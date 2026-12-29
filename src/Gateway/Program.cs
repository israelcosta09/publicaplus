using PublicaPlus.ServiceDefaults;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

builder.AdicionarPadroesServico();
builder.Services.AddOpenApi();
builder.Services
    .AddReverseProxy()
    .LoadFromConfig(builder.Configuration.GetSection("ReverseProxy"))
    .AddServiceDiscoveryDestinationResolver();

var app = builder.Build();

app.MapOpenApi();
app.MapScalarApiReference("/scalar", opcoes =>
{
    opcoes.Title = "Publica+ API Gateway";
});

app.MapGet("/", () => Results.Ok(new
{
    Servico = "Publica+ API Gateway",
    Status = "Operacional"
}));

app.MapearEndpointsPadrao();
app.MapReverseProxy();

app.Run();
