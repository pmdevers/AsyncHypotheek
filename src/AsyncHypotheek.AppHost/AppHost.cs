var builder = DistributedApplication.CreateBuilder(args);

var postgres = builder.AddPostgres("postgres")
    .WithPgAdmin();
var appDb = postgres.AddDatabase("appdb", "AsyncHypotheek");
var securityDb = postgres.AddDatabase("securitydb", "AsyncHypotheekSecurity");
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

var hypotheek = builder.AddProject<Projects.AsyncHypotheek>("async-hypotheek")
    .WithReference(appDb)
    .WithReference(kafka)
    .WaitFor(appDb)
    .WaitFor(kafka)
    .WaitForCompletion(kafkaInit);

builder.AddProject<Projects.AsyncHypotheek_Acceptant>("acceptant")
    .WithReference(redis)
    .WithReference(kafka)
    .WaitFor(redis)
    .WaitFor(kafka)
    .WaitForCompletion(kafkaInit);

builder.AddProject<Projects.AsyncHypotheek_Adviseur>("adviseur")
    .WithReference(redis)
    .WithReference(kafka)
    .WaitFor(redis)
    .WaitFor(kafka)
    .WaitForCompletion(kafkaInit);

builder.AddProject<Projects.AsyncHypotheek_Klant>("klant")
    .WithReference(redis)
    .WithReference(kafka)
    .WaitFor(redis)
    .WaitFor(kafka)
    .WaitForCompletion(kafkaInit);

builder.AddProject<Projects.AsyncHypotheek_Security>("security")
    .WithReference(securityDb)
    .WithReference(kafka)
    .WaitFor(securityDb)
    .WaitFor(kafka)
    .WaitForCompletion(kafkaInit);

builder.AddProject<Projects.AsyncHypotheek_FinancielePositie>("financiele-positie")
    .WithReference(financielePositieDb)
    .WithReference(kafka)
    .WithReference(hypotheek)
    .WaitFor(financielePositieDb)
    .WaitFor(kafka)
    .WaitForCompletion(kafkaInit)
    .WaitFor(hypotheek);

await builder.Build().RunAsync();
