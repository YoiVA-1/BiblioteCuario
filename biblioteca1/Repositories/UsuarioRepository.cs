using System.Collections.Generic;
using Microsoft.Data.Sqlite;
using biblioteca1.Data;
using biblioteca1.models;

namespace biblioteca1.Repositories
{
    public class UsuarioRepository : IUsuarioRepository
    {
        private readonly Database _database;

        public UsuarioRepository(Database database)
        {
            _database = database;
        }

        public long Crear(Usuario usuario)
        {
            using var connection = _database.GetConnection();
            using var command = connection.CreateCommand();

            command.CommandText = """
                INSERT INTO usuarios (documento, nombre, apellido, email, telefono, activo)
                VALUES (@documento, @nombre, @apellido, @email, @telefono, @activo)
                RETURNING id;
                """;

            command.Parameters.AddWithValue("@documento", usuario.Documento);
            command.Parameters.AddWithValue("@nombre", usuario.UsuarioNombre);
            command.Parameters.AddWithValue("@apellido", usuario.UsuarioApellido);
            command.Parameters.AddWithValue("@email", usuario.UsuarioEmail);
            command.Parameters.AddWithValue("@telefono", usuario.UsuarioTelefono);
            command.Parameters.AddWithValue("@activo", usuario.Activo ? 1 : 0);

            object? result = command.ExecuteScalar();
            return result is long id ? id : 0L;
        }

        public IReadOnlyList<Usuario> ObtenerTodos()
        {
            var usuarios = new List<Usuario>();

            using var connection = _database.GetConnection();
            using var command = connection.CreateCommand();
            command.CommandText = """
                SELECT id, documento, nombre, apellido, email, telefono, activo
                FROM usuarios;
                """;

            using var reader = command.ExecuteReader();
            while (reader.Read())
            {
                usuarios.Add(MapearUsuario(reader));
            }

            return usuarios;
        }

        public Usuario? ObtenerPorId(long id)
        {
            using var connection = _database.GetConnection();
            using var command = connection.CreateCommand();

            command.CommandText = """
                SELECT id, documento, nombre, apellido, email, telefono, activo
                FROM usuarios
                WHERE id = @id;
                """;
            command.Parameters.AddWithValue("@id", id);

            using var reader = command.ExecuteReader();
            if (reader.Read())
            {
                return MapearUsuario(reader);
            }

            return null;
        }

        public bool Actualizar(Usuario usuario)
        {
            using var connection = _database.GetConnection();
            using var command = connection.CreateCommand();

            command.CommandText = """
                UPDATE usuarios
                SET documento = @documento,
                    nombre = @nombre,
                    apellido = @apellido,
                    email = @email,
                    telefono = @telefono,
                    activo = @activo
                WHERE id = @id;
                """;

            command.Parameters.AddWithValue("@id", usuario.UsuarioId);
            command.Parameters.AddWithValue("@documento", usuario.Documento);
            command.Parameters.AddWithValue("@nombre", usuario.UsuarioNombre);
            command.Parameters.AddWithValue("@apellido", usuario.UsuarioApellido);
            command.Parameters.AddWithValue("@email", usuario.UsuarioEmail);
            command.Parameters.AddWithValue("@telefono", usuario.UsuarioTelefono);
            command.Parameters.AddWithValue("@activo", usuario.Activo ? 1 : 0);

            int filasAfectadas = command.ExecuteNonQuery();
            return filasAfectadas > 0;
        }

        public bool Eliminar(long id)
        {
            using var connection = _database.GetConnection();
            using var command = connection.CreateCommand();

            command.CommandText = "DELETE FROM usuarios WHERE id = @id;";
            command.Parameters.AddWithValue("@id", id);

            int filasAfectadas = command.ExecuteNonQuery();
            return filasAfectadas > 0;
        }

        private static Usuario MapearUsuario(SqliteDataReader reader)
        {
            return new Usuario
            {
                UsuarioId = reader.GetInt32(reader.GetOrdinal("id")),
                Documento = reader.GetString(reader.GetOrdinal("documento")),
                UsuarioNombre = reader.GetString(reader.GetOrdinal("nombre")),
                UsuarioApellido = reader.GetString(reader.GetOrdinal("apellido")),
                UsuarioEmail = reader.GetString(reader.GetOrdinal("email")),
                UsuarioTelefono = reader.GetString(reader.GetOrdinal("telefono")),
                Activo = reader.GetInt32(reader.GetOrdinal("activo")) == 1
            };
        }
    }
}