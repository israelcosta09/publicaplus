using System.Reflection;
using DbUp;

var connectionString = args.FirstOrDefault()
    ?? Environment.GetEnvironmentVariable("ConnectionStrings__consolidacao-db")
    ?? "Host=localhost;Port=5432;Database=consolidacao_db;Username=postgres;Password=postgres";

EnsureDatabase.For.PostgresqlDatabase(connectionString);

var atualizador = DeployChanges.To
    .PostgresqlDatabase(connectionString)
    .WithScriptsEmbeddedInAssembly(Assembly.GetExecutingAssembly())
    .LogToConsole()
    .Build();

var resultado = atualizador.PerformUpgrade();

if (!resultado.Successful)
{
    Console.ForegroundColor = ConsoleColor.Red;
    Console.WriteLine($"Erro ao aplicar migrations de Consolidação/Lembretes: {resultado.Error}");
    Console.ResetColor();
    return -1;
}

Console.ForegroundColor = ConsoleColor.Green;
Console.WriteLine("Migrations e seeds de Consolidação/Lembretes aplicados com sucesso.");
Console.ResetColor();
return 0;
