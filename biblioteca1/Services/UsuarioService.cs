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
        private readonly Database? _database;

        public UsuarioService(IUsuarioRepository usuarioRepository, Database? database = null)
        {
            _usuarioRepository = usuarioRepository ?? throw new ArgumentNullException(nameof(usuarioRepository));
            _database = database;
        }

        // --- Operaciones básicas ---
        public long AgregarUsuario(Usuario usuario)
        {
            if (usuario == null) throw new ArgumentNullException(nameof(usuario));
            if (string.IsNullOrWhiteSpace(usuario.UsuarioNombre))
                throw new ArgumentException("El nombre del usuario es obligatorio.", nameof(usuario));

            long idGenerado = _usuarioRepository.Crear(usuario);
            usuario.UsuarioId = (int)idGenerado;
            return idGenerado;
        }

        public bool EliminarUsuario(int usuarioId)
        {
            return _usuarioRepository.Eliminar(usuarioId);
        }

        // Lógica simulada: desactivar usuario en lugar de borrarlo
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

        // --- Búsquedas ---
        public Usuario? BuscarPorDocumentoOId(int usuarioId)
        {
            return _usuarioRepository.ObtenerPorId(usuarioId);
        }

        public List<Usuario> BuscarPorDocumento(string documento)
        {
            if (string.IsNullOrWhiteSpace(documento)) return new List<Usuario>();
            string criterio = documento.Trim();

            var todos = _usuarioRepository.ObtenerTodos();

            var porDocumento = todos
                .Where(u => !string.IsNullOrWhiteSpace(u.Documento) &&
                            u.Documento.Contains(criterio, StringComparison.OrdinalIgnoreCase))
                .ToList();

            if (porDocumento.Count > 0) return porDocumento;

            if (int.TryParse(criterio, out int id))
            {
                return todos.Where(u => u.UsuarioId == id).ToList();
            }

            return new List<Usuario>();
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

        // --- Ordenación ---
        public List<Usuario> OrdenarPorNombre()
        {
            return _usuarioRepository.ObtenerTodos()
                .OrderBy(u => u.UsuarioNombre, StringComparer.OrdinalIgnoreCase)
                .ThenBy(u => u.UsuarioApellido, StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        // --- KPIs / Estadísticas ---
        public int ObtenerTotalUsuarios()
        {
            if (_database != null)
            {
                using var connection = _database.GetConnection();
                using var command = connection.CreateCommand();
                command.CommandText = "SELECT COUNT(*) FROM usuarios;";
                object? result = command.ExecuteScalar();
                return result is long count ? (int)count : 0;
            }

            return _usuarioRepository.ObtenerTodos().Count;
        }

        public int ObtenerUsuariosActivos()
        {
            return _usuarioRepository.ObtenerTodos().Count(u => u.Activo);
        }

        public int ObtenerUsuariosInactivos()
        {
            return _usuarioRepository.ObtenerTodos().Count(u => !u.Activo);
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