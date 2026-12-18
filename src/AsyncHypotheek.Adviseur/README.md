# Redis cache

Start the local cache with `docker compose -f tools/docker-compose.yaml up -d redis`.
When running Adviseur locally in the Development environment, it connects to
`localhost:6379`. Redis data is ephemeral and the port is exposed only on the
local machine.

To browse the cache, start Redis Insight with
`docker compose -f tools/docker-compose.yaml up -d redisinsight`, then open
`http://localhost:5540`. Add a Redis database using host `redis` and port
`6379` (no authentication for the local Compose service). Redis Insight
settings are persisted separately; Redis data remains ephemeral.

For other environments, configure `ConnectionStrings__Redis` with the Redis
connection string. An Adviseur container on the Compose default network can use
`redis:6379`. Use a secured Redis instance and appropriate connection settings
outside local development.

The app registers Redis as `IDistributedCache`; features must explicitly use
that service to cache data.
