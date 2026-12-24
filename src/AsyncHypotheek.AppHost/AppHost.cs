using Aspire.Hosting.Yarp;
using Aspire.Hosting.Yarp.Transforms;
using AsyncHypotheek.Shared.Contracts.Aanvragen;
using AsyncHypotheek.Shared.Contracts.Gebruikers;
using Microsoft.Extensions.Configuration;
using Yarp.ReverseProxy.Configuration;
using Yarp.ReverseProxy.Forwarder;
using Yarp.ReverseProxy.Transforms;

var builder = DistributedApplication.CreateBuilder(args);
var aanvragenEnabled = builder.Configuration.GetValue<bool>("Aanvragen:Enabled");
string DatabaseName(string name) => aanvragenEnabled ? $"{name}Greenfield" : name;

var postgres = builder.AddPostgres("postgres")
    .WithPgAdmin(pgAdmin => pgAdmin.WithImageTag("9.20.0"));
if (aanvragenEnabled)
    postgres.WithDataVolume("asynchypotheek-aanvragen-greenfield-postgres");
var appDb = postgres.AddDatabase("appdb", DatabaseName("AsyncHypotheek"));
var securityDb = postgres.AddDatabase("securitydb", DatabaseName("AsyncHypotheekSecurity"));
var adviseurDb = postgres.AddDatabase("adviseurdb", DatabaseName("AsyncHypotheekAdviseur"));
postgres.AddDatabase("financieringsopzetdb", DatabaseName("AsyncHypotheekFinancieringsOpzet"));
var financielePositieDb = postgres.AddDatabase("financielepositiedb", DatabaseName("AsyncHypotheekFinancielePositie"));
var developerDb = postgres.AddDatabase("developerdb", DatabaseName("AsyncHypotheekDeveloper"));

var redis = builder.AddRedis("redis")
    .WithRedisInsight();
if (aanvragenEnabled)
    redis.WithDataVolume("asynchypotheek-aanvragen-greenfield-redis");

var kafka = builder.AddRedPanda("kafka")
    .WithImage("redpandadata/redpanda", "v24.2.5")
    .WithImageRegistry("docker.io")
    .WithDataVolume(aanvragenEnabled ? "asynchypotheek-aanvragen-greenfield-redpanda" : "asynchypotheek-redpanda-v24-data")
    .WithConsole(console => console
        .WithImage("redpandadata/console", "v2.7.2")
        .WithImageRegistry("docker.io"));

// Aspire equivalent of tools/create-topics.sh
string[] topics =
[
    "user-events", "user-errors", "users",
    GebruikerTopics.UserRollen, GebruikerTopics.HypotheekgeverUitnodigingen, GebruikerTopics.HypotheekgeverKoppelingen,
    "dossier-events", "dossier-errors", AanvraagTopics.Dossiers,
    "document-events", "document-errors", "documents",
    "hypotheekgever-events", "hypotheekgever-errors", "hypotheekgevers",
    "financiering-events", "financiering-errors", "financiering",
    "leningdeel-events", "leningdeel-errors", "leningdelen",
];
if (aanvragenEnabled)
    topics = [.. topics, AanvraagTopics.Verzoeken, AanvraagTopics.Uitkomsten, AanvraagTopics.Aanvragen,
        AanvraagTopics.Financieringsverzoeken, AanvraagTopics.Financieringsbeelden];

// dossier-events has a fixed partition count: the Dossiernummer embeds partition and offset,
// so the count must not change (see issue #33).
var createTopics = $"for topic in {string.Join(" ", topics)}; do " +
    "partitions=(); [[ \"$topic\" == dossier-events ]] && partitions=(--partitions 6); " +
    "config=(); [[ \"$topic\" == user-rollen ]] && config=(-c cleanup.policy=compact); " +
    "if output=$(rpk topic create \"$topic\" \"${partitions[@]}\" \"${config[@]}\" --brokers kafka:29092 2>&1); then " +
    "printf '%s\\n' \"$output\"; " +
    "elif [[ \"$output\" == *\"TOPIC_ALREADY_EXISTS:\"* ]]; then " +
    "printf '%s\\n' \"$output\"; " +
    "else printf '%s\\n' \"$output\" >&2; exit 1; fi; done";

