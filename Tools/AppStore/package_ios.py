"""Build or verify the DotNetRu App Store IPA locally on macOS."""

import argparse
import hashlib
import os
import plistlib
import re
import subprocess
import sys
import tempfile
import zipfile
from datetime import datetime, timezone
from pathlib import Path


ROOT = Path(__file__).resolve().parents[2]
MAUI = ROOT / "Tools/maui.sh"
BUNDLE_ID = "com.pfedotovsky.dotnetru"
TEAM = "com.apple.developer.team-identifier"


def require(condition, message):
    if not condition:
        raise RuntimeError(message)


def run(label, *command, data=None):
    # Tool output and command lines can contain signing and configuration data.
    result = subprocess.run(command, cwd=ROOT, capture_output=True, input=data)
    if result.returncode:
        raise RuntimeError(f"{label} failed (exit {result.returncode})")
    return result.stdout


def read_profile(path):
    return plistlib.loads(run("Provisioning profile decoding", "security", "cms", "-D", "-i", path))


def is_store_profile(profile):
    rights = profile["Entitlements"]
    return (
        "iOS" in profile["Platform"]
        and profile["ExpirationDate"] > datetime.now(timezone.utc).replace(tzinfo=None)
        and "ProvisionedDevices" not in profile and not profile.get("ProvisionsAllDevices")
        and rights.get("get-task-allow") is False and rights.get("beta-reports-active") is True
        and rights.get(TEAM) in profile["TeamIdentifier"]
        and rights["application-identifier"] in {
            f"{prefix}.{BUNDLE_ID}" for prefix in profile["ApplicationIdentifierPrefix"]
        }
    )


def select_profile():
    identities = run("Keychain lookup", "security", "find-identity", "-v", "-p", "codesigning")
    fingerprints = set(re.findall(rb'([0-9A-F]{40}) "Apple Distribution:', identities))
    require(fingerprints, "No valid Apple Distribution identity in the keychain")
    requested = os.environ.get("DOTNETRU_IOS_PROFILE")
    candidates = []
    for location in ("Developer/Xcode/UserData", "MobileDevice"):
        directory = Path.home() / "Library" / location / "Provisioning Profiles"
        for path in directory.glob("*.mobileprovision"):
            try:
                profile = read_profile(path)
                if requested and requested not in (profile["UUID"], profile["Name"]):
                    continue
                if is_store_profile(profile) and any(
                    hashlib.sha1(cert).hexdigest().upper().encode() in fingerprints
                    for cert in profile["DeveloperCertificates"]
                ):
                    candidates.append((profile["ExpirationDate"], profile["UUID"]))
            except (RuntimeError, ValueError, KeyError, plistlib.InvalidFileException):
                continue  # Ignore unreadable or unrelated installed profiles.
    require(candidates, "No compatible installed DotNetRu App Store profile and signing identity")
    return max(candidates)[1]


def publish(version, build, output, allow_xcode_mismatch):
    profile = select_profile()
    for project in ("DotNetRu.Mobile.Tests", "DotNetRu.ViewModel.Tests"):
        print(f"Running {project} in Release", flush=True)
        run(project, MAUI, "run", "--project", f"../{project}", "-c", "Release")
    print("Publishing the iOS device archive and IPA", flush=True)
    options = [
        "-p:ArchiveOnBuild=true", "-p:BuildIpa=true", f"-p:IpaPackagePath={output}",
        f"-p:ApplicationDisplayVersion={version}", f"-p:ApplicationVersion={build}",
        "-p:CodesignKey=Apple Distribution", f"-p:CodesignProvision={profile}",
    ]
    if allow_xcode_mismatch:
        options.append("-p:ValidateXcodeVersion=false")
    run("MAUI publish", MAUI, "publish", "DotNetRu.App.csproj", "-f", "net11.0-ios",
        "-c", "Release", "-r", "ios-arm64", "-m:2", *options)


def verify_signature(app):
    profile = read_profile(app / "embedded.mobileprovision")
    require(is_store_profile(profile), "Invalid or expired App Store provisioning profile")
    certificates = " or ".join(f'certificate leaf = H"{hashlib.sha1(cert).hexdigest()}"'
                               for cert in profile["DeveloperCertificates"])
    requirement = 'anchor apple generic and certificate leaf[subject.CN] = "Apple Distribution:"*'
    run("Distribution signature verification", "codesign", "--verify", "--deep", "--strict",
        f"-R={requirement} and ({certificates})", app)
    # Current iOS signatures can contain DER entitlements without an XML copy.
    der = run("Signature inspection", "codesign", "-d", "--entitlements", "-", "--der", app)
    rights = plistlib.loads(run("Entitlement decoding", "derq", "query", "-x", data=der))
    for key in ("application-identifier", TEAM):
        require(rights[key] == profile["Entitlements"][key], "Signed app and profile identity mismatch")
    require(not rights.get("get-task-allow") and "aps-environment" not in rights,
            "Unexpected debugging or push entitlement")


