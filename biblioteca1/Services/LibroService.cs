using System;
using System.Collections.Generic;
using System.Linq;
using biblioteca1.Data;
using biblioteca1.models;
using biblioteca1.Repositories;

namespace biblioteca1.services
{
    public class LibroService
    {
        private readonly ILibroRepository _libroRepository;
        private readonly Database _database;

        public LibroService(ILibroRepository libroRepository, Database database)
        {
            _libroRepository = libroRepository ?? throw new ArgumentNullException(nameof(libroRepository));
            _database = database ?? throw new ArgumentNullException(nameof(database));
        }

        public void AgregarLibro(Libro libro)
        {
            if (libro == null) throw new ArgumentNullException(nameof(libro));
            if (string.IsNullOrWhiteSpace(libro.LibroTitulo))
                throw new ArgumentException("El título del libro es obligatorio.", nameof(libro));
            if (string.IsNullOrWhiteSpace(libro.LibroAutor))
                throw new ArgumentException("El autor del libro es obligatorio.", nameof(libro));
            if (libro.LibroAño <= 0)
                throw new ArgumentException("El año del libro debe ser mayor que cero.", nameof(libro));

            long id = _libroRepository.Crear(libro);
            libro.LibroId = (int)id;
        }

        public bool EliminarLibro(int libroId)
        {
            return _libroRepository.Eliminar(libroId);
        }

        public bool MarcarNoDisponible(int libroId)
        {
            Libro? libro = _libroRepository.ObtenerPorId(libroId);
            if (libro == null) return false;
            libro.LibroDisponible = false;
            return _libroRepository.Actualizar(libro);
        }

        public List<Libro> ObtenerTodos()
        {
            return _libroRepository.ObtenerTodos().ToList();
        }

        public Libro? BuscarPorId(int libroId)
        {
            return _libroRepository.ObtenerPorId(libroId);
        }

        public List<Libro> BuscarPorIsbn(string isbnOCodigo)
        {
            if (string.IsNullOrWhiteSpace(isbnOCodigo)) return new List<Libro>();
            string criterio = isbnOCodigo.Trim();

            if (int.TryParse(criterio, out int idBuscado))
            {
                var porId = _libroRepository.ObtenerPorId(idBuscado);
                return porId != null ? new List<Libro> { porId } : new List<Libro>();
            }

            return _libroRepository.ObtenerTodos()
                .Where(l => l.LibroId.ToString().Equals(criterio, StringComparison.OrdinalIgnoreCase))
                .ToList();
        }

        public List<Libro> BuscarPorTitulo(string titulo)
        {
            if (string.IsNullOrWhiteSpace(titulo)) return new List<Libro>();
            string criterio = titulo.Trim();
            return _libroRepository.ObtenerTodos()
                .Where(l => l.LibroTitulo.Contains(criterio, StringComparison.OrdinalIgnoreCase))
                .ToList();
        }

        public List<Libro> BuscarPorAutor(string autor)
        {
            if (string.IsNullOrWhiteSpace(autor)) return new List<Libro>();
            string criterio = autor.Trim();
            return _libroRepository.ObtenerTodos()
                .Where(l => l.LibroAutor.Contains(criterio, StringComparison.OrdinalIgnoreCase))
                .ToList();
        }

        public List<Libro> OrdenarPorTitulo()
        {
            return _libroRepository.ObtenerTodos()
                .OrderBy(l => l.LibroTitulo, StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        public List<Libro> OrdenarPorAnio()
        {
            return _libroRepository.ObtenerTodos()
                .OrderBy(l => l.LibroAño)
                .ThenBy(l => l.LibroTitulo, StringComparer.OrdinalIgnoreCase)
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

        public int ObtenerTotalLibros()
        {
            return ContarConEscalar("SELECT COUNT(*) FROM libros;");
        }

        public int ObtenerLibrosDisponibles()
        {
            return ContarConEscalar("SELECT COUNT(*) FROM libros WHERE disponible = 1;");
        }

        public int ObtenerLibrosPrestados()
        {
            return ContarConEscalar("SELECT COUNT(*) FROM libros WHERE disponible = 0;");
        }

        public string ObtenerResumenKpis()
        {
            int total = ObtenerTotalLibros();
            int disponibles = ObtenerLibrosDisponibles();
            int prestados = ObtenerLibrosPrestados();
            return $"KPIs Libros -> Total: {total} | Disponibles: {disponibles} | Prestados: {prestados}";
        }
    }
}