var kafkaInit = builder.AddContainer("kafka-init", "redpandadata/redpanda", "v24.2.5")
    .WithImageRegistry("docker.io")
    .WithEntrypoint("/bin/bash")
    .WithArgs("-c", $"until rpk cluster info --brokers kafka:29092 >/dev/null 2>&1; do sleep 2; done; {createTopics}")
    .WaitFor(kafka);

var hypotheek = builder.AddDotnetProject("async-hypotheek", "../AsyncHypotheek/AsyncHypotheek.csproj")
    .WithReference(appDb)
    .WithReference(redis)
    .WithReference(kafka)
    .WaitFor(appDb)
    .WaitFor(redis)
    .WaitFor(kafka)
    .WaitForCompletion(kafkaInit);

var developer = builder.AddDotnetProject("developer", "../AsyncHypotheek.Developer/AsyncHypotheek.Developer.csproj")
    .WithReference(developerDb)
    .WithReference(redis)
    .WithReference(kafka)
    .WaitFor(developerDb)
    .WaitFor(redis)
    .WaitFor(kafka)
    .WaitForCompletion(kafkaInit);

var acceptant = builder.AddDotnetProject("acceptant", "../AsyncHypotheek.Acceptant/AsyncHypotheek.Acceptant.csproj")
    .WithReference(redis)
    .WithReference(kafka)
    .WaitFor(redis)
    .WaitFor(kafka)
    .WaitForCompletion(kafkaInit);

var security = builder.AddDotnetProject("security", "../AsyncHypotheek.Security/AsyncHypotheek.Security.csproj")
    .WithReference(securityDb)
    .WithReference(kafka)
    // The Hoofdbeheerder (ADR 0013) is configured from parameters; the password is a secret
    // (AppHost user secrets "Parameters:hoofdbeheerder-password"), never part of the source.
    .WithEnvironment("Hoofdbeheerder__Email", builder.AddParameter("hoofdbeheerder-email"))
    .WithEnvironment("Hoofdbeheerder__Password", builder.AddParameter("hoofdbeheerder-password", secret: true))
    .WaitFor(securityDb)
    .WaitFor(kafka)
    .WaitForCompletion(kafkaInit);

// Documented exception to ADR 0001 (amendment 2026-12-21): Adviseur reads Security's base
// address from this reference, solely to fetch the JWKS for local JWT validation.
var adviseur = builder.AddDotnetProject("adviseur", "../AsyncHypotheek.Adviseur/AsyncHypotheek.Adviseur.csproj")
    .WithReference(security)
    .WithReference(adviseurDb)
    .WithReference(redis)
    .WithReference(kafka)
    .WaitFor(adviseurDb)
    .WaitFor(redis)
    .WaitFor(kafka)
    .WaitForCompletion(kafkaInit);

var klant = builder.AddDotnetProject("klant", "../AsyncHypotheek.Klant/AsyncHypotheek.Klant.csproj")
    .WithReference(redis)
    .WithReference(kafka)
    .WaitFor(redis)
    .WaitFor(kafka)
    .WaitForCompletion(kafkaInit);

var financielePositie = builder.AddDotnetProject("financiele-positie", "../AsyncHypotheek.FinancielePositie/AsyncHypotheek.FinancielePositie.csproj")
    .WithReference(financielePositieDb)
    .WithReference(redis)
    .WithReference(kafka)
    .WaitFor(financielePositieDb)
    .WaitFor(redis)
    .WaitFor(kafka)
    .WaitForCompletion(kafkaInit);

