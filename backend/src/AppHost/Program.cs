var builder = DistributedApplication.CreateBuilder(args);

var rootDirectory = Path.GetFullPath(Path.Combine(builder.AppHostDirectory, "..", "..", ".."));

var envLocalPath = Path.Combine(rootDirectory, ".env.local");
if (File.Exists(envLocalPath))
{
    foreach (var rawLine in File.ReadAllLines(envLocalPath))
    {
        var line = rawLine.Trim();
        if (string.IsNullOrWhiteSpace(line) || line.StartsWith('#')) continue;
        var sep = line.IndexOf('=');
        if (sep <= 0) continue;
        var key = line[..sep].Trim();
        var value = line[(sep + 1)..].Trim().Trim('"');
        if (string.Equals(key, "GEMINI_API_KEY", StringComparison.OrdinalIgnoreCase) &&
            !string.IsNullOrWhiteSpace(value))
        {
            builder.Configuration["Parameters:gemini-api-key"] = value;
        }
    }
}

var observabilityDirectory = Path.Combine(rootDirectory, "infra", "observability");

var postgres = builder.AddPostgres(
    "postgres",
    userName: builder.AddParameter("postgres-user"),
    password: builder.AddParameter("postgres-password", secret: true))
    .WithDataVolume("publicaplus-postgres-data");

var reviewRemindersDb = postgres.AddDatabase("review-reminders-db");
var curriculumCatalogDb = postgres.AddDatabase("curriculum-catalog-db");
var degreePlanningDb = postgres.AddDatabase("degree-planning-db");
var courseCurationDb = postgres.AddDatabase("course-curation-db");
var studyNotebookDb = postgres.AddDatabase("study-notebook-db");
var activeValidationDb = postgres.AddDatabase("active-validation-db");
var documentManagementDb = postgres.AddDatabase("document-management-db");
var videoIndexingDb = postgres.AddDatabase("video-indexing-db");
var wolverineMessagingDb = postgres.AddDatabase("wolverine-messaging-db");

// --- MIGRATIONS (DbUp) ---
var reviewRemindersMigration = builder
    .AddProject<Projects.PublicaPlus_ReviewReminders_DbUp>("review-reminders-migration")
    .WithReference(reviewRemindersDb)
    .WaitFor(reviewRemindersDb);

var curriculumCatalogMigration = builder
    .AddProject<Projects.PublicaPlus_CurriculumCatalog_DbUp>("curriculum-catalog-migration")
    .WithReference(curriculumCatalogDb)
    .WaitFor(curriculumCatalogDb);

var degreePlanningMigration = builder
    .AddProject<Projects.PublicaPlus_DegreePlanning_DbUp>("degree-planning-migration")
    .WithReference(degreePlanningDb)
    .WaitFor(degreePlanningDb);

var courseCurationMigration = builder
    .AddProject<Projects.PublicaPlus_CourseCuration_DbUp>("course-curation-migration")
    .WithReference(courseCurationDb)
    .WaitFor(courseCurationDb);

var studyNotebookMigration = builder
    .AddProject<Projects.PublicaPlus_StudyNotebook_DbUp>("study-notebook-migration")
    .WithReference(studyNotebookDb)
    .WaitFor(studyNotebookDb);

var activeValidationMigration = builder
    .AddProject<Projects.PublicaPlus_ActiveValidation_DbUp>("active-validation-migration")
    .WithReference(activeValidationDb)
    .WaitFor(activeValidationDb);

var documentManagementMigration = builder
    .AddProject<Projects.PublicaPlus_DocumentManagement_DbUp>("document-management-migration")
    .WithReference(documentManagementDb)
    .WaitFor(documentManagementDb);

var videoIndexingMigration = builder
    .AddProject<Projects.PublicaPlus_VideoIndexing_DbUp>("video-indexing-migration")
    .WithReference(videoIndexingDb)
    .WaitFor(videoIndexingDb);

var identityDirectory = Path.GetFullPath(Path.Combine(builder.AppHostDirectory, "..", "..", "..", "infra", "identity"));

var keycloak = builder.AddContainer("keycloak", "quay.io/keycloak/keycloak", "26.1")
    .WithEnvironment("KEYCLOAK_ADMIN", "admin")
    .WithEnvironment("KEYCLOAK_ADMIN_PASSWORD", "admin")
    // .WithEnvironment("KC_HOSTNAME", "http://192.168.0.14:8080")
    .WithEnvironment("KC_HOSTNAME_STRICT", "false")
    .WithEnvironment("KC_HTTP_ENABLED", "true")
    .WithBindMount(
        Path.Combine(identityDirectory, "keycloak", "realm-publicaplus.json"),
        "/opt/keycloak/data/import/realm-publicaplus.json",
        isReadOnly: true)
    .WithArgs("start-dev", "--import-realm")
    .WithHttpEndpoint(port: 8080, targetPort: 8080, name: "http", isProxied: false);

