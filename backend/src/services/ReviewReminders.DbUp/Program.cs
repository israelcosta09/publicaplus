using System.Reflection;
using DbUp;

var connectionString = args.FirstOrDefault()
    ?? Environment.GetEnvironmentVariable("ConnectionStrings__review-reminders-db")
    ?? "Host=localhost;Port=5432;Database=review_reminders_db;Username=postgres;Password=postgres";

for (var attempt = 1; attempt <= 5; attempt++) { try { EnsureDatabase.For.PostgresqlDatabase(connectionString); break; } catch when (attempt < 5) { Thread.Sleep(attempt * 1000); } }

var upgrader = DeployChanges.To
    .PostgresqlDatabase(connectionString)
    .WithScriptsEmbeddedInAssembly(Assembly.GetExecutingAssembly())
    .LogToConsole()
    .Build();

var result = upgrader.PerformUpgrade();

if (!result.Successful)
{
    Console.ForegroundColor = ConsoleColor.Red;
    Console.WriteLine($"Error applying Review & Reminders migrations: {result.Error}");
    Console.ResetColor();
    return -1;
}

Console.ForegroundColor = ConsoleColor.Green;
Console.WriteLine("Review & Reminders migrations and seeds applied successfully.");
Console.ResetColor();
Environment.Exit(0);
return 0;
