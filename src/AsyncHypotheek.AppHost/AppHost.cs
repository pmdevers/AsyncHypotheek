var builder = DistributedApplication.CreateBuilder(args);

var postgres = builder.AddPostgres("postgres")
    .WithPgAdmin();
var appDb = postgres.AddDatabase("appdb", "AsyncHypotheek");
var securityDb = postgres.AddDatabase("securitydb", "AsyncHypotheekSecurity");

var redis = builder.AddRedis("redis")
    .WithRedisInsight();

var kafka = builder.AddKafka("kafka")
    .WithDataVolume()
    .WithKafkaUI();

// Aspire equivalent of tools/create-topics.sh
string[] topics =
[
    "user-events", "user-errors", "users",
    "dossier-events", "dossier-errors", "dossiers",
    "document-events", "document-errors", "documents",
    "medewerker-events", "medewerker-errors", "medewerkers",
    "hypotheekgever-events", "hypotheekgever-errors", "hypotheekgevers",
    "financiering-events", "financiering-errors", "financiering",
];

var createTopics = string.Join(" && ", topics.Select(t =>
    $"kafka-topics --bootstrap-server kafka:9093 --create --if-not-exists --topic {t}"));

var kafkaInit = builder.AddContainer("kafka-init", "confluentinc/confluent-local", "7.6.0")
    .WithEntrypoint("/bin/bash")
    .WithArgs("-c", createTopics)
    .WaitFor(kafka);

builder.AddProject<Projects.AsyncHypotheek>("async-hypotheek")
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

await builder.Build().RunAsync();
