using System;
using System.Collections.Generic;

namespace Plot.WebApi.Models;

public partial class Filme
{
    public int IdFilme { get; set; }

    public string Titulo { get; set; } = null!;

    public string Sinopse { get; set; } = null!;

    public DateOnly DataLancamento { get; set; }

    public int Duracao { get; set; }

    public string? UrlImagem { get; set; }

    public virtual ICollection<Genero> IdGenero { get; set; } = new List<Genero>();
}
