# AsyncHypotheek AppHost

The Aspire Dashboard uses `https://localhost:18888` with the AppHost's `https`
launch profile in Visual Studio or `dotnet run`, and with the Aspire CLI's
`https` profile. The dashboard login token can change on each restart.

The Aspire Redpanda v24.2.5 broker stores its data in the named container volume
`asynchypotheek-redpanda-v24-data`. Kafka API topics, retained messages, and
consumer offsets survive normal AppHost stops and starts on the same container
runtime. Kafka retention and topic configuration still apply; a volume is not a
backup. Removing the volume removes the stored data.

Redpanda Console v2.7.2 is hosted alongside the broker in the AppHost. The v24
broker uses a separate volume from the previous AppHost broker to avoid a data
downgrade; existing data is not copied automatically. The Compose Redpanda setup
also uses its own separate named volume.
