using System;
using System.Collections.Generic;

namespace Plot.WebApi.Models;

public partial class Genero
{
    public int IdGenero { get; set; }

    public string Nome { get; set; } = null!;

    public virtual ICollection<Filme> IdFilme { get; set; } = new List<Filme>();
}
