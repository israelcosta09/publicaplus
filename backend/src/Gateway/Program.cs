using PublicaPlus.ServiceDefaults;
using PublicaPlus.SharedKernel.Application.Http;
using PublicaPlus.SharedKernel.Application.Identity;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();
builder.Services.AddOpenApi();
builder.Services.AddPublicaPlusProblemDetails();
builder.Services.AddPublicaPlusJwtAuthentication(builder.Configuration);
builder.Services.AddAuthorization();
builder.Services.AddCors(options =>
{
    options.AddPolicy("Frontend", policy =>
    {
        if (builder.Environment.IsDevelopment())
        {
            policy.SetIsOriginAllowed(_ => true)
                .AllowAnyHeader()
                .AllowAnyMethod()
                .AllowCredentials();
        }
        else
        {
            policy.WithOrigins("http://localhost:5173", "http://192.168.0.14:5173")
                .AllowAnyHeader()
                .AllowAnyMethod();
        }
    });
});
builder.Services
    .AddReverseProxy()
    .LoadFromConfig(builder.Configuration.GetSection("ReverseProxy"))
    .AddServiceDiscoveryDestinationResolver();

var app = builder.Build();

app.UsePublicaPlusProblemDetails();

app.MapOpenApi();
app.MapScalarApiReference("/scalar", options =>
{
    options.Title = "Publica+ API Gateway";
});

app.UseCors("Frontend");
app.UseAuthentication();
app.UseAuthorization();

app.MapGet("/", () => Results.Ok(new
{
    Service = "Publica+ API Gateway",
    Status = "Operational"
}));

app.MapDefaultEndpoints();
app.MapReverseProxy();

app.Run();
