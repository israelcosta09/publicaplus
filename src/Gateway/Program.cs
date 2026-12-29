using PublicaPlus.ServiceDefaults;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();
builder.Services.AddOpenApi();
builder.Services
    .AddReverseProxy()
    .LoadFromConfig(builder.Configuration.GetSection("ReverseProxy"))
    .AddServiceDiscoveryDestinationResolver();

var app = builder.Build();

app.MapOpenApi();
app.MapScalarApiReference("/scalar", options =>
{
    options.Title = "Publica+ API Gateway";
});

app.MapGet("/", () => Results.Ok(new
{
    Service = "Publica+ API Gateway",
    Status = "Operational"
}));

app.MapDefaultEndpoints();
app.MapReverseProxy();

app.Run();
