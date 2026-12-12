#!/usr/bin/env bash
# Publish the mock backend and replace the active revision at the mobile client's URL.
set -euo pipefail
cd "$(dirname "$0")/.."
export PATH="$PATH:$HOME/yandex-cloud/bin"

profile=${YC_PROFILE:-dotnetru-feed}
container=bbah0no331g76vo25qmm
tag="mock-$(date -u +%Y%m%d-%H%M%S)"

dotnet run --project DotNetRu.FeedService.Tests --configuration Release

# Reuse the active mock deployment and stop if a different service has taken over.
target=$(yc --profile "$profile" serverless container revision list --container-id "$container" --format json |
    python3 -c '
import json, re, sys
revision = next(r for r in json.load(sys.stdin) if r["status"] == "ACTIVE")
image = revision["image"]
match = re.fullmatch(r"cr\.yandex/([a-z0-9]+/dotnetru-feed):mock-[\w.-]+", image["image_url"])
if not match or not image.get("environment", {}).get("FEED_BUCKET"):
    sys.exit("Expected an active DotNetRu mock feed with a cache bucket")
print(revision["id"], revision["service_account_id"], image["environment"]["FEED_BUCKET"], match[1])
')
read -r previous account bucket repository <<< "$target"
echo "Previous revision $previous"

dotnet publish DotNetRu.FeedService/DotNetRu.FeedService.csproj -c Release \
    --os linux --arch x64 --self-contained false /t:PublishContainer \
    -p:ContainerRegistry=cr.yandex -p:ContainerRepository="$repository" -p:ContainerImageTag="$tag"

yc --profile "$profile" serverless container revision deploy --container-id "$container" \
    --image "cr.yandex/$repository:$tag" --description "DotNetRu mock feed $tag" \
    --service-account-id "$account" --environment "FEED_BUCKET=$bucket" \
    --cores 1 --core-fraction 20 --memory 256MB --execution-timeout 20s --concurrency 4

python3 Tools/check-feed.py "https://$container.containers.yandexcloud.net"
