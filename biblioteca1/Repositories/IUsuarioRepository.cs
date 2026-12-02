using System.Collections.Generic;
using biblioteca1.models;

namespace biblioteca1.Repositories
{
    public interface IUsuarioRepository
    {
        long Crear(Usuario usuario);
        IReadOnlyList<Usuario> ObtenerTodos();
        Usuario? ObtenerPorId(long id);
        bool Actualizar(Usuario usuario);
        bool Eliminar(long id);
    }
}