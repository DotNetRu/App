"""Start a local iOS release from origin/develop, or print the current iOS version and build."""

import argparse
import re
import subprocess
import sys
import time
import xml.etree.ElementTree as ET
from pathlib import Path


ROOT = Path(__file__).resolve().parents[2]
PROJECT = "DotNetRu.App/DotNetRu.App.csproj"
BUNDLE = "com.pfedotovsky.dotnetru"
TOOLS = {"start.py", "package_ios.py", "release.mjs", "workflow.mjs", "apple.mjs", "review.mjs"}


def version_fields(source):
    groups = [g for g in ET.fromstring(source).findall("PropertyGroup")
              if g.findtext("ApplicationId") == BUNDLE]
    if len(groups) != 1 or not re.search(r"==\s*'ios'\s*$", groups[0].get("Condition", "")):
        raise RuntimeError("Expected one iOS property group for DotNetRu")
    values = []
    for key, pattern in (("ApplicationDisplayVersion", r"[0-9]+\.[0-9]+\.[0-9]+"),
                         ("ApplicationVersion", r"[1-9][0-9]*")):
        nodes = groups[0].findall(key)
        if len(nodes) != 1 or not re.fullmatch(pattern, nodes[0].text or ""):
            raise RuntimeError(f"Expected one literal iOS {key}")
        values.append(nodes[0].text)
    return tuple(values)


def read_version(path):
    return version_fields(Path(path).read_bytes())


def update_version(source, version, build):
    # Replace just the version text. XML serialization would also change unrelated lines.
    version_fields(source)
    updated, count = re.subn(
        rb"(<ApplicationId>" + re.escape(BUNDLE.encode()) + rb"</ApplicationId>\s*"
        rb"<ApplicationDisplayVersion>)[^<]+(</ApplicationDisplayVersion>\s*<ApplicationVersion>)[^<]+",
        lambda match: match[1] + version.encode() + match[2] + build.encode(), source)
    if count != 1 or version_fields(updated) != (version, build):
        raise RuntimeError("Unexpected iOS project layout. No version fields changed.")
    return updated


def git(*args):
    result = subprocess.run(["git", *args], cwd=ROOT, capture_output=True)
    if result.returncode:
        raise RuntimeError(f"git {args[0]} failed. Check the repository and working tree.")
    return result.stdout


def start(version, build):
    if not re.fullmatch(r"[0-9]+\.[0-9]+\.[0-9]+", version) or not re.fullmatch(r"[1-9][0-9]*", build):
        raise RuntimeError("Expected X.Y.Z and a positive integer build number")
    branch = f"release/{version}"
    if git("status", "--porcelain", "--untracked-files=no"):
        raise RuntimeError("Commit or stash tracked changes before starting a release")
    git("fetch", "--no-tags", "origin", "refs/heads/develop:refs/remotes/origin/develop",
        "refs/heads/release/*:refs/remotes/origin/release/*")
    if git("for-each-ref", "--format=%(refname)", f"refs/heads/{branch}", f"refs/remotes/origin/{branch}"):
        raise RuntimeError(f"{branch} already exists locally or on origin")
    base = git("rev-parse", "--verify", "refs/remotes/origin/develop").decode().strip()
    files = git("ls-tree", "-r", "--name-only", base, "--", "Tools/AppStore").decode().splitlines()
    if not all(f"Tools/AppStore/{name}" in files for name in TOOLS):
        raise RuntimeError("Merge the App Store automation into develop before starting a release")
    source = git("show", f"{base}:{PROJECT}")
    updated = update_version(source, version, build)
    git("switch", "--no-track", "--no-overwrite-ignore", "-c", branch, base)
    project = ROOT / PROJECT
    if project.is_symlink() or project.read_bytes() != source:
        raise RuntimeError("Project changed during checkout. Kept the working copy untouched.")
    project.write_bytes(updated)
    print(f"Created local {branch} from origin/develop at {base[:10]} with iOS build {build}")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    mode = parser.add_mutually_exclusive_group(required=True)
    mode.add_argument("version", nargs="?", metavar="X.Y.Z")
    mode.add_argument("--current", action="store_true", help="Print version and build without running Git")
    parser.add_argument("--build", help="Positive integer, defaults to the current Unix timestamp")
    args = parser.parse_args()
    if args.current:
        if args.build is not None:
            parser.error("--current cannot be combined with --build")
        print(*read_version(ROOT / PROJECT))
    else:
        start(args.version, str(int(time.time())) if args.build is None else args.build)


if __name__ == "__main__":
    try:
        main()
    except RuntimeError as error:
        sys.exit(str(error))
    except (OSError, ET.ParseError):
        sys.exit("Unable to read or update the iOS project. Check the checkout and XML.")