var loki = builder.AddContainer("loki", "grafana/loki", "3.4.2")
    .WithBindMount(
        Path.Combine(observabilityDirectory, "loki", "loki-config.yaml"),
        "/etc/loki/local-config.yaml",
        isReadOnly: true)
    .WithArgs("-config.file=/etc/loki/local-config.yaml")
    .WithHttpEndpoint(port: 3100, targetPort: 3100, name: "http");

var mimir = builder.AddContainer("mimir", "grafana/mimir", "2.15.0")
    .WithBindMount(
        Path.Combine(observabilityDirectory, "mimir", "mimir-config.yaml"),
        "/etc/mimir/mimir.yaml",
        isReadOnly: true)
    .WithArgs("-config.file=/etc/mimir/mimir.yaml")
    .WithHttpEndpoint(port: 9009, targetPort: 9009, name: "http");

var tempo = builder.AddContainer("tempo", "grafana/tempo", "2.7.2")
    .WithBindMount(
        Path.Combine(observabilityDirectory, "tempo", "tempo-config.yaml"),
        "/etc/tempo/tempo.yaml",
        isReadOnly: true)
    .WithArgs("-config.file=/etc/tempo/tempo.yaml")
    .WithHttpEndpoint(port: 3200, targetPort: 3200, name: "http")
    .WithEndpoint(port: 4317, targetPort: 4317, name: "otlp-grpc");

var alloy = builder.AddContainer("alloy", "grafana/alloy", "v1.7.5")
    .WithBindMount(
        Path.Combine(observabilityDirectory, "alloy", "config.alloy"),
        "/etc/alloy/config.alloy",
        isReadOnly: true)
    .WithArgs("run", "/etc/alloy/config.alloy", "--server.http.listen-addr=0.0.0.0:12345")
    .WithHttpEndpoint(port: 12345, targetPort: 12345, name: "ui")
    .WithHttpEndpoint(port: 4318, targetPort: 4318, name: "otlp-http")
    .WaitFor(loki)
    .WaitFor(mimir)
    .WaitFor(tempo);

var grafana = builder.AddContainer("grafana", "grafana/grafana", "11.5.2")
    .WithEnvironment("GF_SECURITY_ADMIN_USER", "admin")
    .WithEnvironment("GF_SECURITY_ADMIN_PASSWORD", "admin")
    .WithEnvironment("GF_AUTH_ANONYMOUS_ENABLED", "true")
    .WithEnvironment("GF_AUTH_ANONYMOUS_ORG_ROLE", "Admin")
    .WithBindMount(
        Path.Combine(observabilityDirectory, "grafana", "provisioning"),
        "/etc/grafana/provisioning",
        isReadOnly: true)
    .WithBindMount(
        Path.Combine(observabilityDirectory, "grafana", "dashboards"),
        "/var/lib/grafana/dashboards",
        isReadOnly: true)
    .WithHttpEndpoint(port: 3000, targetPort: 3000, name: "http")
    .WaitFor(loki)
    .WaitFor(mimir)
    .WaitFor(tempo);

// --- SERVICES ---
var reviewRemindersService = builder
    .AddProject<Projects.PublicaPlus_ReviewReminders_Service>("review-reminders")
    .WithReference(reviewRemindersDb)
    .WaitForCompletion(reviewRemindersMigration)
    .WithEnvironment("OTEL_EXPORTER_OTLP_ENDPOINT", alloy.GetEndpoint("otlp-http"))
    .WithEnvironment("OTEL_EXPORTER_OTLP_PROTOCOL", "http/protobuf");

var curriculumCatalogService = builder
    .AddProject<Projects.PublicaPlus_CurriculumCatalog_Service>("curriculum-catalog")
    .WithReference(curriculumCatalogDb)
    .WaitForCompletion(curriculumCatalogMigration)
    .WithEnvironment("OTEL_EXPORTER_OTLP_ENDPOINT", alloy.GetEndpoint("otlp-http"))
    .WithEnvironment("OTEL_EXPORTER_OTLP_PROTOCOL", "http/protobuf");

var geminiApiKey = builder.AddParameter("gemini-api-key", secret: true);

var aiOrchestrationService = builder
    .AddProject<Projects.PublicaPlus_AiOrchestration_Service>("ai-orchestration")
    .WithEnvironment("Ai__ApiKey", geminiApiKey)
    .WithEnvironment("OTEL_EXPORTER_OTLP_ENDPOINT", alloy.GetEndpoint("otlp-http"))
    .WithEnvironment("OTEL_EXPORTER_OTLP_PROTOCOL", "http/protobuf");

