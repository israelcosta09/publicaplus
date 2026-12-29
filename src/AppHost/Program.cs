var builder = DistributedApplication.CreateBuilder(args);

var pastaRaiz = Path.GetFullPath(Path.Combine(builder.AppHostDirectory, "..", ".."));
var pastaObservabilidade = Path.Combine(pastaRaiz, "infra", "observabilidade");

var postgres = builder.AddPostgres("postgres")
    .WithDataVolume("publicaplus-postgres-data");

var consolidacaoDb = postgres.AddDatabase("consolidacao-db");

var keycloak = builder.AddContainer("keycloak", "quay.io/keycloak/keycloak", "26.1")
    .WithEnvironment("KEYCLOAK_ADMIN", "admin")
    .WithEnvironment("KEYCLOAK_ADMIN_PASSWORD", "admin")
    .WithBindMount(
        Path.Combine(pastaObservabilidade, "keycloak", "realm-publicaplus.json"),
        "/opt/keycloak/data/import/realm-publicaplus.json",
        isReadOnly: true)
    .WithArgs("start-dev", "--import-realm")
    .WithHttpEndpoint(port: 8080, targetPort: 8080, name: "http");

var loki = builder.AddContainer("loki", "grafana/loki", "3.4.2")
    .WithBindMount(
        Path.Combine(pastaObservabilidade, "loki", "loki-config.yaml"),
        "/etc/loki/local-config.yaml",
        isReadOnly: true)
    .WithArgs("-config.file=/etc/loki/local-config.yaml")
    .WithHttpEndpoint(port: 3100, targetPort: 3100, name: "http");

var mimir = builder.AddContainer("mimir", "grafana/mimir", "2.15.0")
    .WithBindMount(
        Path.Combine(pastaObservabilidade, "mimir", "mimir-config.yaml"),
        "/etc/mimir/mimir.yaml",
        isReadOnly: true)
    .WithArgs("-config.file=/etc/mimir/mimir.yaml")
    .WithHttpEndpoint(port: 9009, targetPort: 9009, name: "http");

var tempo = builder.AddContainer("tempo", "grafana/tempo", "2.7.2")
    .WithBindMount(
        Path.Combine(pastaObservabilidade, "tempo", "tempo-config.yaml"),
        "/etc/tempo/tempo.yaml",
        isReadOnly: true)
    .WithArgs("-config.file=/etc/tempo/tempo.yaml")
    .WithHttpEndpoint(port: 3200, targetPort: 3200, name: "http")
    .WithEndpoint(port: 4317, targetPort: 4317, name: "otlp-grpc");

var alloy = builder.AddContainer("alloy", "grafana/alloy", "v1.7.5")
    .WithBindMount(
        Path.Combine(pastaObservabilidade, "alloy", "config.alloy"),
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
        Path.Combine(pastaObservabilidade, "grafana", "provisioning"),
        "/etc/grafana/provisioning",
        isReadOnly: true)
    .WithBindMount(
        Path.Combine(pastaObservabilidade, "grafana", "dashboards"),
        "/var/lib/grafana/dashboards",
        isReadOnly: true)
    .WithHttpEndpoint(port: 3000, targetPort: 3000, name: "http")
    .WaitFor(loki)
    .WaitFor(mimir)
    .WaitFor(tempo);

var consolidacaoService = builder
    .AddProject<Projects.PublicaPlus_ConsolidacaoRevisaoLembretes_Service>("consolidacao-revisao-lembretes")
    .WithReference(consolidacaoDb)
    .WaitFor(consolidacaoDb)
    .WithEnvironment("OTEL_EXPORTER_OTLP_ENDPOINT", alloy.GetEndpoint("otlp-http"))
    .WithEnvironment("OTEL_EXPORTER_OTLP_PROTOCOL", "http/protobuf");

builder.AddProject<Projects.PublicaPlus_Gateway>("gateway")
    .WithReference(consolidacaoService)
    .WaitFor(consolidacaoService)
    .WaitFor(keycloak)
    .WithEnvironment("OTEL_EXPORTER_OTLP_ENDPOINT", alloy.GetEndpoint("otlp-http"))
    .WithEnvironment("OTEL_EXPORTER_OTLP_PROTOCOL", "http/protobuf")
    .WithExternalHttpEndpoints();

builder.Build().Run();
