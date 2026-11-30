using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Plot.WebApi.DTOs;
using Plot.WebApi.Interfaces;
using Plot.WebApi.Models;
using Plot.WebApi.Services;

namespace Plot.WebApi.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class FilmeController : ControllerBase
    {
        private readonly IFilmeRepository _filmeRepository;
        private readonly IGeneroRepository _generoRepository;
        private readonly IImagemService _imagemService;

        public FilmeController(IFilmeRepository filmeRepository, IGeneroRepository generoRepository, IImagemService imagemService)
        {
            _filmeRepository = filmeRepository;
            _generoRepository = generoRepository;
            _imagemService = imagemService;
        }

        [HttpGet]
        public async Task<IActionResult> Listar([FromQuery] int pagina = 1, [FromQuery] int tamanhoPagina = 10, [FromQuery] string? busca = null)
        {
            if (pagina < 1 || tamanhoPagina is < 1 or > 100)
                return BadRequest("Página deve ser positiva e o tamanho da pagina deve estar entre 1 e 100");

            var (itens, total) = await _filmeRepository.ListarPaginado(pagina, tamanhoPagina, busca);
            return Ok(new { itens, total, pagina, tamanhoPagina });

        }

        [HttpGet("{id:int}")]
        public async Task<IActionResult> BuscarPorId(int id)
        {
            var filme = await _filmeRepository.BuscarPorId(id);
            return filme is null ? NotFound() : Ok(filme);
        }

        [HttpPost]
        [Authorize]
        [Consumes("multipart/form-data")]
        [RequestSizeLimit(11 * 1024 * 1024)]
        public async Task<IActionResult> Cadastrar([FromForm] FilmeDTO dto)
        {
            var generos = await BuscarGeneros(dto.IdGeneros ?? new List<int>());
            if (generos is null) return BadRequest("Um ou mais Ids de gêneros não existem.");

            if (dto.ArquivoImagem is not null && !_imagemService.IsConfigured)
                return Problem("Confiure as credenciais do Cloudinary para enviar imagens.", statusCode: 503);

            string? novaUrl = null;
            try
            {
                if (dto.ArquivoImagem is not null)
                    novaUrl = await _imagemService.UploadImagemAsync(dto.ArquivoImagem, ImageFolder.Filmes);
            }
            catch (ArgumentException erro) { return BadRequest(erro.Message); }
            catch (HttpRequestException) { return Problem("Falha ao enviar a capa ao Cloudinary.", statusCode: 502); }

            var imagem = string.IsNullOrWhiteSpace(dto.UrlImagem) ? null : dto.UrlImagem;
            var filme = Converter(dto, generos, novaUrl ?? imagem);

            try
            {
                await _filmeRepository.Cadastrar(filme);
            }
            catch
            {
                if (novaUrl is not null) await _imagemService.DeleteImagemAsync(novaUrl);
                throw;
            }
            return CreatedAtAction(nameof(BuscarPorId), new { id = filme.IdFilme }, filme);
        }

        [HttpPut("{id:int}")]
        [Authorize]
        [Consumes("multipart/form-data")]
        [RequestSizeLimit(11 * 1024 * 1024)]
        public async Task<IActionResult> Atualizar(int id, [FromForm] FilmeDTO dto)
        {
            var atual = await _filmeRepository.BuscarPorId(id);
            if (atual is null) return NotFound();

            var idsGeneros = dto.IdGeneros ?? atual.IdGenero.Select(g => g.IdGenero).ToList();
            var generos = await BuscarGeneros(idsGeneros);
            if (generos is null) return BadRequest("Um ou mais Ids de gênero não existem.");

            if (dto.ArquivoImagem is not null && !_imagemService.IsConfigured)
                return Problem("Configure as credenciais do Cloudinary para enviar imagens", statusCode: 503);

            string? novaUrl = null;

            try
            {
                if (dto.ArquivoImagem is not null)
                    novaUrl = await _imagemService.UploadImagemAsync(dto.ArquivoImagem, ImageFolder.Filmes);
            }
            catch (ArgumentException erro) { return BadRequest(erro.Message); }
            catch (HttpRequestException) { return Problem("Falha ao enviar a capa para o Cloudinary", statusCode: 502); }

            var imagem = novaUrl ?? (string.IsNullOrWhiteSpace(dto.UrlImagem) ? atual.UrlImagem : dto.UrlImagem);
            try
            {
                await _filmeRepository.Atualizar(id, Converter(dto, generos, imagem));
            }
            catch
            {
                if (novaUrl is not null) await _imagemService.DeleteImagemAsync(novaUrl);
                throw;
            }

            if (!string.IsNullOrWhiteSpace(atual.UrlImagem) && atual.UrlImagem != imagem)
                await _imagemService.DeleteImagemAsync(atual.UrlImagem);
            return NoContent();
        }

        [HttpDelete("{id:int}")]
        [Authorize]
        public async Task<IActionResult> Deletar(int id)
        {
            var filme = await _filmeRepository.BuscarPorId(id);
            if (filme is null) return NotFound();
            await _filmeRepository.Deletar(id);
            if (!string.IsNullOrWhiteSpace(filme.UrlImagem))
                await _imagemService.DeleteImagemAsync(filme.UrlImagem);
            return NoContent();
        }


        private async Task<List<Genero>?> BuscarGeneros(List<int> ids)
        {
            var distintos = ids.Distinct().ToArray();
            var generos = await _generoRepository.BuscarPorIds(distintos);
            return generos.Count == distintos.Length ? generos : null;
        }

        private static Filme Converter(FilmeDTO dto, List<Genero> generos, string? imagemCapa) => new()
        {
            Titulo = dto.Titulo,
            Sinopse = dto.Sinopse,
            DataLancamento = dto.DataLancamento,
            Duracao = dto.Duracao,
            UrlImagem = imagemCapa,
            IdGenero = generos
        };
    }
}
