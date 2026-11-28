using System.Collections.Generic;
using Microsoft.Data.Sqlite;
using biblioteca1.Data;
using biblioteca1.models;

namespace biblioteca1.Repositories
{
    public class LibroRepository : ILibroRepository
    {
        private readonly Database _database;

        public LibroRepository(Database database)
        {
            _database = database;
        }

        public long Crear(Libro libro)
        {
            using var connection = _database.GetConnection();
            using var command = connection.CreateCommand();

            command.CommandText = """
                INSERT INTO libros (isbn, titulo, autor, anio, categoria, disponible)
                VALUES (@isbn, @titulo, @autor, @anio, @categoria, @disponible)
                RETURNING id;
                """;

            command.Parameters.AddWithValue("@isbn", libro.Isbn);
            command.Parameters.AddWithValue("@titulo", libro.LibroTitulo);
            command.Parameters.AddWithValue("@autor", libro.LibroAutor);
            command.Parameters.AddWithValue("@anio", libro.LibroAño);
            command.Parameters.AddWithValue("@categoria", libro.LibroCategoria);
            command.Parameters.AddWithValue("@disponible", libro.LibroDisponible ? 1 : 0);

            object? result = command.ExecuteScalar();
            return result is long id ? id : 0L;
        }

        public IReadOnlyList<Libro> ObtenerTodos()
        {
            var libros = new List<Libro>();

            using var connection = _database.GetConnection();
            using var command = connection.CreateCommand();
            command.CommandText = """
                SELECT id, isbn, titulo, autor, anio, categoria, disponible
                FROM libros;
                """;

            using var reader = command.ExecuteReader();
            while (reader.Read())
            {
                libros.Add(MapearLibro(reader));
            }

            return libros;
        }

        public Libro? ObtenerPorId(long id)
        {
            using var connection = _database.GetConnection();
            using var command = connection.CreateCommand();

            command.CommandText = """
                SELECT id, isbn, titulo, autor, anio, categoria, disponible
                FROM libros
                WHERE id = @id;
                """;
            command.Parameters.AddWithValue("@id", id);

            using var reader = command.ExecuteReader();
            if (reader.Read())
            {
                return MapearLibro(reader);
            }

            return null;
        }

        public bool Actualizar(Libro libro)
        {
            using var connection = _database.GetConnection();
            using var command = connection.CreateCommand();

            command.CommandText = """
                UPDATE libros
                SET isbn = @isbn,
                    titulo = @titulo,
                    autor = @autor,
                    anio = @anio,
                    categoria = @categoria,
                    disponible = @disponible
                WHERE id = @id;
                """;

            command.Parameters.AddWithValue("@id", libro.LibroId);
            command.Parameters.AddWithValue("@isbn", libro.Isbn);
            command.Parameters.AddWithValue("@titulo", libro.LibroTitulo);
            command.Parameters.AddWithValue("@autor", libro.LibroAutor);
            command.Parameters.AddWithValue("@anio", libro.LibroAño);
            command.Parameters.AddWithValue("@categoria", libro.LibroCategoria);
            command.Parameters.AddWithValue("@disponible", libro.LibroDisponible ? 1 : 0);

            int filasAfectadas = command.ExecuteNonQuery();
            return filasAfectadas > 0;
        }

        public bool Eliminar(long id)
        {
            using var connection = _database.GetConnection();
            using var command = connection.CreateCommand();

            command.CommandText = "DELETE FROM libros WHERE id = @id;";
            command.Parameters.AddWithValue("@id", id);

            int filasAfectadas = command.ExecuteNonQuery();
            return filasAfectadas > 0;
        }

        private static Libro MapearLibro(SqliteDataReader reader)
        {
            return new Libro
            {
                LibroId = reader.GetInt32(reader.GetOrdinal("id")),
                Isbn = reader.GetString(reader.GetOrdinal("isbn")),
                LibroTitulo = reader.GetString(reader.GetOrdinal("titulo")),
                LibroAutor = reader.GetString(reader.GetOrdinal("autor")),
                LibroAño = reader.GetInt32(reader.GetOrdinal("anio")),
                LibroCategoria = reader.GetString(reader.GetOrdinal("categoria")),
                LibroDisponible = reader.GetInt32(reader.GetOrdinal("disponible")) == 1
            };
        }
    }
}