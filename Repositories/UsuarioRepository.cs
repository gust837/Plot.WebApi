using Microsoft.EntityFrameworkCore;
using Plot.WebApi.BdContextPlot;
using Plot.WebApi.Interfaces;
using Plot.WebApi.Models;
using Plot.WebApi.Utils;

namespace Plot.WebApi.Repositories
{
    public class UsuarioRepository : IUsuarioRepository
    {
        private readonly PlotContext _context;

        public UsuarioRepository(PlotContext context)
        {
            _context = context;
        }

        public async Task Atualizar(int id, Usuario usuario)
        {
            var usuarioExistente = await _context.Usuario.FindAsync(id);

            if (usuarioExistente != null)
            {
                usuarioExistente.Nome = usuario.Nome;
                usuarioExistente.Email = usuario.Email;
                usuarioExistente.TipoUsuario = usuario.TipoUsuario;
                usuarioExistente.Ativo = usuario.Ativo;
                usuarioExistente.FotoPerfil = usuario.FotoPerfil;
                if (!string.IsNullOrEmpty(usuario.Senha))
                {
                    usuarioExistente.Senha = Criptografia.GerarHash(usuario.Senha);
                }
                await _context.SaveChangesAsync();
            }
        }

        public async Task<Usuario?> BuscarPorEmailESenha(string email, string senha)
        {
            var usuarioBuscado = await _context.Usuario.AsNoTracking().FirstOrDefaultAsync(u => u.Email == email);

            if (usuarioBuscado == null)
            {
                return null;
            }

            bool senhaValida = Criptografia.ComprarHash(senha, usuarioBuscado.Senha);

            if(!senhaValida) { return null; }

            return usuarioBuscado;
        }

        public async Task<Usuario?> BuscarPorId(int id)
        {
            return await _context.Usuario.AsNoTracking().FirstOrDefaultAsync(u => u.IdUsuario == id);
        }

        public async Task Cadastrar(Usuario usuario)
        {
            usuario.Senha = Criptografia.GerarHash(usuario.Senha);
            await _context.Usuario.AddAsync(usuario);
            await _context.SaveChangesAsync();
        }

        public async Task Deletar(int id)
        {
            var usuarioBuscado = await _context.Usuario.FindAsync(id);

            if (usuarioBuscado != null)
            {
                _context.Remove(usuarioBuscado);
                await _context.SaveChangesAsync();
            }
        }

        public async Task<List<Usuario>> Listar()
        {
            return await _context.Usuario.AsNoTracking().OrderBy(u => u.Nome).ToListAsync();
        }
    }
}
