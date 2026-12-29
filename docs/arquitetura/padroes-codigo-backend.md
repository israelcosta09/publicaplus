# Padrões de Código Backend (.NET / C#) — Publica+

Exemplos de referência obrigatórios para todos os microsserviços `.NET` do Publica+, seguindo `.agent/rules/padroes-backend.md` e `docs/arquitetura/linguagem-ubiqua.md`.

---

## 1. Estrutura de Pastas por Microsserviço

```text
src/
├── SharedKernel/                              # Mesma estrutura de pastas de um serviço normal
│   ├── Domain/
│   │   └── Identidade/AlunoId.cs
│   ├── Application/
│   │   └── Formatters/
│   │       ├── EntidadeInputFormatter.cs      # Padrão HTTP (POST sem id, PUT com id na rota)
│   │       └── EntidadeOutputFormatter.cs
│   ├── Semantic/
│   │   └── BlobStorage/
│   │       ├── BlobStorage.cs
│   │       └── Models/ReferenciaArquivo.cs
│   └── Syntactic/                             # Quando não há SDK oficial (com Models/ se necessário)
├── AppHost/                                   # .NET Aspire AppHost (serviços + Postgres + Alloy + Grafana LGTM)
├── ServiceDefaults/                           # OpenTelemetry (Logs, Traces, Métricas + Exemplars)
└── services/ConsolidacaoRevisaoLembretes.Service/
    ├── Domain/
    │   ├── Lembretes/
    │   │   ├── LembreteId.cs                  # Strongly Typed ID (readonly record struct)
    │   │   ├── TipoLembrete.cs                # Enum de domínio
    │   │   ├── Lembrete.cs                    # Entidade / Agregado (class)
    │   │   ├── LembreteFactory.cs
    │   │   ├── LembreteBuilder.cs
    │   │   ├── LembreteErrors.cs
    │   │   └── LembreteRepository.cs          # EF Core / Npgsql direto
    │   └── Persistencia/ConsolidacaoDbContext.cs
    ├── Application/
    │   ├── Endpoints/LembreteEndpoints.cs     # REST + OpenAPI + Scalar
    │   └── Consumidores/ProvaAgendadaHandler.cs
    ├── Semantic/
    │   └── BlobStorage/
    │       ├── BlobStorage.cs
    │       └── Models/ReferenciaArquivo.cs
    └── Syntactic/                             # Pasta por API externa (com Models/ se necessário)
```

> **Regras rígidas:**
> - **Sem `interface`:** pergunte ao usuário antes de criar qualquer interface.
> - **Sem métodos `private`:** pergunte ao usuário antes; prefira segregar responsabilidades em outra classe.
> - **Sem DTOs:** objetos de domínio entram e saem via Input/Output Formatters.

---

## 2. Strongly Typed ID, Value Object e Entidade (`Domain/`)

```csharp
// Domain/Lembretes/LembreteId.cs
public readonly record struct LembreteId(Guid Valor)
{
    public static LembreteId Novo() => new(Guid.CreateVersion7());
}

// Domain/Compartilhado/AlunoId.cs
public readonly record struct AlunoId(string SubjectOidc);

// Domain/Lembretes/TipoLembrete.cs
public enum TipoLembrete { Prova, Revisao, Entrega, Lista }

// Domain/Lembretes/Lembrete.cs
using System.ComponentModel.DataAnnotations;

public class Lembrete
{
    public LembreteId Id { get; }
    public AlunoId AlunoId { get; }

    [Required, StringLength(120, MinimumLength = 3)]
    public string Titulo { get; private set; }

    [Required]
    public DateTimeOffset DataEvento { get; private set; }

    [Required]
    public TipoLembrete Tipo { get; private set; }

    [StringLength(500)]
    public string Descricao { get; private set; }

    public Lembrete(LembreteId id, AlunoId alunoId, string titulo, DateTimeOffset dataEvento, TipoLembrete tipo, string descricao)
    {
        Id = id;
        AlunoId = alunoId;
        Titulo = titulo;
        DataEvento = dataEvento;
        Tipo = tipo;
        Descricao = descricao;
    }

    public void Atualizar(string titulo, DateTimeOffset dataEvento, TipoLembrete tipo, string descricao)
    {
        Titulo = titulo;
        DataEvento = dataEvento;
        Tipo = tipo;
        Descricao = descricao;
    }
}
```

