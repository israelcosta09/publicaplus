using System.Reflection;
using DbUp;

var connectionString = args.FirstOrDefault()
    ?? Environment.GetEnvironmentVariable("ConnectionStrings__document-management-db")
    ?? "Host=localhost;Port=5432;Database=document_management_db;Username=postgres;Password=postgres";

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
    Console.WriteLine($"Error applying Document Management migrations: {result.Error}");
    Console.ResetColor();
    return -1;
}

Console.ForegroundColor = ConsoleColor.Green;
Console.WriteLine("Document Management migrations applied successfully.");
Console.ResetColor();
Environment.Exit(0);
return 0;
