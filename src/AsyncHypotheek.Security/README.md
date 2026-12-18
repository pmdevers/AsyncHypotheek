# AsyncHypotheek.Security

Security uses a separate PostgreSQL database, `AsyncHypotheekSecurity`, and its
own EF Core migration history. Aspire creates the database and supplies the
`ConnectionStrings:securitydb` connection string automatically.

When running Security outside Aspire, create the database and configure
`ConnectionStrings__securitydb` with a PostgreSQL connection string for it. The
Docker Compose PostgreSQL initializer in `tools\create-databases.sh` creates the
database for local development; it can also be rerun against an existing Compose
volume. Do not point this connection string at the main `AsyncHypotheek` database.

Security applies its migrations at startup. For EF Core CLI commands, set the same
connection string in the environment. The initial migration creates the `Users`
table in the Security database; it does not copy existing users from the main
database or remove the old table. Moving existing data requires a separate plan.
