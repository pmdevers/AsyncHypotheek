#!/bin/bash

echo "Waiting for Redpanda..."

until rpk cluster info --brokers redpanda:9092 > /dev/null 2>&1; do
  sleep 2
done

echo "Creating topics..."

topics=(
  "user-events"
)

for topic in "${topics[@]}"; do
  rpk topic create "$topic" --brokers redpanda:9092 || true
done

echo "Done"