var builder = DistributedApplication.CreateBuilder(args);

var postgres = builder.AddPostgres("postgres")
    .WithPgAdmin(pgAdmin => pgAdmin.WithImageTag("9.20.0"));
var appDb = postgres.AddDatabase("appdb", "AsyncHypotheek");
var securityDb = postgres.AddDatabase("securitydb", "AsyncHypotheekSecurity");
var financieringsOpzetDb = postgres.AddDatabase("financieringsopzetdb", "AsyncHypotheekFinancieringsOpzet");
var financielePositieDb = postgres.AddDatabase("financielepositiedb", "AsyncHypotheekFinancielePositie");

var redis = builder.AddRedis("redis")
    .WithRedisInsight();

var kafka = builder.AddRedPanda("kafka")
    .WithImage("redpandadata/redpanda", "v24.2.5")
    .WithImageRegistry("docker.io")
    .WithDataVolume("asynchypotheek-redpanda-v24-data")
    .WithConsole(console => console
        .WithImage("redpandadata/console", "v2.7.2")
        .WithImageRegistry("docker.io"));

// Aspire equivalent of tools/create-topics.sh
string[] topics =
[
    "user-events", "user-errors", "users",
    "dossier-events", "dossier-errors", "dossiers",
    "document-events", "document-errors", "documents",
    "medewerker-events", "medewerker-errors", "medewerkers",
    "hypotheekgever-events", "hypotheekgever-errors", "hypotheekgevers",
    "financiering-events", "financiering-errors", "financiering",
    "leningdeel-events", "leningdeel-errors", "leningdelen",
];

var createTopics = $"for topic in {string.Join(" ", topics)}; do " +
    "if output=$(rpk topic create \"$topic\" --brokers kafka:29092 2>&1); then " +
    "printf '%s\\n' \"$output\"; " +
    "elif [[ \"$output\" == *\"TOPIC_ALREADY_EXISTS:\"* ]]; then " +
    "printf '%s\\n' \"$output\"; " +
    "else printf '%s\\n' \"$output\" >&2; exit 1; fi; done";

var kafkaInit = builder.AddContainer("kafka-init", "redpandadata/redpanda", "v24.2.5")
    .WithImageRegistry("docker.io")
    .WithEntrypoint("/bin/bash")
    .WithArgs("-c", $"until rpk cluster info --brokers kafka:29092 >/dev/null 2>&1; do sleep 2; done; {createTopics}")
    .WaitFor(kafka);

builder.AddDotnetProject("async-hypotheek", "../AsyncHypotheek/AsyncHypotheek.csproj")
    .WithReference(appDb)
    .WithReference(redis)
    .WithReference(kafka)
    .WaitFor(appDb)
    .WaitFor(redis)
    .WaitFor(kafka)
    .WaitForCompletion(kafkaInit);

builder.AddDotnetProject("acceptant", "../AsyncHypotheek.Acceptant/AsyncHypotheek.Acceptant.csproj")
    .WithReference(redis)
    .WithReference(kafka)
    .WaitFor(redis)
    .WaitFor(kafka)
    .WaitForCompletion(kafkaInit);

builder.AddDotnetProject("adviseur", "../AsyncHypotheek.Adviseur/AsyncHypotheek.Adviseur.csproj")
    .WithReference(redis)
    .WithReference(kafka)
    .WaitFor(redis)
    .WaitFor(kafka)
    .WaitForCompletion(kafkaInit);

builder.AddDotnetProject("klant", "../AsyncHypotheek.Klant/AsyncHypotheek.Klant.csproj")
    .WithReference(redis)
    .WithReference(kafka)
    .WaitFor(redis)
    .WaitFor(kafka)
    .WaitForCompletion(kafkaInit);

builder.AddDotnetProject("security", "../AsyncHypotheek.Security/AsyncHypotheek.Security.csproj")
    .WithReference(securityDb)
    .WithReference(kafka)
    .WaitFor(securityDb)
    .WaitFor(kafka)
    .WaitForCompletion(kafkaInit);

builder.AddDotnetProject("financiele-positie", "../AsyncHypotheek.FinancielePositie/AsyncHypotheek.FinancielePositie.csproj")
    .WithReference(financielePositieDb)
    .WithReference(redis)
    .WithReference(kafka)
    .WaitFor(financielePositieDb)
    .WaitFor(redis)
    .WaitFor(kafka)
    .WaitForCompletion(kafkaInit);

await builder.Build().RunAsync();
