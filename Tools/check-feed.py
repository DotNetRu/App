"""Verify the DotNetRu mock feed through the same public GET used by mobile clients."""

import json
import sys
from urllib.request import urlopen


def check_feed(base_url):
    with urlopen(base_url + "/health", timeout=30) as response:
        if response.status != 200 or json.load(response).get("status") != "ok":
            raise RuntimeError("Unexpected health response")

    previous = None
    for attempt in range(2):
        with urlopen(base_url + "/vkontaktePosts", timeout=30) as response:
            if response.status != 200 or response.headers.get_content_type() != "application/json":
                raise RuntimeError("Expected HTTP 200 and a JSON array")
            source = response.headers.get("X-Feed-Source")
            status = response.headers.get("X-Feed-Cache")
            updated = response.headers.get("X-Feed-Updated")
            posts = json.load(response)

        if source != "mock-v1" or not updated or status not in {"MISS", "HIT", "REFRESH"}:
            raise RuntimeError("Missing or invalid mock/cache metadata")
        if not isinstance(posts, list) or not posts:
            raise RuntimeError("Empty feed")
        required = ("CommunityGroupId", "CreatedDate", "Name", "Text", "Url", "ScreenName")
        if not all(all(post.get(key) for key in required) for post in posts):
            raise RuntimeError("Invalid mobile post")
        if not {"SpbDotNet", "DotNetRu"}.issubset({post["CommunityGroupId"] for post in posts}):
            raise RuntimeError("Missing test community")
        if attempt and (status != "HIT" or previous != (updated, posts)):
            raise RuntimeError("Second request did not reuse the previous response")
        print(f"GET /vkontaktePosts 200, {len(posts)} posts, {source}, {status}, {updated}")
        previous = (updated, posts)


if __name__ == "__main__":
    if len(sys.argv) != 2:
        sys.exit("Usage: python3 Tools/check-feed.py <base-url>")
    check_feed(sys.argv[1].rstrip("/"))
