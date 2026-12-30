using Microsoft.EntityFrameworkCore;
using PublicaPlus.CurriculumCatalog.Service.Domain.Courses;
using PublicaPlus.CurriculumCatalog.Service.Syntactic.Persistence;
using PublicaPlus.ServiceDefaults;
using PublicaPlus.SharedKernel.Application.Formatters;
using PublicaPlus.SharedKernel.Application.Http;
using PublicaPlus.SharedKernel.Application.Identity;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();
builder.Services.AddOpenApi();
builder.Services.AddPublicaPlusProblemDetails();
builder.Services.AddPublicaPlusJwtAuthentication(builder.Configuration);
builder.Services.AddAuthorization();
builder.Services
    .AddControllers(options =>
    {
        options.InputFormatters.Insert(0, new EntityInputFormatter());
        options.OutputFormatters.Insert(0, new EntityOutputFormatter());
    })
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.Converters.Add(new SingleValueObjectJsonConverterFactory());
    });

if (builder.Environment.IsDevelopment())
{
    builder.Services.AddCors(options =>
    {
        options.AddPolicy("DevFrontend", policy =>
            policy.WithOrigins("http://localhost:5173", "http://192.168.0.14:5173")
                .AllowAnyHeader()
                .AllowAnyMethod());
    });
}

var connectionString = builder.Configuration.GetConnectionString("curriculum-catalog-db")
    ?? "Host=localhost;Port=5432;Database=curriculum_catalog_db;Username=postgres;Password=postgres";

builder.Services.AddDbContext<CurriculumCatalogDbContext>(options =>
    options.UseNpgsql(connectionString));

builder.Services.AddScoped<CatalogCourseRepository>();

var app = builder.Build();

app.UsePublicaPlusProblemDetails();

app.MapOpenApi();
app.MapScalarApiReference("/scalar", options =>
{
    options.Title = "Publica+ Curriculum Catalog Service";
});

if (app.Environment.IsDevelopment())
{
    app.UseCors("DevFrontend");
}

app.UseAuthentication();
app.UseAuthorization();

app.MapDefaultEndpoints();
app.MapControllers();

app.Run();
