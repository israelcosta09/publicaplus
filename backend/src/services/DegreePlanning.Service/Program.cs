using Microsoft.EntityFrameworkCore;
using PublicaPlus.DegreePlanning.Service.Domain.Planning;
using PublicaPlus.DegreePlanning.Service.Semantic.Documents;
using PublicaPlus.DegreePlanning.Service.Semantic.PdfExtraction;
using PublicaPlus.DegreePlanning.Service.Syntactic.Persistence;
using PublicaPlus.ServiceDefaults;
using PublicaPlus.SharedKernel.Application.Formatters;
using PublicaPlus.SharedKernel.Application.Http;
using PublicaPlus.SharedKernel.Application.Identity;
using JasperFx.Resources;
using PublicaPlus.SharedKernel.Domain.Events;
using PublicaPlus.SharedKernel.Domain.Identity;
using PublicaPlus.SharedKernel.Syntactic.Persistence;
using Scalar.AspNetCore;
using Wolverine;
using Wolverine.Postgresql;

var builder = WebApplication.CreateBuilder(args);

var wolverineConnectionString = builder.Configuration.GetConnectionString("wolverine-messaging-db");
builder.Host.UseWolverine(opts =>
{
    opts.ServiceLocationPolicy = JasperFx.CodeGeneration.Model.ServiceLocationPolicy.AlwaysAllowed;

    if (!string.IsNullOrWhiteSpace(wolverineConnectionString))
    {
        opts.AutoBuildMessageStorageOnStartup = JasperFx.AutoCreate.All;
        opts.PersistMessagesWithPostgresql(wolverineConnectionString, "wolverine_degree_planning")
            .EnableMessageTransport(t => t.TransportSchemaName("wolverine_queues").AutoProvision());
        opts.PublishMessage<DegreePlanCreated>().ToPostgresqlQueue("degree-plan-created");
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

builder.Services.AddStudentRlsContext();
builder.Services.AddHttpContextAccessor();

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

var connectionString = builder.Configuration.GetConnectionString("degree-planning-db")
    ?? "Host=localhost;Port=5432;Database=degree_planning_db;Username=postgres;Password=postgres";

builder.Services.AddDbContext<DegreePlanningDbContext>((serviceProvider, options) =>
    options.UseNpgsql(connectionString)
        .AddInterceptors(serviceProvider.GetRequiredService<PostgresRlsConnectionInterceptor>()));

builder.Services.AddHttpClient<DocumentStorageClient>(client =>
{
    var baseUrl = builder.Configuration["Services:DocumentManagement:BaseUrl"];
    if (!string.IsNullOrWhiteSpace(baseUrl))
    {
        client.BaseAddress = new Uri(baseUrl.TrimEnd('/') + "/");
    }

    client.Timeout = TimeSpan.FromSeconds(15);
});

builder.Services.AddScoped<DegreePlanRepository>();
builder.Services.AddSingleton<PdfTextExtractor>();
builder.Services.AddSingleton<SigaaTranscriptParser>();
builder.Services.AddSingleton<AcademicCoefficientsCalculator>();
builder.Services.AddSingleton<ChainReallocationService>();

var app = builder.Build();

app.UsePublicaPlusProblemDetails();

app.MapOpenApi();
app.MapScalarApiReference("/scalar", options =>
{
    options.Title = "Publica+ Degree Planning Service";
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