---

## 3. Repositório no `Domain` (EF Core / Npgsql direto)

```csharp
// Domain/Lembretes/LembreteRepository.cs
using Microsoft.EntityFrameworkCore;

public class LembreteRepository(ConsolidacaoDbContext db)
{
    public Task<Lembrete?> ObterPorIdAsync(LembreteId id, AlunoId alunoId, CancellationToken ct) =>
        db.Lembretes.FirstOrDefaultAsync(l => l.Id == id && l.AlunoId == alunoId, ct);

    public async Task SalvarAsync(Lembrete lembrete, CancellationToken ct)
    {
        await db.Lembretes.AddAsync(lembrete, ct);
        await db.SaveChangesAsync(ct);
    }

    public Task AtualizarAsync(Lembrete lembrete, CancellationToken ct)
    {
        db.Lembretes.Update(lembrete);
        return db.SaveChangesAsync(ct);
    }
}
```

---

## 4. Input/Output Formatter (Mark Seemann — sem DTOs)

- No `POST /lembretes`: o formatter **ignora/rejeita `id` no body**, gera `LembreteId.Novo()`, extrai `AlunoId` das claims do JWT (já emitido pelo Identity Broker) e valida via Data Annotations.
- No `PUT /lembretes/{id}`: o formatter lê o `id` do **route param**, combina com o body validado e entrega o objeto `Lembrete` pronto ao endpoint.

```csharp
// Application/Formatters/LembreteInputFormatter.cs
using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Formatters;

public class LembreteInputFormatter : TextInputFormatter
{
    public LembreteInputFormatter()
    {
        SupportedMediaTypes.Add("application/json");
        SupportedEncodings.Add(System.Text.Encoding.UTF8);
    }

    protected override bool CanReadType(Type type) => type == typeof(Lembrete);

    public override async Task<InputFormatterResult> ReadRequestBodyAsync(InputFormatterContext context, System.Text.Encoding encoding)
    {
        var http = context.HttpContext;
        using var doc = await JsonDocument.ParseAsync(http.Request.Body);
        var root = doc.RootElement;

        // Identidade já vem formatada nas claims do token emitido pelo Identity Broker
        var alunoId = new AlunoId(http.User.FindFirst("sub")!.Value);

        // POST gera novo ID; PUT lê ID do route param (nunca do body)
        var lembreteId = HttpMethods.IsPut(http.Request.Method)
            ? new LembreteId(Guid.Parse(http.Request.RouteValues["id"]!.ToString()!))
            : LembreteId.Novo();

        var lembrete = new Lembrete(
            lembreteId,
            alunoId,
            root.GetProperty("titulo").GetString()!,
            root.GetProperty("dataEvento").GetDateTimeOffset(),
            Enum.Parse<TipoLembrete>(root.GetProperty("tipo").GetString()!, ignoreCase: true),
            root.TryGetProperty("descricao", out var d) ? d.GetString() ?? "" : ""
        );

        var erros = new List<ValidationResult>();
        if (!Validator.TryValidateObject(lembrete, new ValidationContext(lembrete), erros, validateAllProperties: true))
        {
            foreach (var erro in erros)
                context.ModelState.AddModelError(erro.MemberNames.FirstOrDefault() ?? "", erro.ErrorMessage ?? "Inválido");
            return await InputFormatterResult.FailureAsync();
        }

        return await InputFormatterResult.SuccessAsync(lembrete);
    }
}
```

---

## 5. Endpoint REST + OpenAPI/Scalar + Wolverine (PostgreSQL Outbox)

