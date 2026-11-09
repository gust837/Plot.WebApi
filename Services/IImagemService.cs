namespace Plot.WebApi.Services
{
    public interface IImagemService
    {
        bool IsConfigured { get; }

        Task<string> UploadImagemAsync(IFormFile arquivo, ImageFolder pasta);

        Task<bool> DeleteImagemAsync(string imagemUrl);
    }
}
