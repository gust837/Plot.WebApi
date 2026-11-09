using Microsoft.EntityFrameworkCore;
using Plot.WebApi.BdContextPlot;
using Plot.WebApi.Interfaces;
using Plot.WebApi.Repositories;
using Plot.WebApi.Services;
using Plot.WebApi.Utils;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<PlotContext>(options =>
options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection") ?? throw new InvalidOperationException("Configure a ConnectionString")));

builder.Services.AddScoped<IGeneroRepository, GeneroRepository>();
builder.Services.AddScoped<IFilmeRepository, FilmeRepository>();
builder.Services.AddScoped<IUsuarioRepository, UsuarioRepository>();

builder.Services.Configure<CloudinarySettings> (builder.Configuration.GetSection(CloudinarySettings.SectionName));
builder.Services.AddScoped<IImagemService, CloudinaryService>();

builder.Services.AddControllers();

builder.Services.AddEndpointsApiExplorer();

builder.Services.AddSwaggerGen(options => options.SwaggerDoc("v1", new Microsoft.OpenApi.OpenApiInfo
{
    Title = "Plot.WebApi",
    Version = "v1",
    Description = "Api de filmes, genero e usuarios."
}));

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "Plot.WebApi v1");
        options.RoutePrefix = string.Empty;
    });
    app.MapGet("/swagger", () => Results.Redirect("/"));
}

app.UseHttpsRedirection();

app.MapControllers();

app.Run();