var documentManagementService = builder
    .AddProject<Projects.PublicaPlus_DocumentManagement_Service>("document-management")
    .WithReference(documentManagementDb)
    .WaitForCompletion(documentManagementMigration)
    .WithEnvironment("OTEL_EXPORTER_OTLP_ENDPOINT", alloy.GetEndpoint("otlp-http"))
    .WithEnvironment("OTEL_EXPORTER_OTLP_PROTOCOL", "http/protobuf");

var videoIndexingService = builder
    .AddProject<Projects.PublicaPlus_VideoIndexing_Service>("video-indexing")
    .WithReference(videoIndexingDb)
    .WaitForCompletion(videoIndexingMigration)
    .WithReference(aiOrchestrationService)
    .WithEnvironment("Services__AiOrchestration__BaseUrl", aiOrchestrationService.GetEndpoint("http"))
    .WithEnvironment("OTEL_EXPORTER_OTLP_ENDPOINT", alloy.GetEndpoint("otlp-http"))
    .WithEnvironment("OTEL_EXPORTER_OTLP_PROTOCOL", "http/protobuf");

var studyNotebookService = builder
    .AddProject<Projects.PublicaPlus_StudyNotebook_Service>("study-notebook")
    .WithReference(studyNotebookDb)
    .WithReference(wolverineMessagingDb)
    .WaitForCompletion(studyNotebookMigration)
    .WithReference(aiOrchestrationService)
    .WithEnvironment("Services__AiOrchestration__BaseUrl", aiOrchestrationService.GetEndpoint("http"))
    .WithReference(videoIndexingService)
    .WithEnvironment("Services__VideoIndexing__BaseUrl", videoIndexingService.GetEndpoint("http"))
    .WithEnvironment("OTEL_EXPORTER_OTLP_ENDPOINT", alloy.GetEndpoint("otlp-http"))
    .WithEnvironment("OTEL_EXPORTER_OTLP_PROTOCOL", "http/protobuf");

var degreePlanningService = builder
    .AddProject<Projects.PublicaPlus_DegreePlanning_Service>("degree-planning")
    .WithReference(degreePlanningDb)
    .WithReference(wolverineMessagingDb)
    .WaitForCompletion(degreePlanningMigration)
    .WithReference(documentManagementService)
    .WithEnvironment("OTEL_EXPORTER_OTLP_ENDPOINT", alloy.GetEndpoint("otlp-http"))
    .WithEnvironment("OTEL_EXPORTER_OTLP_PROTOCOL", "http/protobuf");

var courseCurationService = builder
    .AddProject<Projects.PublicaPlus_CourseCuration_Service>("course-curation")
    .WithReference(courseCurationDb)
    .WaitForCompletion(courseCurationMigration)
    .WithReference(aiOrchestrationService)
    .WithEnvironment("Services__AiOrchestration__BaseUrl", aiOrchestrationService.GetEndpoint("http"))
    .WithReference(documentManagementService)
    .WithEnvironment("OTEL_EXPORTER_OTLP_ENDPOINT", alloy.GetEndpoint("otlp-http"))
    .WithEnvironment("OTEL_EXPORTER_OTLP_PROTOCOL", "http/protobuf");

var activeValidationService = builder
    .AddProject<Projects.PublicaPlus_ActiveValidation_Service>("active-validation")
    .WithReference(activeValidationDb)
    .WaitForCompletion(activeValidationMigration)
    .WithReference(aiOrchestrationService)
    .WithEnvironment("Services__AiOrchestration__BaseUrl", aiOrchestrationService.GetEndpoint("http"))
    .WithEnvironment("OTEL_EXPORTER_OTLP_ENDPOINT", alloy.GetEndpoint("otlp-http"))
    .WithEnvironment("OTEL_EXPORTER_OTLP_PROTOCOL", "http/protobuf");

// --- GATEWAY ---
builder.AddProject<Projects.PublicaPlus_Gateway>("gateway")
    .WithReference(reviewRemindersService)
    .WithReference(curriculumCatalogService)
    .WithReference(degreePlanningService)
    .WithReference(courseCurationService)
    .WithReference(studyNotebookService)
    .WithReference(activeValidationService)
    .WithReference(aiOrchestrationService)
    .WithReference(documentManagementService)
    .WithReference(videoIndexingService)
    .WithEnvironment("OTEL_EXPORTER_OTLP_ENDPOINT", alloy.GetEndpoint("otlp-http"))
    .WithEnvironment("OTEL_EXPORTER_OTLP_PROTOCOL", "http/protobuf");

builder.Build().Run();