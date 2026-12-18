# AsyncHypotheek AppHost

The Aspire Redpanda broker stores its data in a named container volume. Kafka
API topics, retained messages, and consumer offsets survive normal AppHost stops
and starts on the same container runtime. Kafka retention and topic configuration
still apply; a volume is not a backup. Removing the volume removes the stored data.

The Redpanda Console is hosted alongside the broker in the AppHost. The first run
with this configuration starts with a new volume; data from an existing Kafka
container or the Compose Redpanda setup is not copied automatically. Compose
continues to use its own separate named volume.
