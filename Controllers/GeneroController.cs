using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Plot.WebApi.DTOs;
using Plot.WebApi.Interfaces;
using Plot.WebApi.Models;

namespace Plot.WebApi.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class GeneroController : ControllerBase
    {
        private readonly IGeneroRepository _generoRepository;

        public GeneroController(IGeneroRepository generoRepository)
        {
            _generoRepository = generoRepository;
        }

        /// <summary>
        /// Lista todos os gêneros em ordem de nome
        /// </summary>
        /// <returns>Lista de gêneros</returns>
        [HttpGet]
        public async Task<IActionResult> Listar() => Ok(await _generoRepository.Listar());

        [HttpGet("{id:int}")]
        public async Task<IActionResult> BuscarPorId(int id)
        {
            var genero = await _generoRepository.BuscarPorId(id);
            return genero is null ? NotFound() : Ok(genero);
        }

        [HttpPost]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Cadastrar([FromBody] GeneroDTO dto)
        {
            var genero = new Genero { Nome =  dto.Nome };

            try
            {
                await _generoRepository.Cadastrar(genero);
            }
            catch (DbUpdateException erro)
                when(erro.GetBaseException() is SqlException { Number: 2601 or 2627})
            {
                return Conflict("Já existe um gênero com esse nome");
            }

            return CreatedAtAction(nameof(BuscarPorId), new { id = genero.IdGenero }, genero);
        }

        [HttpPut("{id:int}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Atualizar(int id, [FromBody] GeneroDTO dto)
        {
            if (await _generoRepository.BuscarPorId(id) is null) return NotFound();

            try
            {
                await _generoRepository.Atualizar(id, new Genero { Nome = dto.Nome });

            }
            catch (DbUpdateException erro)
                when (erro.GetBaseException() is SqlException { Number: 2601 or 2627 })
            {
                return Conflict("Já existe um gênero com esse nome");
            }

            return NoContent();
        }

        [HttpDelete("{id:int}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Deletar(int id)
        {
            if (await _generoRepository.BuscarPorId(id) is null) return NotFound();
            await _generoRepository.Deletar(id);
            return NoContent();
        }
    }
}
