# DotNetRu news feed

The .NET 10 project in `DotNetRuBackend.sln` serves the mobile client's
`GET /vkontaktePosts` as a JSON array with PascalCase fields. `GET /health`
checks process startup only. The image contains just `DotNetRu.FeedService`.
The original AppService, its configuration, archive generation, push and
diagnostics endpoints are excluded. On refresh the service reads up to ten
owner posts each from the public DotNetRu and SpbDotNet walls. The two
`wall.get` calls use the app service key in a Bearer header. Mobile clients
receive the resulting posts and filter them by community.

## Local checks

Run these commands from the repository root using the .NET 10 SDK.

```sh
dotnet run --project DotNetRu.FeedService.Tests -c Release
ASPNETCORE_ENVIRONMENT=Development dotnet run --project DotNetRu.FeedService --no-launch-profile --urls http://127.0.0.1:5088
```

In another terminal run `python3 Tools/check-feed.py http://127.0.0.1:5088 --mock`.
Local Development without `FEED_BUCKET` uses memory and defaults to the
mock when `VK_SERVICE_KEY` is absent. To test real posts, supply the key in
the server process environment and omit `--mock` from the check. Production
requires the private bucket and obtains a service account token from the
Yandex Cloud metadata service. The server listens on the platform's `PORT`.

## Deploy to Yandex Cloud

Store the DotNetRu News service access key in the `VK_SERVICE_KEY` entry
of a Yandex Lockbox secret named `dotnetru-vk-feed` in the container's folder.
Grant the container service account `lockbox.payloadViewer` on this secret.
The deployment script reads the secret metadata and pins the current version
in the revision. Deploy again after rotating the key. Keep the key out of
source files, shell arguments, image layers and the mobile app.

`bash Tools/deploy-feed.sh` updates the **public** DotNetRu container.
It runs the checks, prints the current revision, publishes a timestamped
linux/amd64 image, deploys it and checks the public response. It reuses the
repository, service account and private cache bucket of the active
`dotnetru-feed` revision. It accepts both the initial mock and VK images.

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

## Cache and VK failures

Each request reads the private `news.json` snapshot. The first request after
one hour refreshes it. A per-instance semaphore serializes refreshes. Conditional
PUT with ETags protects the winning update across instances. A competing instance
may still call the upstream. Empty results and transport errors preserve the
last good snapshot, with a 30-second retry delay. If none exists the API returns
503. Check `X-Feed-Source`, `X-Feed-Updated` and `X-Feed-Cache`
(`MISS`, `HIT`, `REFRESH`, `STALE` or `ERROR`).

The real source uses `vk-v1`. Its first refresh replaces any `mock-v1`
snapshot. A VK error in an HTTP 200 response or a wall without usable posts
prevents the entire refresh so that both communities keep their last good
posts. Only a snapshot from the current source can be served as stale.
