"""Local release checks. No keychain, SDK, signing or App Store access required."""

import plistlib
import sys
import tempfile
import unittest
from datetime import datetime
from pathlib import Path
from unittest.mock import patch

from Tools.AppStore import package_ios as ios


def store_profile():
    return {
        "Platform": ["iOS"], "ExpirationDate": datetime.max,
        "ApplicationIdentifierPrefix": ["TEST"], "TeamIdentifier": ["TEST"],
        "DeveloperCertificates": [b"test"],
        "Entitlements": {
            "application-identifier": f"TEST.{ios.BUNDLE_ID}", ios.TEAM: "TEST",
            "get-task-allow": False, "beta-reports-active": True, "aps-environment": "production",
        },
    }


class PackageTests(unittest.TestCase):
    def test_require_app_specific_store_profile(self):
        profile = store_profile()
        self.assertTrue(ios.is_store_profile(profile))
        for change in ({"ExpirationDate": datetime.min}, {"ProvisionedDevices": ["device"]},
                       {"ProvisionsAllDevices": True}, {"Platform": ["OSX"]}):
            self.assertFalse(ios.is_store_profile({**profile, **change}))
        profile["Entitlements"]["application-identifier"] = "TEST.*"
        self.assertFalse(ios.is_store_profile(profile))

    @patch.object(ios, "read_profile", return_value=store_profile())
    @patch.object(ios, "run")
    def test_signed_app_excludes_debugging_and_push_even_if_profile_allows_push(self, run, profile):
        signed = profile.return_value["Entitlements"].copy()
        del signed["aps-environment"]
        run.return_value = plistlib.dumps(signed)
        ios.verify_signature(Path("app"))
        for extra in ({"get-task-allow": True}, {"aps-environment": "production"}, {ios.TEAM: "OTHER"}):
            run.return_value = plistlib.dumps({**signed, **extra})
            with self.assertRaises(RuntimeError):
                ios.verify_signature(Path("app"))

    @patch.object(ios, "select_profile", return_value="TEST")
    @patch.object(ios, "run")
    @patch("builtins.print")
    def test_release_publish_command(self, log, run, profile):
        for allow in (False, True):
            run.reset_mock()
            ios.publish("2.6.0", "123", Path("/test.ipa"), allow)
            tests, view_models, publish = [call.args for call in run.call_args_list]
            self.assertIn("../DotNetRu.Mobile.Tests", tests)
            self.assertIn("../DotNetRu.ViewModel.Tests", view_models)
            for command in (tests, view_models, publish):
                self.assertIn(ios.MAUI, command)
                self.assertIn("Release", command)
            for option in ("ios-arm64", "-p:ArchiveOnBuild=true", "-p:BuildIpa=true",
                           "-p:ApplicationDisplayVersion=2.6.0", "-p:ApplicationVersion=123",
                           "-p:CodesignProvision=TEST", "-p:IpaPackagePath=/test.ipa"):
                self.assertIn(option, publish)
            self.assertEqual("-p:ValidateXcodeVersion=false" in publish, allow)

    @patch.object(ios, "publish")
    @patch.object(ios, "verify", side_effect=RuntimeError("signature rejected"))
    def test_no_unverified_output_or_overwrite(self, verify, publish):
        with tempfile.TemporaryDirectory() as work:
            ipa = Path(work).resolve() / "App.ipa"
            args = ["package_ios.py", "build", "--version", "2.6.0", "--build", "123", "--ipa", str(ipa)]
            with patch.object(sys, "argv", args):
                with self.assertRaisesRegex(RuntimeError, "signature rejected"):
                    ios.main()
                self.assertFalse(ipa.exists())
                ipa.write_bytes(b"previous")
                with self.assertRaisesRegex(RuntimeError, "overwrite"):
                    ios.main()
                self.assertEqual(ipa.read_bytes(), b"previous")
                publish.assert_called_once()

    @patch("subprocess.run")
    def test_tool_error_keeps_signing_data_private(self, run):
        run.return_value.returncode = 1
        run.return_value.stdout = run.return_value.stderr = b"private details"
        with self.assertRaisesRegex(RuntimeError, r"^Signing failed \(exit 1\)$"):
            ios.run("Signing", "command", "private argument")
