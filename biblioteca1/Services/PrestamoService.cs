using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Data.Sqlite;
using biblioteca1.Data;
using biblioteca1.models;
using biblioteca1.Repositories;

namespace biblioteca1.services
{
    public class PrestamoService
    {
        private readonly IPrestamoRepository _prestamoRepository;
        private readonly ILibroRepository? _libroRepository;
        private readonly Database? _database;

        public PrestamoService(
            IPrestamoRepository prestamoRepository,
            ILibroRepository? libroRepository = null,
            Database? database = null)
        {
            _prestamoRepository = prestamoRepository ?? throw new ArgumentNullException(nameof(prestamoRepository));
            _libroRepository = libroRepository;
            _database = database;
        }

        // --- Operaciones básicas con transacciones ---
        public long AgregarPrestamo(Prestamo prestamo)
        {
            if (prestamo == null) throw new ArgumentNullException(nameof(prestamo));

            int libroId = prestamo.LibroID?.LibroId ?? 0;
            int usuarioId = prestamo.UsuarioID?.UsuarioId ?? 0;

            if (libroId <= 0)
                throw new ArgumentException("Debe indicar un libro válido para el préstamo.", nameof(prestamo));
            if (usuarioId <= 0)
                throw new ArgumentException("Debe indicar un usuario válido para el préstamo.", nameof(prestamo));

            if (_libroRepository != null)
            {
                Libro? libro = _libroRepository.ObtenerPorId(libroId);
                if (libro == null)
                    throw new InvalidOperationException($"No existe un libro con ID {libroId}.");
                if (!libro.LibroDisponible)
                    throw new InvalidOperationException($"El libro '{libro.LibroTitulo}' (ID {libroId}) no está disponible para préstamo.");
            }

            prestamo.EstaVencido();

            if (_database == null)
            {
                long idSimple = _prestamoRepository.Crear(prestamo);
                prestamo.prestamoID = (int)idSimple;
                return idSimple;
            }

            using var connection = _database.GetConnection();
            using var transaction = connection.BeginTransaction();

            try
            {
                // 1. Insertar préstamo
                using var insertCmd = connection.CreateCommand();
                insertCmd.Transaction = transaction;
                insertCmd.CommandText = """
                    INSERT INTO prestamos (libro_id, usuario_id, fecha_prestamo, fecha_limite, fecha_devolucion, estado)
                    VALUES (@libroId, @usuarioId, @fechaPrestamo, @fechaLimite, @fechaDevolucion, @estado)
                    RETURNING id;
                    """;

                insertCmd.Parameters.AddWithValue("@libroId", libroId);
                insertCmd.Parameters.AddWithValue("@usuarioId", usuarioId);
                insertCmd.Parameters.AddWithValue("@fechaPrestamo", prestamo.FechaPrestamo.ToString("O"));
                insertCmd.Parameters.AddWithValue("@fechaLimite", prestamo.FechaVencimiento.ToString("O"));
                insertCmd.Parameters.AddWithValue(
                    "@fechaDevolucion",
                    prestamo.FechaDevolucion.HasValue
                        ? prestamo.FechaDevolucion.Value.ToString("O")
                        : DBNull.Value
                );
                insertCmd.Parameters.AddWithValue("@estado", prestamo.Estado.ToString());

                object? idResult = insertCmd.ExecuteScalar();
                long nuevoId = idResult is long idGenerado ? idGenerado : 0L;

                // 2. Marcar libro como no disponible (disponible = 0)
                using var updateLibroCmd = connection.CreateCommand();
                updateLibroCmd.Transaction = transaction;
                updateLibroCmd.CommandText = """
                    UPDATE libros
                    SET disponible = 0
                    WHERE id = @libroId AND disponible = 1;
                    """;
                updateLibroCmd.Parameters.AddWithValue("@libroId", libroId);

                int filasLibro = updateLibroCmd.ExecuteNonQuery();
                if (filasLibro == 0)
                {
                    throw new InvalidOperationException("No se pudo marcar el libro como no disponible (puede que ya esté prestado).");
                }

                transaction.Commit();

                prestamo.prestamoID = (int)nuevoId;
                prestamo.PrestamoActivo = prestamo.Estado == EstadoPrestamo.Activo;
                if (prestamo.LibroID != null) prestamo.LibroID.LibroDisponible = false;

                return nuevoId;
            }
            catch (SqliteException ex)
            {
                transaction.Rollback();
                throw new InvalidOperationException($"Error de base de datos al registrar el préstamo (código {ex.SqliteErrorCode}): {ex.Message}", ex);
            }
            catch
            {
                transaction.Rollback();
                throw;
            }
        }

