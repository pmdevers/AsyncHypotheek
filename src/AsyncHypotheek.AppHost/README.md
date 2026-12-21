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

## Reset dev data

`Dossier` has a required `Dossiernummer` and `AangemaaktOp`; there is no backfill
for dossiers created earlier, and events on `dossier-events` without these fields
cannot be projected. After pulling this change, reset Postgres and Redpanda
together (a partial reset leaves the read model and the topics out of sync):

1. Stop the AppHost.
2. Remove the Postgres data volume (or drop the `appdb` database).
3. Delete the Redpanda topics `dossier-events`, `dossiers` and `dossier-errors`
   (or remove the `asynchypotheek-redpanda-v24-data` volume).
4. Start the AppHost; the EF migration recreates the schema, including the
   `DossiernummerTellers` counter table.
