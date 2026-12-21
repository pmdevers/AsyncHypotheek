# syntax=docker/dockerfile:1
# Build context: repository root (docker build -f src/AsyncHypotheek.Acceptant/Dockerfile .)
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
COPY --from=oven/bun:1 /usr/local/bin/bun /usr/local/bin/bun
WORKDIR /src
COPY global.json Directory.Build.props Directory.Packages.props NuGet.config ./
COPY src/ src/
ARG VERSION=0.0.0
RUN dotnet publish src/AsyncHypotheek.Acceptant/AsyncHypotheek.Acceptant.csproj -c Release -o /app/publish \
    -p:Version=${VERSION} -p:UseAppHost=false -p:IsPublishable=true

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
ARG VERSION=0.0.0
ARG REVISION=unknown
ARG CREATED=1970-01-01T00:00:00Z
ARG SOURCE=https://github.com/pmdevers/AsyncHypotheek
LABEL org.opencontainers.image.title="AsyncHypotheek.Acceptant" \
      org.opencontainers.image.version="${VERSION}" \
      org.opencontainers.image.revision="${REVISION}" \
      org.opencontainers.image.created="${CREATED}" \
      org.opencontainers.image.source="${SOURCE}"
WORKDIR /app
COPY --from=build /app/publish .
EXPOSE 8080
USER $APP_UID
ENTRYPOINT ["dotnet", "AsyncHypotheek.Acceptant.dll"]
