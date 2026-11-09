using System.ComponentModel.DataAnnotations;

namespace Plot.WebApi.DTOs
{
   public class GeneroDTO
    {
        [Required(ErrorMessage = "O nome do gênero é obrigatorio.")]
        [StringLength(50)]
        public string Nome { get; set; } = string.Empty;
    }
}
