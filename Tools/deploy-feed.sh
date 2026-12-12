#!/usr/bin/env bash
# Publish the VK feed and replace the active revision at the mobile client's URL.
set -euo pipefail
cd "$(dirname "$0")/.."
export PATH="$PATH:$HOME/yandex-cloud/bin"

profile=${YC_PROFILE:-dotnetru-feed}
container=bbah0no331g76vo25qmm
folder=b1ghvtp9edgufb4vf3i2
tag="vk-$(date -u +%Y%m%d-%H%M%S)"

dotnet run --project DotNetRu.FeedService.Tests --configuration Release

# Accept the initial mock-to-VK transition and subsequent VK updates.
target=$(yc --profile "$profile" serverless container revision list --container-id "$container" --format json |
    python3 -c '
import json, re, sys
revision = next(r for r in json.load(sys.stdin) if r["status"] == "ACTIVE")
image = revision["image"]
match = re.fullmatch(r"cr\.yandex/([a-z0-9]+/dotnetru-feed):(?:mock|vk)-[\w.-]+", image["image_url"])
if not match or set(image.get("environment", {})) != {"FEED_BUCKET"} or not image["environment"]["FEED_BUCKET"]:
    sys.exit("Expected an active DotNetRu feed with a cache bucket")
if any(secret["environment_variable"] != "VK_SERVICE_KEY" for secret in revision.get("secrets", [])):
    sys.exit("Unexpected additional secrets on the active revision")
print(revision["id"], revision["service_account_id"], image["environment"]["FEED_BUCKET"], match[1])
')
read -r previous account bucket repository <<< "$target"
echo "Previous revision $previous"

secret=$(yc --profile "$profile" lockbox secret get --name dotnetru-vk-feed --folder-id "$folder" --format json |
    python3 -c '
import json, sys
secret = json.load(sys.stdin)
version = secret.get("current_version") or {}
if secret["status"] != "ACTIVE" or "VK_SERVICE_KEY" not in version.get("payload_entry_keys", []):
    sys.exit("Expected an active dotnetru-vk-feed secret with a VK_SERVICE_KEY entry")
print(secret["id"], version["id"])
')
read -r secret_id version_id <<< "$secret"

dotnet publish DotNetRu.FeedService/DotNetRu.FeedService.csproj -c Release \
    --os linux --arch x64 --self-contained false /t:PublishContainer \
    -p:ContainerRegistry=cr.yandex -p:ContainerRepository="$repository" -p:ContainerImageTag="$tag"

yc --profile "$profile" serverless container revision deploy --container-id "$container" \
    --image "cr.yandex/$repository:$tag" --description "DotNetRu VK feed $tag" \
    --service-account-id "$account" --environment "FEED_BUCKET=$bucket" \
    --secret "environment-variable=VK_SERVICE_KEY,id=$secret_id,version-id=$version_id,key=VK_SERVICE_KEY" \
    --cores 1 --core-fraction 20 --memory 256MB --execution-timeout 20s --concurrency 4

python3 Tools/check-feed.py "https://$container.containers.yandexcloud.net"
