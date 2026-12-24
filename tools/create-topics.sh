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
  "user-rollen"
  "hypotheekgever-uitnodigingen"
  "hypotheekgever-koppelingen"
  "dossier-events"
  "dossier-errors"
  "dossiers"
  "document-events"
  "document-errors"
  "documents"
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

if [[ "${AANVRAGEN_ENABLED:-false}" == "true" ]]; then
  topics+=("dossier-verzoeken" "dossier-uitkomsten" "dossier-aanvragen" \
    "dossier-financieringsverzoeken" "dossier-financieringsbeelden")
fi

for topic in "${topics[@]}"; do
  # dossier-events: fixed 6 partitions (Dossiernummer embeds partition and offset; never change).
  partitions=()
  [[ "$topic" == "dossier-events" ]] && partitions=(--partitions 6)
  # user-rollen: compacted snapshot topic keyed by SubjectId (ADR 0013).
  config=()
  [[ "$topic" == "user-rollen" ]] && config=(-c cleanup.policy=compact)
  if output=$(rpk topic create "$topic" "${partitions[@]}" "${config[@]}" --brokers redpanda:9092 2>&1); then
    printf '%s\n' "$output"
  elif [[ "$output" == *"TOPIC_ALREADY_EXISTS:"* ]]; then
    printf '%s\n' "$output"
  else
    printf '%s\n' "$output" >&2
    exit 1
  fi
done

echo "Done"
