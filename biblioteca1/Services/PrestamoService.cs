using System;
using System.Collections.Generic;
using System.Linq;
using biblioteca1.Data;
using biblioteca1.models;
using biblioteca1.Repositories;

namespace biblioteca1.services
{
    public class PrestamoService
    {
        private readonly IPrestamoRepository _prestamoRepository;
        private readonly ILibroRepository _libroRepository;
        private readonly Database _database;

        public PrestamoService(IPrestamoRepository prestamoRepository, ILibroRepository libroRepository, Database database)
        {
            _prestamoRepository = prestamoRepository ?? throw new ArgumentNullException(nameof(prestamoRepository));
            _libroRepository = libroRepository ?? throw new ArgumentNullException(nameof(libroRepository));
            _database = database ?? throw new ArgumentNullException(nameof(database));
        }

        public void AgregarPrestamo(Prestamo prestamo)
        {
            if (prestamo == null) throw new ArgumentNullException(nameof(prestamo));
            if (prestamo.UsuarioID == null || prestamo.UsuarioID.UsuarioId <= 0)
                throw new ArgumentException("El préstamo requiere un usuario válido.", nameof(prestamo));
            if (prestamo.LibroID == null || prestamo.LibroID.LibroId <= 0)
                throw new ArgumentException("El préstamo requiere un libro válido.", nameof(prestamo));

            prestamo.EstaVencido();

            using var connection = _database.GetConnection();
            using var transaction = connection.BeginTransaction();

            try
            {
                using var checkCmd = connection.CreateCommand();
                checkCmd.Transaction = transaction;
                checkCmd.CommandText = "SELECT disponible FROM libros WHERE id = @libroId;";
                checkCmd.Parameters.AddWithValue("@libroId", prestamo.LibroID.LibroId);

                object? dispObj = checkCmd.ExecuteScalar();
                if (dispObj == null || dispObj == DBNull.Value)
                    throw new InvalidOperationException("El libro seleccionado no existe en la base de datos.");

                int disponible = Convert.ToInt32(dispObj);
                if (disponible == 0)
                    throw new InvalidOperationException("El libro no está disponible para préstamo.");

                using var insertCmd = connection.CreateCommand();
                insertCmd.Transaction = transaction;
                insertCmd.CommandText = """
                    INSERT INTO prestamos (libro_id, usuario_id, fecha_prestamo, fecha_limite, fecha_devolucion, estado)
                    VALUES (@libroId, @usuarioId, @fechaPrestamo, @fechaLimite, @fechaDevolucion, @estado);
                    SELECT last_insert_rowid();
                    """;
                insertCmd.Parameters.AddWithValue("@libroId", prestamo.LibroID.LibroId);
                insertCmd.Parameters.AddWithValue("@usuarioId", prestamo.UsuarioID.UsuarioId);
                insertCmd.Parameters.AddWithValue("@fechaPrestamo", prestamo.FechaPrestamo.ToString("o"));
                insertCmd.Parameters.AddWithValue("@fechaLimite", prestamo.FechaVencimiento.ToString("o"));
                insertCmd.Parameters.AddWithValue("@fechaDevolucion", prestamo.FechaDevolucion.HasValue ? prestamo.FechaDevolucion.Value.ToString("o") : DBNull.Value);
                insertCmd.Parameters.AddWithValue("@estado", prestamo.Estado.ToString());

                object? newId = insertCmd.ExecuteScalar();
                if (newId != null && newId != DBNull.Value)
                {
                    prestamo.prestamoID = Convert.ToInt32(newId);
                }

                using var updateLibroCmd = connection.CreateCommand();
                updateLibroCmd.Transaction = transaction;
                updateLibroCmd.CommandText = "UPDATE libros SET disponible = 0 WHERE id = @libroId;";
                updateLibroCmd.Parameters.AddWithValue("@libroId", prestamo.LibroID.LibroId);
                updateLibroCmd.ExecuteNonQuery();

                transaction.Commit();
                prestamo.LibroID.LibroDisponible = false;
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

            using var connection = _database.GetConnection();
            using var transaction = connection.BeginTransaction();

            try
            {
                using var delCmd = connection.CreateCommand();
                delCmd.Transaction = transaction;
                delCmd.CommandText = "DELETE FROM prestamos WHERE id = @id;";
                delCmd.Parameters.AddWithValue("@id", idPrestamo);
                int rows = delCmd.ExecuteNonQuery();

                if (rows > 0 && prestamo.LibroID != null && prestamo.Estado != EstadoPrestamo.Devuelto)
                {
                    using var updCmd = connection.CreateCommand();
                    updCmd.Transaction = transaction;
                    updCmd.CommandText = "UPDATE libros SET disponible = 1 WHERE id = @libroId;";
                    updCmd.Parameters.AddWithValue("@libroId", prestamo.LibroID.LibroId);
                    updCmd.ExecuteNonQuery();
                }

                transaction.Commit();
                return rows > 0;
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

            using var connection = _database.GetConnection();
            using var transaction = connection.BeginTransaction();

            try
            {
                using var updPrestamo = connection.CreateCommand();
                updPrestamo.Transaction = transaction;
                updPrestamo.CommandText = """
                    UPDATE prestamos
                    SET fecha_devolucion = @fechaDev, estado = @estado
                    WHERE id = @id;
                    """;
                updPrestamo.Parameters.AddWithValue("@fechaDev", fechaDev.ToString("o"));
                updPrestamo.Parameters.AddWithValue("@estado", EstadoPrestamo.Devuelto.ToString());
                updPrestamo.Parameters.AddWithValue("@id", idPrestamo);
                int rows = updPrestamo.ExecuteNonQuery();

                if (rows == 0)
                {
                    transaction.Rollback();
                    return false;
                }

                if (prestamo.LibroID != null)
                {
                    using var updLibro = connection.CreateCommand();
                    updLibro.Transaction = transaction;
                    updLibro.CommandText = "UPDATE libros SET disponible = 1 WHERE id = @libroId;";
                    updLibro.Parameters.AddWithValue("@libroId", prestamo.LibroID.LibroId);
                    updLibro.ExecuteNonQuery();
                    prestamo.LibroID.LibroDisponible = true;
                }

                transaction.Commit();
                prestamo.FechaDevolucion = fechaDev;
                prestamo.Estado = EstadoPrestamo.Devuelto;
                prestamo.PrestamoActivo = false;
                return true;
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

        public Prestamo? BuscarPorId(int idPrestamo)
        {
            Prestamo? prestamo = _prestamoRepository.ObtenerPorId(idPrestamo);
            prestamo?.EstaVencido();
            return prestamo;
        }

        public List<Prestamo> BuscarPorEstado(EstadoPrestamo estado)
        {
            return ObtenerTodos().Where(p => p.Estado == estado).ToList();
        }

        public List<Prestamo> OrdenarPorFechaLimite()
        {
            return ObtenerTodos()
                .OrderBy(p => p.FechaVencimiento)
                .ToList();
        }

        private int ContarConEscalar(string sql)
        {
            using var connection = _database.GetConnection();
            using var cmd = connection.CreateCommand();
            cmd.CommandText = sql;
            object? result = cmd.ExecuteScalar();
            return result == null || result == DBNull.Value ? 0 : Convert.ToInt32(result);
        }

        public int ObtenerTotalPrestamos()
        {
            return ContarConEscalar("SELECT COUNT(*) FROM prestamos;");
        }

        public int ObtenerPrestamosActivos()
        {
            return ObtenerTodos().Count(p => p.Estado == EstadoPrestamo.Activo);
        }

        public int ObtenerPrestamosVencidos()
        {
            return ObtenerTodos().Count(p => p.Estado == EstadoPrestamo.Vencido);
        }

        public int ObtenerPrestamosDevueltos()
        {
            return ContarConEscalar($"SELECT COUNT(*) FROM prestamos WHERE estado = '{EstadoPrestamo.Devuelto}';");
        }

        public double ObtenerPromedioDiasPrestamo()
        {
            var lista = ObtenerTodos();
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