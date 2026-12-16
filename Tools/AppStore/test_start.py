"""Exercise the release starter with two disposable local Git repositories."""

import os
import subprocess
import sys
import tempfile
import unittest
from pathlib import Path
from unittest.mock import patch

from Tools.AppStore import start


def git(repo, *args):
    return subprocess.run(["git", "-C", repo, *args], check=True, capture_output=True,
                          text=True).stdout.strip()


class ReleaseStartTests(unittest.TestCase):
    def setUp(self):
        env = {k: v for k, v in os.environ.items() if not k.startswith("GIT_")}
        env.update(GIT_CONFIG_GLOBAL=os.devnull, GIT_CONFIG_NOSYSTEM="1")
        environment = patch.dict(os.environ, env, clear=True)
        environment.start()
        self.addCleanup(environment.stop)
        temp = tempfile.TemporaryDirectory()
        self.addCleanup(temp.cleanup)
        self.origin = Path(temp.name) / "origin"
        self.repo = Path(temp.name) / "checkout"
        self.origin.mkdir()
        git(self.origin, "init", "-b", "develop")
        git(self.origin, "config", "user.name", "Test")
        git(self.origin, "config", "user.email", "test@example.invalid")
        tools = self.origin / "Tools/AppStore"
        tools.mkdir(parents=True)
        for name in start.TOOLS:
            (tools / name).touch()
        project = self.origin / start.PROJECT
        project.parent.mkdir()
        self.source = (start.ROOT / start.PROJECT).read_bytes()
        project.write_bytes(self.source)
        self.commit()
        git(self.origin, "clone", "--local", self.origin, self.repo)
        root = patch.object(start, "ROOT", self.repo)
        root.start()
        self.addCleanup(root.stop)

    def commit(self):
        git(self.origin, "add", ".")
        git(self.origin, "commit", "-m", "Fixture")

    def test_latest_develop_epoch_build_and_only_ios_changes(self):
        (self.origin / "new").touch()
        self.commit()
        note = self.repo / "keep"
        note.write_text("untouched")
        with patch.object(sys, "argv", ["start.py", "8.9.0"]), patch("time.time", return_value=123.9), \
                patch("builtins.print"):
            start.main()
        self.assertEqual(git(self.repo, "branch", "--show-current"), "release/8.9.0")
        self.assertEqual(git(self.repo, "rev-parse", "HEAD"), git(self.origin, "rev-parse", "develop"))
        self.assertEqual(git(self.repo, "diff", "--name-only"), start.PROJECT)
        self.assertEqual(git(self.repo, "diff", "--cached"), "")
        self.assertEqual(note.read_text(), "untouched")
        project = self.repo / start.PROJECT
        self.assertEqual(start.read_version(project), ("8.9.0", "123"))
        before, after = self.source.split(start.BUNDLE.encode())
        self.assertTrue(project.read_bytes().startswith(before))
        old_version, old_build = start.version_fields(self.source)
        expected = after.replace(old_version.encode(), b"8.9.0", 1).replace(old_build.encode(), b"123", 1)
        self.assertEqual(project.read_bytes().split(start.BUNDLE.encode())[1], expected)

    def test_protects_tracked_work_and_local_and_remote_branches(self):
        project = self.repo / start.PROJECT
        project.write_bytes(self.source + b"\n")
        with self.assertRaisesRegex(RuntimeError, "tracked changes"):
            start.start("8.9.0", "123")
        self.assertEqual(project.read_bytes(), self.source + b"\n")
        project.write_bytes(self.source)
        for repo, version in ((self.repo, "8.9.0"), (self.origin, "8.9.1")):
            git(repo, "branch", f"release/{version}")
            with self.assertRaisesRegex(RuntimeError, "already exists"):
                start.start(version, "123")
        self.assertEqual(git(self.repo, "branch", "--show-current"), "develop")

    def test_missing_automation_or_wrong_bundle_stops_before_switch(self):
        release = self.origin / "Tools/AppStore/release.mjs"
        release.unlink()
        self.commit()
        with self.assertRaisesRegex(RuntimeError, "automation"):
            start.start("8.9.0", "123")
        release.touch()
        (self.origin / start.PROJECT).write_bytes(self.source.replace(start.BUNDLE.encode(), b"wrong"))
        self.commit()
        with self.assertRaisesRegex(RuntimeError, "property group"):
            start.start("8.9.0", "123")
        self.assertEqual(git(self.repo, "branch", "--show-current"), "develop")

    def test_current_does_not_invoke_git(self):
        with patch.object(sys, "argv", ["start.py", "--current"]), patch.object(start, "git") as command, \
                patch("builtins.print") as output:
            start.main()
        command.assert_not_called()
        output.assert_called_once_with(*start.version_fields(self.source))
