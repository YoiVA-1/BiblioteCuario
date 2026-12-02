using System;
using System.Collections.Generic;
using System.Linq;
using biblioteca1.Data;
using biblioteca1.models;
using biblioteca1.Repositories;

namespace biblioteca1.services
{
    public class UsuarioService
    {
        private readonly IUsuarioRepository _usuarioRepository;
        private readonly Database _database;

        public UsuarioService(IUsuarioRepository usuarioRepository, Database database)
        {
            _usuarioRepository = usuarioRepository ?? throw new ArgumentNullException(nameof(usuarioRepository));
            _database = database ?? throw new ArgumentNullException(nameof(database));
        }

        public void AgregarUsuario(Usuario usuario)
        {
            if (usuario == null) throw new ArgumentNullException(nameof(usuario));
            if (string.IsNullOrWhiteSpace(usuario.UsuarioNombre))
                throw new ArgumentException("El nombre del usuario es obligatorio.", nameof(usuario));

            long id = _usuarioRepository.Crear(usuario);
            usuario.UsuarioId = (int)id;
        }

        public bool EliminarUsuario(int usuarioId)
        {
            return _usuarioRepository.Eliminar(usuarioId);
        }

        public bool DesactivarUsuario(int usuarioId)
        {
            Usuario? usuario = _usuarioRepository.ObtenerPorId(usuarioId);
            if (usuario == null) return false;
            usuario.Activo = false;
            return _usuarioRepository.Actualizar(usuario);
        }

        public List<Usuario> ObtenerTodos()
        {
            return _usuarioRepository.ObtenerTodos().ToList();
        }

        public Usuario? BuscarPorDocumentoOId(int usuarioId)
        {
            return _usuarioRepository.ObtenerPorId(usuarioId);
        }

        public List<Usuario> BuscarPorDocumento(string documento)
        {
            if (string.IsNullOrWhiteSpace(documento)) return new List<Usuario>();
            string criterio = documento.Trim();

            if (int.TryParse(criterio, out int id))
            {
                var porId = _usuarioRepository.ObtenerPorId(id);
                return porId != null ? new List<Usuario> { porId } : new List<Usuario>();
            }

            return _usuarioRepository.ObtenerTodos()
                .Where(u => u.UsuarioId.ToString().Equals(criterio, StringComparison.OrdinalIgnoreCase))
                .ToList();
        }

        public List<Usuario> BuscarPorNombre(string nombre)
        {
            if (string.IsNullOrWhiteSpace(nombre)) return new List<Usuario>();
            string criterio = nombre.Trim();

            return _usuarioRepository.ObtenerTodos()
                .Where(u =>
                    u.UsuarioNombre.Contains(criterio, StringComparison.OrdinalIgnoreCase) ||
                    u.UsuarioApellido.Contains(criterio, StringComparison.OrdinalIgnoreCase))
                .ToList();
        }

        public List<Usuario> OrdenarPorNombre()
        {
            return _usuarioRepository.ObtenerTodos()
                .OrderBy(u => u.UsuarioNombre, StringComparer.OrdinalIgnoreCase)
                .ThenBy(u => u.UsuarioApellido, StringComparer.OrdinalIgnoreCase)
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

        public int ObtenerTotalUsuarios()
        {
            return ContarConEscalar("SELECT COUNT(*) FROM usuarios;");
        }

        public int ObtenerUsuariosActivos()
        {
            return ContarConEscalar("SELECT COUNT(*) FROM usuarios WHERE activo = 1;");
        }

        public int ObtenerUsuariosInactivos()
        {
            return ContarConEscalar("SELECT COUNT(*) FROM usuarios WHERE activo = 0;");
        }

        public string ObtenerResumenKpis()
        {
            int total = ObtenerTotalUsuarios();
            int activos = ObtenerUsuariosActivos();
            int inactivos = ObtenerUsuariosInactivos();
            return $"KPIs Usuarios -> Total: {total} | Activos: {activos} | Inactivos: {inactivos}";
        }
    }
}