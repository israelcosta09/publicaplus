using Microsoft.EntityFrameworkCore;
using PublicaPlus.ConsolidacaoRevisaoLembretes.Service.Application.Endpoints;
using PublicaPlus.ConsolidacaoRevisaoLembretes.Service.Domain.Lembretes;
using PublicaPlus.ConsolidacaoRevisaoLembretes.Service.Syntactic.Persistencia;
using PublicaPlus.ServiceDefaults;
using PublicaPlus.SharedKernel.Application.Formatters;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

builder.AdicionarPadroesServico();
builder.Services.AddOpenApi();
builder.Services.AddControllers(opcoes =>
{
    opcoes.InputFormatters.Insert(0, new EntidadeInputFormatter());
    opcoes.OutputFormatters.Insert(0, new EntidadeOutputFormatter());
});

var connectionString = builder.Configuration.GetConnectionString("consolidacao-db")
    ?? "Host=localhost;Port=5432;Database=consolidacao_db;Username=postgres;Password=postgres";

builder.Services.AddDbContext<ConsolidacaoDbContext>(opcoes =>
    opcoes.UseNpgsql(connectionString));

builder.Services.AddScoped<LembreteRepository>();

var app = builder.Build();

app.MapOpenApi();
app.MapScalarApiReference("/scalar", opcoes =>
{
    opcoes.Title = "Publica+ Consolidação, Revisão e Lembretes";
});

app.MapearEndpointsPadrao();
app.MapearEndpointsLembretes();

app.Run();