if (aanvragenEnabled)
{
    var portalKey = builder.AddParameter("aanvragen-portal-key", secret: true);
    var financeKey = builder.AddParameter("aanvragen-finance-key", secret: true);
    var aanvragenDb = postgres.AddDatabase("aanvragendb", "AsyncHypotheekAanvragen");
    builder.AddDotnetProject("aanvragen", "../AsyncHypotheek.Aanvragen/AsyncHypotheek.Aanvragen.csproj")
        .WithReference(aanvragenDb)
        .WithReference(kafka)
        .WithEnvironment("Aanvragen__InitializeDatabase", "true")
        .WithEnvironment("Aanvragen__PortalKey", portalKey)
        .WithEnvironment("Aanvragen__FinanceKey", financeKey)
        .WithHttpHealthCheck("/ready")
        .WaitFor(aanvragenDb)
        .WaitFor(kafka)
        .WaitForCompletion(kafkaInit);

    hypotheek.WithEnvironment("Aanvragen__Enabled", "true");
    adviseur.WithEnvironment("Aanvragen__Enabled", "true")
        .WithEnvironment("Aanvragen__PortalKey", portalKey);
    financielePositie.WithEnvironment("Aanvragen__Enabled", "true")
        .WithEnvironment("Aanvragen__FinanceKey", financeKey)
        .WithEnvironment("Aanvragen__InitializeDatabase", "true")
        .WithHttpHealthCheck("/ready");
}

// Single browser origin (ADR 0001). Portal and API paths are forwarded unchanged.
// YARP adds X-Forwarded-For/Proto/Host/Prefix by default; backends only see the real
// client IP once they enable forwarded-headers handling themselves.
builder.AddYarp("gateway")
    .WithConfiguration(yarp =>
    {
        // SSE (EventSource sends Accept: text/event-stream): no buffering, no compression,
        // 5 minute activity timeout (heartbeat is 20 s), proxy-hostile caching disabled.
        var sseCluster = yarp.AddCluster(adviseur)
            .WithForwarderRequestConfig(new ForwarderRequestConfig
            {
                AllowResponseBuffering = false,
                ActivityTimeout = TimeSpan.FromMinutes(5),
            });

        var developerCluster = yarp.AddCluster(developer);
        var developerSseCluster = yarp.AddCluster(developer)
            .WithForwarderRequestConfig(new ForwarderRequestConfig
            {
                AllowResponseBuffering = false,
                ActivityTimeout = TimeSpan.FromMinutes(5),
            });

        yarp.AddRoute("/api/dossiers/stream", sseCluster)
            .WithMatchHeaders(new RouteHeader
            {
                Name = "Accept",
                Values = ["text/event-stream"],
                Mode = HeaderMatchMode.Contains,
            })
            .WithOrder(-1)
            .WithTransformRequestHeaderRemove("Accept-Encoding")
            .WithTransformResponseHeader("Cache-Control", "no-cache", append: false, ResponseCondition.Always)
            .WithTransformResponseHeader("X-Accel-Buffering", "no", append: false, ResponseCondition.Always);

        yarp.AddRoute("/auth/{**catch-all}", security);
        yarp.AddRoute("/beheer/{**catch-all}", security);
        yarp.AddRoute("/api/developer/workflows/realtime", developerSseCluster)
            .WithMatchHeaders(new RouteHeader
            {
                Name = "Accept",
                Values = ["text/event-stream"],
                Mode = HeaderMatchMode.Contains,
            })
            .WithOrder(-2)
            .WithTransformRequestHeaderRemove("Accept-Encoding")
            .WithTransformResponseHeader("Cache-Control", "no-cache", append: false, ResponseCondition.Always)
            .WithTransformResponseHeader("X-Accel-Buffering", "no", append: false, ResponseCondition.Always);
        yarp.AddRoute("/api/developer/{**catch-all}", developerCluster)
            .WithOrder(-2);
        yarp.AddRoute("/klant/{**catch-all}", klant);
        yarp.AddRoute("/developer/{**catch-all}", developerCluster);
        yarp.AddRoute("/adviseur/{**catch-all}", adviseur);
        yarp.AddRoute("/acceptant/{**catch-all}", acceptant);
        yarp.AddRoute("/{**catch-all}", adviseur);
    });

await builder.Build().RunAsync();
