# ADR 0011: Docker images and semver release pipeline

- Status: Accepted
- Date: 2026-12-20

## Context
Each service must be deployable as its own container image with a traceable
semantic version.

## Decision
- Every deployable service has its own `src/<Project>/Dockerfile` (multi-stage,
  build context = repository root). UI services install Bun in the build stage
  (ADR 0008). Images are published to `ghcr.io/<owner>/<image-name>`.
- The pipeline is modular: `.github/workflows/build.yml` orchestrates the
  reusable workflows `_version.yml` (semver), `_test.yml` (build and test) and
  `_docker-image.yml` (build/push one image, called once per service via a
  matrix).
- Versions come from git tags `vX.Y.Z[-prerelease]`.
  - Tag `v1.2.3`: images tagged `1.2.3`, `1.2`, `1`, `latest`, `sha-<short>`.
  - Pre-release tag (`v1.3.0-rc.1`): only `1.3.0-rc.1` and `sha-<short>`.
  - Push to `main`: `<latest tag, patch+1>-main.<run number>` and `sha-<short>`.
  - Pull requests: images are built but not pushed.
- A new service needs a Dockerfile and one entry in the `build.yml` matrix.

## Consequences
- Releasing is `git tag vX.Y.Z && git push --tags`.
- `Directory.Build.props` sets `IsPublishable=false`, so Dockerfiles pass
  `-p:IsPublishable=true` to `dotnet publish`.
