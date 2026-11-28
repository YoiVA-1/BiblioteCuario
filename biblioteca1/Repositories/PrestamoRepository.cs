using System;
using System.Collections.Generic;
using System.Globalization;
using Microsoft.Data.Sqlite;
using biblioteca1.Data;
using biblioteca1.models;

namespace biblioteca1.Repositories
{
    public class PrestamoRepository : IPrestamoRepository
    {
        private readonly Database _database;

        public PrestamoRepository(Database database)
        {
            _database = database;
        }

        public long Crear(Prestamo prestamo)
        {
            using var connection = _database.GetConnection();
            using var command = connection.CreateCommand();

            command.CommandText = """
                INSERT INTO prestamos (libro_id, usuario_id, fecha_prestamo, fecha_limite, fecha_devolucion, estado)
                VALUES (@libroId, @usuarioId, @fechaPrestamo, @fechaLimite, @fechaDevolucion, @estado)
                RETURNING id;
                """;

            int libroId = prestamo.LibroID?.LibroId ?? 0;
            int usuarioId = prestamo.UsuarioID?.UsuarioId ?? 0;

            command.Parameters.AddWithValue("@libroId", libroId);
            command.Parameters.AddWithValue("@usuarioId", usuarioId);
            command.Parameters.AddWithValue("@fechaPrestamo", prestamo.FechaPrestamo.ToString("O"));
            command.Parameters.AddWithValue("@fechaLimite", prestamo.FechaVencimiento.ToString("O"));
            command.Parameters.AddWithValue(
                "@fechaDevolucion",
                prestamo.FechaDevolucion.HasValue
                    ? prestamo.FechaDevolucion.Value.ToString("O")
                    : DBNull.Value
            );
            command.Parameters.AddWithValue("@estado", prestamo.Estado.ToString());

            object? result = command.ExecuteScalar();
            return result is long id ? id : 0L;
        }

        public IReadOnlyList<Prestamo> ObtenerTodos()
        {
            var prestamos = new List<Prestamo>();

            using var connection = _database.GetConnection();
            using var command = connection.CreateCommand();
            command.CommandText = """
                SELECT id, libro_id, usuario_id, fecha_prestamo, fecha_limite, fecha_devolucion, estado
                FROM prestamos;
                """;

            using var reader = command.ExecuteReader();
            while (reader.Read())
            {
                prestamos.Add(MapearPrestamo(reader));
            }

            return prestamos;
        }

        public Prestamo? ObtenerPorId(long id)
        {
            using var connection = _database.GetConnection();
            using var command = connection.CreateCommand();

            command.CommandText = """
                SELECT id, libro_id, usuario_id, fecha_prestamo, fecha_limite, fecha_devolucion, estado
                FROM prestamos
                WHERE id = @id;
                """;
            command.Parameters.AddWithValue("@id", id);

            using var reader = command.ExecuteReader();
            if (reader.Read())
            {
                return MapearPrestamo(reader);
            }

            return null;
        }

        public bool Actualizar(Prestamo prestamo)
        {
            using var connection = _database.GetConnection();
            using var command = connection.CreateCommand();

            command.CommandText = """
                UPDATE prestamos
                SET libro_id = @libroId,
                    usuario_id = @usuarioId,
                    fecha_prestamo = @fechaPrestamo,
                    fecha_limite = @fechaLimite,
                    fecha_devolucion = @fechaDevolucion,
                    estado = @estado
                WHERE id = @id;
                """;

            int libroId = prestamo.LibroID?.LibroId ?? 0;
            int usuarioId = prestamo.UsuarioID?.UsuarioId ?? 0;

            command.Parameters.AddWithValue("@id", prestamo.prestamoID);
            command.Parameters.AddWithValue("@libroId", libroId);
            command.Parameters.AddWithValue("@usuarioId", usuarioId);
            command.Parameters.AddWithValue("@fechaPrestamo", prestamo.FechaPrestamo.ToString("O"));
            command.Parameters.AddWithValue("@fechaLimite", prestamo.FechaVencimiento.ToString("O"));
            command.Parameters.AddWithValue(
                "@fechaDevolucion",
                prestamo.FechaDevolucion.HasValue
                    ? prestamo.FechaDevolucion.Value.ToString("O")
                    : DBNull.Value
            );
            command.Parameters.AddWithValue("@estado", prestamo.Estado.ToString());

            int filasAfectadas = command.ExecuteNonQuery();
            return filasAfectadas > 0;
        }

        public bool Eliminar(long id)
        {
            using var connection = _database.GetConnection();
            using var command = connection.CreateCommand();

            command.CommandText = "DELETE FROM prestamos WHERE id = @id;";
            command.Parameters.AddWithValue("@id", id);

            int filasAfectadas = command.ExecuteNonQuery();
            return filasAfectadas > 0;
        }

        private static Prestamo MapearPrestamo(SqliteDataReader reader)
        {
            int libroId = reader.GetInt32(reader.GetOrdinal("libro_id"));
            int usuarioId = reader.GetInt32(reader.GetOrdinal("usuario_id"));

            int colDevolucion = reader.GetOrdinal("fecha_devolucion");
            DateTime? fechaDevolucion = reader.IsDBNull(colDevolucion)
                ? null
                : DateTime.Parse(
                    reader.GetString(colDevolucion),
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.RoundtripKind
                );

            DateTime fechaPrestamo = DateTime.Parse(
                reader.GetString(reader.GetOrdinal("fecha_prestamo")),
                CultureInfo.InvariantCulture,
                DateTimeStyles.RoundtripKind
            );

            DateTime fechaLimite = DateTime.Parse(
                reader.GetString(reader.GetOrdinal("fecha_limite")),
                CultureInfo.InvariantCulture,
                DateTimeStyles.RoundtripKind
            );

            string estadoTexto = reader.GetString(reader.GetOrdinal("estado"));
            var estado = Enum.Parse<EstadoPrestamo>(estadoTexto, ignoreCase: true);

            return new Prestamo
            {
                prestamoID = reader.GetInt32(reader.GetOrdinal("id")),
                LibroID = new Libro { LibroId = libroId },
                UsuarioID = new Usuario { UsuarioId = usuarioId },
                FechaPrestamo = fechaPrestamo,
                FechaVencimiento = fechaLimite,
                FechaDevolucion = fechaDevolucion,
                Estado = estado,
                PrestamoActivo = estado == EstadoPrestamo.Activo
            };
        }
    }
}