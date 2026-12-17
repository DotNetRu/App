import assert from 'node:assert/strict';
import { spawnSync } from 'node:child_process';
import { copyFileSync, mkdirSync, mkdtempSync, readFileSync, rmSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import test from 'node:test';

// Use a disposable checkout with no access to the real delivery or signing code.
function checkout(t) {
    const root = mkdtempSync(join(tmpdir(), 'dotnetru-cli-'));
    t.after(() => rmSync(root, { force: true, recursive: true }));
    const tools = join(root, 'Tools/AppStore');
    const notes = join(root, 'AppStoreArtifacts/iOS/metadata');
    for (const dir of [tools, join(notes, 'en-US'), join(notes, 'ru')]) mkdirSync(dir, { recursive: true });
    for (const file of ['release.mjs', 'workflow.mjs', 'review.mjs']) {
        copyFileSync(new URL(file, import.meta.url), join(tools, file));
    }
    writeFileSync(join(tools, 'start.py'), 'print("3.1.0 123")');
    writeFileSync(join(tools, 'package_ios.py'), 'print("package check")');
    writeFileSync(join(tools, 'apple.mjs'), `
        export const APP_ID = 'app', BUNDLE_ID = 'example.test';
        export const credentials = () => ({});
        export const appleApi = () => async path => path.startsWith('apps/app?')
            ? {data:{id:APP_ID,attributes:{bundleId:BUNDLE_ID}}} : {data:[]};
        export function deliver(auth, ipa, mode) {
            if (mode === 'upload') throw new Error('simulated delivery timeout');
            return { warningCount: 0 };
        }
    `);
    for (const name of ['en-US/release_notes', 'ru/release_notes', 'review_notes']) {
        writeFileSync(join(notes, name + '.txt'), 'Sample\n');
    }
    const versionFile = join(notes, 'version.txt');
    writeFileSync(versionFile, '3.1.0\n');
    const run = (...args) => spawnSync(process.execPath, [join(tools, 'release.mjs'), ...args],
        { cwd: root, encoding: 'utf8', timeout: 15000 });
    return { run, versionFile, marker: join(root, '.migration/appstore/3.1.0-123/upload-started') };
}

test('CLI requires an explicit matching target and versioned metadata', t => {
    const { run, versionFile } = checkout(t);
    assert.equal(run('plan').status, 0);
    for (const action of ['upload', 'prepare', 'submit']) {
        assert.match(run(action).stderr, /exact iOS project version/);
        assert.match(run(action, '3.0.0').stderr, /exact iOS project version/);
    }
    writeFileSync(versionFile, '3.0.0');
    assert.match(run('submit', '3.1.0').stderr, /metadata\/version.txt/);
    assert.equal(run('status').status, 0);
});

test('after a delivery timeout the CLI refuses another upload until Apple lists the build', t => {
    const { run, marker } = checkout(t);
    const first = run('upload', '3.1.0');
    assert.equal(first.status, 1);
    assert.match(first.stderr, /simulated delivery timeout/);
    const reserved = readFileSync(marker, 'utf8');
    const retry = run('submit', '3.1.0');
    assert.equal(retry.status, 1);
    assert.match(retry.stderr, /already attempted/);
    assert.doesNotMatch(retry.stdout, /package check/);
    assert.equal(readFileSync(marker, 'utf8'), reserved);
});
