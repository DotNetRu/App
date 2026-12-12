# DotNetRu news feed

The .NET 10 project in `DotNetRuBackend.sln` serves the mobile client's
`GET /vkontaktePosts` as a JSON array with PascalCase fields. `GET /health`
checks process startup only. The image contains just `DotNetRu.FeedService`.
The original AppService, its configuration, archive generation, push and
diagnostics endpoints are excluded. There are no calls to VK and no VK credentials.

## Local checks

Run these commands from the repository root using the .NET 10 SDK.

```sh
dotnet run --project DotNetRu.FeedService.Tests -c Release
ASPNETCORE_ENVIRONMENT=Development dotnet run --project DotNetRu.FeedService --no-launch-profile --urls http://127.0.0.1:5088
```

In another terminal run `python3 Tools/check-feed.py http://127.0.0.1:5088`.
Local Development uses memory when `FEED_BUCKET` is absent. Production
requires the private bucket and obtains a service account token from the
Yandex Cloud metadata service. The server listens on the platform's `PORT`.

## Deploy the mock to Yandex Cloud

`bash Tools/deploy-feed.sh` updates the **public** DotNetRu container.
It runs the checks, prints the current revision, publishes a timestamped
linux/amd64 image, deploys it and checks the public response. It reuses the
repository, service account and private cache bucket of the active mock
revision. It stops if the active image no longer matches the mock feed.

The script needs Python 3,
a current, signed-in `yc` CLI on PATH (tested with 1.52.0, profile
`dotnetru-feed`, overridable via `YC_PROFILE`)
and an authorized Docker credential helper for `cr.yandex`
(`yc --profile dotnetru-feed container registry configure-docker`). The SDK builds and pushes without
a running Docker daemon. The service account needs image pull access and
read/write access to the private bucket configured in `FEED_BUCKET`.

Use a current CLI with browser login. Check the profile and folder
before configuring the registry helper. The helper must use the same modern
CLI as the deployment command.

To check an existing deployment, run
`python3 Tools/check-feed.py https://bbah0no331g76vo25qmm.containers.yandexcloud.net`.
If verification fails, inspect the container logs and revision. Before switching
traffic back, review the target revision's endpoints and configuration.
The historical AppService can expose sensitive settings.

## Cache and future VK integration

Each request reads the private `news.json` snapshot. The first request after
one hour refreshes it. A per-instance semaphore serializes refreshes. Conditional
PUT with ETags protects the winning update across instances. A competing instance
may still call the upstream. Empty results and transport errors preserve the
last good snapshot, with a 30-second retry delay. If none exists the API returns
503. Check `X-Feed-Source`, `X-Feed-Updated` and `X-Feed-Cache`
(`MISS`, `HIT`, `REFRESH`, `STALE` or `ERROR`).

To connect VK, implement `IFeedSource` with a different version from `mock-v1`,
replace its registration in `Program.cs`, and update the smoke test for the
real communities. Keep `CommunityGroupId` aligned with community names in Realm.
Use bounded HTTP timeouts and surface upstream failures as HTTP or JSON errors.
Supply the future VK key through Lockbox. No key belongs in the image.
