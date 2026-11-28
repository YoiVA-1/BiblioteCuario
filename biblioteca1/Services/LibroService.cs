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
        private readonly Database? _database;

        public LibroService(ILibroRepository libroRepository, Database? database = null)
        {
            _libroRepository = libroRepository ?? throw new ArgumentNullException(nameof(libroRepository));
            _database = database;
        }

        // --- Operaciones básicas ---
        public long AgregarLibro(Libro libro)
        {
            if (libro == null) throw new ArgumentNullException(nameof(libro));
            if (string.IsNullOrWhiteSpace(libro.LibroTitulo))
                throw new ArgumentException("El título del libro es obligatorio.", nameof(libro));
            if (libro.LibroAño <= 0)
                throw new ArgumentException("El año del libro debe ser mayor que 0.", nameof(libro));

            long idGenerado = _libroRepository.Crear(libro);
            libro.LibroId = (int)idGenerado;
            return idGenerado;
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

        // --- Búsquedas ---
        public Libro? BuscarPorId(int libroId)
        {
            return _libroRepository.ObtenerPorId(libroId);
        }

        public List<Libro> BuscarPorIsbn(string isbnOCodigo)
        {
            if (string.IsNullOrWhiteSpace(isbnOCodigo)) return new List<Libro>();
            string criterio = isbnOCodigo.Trim();

            var todos = _libroRepository.ObtenerTodos();

            var porIsbn = todos
                .Where(l => !string.IsNullOrWhiteSpace(l.Isbn) &&
                            l.Isbn.Contains(criterio, StringComparison.OrdinalIgnoreCase))
                .ToList();

            if (porIsbn.Count > 0) return porIsbn;

            if (int.TryParse(criterio, out int idBuscado))
            {
                return todos.Where(l => l.LibroId == idBuscado).ToList();
            }

            return new List<Libro>();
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

        // --- Ordenación ---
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

        // --- KPIs / Estadísticas ---
        public int ObtenerTotalLibros()
        {
            if (_database != null)
            {
                using var connection = _database.GetConnection();
                using var command = connection.CreateCommand();
                command.CommandText = "SELECT COUNT(*) FROM libros;";
                object? result = command.ExecuteScalar();
                return result is long count ? (int)count : 0;
            }

            return _libroRepository.ObtenerTodos().Count;
        }

        public int ObtenerLibrosDisponibles()
        {
            return _libroRepository.ObtenerTodos().Count(l => l.LibroDisponible);
        }

        public int ObtenerLibrosPrestados()
        {
            return _libroRepository.ObtenerTodos().Count(l => !l.LibroDisponible);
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