#!/bin/bash

echo "Waiting for Redpanda..."

until rpk cluster info --brokers redpanda:9092 > /dev/null 2>&1; do
  sleep 2
done

echo "Creating topics..."

topics=(
  "user-events"
  "user-errors"
  "users"
  "dossier-events"
  "dossier-errors"
  "dossiers"
  "document-events"
  "document-errors"
  "documents"
  "medewerker-events"
  "medewerker-errors"
  "medewerkers"
  "hypotheekgever-events"
  "hypotheekgever-errors"
  "hypotheekgevers"
  "financiering-events"
  "financiering-errors"
  "financiering"
  "leningdeel-events"
  "leningdeel-errors"
  "leningdelen"
)

for topic in "${topics[@]}"; do
  if output=$(rpk topic create "$topic" --brokers redpanda:9092 2>&1); then
    printf '%s\n' "$output"
  elif [[ "$output" == *"TOPIC_ALREADY_EXISTS:"* ]]; then
    printf '%s\n' "$output"
  else
    printf '%s\n' "$output" >&2
    exit 1
  fi
done

echo "Done"
