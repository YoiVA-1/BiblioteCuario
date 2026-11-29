using System;
using System.IO;
using System.Runtime.Serialization;
using Microsoft.Data.Sqlite;

namespace biblioteca1.Data
{
    public class Database
    {
        private readonly string _connectionString;

        public Database()
        {
            // Carpeta local segura del usuario en el sistema operativo
            string appData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            string carpetaApp = Path.Combine(appData, "SistemaBiblioteca");
            Directory.CreateDirectory(carpetaApp);

            string rutaDb = Path.Combine(carpetaApp, "biblioteca.db");

            // cadena de conexión de forma segura
            var builder = new SqliteConnectionStringBuilder
            {
                DataSource = rutaDb,
                Mode = SqliteOpenMode.ReadWriteCreate,
                ForeignKeys = true // Muy importante: activa las claves foráneas en SQLite
            };

            _connectionString = builder.ConnectionString;
        }

        public SqliteConnection GetConnection()
        {
            var connection = new SqliteConnection(_connectionString);
            try
            {
                connection.Open();

                using var pragmaCmd = connection.CreateCommand();
                pragmaCmd.CommandText = "PRAGMA foreign_keys = ON;";
                pragmaCmd.ExecuteNonQuery();

                return connection;
            }
            catch
            {
                connection.Dispose();
                throw;
            }
        }

        public void Initialize()
        {
            using var connection = GetConnection();
            using var command = connection.CreateCommand();

            command.CommandText = """
    CREATE TABLE IF NOT EXISTS libros (
        id INTEGER PRIMARY KEY,
        isbn TEXT NOT NULL UNIQUE,
        titulo TEXT NOT NULL CHECK(length(trim(titulo)) > 0),
        autor TEXT NOT NULL,
        anio INTEGER NOT NULL CHECK(anio > 0),
        categoria TEXT NOT NULL DEFAULT '',
        disponible INTEGER NOT NULL DEFAULT 1 CHECK(disponible IN (0, 1))
    ) STRICT;

    CREATE TABLE IF NOT EXISTS usuarios (
        id INTEGER PRIMARY KEY,
        documento TEXT NOT NULL UNIQUE,
        nombre TEXT NOT NULL,
        apellido TEXT NOT NULL DEFAULT '',
        email TEXT NOT NULL DEFAULT '',
        telefono TEXT NOT NULL DEFAULT '',
        activo INTEGER NOT NULL DEFAULT 1 CHECK(activo IN (0, 1))
    ) STRICT;

    CREATE TABLE IF NOT EXISTS prestamos (
        id INTEGER PRIMARY KEY,
        libro_id INTEGER NOT NULL,
        usuario_id INTEGER NOT NULL,
        fecha_prestamo TEXT NOT NULL,
        fecha_limite TEXT NOT NULL,
        fecha_devolucion TEXT NULL,
        estado TEXT NOT NULL,
        FOREIGN KEY (libro_id) REFERENCES libros(id),
        FOREIGN KEY (usuario_id) REFERENCES usuarios(id)
    ) STRICT;
    """;

            command.ExecuteNonQuery();
        }
    }
}