def verify_app(app, version, build):
    info = plistlib.loads((app / "Info.plist").read_bytes())
    expected = {
        "CFBundleIdentifier": BUNDLE_ID, "CFBundleExecutable": "DotNetRu.App",
        "CFBundleShortVersionString": version, "CFBundleVersion": build,
        "DTPlatformName": "iphoneos", "UIDeviceFamily": [1, 2],
        "ITSAppUsesNonExemptEncryption": False,
    }
    for key, value in expected.items():
        require(info.get(key) == value, f"Unexpected {key} in the IPA")
    binary = run("Device architecture inspection", "xcrun", "vtool", "-arch", "arm64",
                 "-show-build", app / "DotNetRu.App")
    require(re.search(rb"platform\s+IOS\b", binary), "Expected an ARM64 iOS device executable")
    verify_signature(app)
    manifest = ROOT / "DotNetRu.App/Platforms/iOS/PrivacyInfo.xcprivacy"
    require((app / manifest.name).read_bytes() == manifest.read_bytes(), "Privacy manifest mismatch")
    for assembly, source in (
        ("DotNetRu.Mobile.Core", "Archive/DotNetRuOffline.json"),
        ("DotNetRu.AppUtils", "Config/config.PROD.json"),
    ):
        content = (ROOT / assembly / source).read_bytes()
        # A managed resource is prefixed by a four-byte little-endian length.
        resource = len(content).to_bytes(4, "little") + content
        require(content and resource in (app / f"{assembly}.dll").read_bytes(),
                f"Embedded resource mismatch in {assembly}")


def verify(ipa, version, build):
    with tempfile.TemporaryDirectory() as work, zipfile.ZipFile(ipa) as archive:
        for member in archive.infolist():
            if member.filename.startswith("Payload/"):
                location = Path(archive.extract(member, work))
                if member.external_attr >> 16 & 0o111:
                    location.chmod(0o700)
        payload = Path(work) / "Payload"
        app = payload / "DotNetRu.App.app"
        require(list(payload.glob("*.app")) == [app], "Expected one DotNetRu app in the IPA")
        verify_app(app, version, build)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("action", choices=("build", "verify"))
    parser.add_argument("--version", required=True)
    parser.add_argument("--build", required=True)
    parser.add_argument("--ipa", required=True, type=Path, help="Absolute path to the IPA")
    parser.add_argument("--allow-xcode-mismatch", action="store_true",
                        help="Disable the MAUI workload's Xcode version check for this publish only")
    args = parser.parse_args()
    require(re.fullmatch(r"[0-9]+\.[0-9]+\.[0-9]+", args.version), "Expected a three-part version")
    require(re.fullmatch(r"[1-9][0-9]*", args.build), "Expected a positive build number")
    require(args.ipa.is_absolute() and args.ipa.suffix == ".ipa", "Expected an absolute .ipa path")
    if args.action == "build":
        require(not args.ipa.exists(), "Refusing to overwrite an existing IPA")
        args.ipa.parent.mkdir(mode=0o700, parents=True, exist_ok=True)
        with tempfile.TemporaryDirectory(dir=args.ipa.parent) as work:
            staged = Path(work) / "DotNetRu.App.ipa"
            publish(args.version, args.build, staged, args.allow_xcode_mismatch)
            verify(staged, args.version, args.build)
            staged.chmod(0o600)
            os.link(staged, args.ipa)  # Publish only a verified IPA, without replacing an earlier one.
    else:
        verify(args.ipa, args.version, args.build)
    print(f"Verified DotNetRu {args.version} ({args.build}) for the iOS App Store")


if __name__ == "__main__":
    try:
        main()
    except RuntimeError as error:
        sys.exit(str(error))
    except (OSError, ValueError, KeyError, TypeError, plistlib.InvalidFileException, zipfile.BadZipFile):
        sys.exit("Unable to read or create the iOS package. Check the IPA, source files and macOS tools.")
