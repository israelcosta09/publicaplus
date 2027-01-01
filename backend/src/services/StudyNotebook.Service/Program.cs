using Microsoft.EntityFrameworkCore;
using PublicaPlus.ServiceDefaults;
using PublicaPlus.SharedKernel.Application.Formatters;
using PublicaPlus.SharedKernel.Application.Http;
using PublicaPlus.SharedKernel.Application.Identity;
using PublicaPlus.SharedKernel.Domain.Identity;
using PublicaPlus.SharedKernel.Syntactic.Persistence;
using PublicaPlus.StudyNotebook.Service.Domain.GuidedExercises;
using PublicaPlus.StudyNotebook.Service.Domain.Notebook;
using PublicaPlus.StudyNotebook.Service.Domain.VideoBookmarks;
using PublicaPlus.StudyNotebook.Service.Semantic.OcrDiagnostic;
using PublicaPlus.StudyNotebook.Service.Syntactic.Persistence;
using JasperFx.Resources;
using PublicaPlus.StudyNotebook.Service.Semantic.Preparation;
using Scalar.AspNetCore;
using Wolverine;
using Wolverine.Postgresql;

var builder = WebApplication.CreateBuilder(args);

var wolverineConnectionString = builder.Configuration.GetConnectionString("wolverine-messaging-db");
builder.Host.UseWolverine(opts =>
{
    opts.ServiceLocationPolicy = JasperFx.CodeGeneration.Model.ServiceLocationPolicy.AlwaysAllowed;
    opts.DefaultExecutionTimeout = TimeSpan.FromMinutes(10);

    if (!string.IsNullOrWhiteSpace(wolverineConnectionString))
    {
        opts.AutoBuildMessageStorageOnStartup = JasperFx.AutoCreate.All;
        opts.PersistMessagesWithPostgresql(wolverineConnectionString, "wolverine_study_notebook")
            .EnableMessageTransport(t => t.TransportSchemaName("wolverine_queues").AutoProvision());
        opts.ListenToPostgresqlQueue("degree-plan-created");
    }
});
builder.Services.AddResourceSetupOnStartup();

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

builder.Services.AddHttpContextAccessor();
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

var connectionString = builder.Configuration.GetConnectionString("study-notebook-db")
    ?? "Host=localhost;Port=5432;Database=study_notebook_db;Username=postgres;Password=postgres";

builder.Services.AddDbContext<StudyNotebookDbContext>((serviceProvider, options) =>
    options.UseNpgsql(connectionString)
        .AddInterceptors(serviceProvider.GetRequiredService<PostgresRlsConnectionInterceptor>()));

builder.Services.AddHttpContextAccessor();
builder.Services.AddPublicaPlusServiceToServiceAuth();
builder.Services.AddHttpClient("AiOrchestration", client =>
{
    client.Timeout = TimeSpan.FromSeconds(120);
}).AddHttpMessageHandler<ServiceToServiceAuthHandler>();
builder.Services.AddSingleton<CoursePreparationTracker>();
builder.Services.AddScoped<PublicaPlus.StudyNotebook.Service.Semantic.GuidedExercises.AiExerciseGenerator>();
builder.Services.AddScoped<NotebookPageRepository>();
builder.Services.AddScoped<VideoBookmarkRepository>();
builder.Services.AddScoped<GuidedExerciseRepository>();
var aiOrchestrationBaseUrl = builder.Configuration["Services:AiOrchestration:BaseUrl"];
builder.Services.AddHttpClient<OcrDiagnosticEvaluator>(client =>
{
    if (!string.IsNullOrWhiteSpace(aiOrchestrationBaseUrl) &&
        Uri.TryCreate(aiOrchestrationBaseUrl, UriKind.Absolute, out var baseUri))
    {
        client.BaseAddress = baseUri;
    }

    client.Timeout = TimeSpan.FromSeconds(15);
});

var app = builder.Build();

app.UsePublicaPlusProblemDetails();

app.MapOpenApi();
app.MapScalarApiReference("/scalar", options =>
{
    options.Title = "Publica+ Study Notebook Service";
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
