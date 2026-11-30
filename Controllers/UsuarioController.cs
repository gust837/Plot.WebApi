using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Plot.WebApi.DTOs;
using Plot.WebApi.Interfaces;
using Plot.WebApi.Models;
using Plot.WebApi.Services;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;

namespace Plot.WebApi.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class UsuarioController : ControllerBase
    {
        private readonly IUsuarioRepository _usuarioRepository;
        private readonly IImagemService _imageService;

        public UsuarioController(IUsuarioRepository usuarioRepository, IImagemService imageService)
        {
            _usuarioRepository = usuarioRepository;
            _imageService = imageService;
        }

        [HttpGet]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Listar()
        {
            var usuarios = await _usuarioRepository.Listar();
            return Ok(usuarios.Select(UsuarioRespostaDTO.Converter));
        }

        [HttpGet("{id:int}")]
        [Authorize]
        public async Task<IActionResult> BuscarPorId(int id)
        {
            if (!PodeAcessar(id)) return Forbid();
            var usuario = await _usuarioRepository.BuscarPorId(id);
            return usuario is null ? NotFound() : Ok(UsuarioRespostaDTO.Converter(usuario));
        }

        [HttpPost]
        [AllowAnonymous]
        [Consumes("multipart/form-data")]
        [RequestSizeLimit(11 * 1024 * 1024)]
        public async Task<IActionResult> Cadastrar([FromForm] UsuarioDTO dto)
        {
            if (dto.ArquivoImagem is not null && !_imageService.IsConfigured)
                return Problem("Configure as credenciais do Cloudinary para enviar imagens.", statusCode: 503);

            string? novaUrl = null;
            try
            {
                if (dto.ArquivoImagem is not null)
                    novaUrl = await _imageService.UploadImagemAsync(dto.ArquivoImagem, ImageFolder.Usuarios);
            }
            catch (ArgumentException erro) { return BadRequest(erro.Message); }
            catch (HttpRequestException) { return Problem("Falha ao enviar foto ao Cloudinary.", statusCode: 502); }

            var usuario = new Usuario
            {
                Nome = dto.Nome,
                Email = dto.Email,
                Senha = dto.Senha,
                TipoUsuario = dto.TipoUsuario,
                Ativo = dto.Ativo, // modificar aq
                FotoPerfil = novaUrl ?? (string.IsNullOrWhiteSpace(dto.FotoPerfil) ? null : dto.FotoPerfil)
            };

            try
            {
                await _usuarioRepository.Cadastrar(usuario);
            }
            catch
            {
                if (novaUrl is not null) await _imageService.DeleteImagemAsync(novaUrl);
                throw;
            }

            return CreatedAtAction(nameof(BuscarPorId), new { id = usuario.IdUsuario }, UsuarioRespostaDTO.Converter(usuario));
        }

        [HttpPut("{id:int}")]
        [Authorize]
        [Consumes("multipart/form-data")]
        [RequestSizeLimit(11 * 1024 * 1024)]
        public async Task<IActionResult> Atualizar(int id, [FromForm] UsuarioAtualizacaoDTO dto)
        {
            if (!PodeAcessar(id)) return Forbid();
            var atual = await _usuarioRepository.BuscarPorId(id);
            if (atual is null) return NotFound();

            if (dto.ArquivoImagem is not null && !_imageService.IsConfigured)
                return Problem("Configure as credenciais do Cloudinary para enviar imagens.", statusCode: 503);

            string? novaUrl = null;
            try
            {
                if (dto.ArquivoImagem is not null)
                    novaUrl = await _imageService.UploadImagemAsync(dto.ArquivoImagem, ImageFolder.Usuarios);
            }
            catch (ArgumentException erro) { return BadRequest(erro.Message); }
            catch (HttpRequestException) { return Problem("Falha ao enviar foto ao Cloudinary.", statusCode: 502); }

            var foto = novaUrl ?? (string.IsNullOrWhiteSpace(dto.FotoPerfil) ? atual.FotoPerfil : dto.FotoPerfil);

            try
            {
                await _usuarioRepository.Atualizar(id, new Usuario
                {
                    Nome = dto.Nome,
                    Email = dto.Email,
                    Senha = dto.Senha ?? string.Empty,
                    TipoUsuario = User.IsInRole("Admin")
                    ? dto.TipoUsuario ?? atual.TipoUsuario
                    : atual.TipoUsuario,
                    Ativo = User.IsInRole("Admin")
                    ? dto.Ativo ?? atual.Ativo
                    : atual.Ativo,
                    // Ativo = dto.Ativo,
                    FotoPerfil = foto
                });
            }
            catch
            {
                if (novaUrl is not null) await _imageService.DeleteImagemAsync(novaUrl);
                throw;
            }

            if (!string.IsNullOrWhiteSpace(atual.FotoPerfil) && atual.FotoPerfil != foto)
                await _imageService.DeleteImagemAsync(atual.FotoPerfil);

            return NoContent();
        }

        [HttpDelete("{id:int}")]
        [Authorize]
        public async Task<IActionResult> Excluir(int id)
        {
            if (!PodeAcessar(id)) return Forbid();
            if (await _usuarioRepository.BuscarPorId(id) is null) return NotFound();
            await _usuarioRepository.Deletar(id);
            return NoContent();
        }

        private bool PodeAcessar(int id) => User.IsInRole("Admin")
            || (int.TryParse(User.FindFirstValue(JwtRegisteredClaimNames.Sub), out var usuarioId) && usuarioId == id);
    }

}
