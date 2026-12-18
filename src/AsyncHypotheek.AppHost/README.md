# AsyncHypotheek AppHost

The Aspire Kafka broker stores its data in a named container volume. Topics,
retained messages, and consumer offsets survive normal AppHost stops and starts
on the same container runtime. Kafka retention and topic configuration still
apply; a volume is not a backup. Removing the volume removes the stored data.

The first run with this configuration starts with a new volume; data from an
existing Kafka container is not copied automatically. The Compose Redpanda setup
uses its own separate named volume.
