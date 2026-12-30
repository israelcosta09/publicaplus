using Microsoft.EntityFrameworkCore;
using PublicaPlus.ReviewReminders.Service.Domain.Reminders;
using PublicaPlus.ReviewReminders.Service.Syntactic.Persistence;
using PublicaPlus.ServiceDefaults;
using PublicaPlus.SharedKernel.Application.Formatters;
using PublicaPlus.SharedKernel.Application.Identity;
using PublicaPlus.SharedKernel.Syntactic.Persistence;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();
builder.Services.AddOpenApi();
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

var connectionString = builder.Configuration.GetConnectionString("review-reminders-db")
    ?? "Host=localhost;Port=5432;Database=review_reminders_db;Username=postgres;Password=postgres";

builder.Services.AddDbContext<ReviewRemindersDbContext>((serviceProvider, options) =>
    options.UseNpgsql(connectionString)
        .AddInterceptors(serviceProvider.GetRequiredService<PostgresRlsConnectionInterceptor>()));

builder.Services.AddScoped<ReminderRepository>();

var app = builder.Build();

app.MapOpenApi();
app.MapScalarApiReference("/scalar", options =>
{
    options.Title = "Publica+ Review & Reminders Service";
});

app.UseStudentRlsContext();
app.MapDefaultEndpoints();
app.MapControllers();

app.Run();
