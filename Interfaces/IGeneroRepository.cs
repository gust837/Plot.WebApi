using Plot.WebApi.Models;

namespace Plot.WebApi.Interfaces
{
    public interface IGeneroRepository
    {
        Task Cadastrar(Genero genero);

        Task Deletar(int id);

        Task Atualizar(int id, Genero genero);

        Task<Genero?> BuscarPorId(int id);

        Task<List<Genero>> Listar();

        Task<List<Genero>> BuscarPorIds(IReadOnlyCollection<int> ids);
    }
}
