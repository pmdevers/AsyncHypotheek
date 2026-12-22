#!/bin/bash
set -e

export PGPASSWORD=$POSTGRES_PASSWORD

echo "Creating databases..."

# Create user once (this CAN use DO block)
psql -h postgres -U "$POSTGRES_USER" -d postgres <<-EOSQL
DO \$\$
BEGIN
   IF NOT EXISTS (SELECT FROM pg_roles WHERE rolname = 'username') THEN
      CREATE USER username WITH PASSWORD 'secret';
   END IF;
END
\$\$;
EOSQL

databases=(
    AsyncHypotheek
    AsyncHypotheekSecurity
    AsyncHypotheekFinancieringsOpzet
    AsyncHypotheekAdviseur
    AsyncHypotheekDeveloper
)

if [[ "${AANVRAGEN_ENABLED:-false}" == "true" ]]; then
    databases+=(AsyncHypotheekAanvragen AsyncHypotheekFinancielePositie)
fi

for db in "${databases[@]}"; do
  echo "Creating database: $db"

  # Check existence OUTSIDE SQL transaction
  EXISTS=$(psql -h postgres -U "$POSTGRES_USER" -d postgres -tAc "SELECT 1 FROM pg_database WHERE datname='$db'")

  if [ "$EXISTS" != "1" ]; then
    echo "→ Creating $db"
    psql -h postgres -U "$POSTGRES_USER" -d postgres -c "CREATE DATABASE \"$db\";"
  else
    echo "→ $db already exists"
  fi

  # Always safe to run
  psql -h postgres -U "$POSTGRES_USER" -d postgres -c "GRANT ALL PRIVILEGES ON DATABASE \"$db\" TO username;"

done

echo "Databases created"