        public bool EliminarPrestamo(int idPrestamo)
        {
            Prestamo? prestamo = _prestamoRepository.ObtenerPorId(idPrestamo);
            if (prestamo == null) return false;

            if (_database == null)
            {
                return _prestamoRepository.Eliminar(idPrestamo);
            }

            using var connection = _database.GetConnection();
            using var transaction = connection.BeginTransaction();

            try
            {
                int libroId = prestamo.LibroID?.LibroId ?? 0;

                using var deleteCmd = connection.CreateCommand();
                deleteCmd.Transaction = transaction;
                deleteCmd.CommandText = "DELETE FROM prestamos WHERE id = @id;";
                deleteCmd.Parameters.AddWithValue("@id", idPrestamo);
                int borrados = deleteCmd.ExecuteNonQuery();

                if (borrados > 0 && libroId > 0)
                {
                    using var libroCmd = connection.CreateCommand();
                    libroCmd.Transaction = transaction;
                    libroCmd.CommandText = "UPDATE libros SET disponible = 1 WHERE id = @libroId;";
                    libroCmd.Parameters.AddWithValue("@libroId", libroId);
                    libroCmd.ExecuteNonQuery();
                }

                transaction.Commit();
                return borrados > 0;
            }
            catch (SqliteException ex)
            {
                transaction.Rollback();
                throw new InvalidOperationException($"Error de base de datos al eliminar el préstamo (código {ex.SqliteErrorCode}): {ex.Message}", ex);
            }
            catch
            {
                transaction.Rollback();
                throw;
            }
        }

        public bool RegistrarDevolucion(int idPrestamo, DateTime? fechaDevolucion = null)
        {
            Prestamo? prestamo = _prestamoRepository.ObtenerPorId(idPrestamo);
            if (prestamo == null) return false;

            DateTime fechaDev = fechaDevolucion ?? DateTime.Now;
            int libroId = prestamo.LibroID?.LibroId ?? 0;

            if (_database == null)
            {
                prestamo.FechaDevolucion = fechaDev;
                prestamo.Estado = EstadoPrestamo.Devuelto;
                prestamo.PrestamoActivo = false;
                if (prestamo.LibroID != null) prestamo.LibroID.LibroDisponible = true;
                return _prestamoRepository.Actualizar(prestamo);
            }

            using var connection = _database.GetConnection();
            using var transaction = connection.BeginTransaction();

            try
            {
                // 1. Actualizar préstamo a Devuelto y registrar fecha_devolucion
                using var updatePrestamoCmd = connection.CreateCommand();
                updatePrestamoCmd.Transaction = transaction;
                updatePrestamoCmd.CommandText = """
                    UPDATE prestamos
                    SET fecha_devolucion = @fechaDevolucion,
                        estado = @estado
                    WHERE id = @id;
                    """;
                updatePrestamoCmd.Parameters.AddWithValue("@id", idPrestamo);
                updatePrestamoCmd.Parameters.AddWithValue("@fechaDevolucion", fechaDev.ToString("O"));
                updatePrestamoCmd.Parameters.AddWithValue("@estado", EstadoPrestamo.Devuelto.ToString());
                int filasPrestamo = updatePrestamoCmd.ExecuteNonQuery();

                // 2. Marcar libro como disponible (disponible = 1)
                if (filasPrestamo > 0 && libroId > 0)
                {
                    using var updateLibroCmd = connection.CreateCommand();
                    updateLibroCmd.Transaction = transaction;
                    updateLibroCmd.CommandText = """
                        UPDATE libros
                        SET disponible = 1
                        WHERE id = @libroId;
                        """;
                    updateLibroCmd.Parameters.AddWithValue("@libroId", libroId);
                    updateLibroCmd.ExecuteNonQuery();
                }

                transaction.Commit();

                prestamo.FechaDevolucion = fechaDev;
                prestamo.Estado = EstadoPrestamo.Devuelto;
                prestamo.PrestamoActivo = false;
                if (prestamo.LibroID != null) prestamo.LibroID.LibroDisponible = true;

                return filasPrestamo > 0;
            }
            catch (SqliteException ex)
            {
                transaction.Rollback();
                throw new InvalidOperationException($"Error de base de datos al registrar la devolución (código {ex.SqliteErrorCode}): {ex.Message}", ex);
            }
            catch
            {
                transaction.Rollback();
                throw;
            }
        }