```csharp
// Application/Endpoints/LembreteEndpoints.cs
using Microsoft.AspNetCore.Mvc;
using Wolverine;

[ApiController]
[Route("api/v1/lembretes")]
public class LembreteEndpoints(LembreteRepository repositorio, IMessageBus bus) : ControllerBase
{
    [HttpPost]
    [ProducesResponseType(typeof(Lembrete), StatusCodes.Status201Created)]
    public async Task<IActionResult> Criar([FromBody] Lembrete lembrete, CancellationToken ct)
    {
        await repositorio.SalvarAsync(lembrete, ct);
        await bus.PublishAsync(new LembreteCriado(lembrete.Id, lembrete.AlunoId, lembrete.DataEvento));
        return CreatedAtAction(nameof(ObterPorId), new { id = lembrete.Id.Valor }, lembrete);
    }

    [HttpPut("{id:guid}")]
    [ProducesResponseType(typeof(Lembrete), StatusCodes.Status200OK)]
    public async Task<IActionResult> Atualizar([FromRoute] Guid id, [FromBody] Lembrete lembrete, CancellationToken ct)
    {
        await repositorio.AtualizarAsync(lembrete, ct);
        return Ok(lembrete);
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(Lembrete), StatusCodes.Status200OK)]
    public async Task<IActionResult> ObterPorId([FromRoute] Guid id, CancellationToken ct)
    {
        var alunoId = new AlunoId(User.FindFirst("sub")!.Value);
        var lembrete = await repositorio.ObterPorIdAsync(new LembreteId(id), alunoId, ct);
        return lembrete is null ? NotFound() : Ok(lembrete);
    }
}
```

Configuração de **OpenAPI + Scalar** e **Wolverine + PostgreSQL** no `Program.cs`:

```csharp
builder.Services.AddOpenApi();
builder.Host.UseWolverine(opts =>
{
    opts.PersistMessagesWithPostgresql(builder.Configuration.GetConnectionString("Postgres")!);
    opts.Policies.UseDurableLocalQueues();
    opts.Policies.AutoApplyTransactions();
});

// Pipeline
app.MapOpenApi();
app.MapScalarApiReference(); // UI interativa em /scalar/v1
```

---

## 6. Camada `Semantic` (Pasta por Capacidade + `Models/`)

```csharp
// Semantic/BlobStorage/Models/ReferenciaArquivo.cs
public readonly record struct ReferenciaArquivo(string Chave, string ContentType, long TamanhoBytes);

// Semantic/BlobStorage/BlobStorage.cs
using Amazon.S3;
using Amazon.S3.Model;

public class BlobStorage(AmazonS3Client s3, string bucket)
{
    public async Task<ReferenciaArquivo> EnviarAsync(string chave, Stream conteudo, string contentType, CancellationToken ct)
    {
        var req = new PutObjectRequest { BucketName = bucket, Key = chave, InputStream = conteudo, ContentType = contentType };
        await s3.PutObjectAsync(req, ct);
        return new ReferenciaArquivo(chave, contentType, conteudo.Length);
    }
}
```

---

## 7. Estratégia de Testes (Unitários em `Domain` + Testcontainers em Integração)

- **Unitários:** testam entidades, VOs, factories e serviços de domínio puros (sem I/O).
- **Integração (Testcontainers):** testam `LembreteRepository`, endpoints REST, Wolverine/PostgreSQL e `BlobStorage` contra containers reais (`Testcontainers.PostgreSql`, `Testcontainers.Minio`).

```csharp
// tests/ConsolidacaoRevisaoLembretes.Tests/Integracao/LembreteRepositoryTests.cs
using Testcontainers.PostgreSql;

public class LembreteRepositoryTests : IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder().WithImage("postgres:16-alpine").Build();

    public Task InitializeAsync() => _postgres.StartAsync();
    public Task DisposeAsync() => _postgres.DisposeAsync().AsTask();
}
```

---

## 8. Observabilidade (.NET Aspire + OpenTelemetry + Grafana Alloy / LGTM)

- **ServiceDefaults (`.NET Aspire`):** configura `OpenTelemetry` com exportação OTLP (Logs, Traces, Métricas com **Exemplars** ativados para vincular cada métrica ao `trace_id`).
- **Infraestrutura (`infra/observabilidade/`):** `Grafana Alloy` recebe OTLP dos microsserviços e roteia para **Loki** (logs), **Mimir** (métricas + exemplars) e **Tempo** (traces), com **Grafana** já provisionado com dashboard inicial (taxa de requests, latência P95/P99 com exemplars clicáveis para o trace no Tempo, erros 4xx/5xx e filas Wolverine).
