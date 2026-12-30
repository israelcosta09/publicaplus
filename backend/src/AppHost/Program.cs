var builder = DistributedApplication.CreateBuilder(args);

var rootDirectory = Path.GetFullPath(Path.Combine(builder.AppHostDirectory, "..", ".."));
var observabilityDirectory = Path.Combine(rootDirectory, "infra", "observability");

var postgres = builder.AddPostgres("postgres")
    .WithDataVolume("publicaplus-postgres-data");

var reviewRemindersDb = postgres.AddDatabase("review-reminders-db");
var curriculumCatalogDb = postgres.AddDatabase("curriculum-catalog-db");
var degreePlanningDb = postgres.AddDatabase("degree-planning-db");
var courseCurationDb = postgres.AddDatabase("course-curation-db");
var studyNotebookDb = postgres.AddDatabase("study-notebook-db");
var activeValidationDb = postgres.AddDatabase("active-validation-db");
var documentManagementDb = postgres.AddDatabase("document-management-db");
var videoIndexingDb = postgres.AddDatabase("video-indexing-db");

var identityDirectory = Path.GetFullPath(Path.Combine(builder.AppHostDirectory, "..", "..", "..", "infra", "identity"));

var keycloak = builder.AddContainer("keycloak", "quay.io/keycloak/keycloak", "26.1")
    .WithEnvironment("KEYCLOAK_ADMIN", "admin")
    .WithEnvironment("KEYCLOAK_ADMIN_PASSWORD", "admin")
    .WithBindMount(
        Path.Combine(identityDirectory, "keycloak", "realm-publicaplus.json"),
        "/opt/keycloak/data/import/realm-publicaplus.json",
        isReadOnly: true)
    .WithArgs("start-dev", "--import-realm")
    .WithHttpEndpoint(port: 8080, targetPort: 8080, name: "http");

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

var reviewRemindersService = builder
    .AddProject<Projects.PublicaPlus_ReviewReminders_Service>("review-reminders")
    .WithReference(reviewRemindersDb)
    .WaitFor(reviewRemindersDb)
    .WithEnvironment("OTEL_EXPORTER_OTLP_ENDPOINT", alloy.GetEndpoint("otlp-http"))
    .WithEnvironment("OTEL_EXPORTER_OTLP_PROTOCOL", "http/protobuf");

var curriculumCatalogService = builder
    .AddProject<Projects.PublicaPlus_CurriculumCatalog_Service>("curriculum-catalog")
    .WithReference(curriculumCatalogDb)
    .WaitFor(curriculumCatalogDb)
    .WithEnvironment("OTEL_EXPORTER_OTLP_ENDPOINT", alloy.GetEndpoint("otlp-http"))
    .WithEnvironment("OTEL_EXPORTER_OTLP_PROTOCOL", "http/protobuf");

var aiOrchestrationService = builder
    .AddProject<Projects.PublicaPlus_AiOrchestration_Service>("ai-orchestration")
    .WithEnvironment("OTEL_EXPORTER_OTLP_ENDPOINT", alloy.GetEndpoint("otlp-http"))
    .WithEnvironment("OTEL_EXPORTER_OTLP_PROTOCOL", "http/protobuf");

var documentManagementService = builder
    .AddProject<Projects.PublicaPlus_DocumentManagement_Service>("document-management")
    .WithReference(documentManagementDb)
    .WaitFor(documentManagementDb)
    .WithEnvironment("OTEL_EXPORTER_OTLP_ENDPOINT", alloy.GetEndpoint("otlp-http"))
    .WithEnvironment("OTEL_EXPORTER_OTLP_PROTOCOL", "http/protobuf");

var videoIndexingService = builder
    .AddProject<Projects.PublicaPlus_VideoIndexing_Service>("video-indexing")
    .WithReference(videoIndexingDb)
    .WaitFor(videoIndexingDb)
    .WithEnvironment("OTEL_EXPORTER_OTLP_ENDPOINT", alloy.GetEndpoint("otlp-http"))
    .WithEnvironment("OTEL_EXPORTER_OTLP_PROTOCOL", "http/protobuf");

var degreePlanningService = builder
    .AddProject<Projects.PublicaPlus_DegreePlanning_Service>("degree-planning")
    .WithReference(degreePlanningDb)
    .WaitFor(degreePlanningDb)
    .WithReference(documentManagementService)
    .WithEnvironment("OTEL_EXPORTER_OTLP_ENDPOINT", alloy.GetEndpoint("otlp-http"))
    .WithEnvironment("OTEL_EXPORTER_OTLP_PROTOCOL", "http/protobuf");

var courseCurationService = builder
    .AddProject<Projects.PublicaPlus_CourseCuration_Service>("course-curation")
    .WithReference(courseCurationDb)
    .WaitFor(courseCurationDb)
    .WithReference(aiOrchestrationService)
    .WithReference(documentManagementService)
    .WithEnvironment("OTEL_EXPORTER_OTLP_ENDPOINT", alloy.GetEndpoint("otlp-http"))
    .WithEnvironment("OTEL_EXPORTER_OTLP_PROTOCOL", "http/protobuf");

var studyNotebookService = builder
    .AddProject<Projects.PublicaPlus_StudyNotebook_Service>("study-notebook")
    .WithReference(studyNotebookDb)
    .WaitFor(studyNotebookDb)
    .WithReference(aiOrchestrationService)
    .WithEnvironment("OTEL_EXPORTER_OTLP_ENDPOINT", alloy.GetEndpoint("otlp-http"))
    .WithEnvironment("OTEL_EXPORTER_OTLP_PROTOCOL", "http/protobuf");

var activeValidationService = builder
    .AddProject<Projects.PublicaPlus_ActiveValidation_Service>("active-validation")
    .WithReference(activeValidationDb)
    .WaitFor(activeValidationDb)
    .WithReference(aiOrchestrationService)
    .WithEnvironment("OTEL_EXPORTER_OTLP_ENDPOINT", alloy.GetEndpoint("otlp-http"))
    .WithEnvironment("OTEL_EXPORTER_OTLP_PROTOCOL", "http/protobuf");

builder.AddProject<Projects.PublicaPlus_Gateway>("gateway")
    .WithReference(reviewRemindersService)
    .WaitFor(reviewRemindersService)
    .WithReference(curriculumCatalogService)
    .WaitFor(curriculumCatalogService)
    .WithReference(degreePlanningService)
    .WaitFor(degreePlanningService)
    .WithReference(courseCurationService)
    .WaitFor(courseCurationService)
    .WithReference(studyNotebookService)
    .WaitFor(studyNotebookService)
    .WithReference(activeValidationService)
    .WaitFor(activeValidationService)
    .WithReference(aiOrchestrationService)
    .WaitFor(aiOrchestrationService)
    .WithReference(documentManagementService)
    .WaitFor(documentManagementService)
    .WithReference(videoIndexingService)
    .WaitFor(videoIndexingService)
    .WaitFor(keycloak)
    .WithEnvironment("OTEL_EXPORTER_OTLP_ENDPOINT", alloy.GetEndpoint("otlp-http"))
    .WithEnvironment("OTEL_EXPORTER_OTLP_PROTOCOL", "http/protobuf")
    .WithExternalHttpEndpoints();

builder.Build().Run();
