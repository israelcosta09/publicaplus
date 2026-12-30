using Microsoft.EntityFrameworkCore;
using PublicaPlus.DocumentManagement.Service.Domain.Documents;
using PublicaPlus.DocumentManagement.Service.Semantic.Storage;
using PublicaPlus.DocumentManagement.Service.Syntactic.Persistence;
using PublicaPlus.ServiceDefaults;
using PublicaPlus.SharedKernel.Application.Formatters;
using PublicaPlus.SharedKernel.Application.Http;
using PublicaPlus.SharedKernel.Application.Identity;
using PublicaPlus.SharedKernel.Domain.Identity;
using PublicaPlus.SharedKernel.Syntactic.Persistence;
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

builder.Services.AddStudentRlsContext();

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

var connectionString = builder.Configuration.GetConnectionString("document-management-db")
    ?? "Host=localhost;Port=5432;Database=document_management_db;Username=postgres;Password=postgres";

builder.Services.AddDbContext<DocumentManagementDbContext>((serviceProvider, options) =>
    options.UseNpgsql(connectionString)
        .AddInterceptors(serviceProvider.GetRequiredService<PostgresRlsConnectionInterceptor>()));

builder.Services.AddScoped<StoredDocumentRepository>();
builder.Services.AddSingleton<BlobStorage>();

var app = builder.Build();

app.UsePublicaPlusProblemDetails();

app.MapOpenApi();
app.MapScalarApiReference("/scalar", options =>
{
    options.Title = "Publica+ Document Management Service";
});

if (app.Environment.IsDevelopment())
{
    app.UseCors("DevFrontend");
}

app.UseAuthentication();
app.UseAuthorization();
app.UseStudentRlsContext();

if (app.Configuration.GetValue("Authentication:AllowDevHeaderFallback", false))
{
    var devDefaultStudentId = StudentId.From(Guid.Parse("22222222-2222-2222-2222-222222222222"));
    app.Use(async (context, next) =>
    {
        if (context.User.Identity?.IsAuthenticated != true)
        {
            var studentContext = context.RequestServices.GetRequiredService<StudentContext>();
            if (studentContext.CurrentStudentId is null)
            {
                var headerStudentId = context.Request.Headers["X-Dev-Student-Id"].FirstOrDefault();
                studentContext.CurrentStudentId = StudentId.TryParse(headerStudentId, out var parsed)
                    ? parsed
                    : devDefaultStudentId;
            }
        }

        await next();
    });
}

app.MapDefaultEndpoints();
app.MapControllers();

app.Run();
