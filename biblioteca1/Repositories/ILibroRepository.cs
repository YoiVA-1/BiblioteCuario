using System.Collections.Generic;
using biblioteca1.models;

namespace biblioteca1.Repositories
{
    public interface ILibroRepository
    {
        long Crear(Libro libro);
        IReadOnlyList<Libro> ObtenerTodos();
        Libro? ObtenerPorId(long id);
        bool Actualizar(Libro libro);
        bool Eliminar(long id);
    }
}