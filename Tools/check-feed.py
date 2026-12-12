"""Verify the DotNetRu feed through the same public GET used by mobile clients."""

import argparse
import json
import re
from datetime import datetime
from urllib.request import urlopen


def check_feed(base_url, expected_source):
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

        if source != expected_source or not updated or status not in {"MISS", "HIT", "REFRESH"}:
            raise RuntimeError(f"Unexpected feed source or cache state: {source}, {status}")
        if not isinstance(posts, list) or not posts:
            raise RuntimeError("Empty feed")
        required = ("CommunityGroupId", "CreatedDate", "Name", "Text", "Url", "ScreenName")
        if not all(all(post.get(key) for key in required) for post in posts):
            raise RuntimeError("Invalid mobile post")
        if not {"SpbDotNet", "DotNetRu"}.issubset({post["CommunityGroupId"] for post in posts}):
            raise RuntimeError("Missing community")
        if source == "vk-v1":
            urls = [post["Url"] for post in posts]
            if len(set(urls)) != len(posts) or not all(re.fullmatch(r"https://vk\.ru/wall-\d+_\d+", url) for url in urls):
                raise RuntimeError("Expected distinct VK wall links")
            dates = [datetime.fromisoformat(post["CreatedDate"].replace("Z", "+00:00")) for post in posts]
            if dates != sorted(dates, reverse=True):
                raise RuntimeError("Posts are out of order")
        if attempt and (status != "HIT" or previous != (updated, posts)):
            raise RuntimeError("Second request did not reuse the previous response")
        print(f"GET /vkontaktePosts 200, {len(posts)} posts, {source}, {status}, {updated}")
        previous = (updated, posts)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("base_url")
    parser.add_argument("--mock", action="store_true", help="Expect the local development mock")
    args = parser.parse_args()
    check_feed(args.base_url.rstrip("/"), "mock-v1" if args.mock else "vk-v1")