        public List<Prestamo> ObtenerTodos()
        {
            var lista = _prestamoRepository.ObtenerTodos().ToList();
            foreach (var p in lista) p.EstaVencido();
            return lista;
        }

        // --- Búsquedas ---
        public Prestamo? BuscarPorId(int idPrestamo)
        {
            Prestamo? prestamo = _prestamoRepository.ObtenerPorId(idPrestamo);
            prestamo?.EstaVencido();
            return prestamo;
        }

        public List<Prestamo> BuscarPorEstado(EstadoPrestamo estado)
        {
            var lista = _prestamoRepository.ObtenerTodos().ToList();
            foreach (var p in lista) p.EstaVencido();
            return lista.Where(p => p.Estado == estado).ToList();
        }

        // --- Ordenación ---
        public List<Prestamo> OrdenarPorFechaLimite()
        {
            return _prestamoRepository.ObtenerTodos()
                .OrderBy(p => p.FechaVencimiento)
                .ToList();
        }

        // --- KPIs / Estadísticas ---
        public int ObtenerTotalPrestamos()
        {
            return _prestamoRepository.ObtenerTodos().Count;
        }

        public int ObtenerPrestamosActivos()
        {
            if (_database != null)
            {
                using var connection = _database.GetConnection();
                using var command = connection.CreateCommand();
                command.CommandText = "SELECT COUNT(*) FROM prestamos WHERE estado = @estado;";
                command.Parameters.AddWithValue("@estado", EstadoPrestamo.Activo.ToString());
                object? result = command.ExecuteScalar();
                return result is long count ? (int)count : 0;
            }

            var lista = _prestamoRepository.ObtenerTodos().ToList();
            foreach (var p in lista) p.EstaVencido();
            return lista.Count(p => p.Estado == EstadoPrestamo.Activo);
        }

        public int ObtenerPrestamosVencidos()
        {
            var lista = _prestamoRepository.ObtenerTodos().ToList();
            foreach (var p in lista) p.EstaVencido();
            return lista.Count(p => p.Estado == EstadoPrestamo.Vencido);
        }

        public int ObtenerPrestamosDevueltos()
        {
            var lista = _prestamoRepository.ObtenerTodos().ToList();
            foreach (var p in lista) p.EstaVencido();
            return lista.Count(p => p.Estado == EstadoPrestamo.Devuelto);
        }

        public double ObtenerPromedioDiasPrestamo()
        {
            var lista = _prestamoRepository.ObtenerTodos().ToList();
            if (lista.Count == 0) return 0.0;
            return lista.Average(p => Math.Max(0, p.DiasTranscurridos()));
        }

        public string ObtenerResumenKpis()
        {
            int total = ObtenerTotalPrestamos();
            int activos = ObtenerPrestamosActivos();
            int vencidos = ObtenerPrestamosVencidos();
            int devueltos = ObtenerPrestamosDevueltos();
            double promedioDias = ObtenerPromedioDiasPrestamo();

            return $"KPIs Préstamos -> Total: {total} | Activos: {activos} | Vencidos: {vencidos} | Devueltos: {devueltos} | Promedio días: {promedioDias:F1}";
        }
    }
}