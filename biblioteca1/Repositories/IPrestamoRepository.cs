using System.Collections.Generic;
using biblioteca1.models;

namespace biblioteca1.Repositories
{
    public interface IPrestamoRepository
    {
        long Crear(Prestamo prestamo);
        IReadOnlyList<Prestamo> ObtenerTodos();
        Prestamo? ObtenerPorId(long id);
        bool Actualizar(Prestamo prestamo);
        bool Eliminar(long id);
    }
}