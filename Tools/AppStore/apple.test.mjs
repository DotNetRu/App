import assert from 'node:assert/strict';
import childProcess from 'node:child_process';
import { generateKeyPairSync, randomUUID, verify } from 'node:crypto';
import { chmodSync, mkdtempSync, realpathSync, renameSync, rmSync, symlinkSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import test from 'node:test';
import { APP_ID, appleApi, credentials, deliver } from './apple.mjs';

function fixture(t) {
    const dir = mkdtempSync(join(realpathSync(tmpdir()), 'dotnetru-test-'));
    const previous = process.env.DOTNETRU_ASC_DIR;
    process.env.DOTNETRU_ASC_DIR = dir;
    t.after(() => {
        if (previous === undefined) delete process.env.DOTNETRU_ASC_DIR;
        else process.env.DOTNETRU_ASC_DIR = previous;
        rmSync(dir, { recursive: true, force: true });
    });
    const { privateKey, publicKey } = generateKeyPairSync('ec', { namedCurve: 'prime256v1' });
    const keyId = 'TEST000001';
    const keyPath = join(dir, `AuthKey_${keyId}.p8`);
    const issuerId = randomUUID();
    const issuerPath = join(dir, 'issuer.txt');
    writeFileSync(keyPath, privateKey.export({ type: 'pkcs8', format: 'pem' }), { mode: 0o600 });
    writeFileSync(issuerPath, issuerId + '\n', { mode: 0o600 });
    return { dir, issuerPath, publicKey, auth: { keyId, keyPath, issuerId } };
}

test('requires a private directory with one correctly named team key and issuer', t => {
    const { dir, auth, issuerPath } = fixture(t);
    assert.deepEqual(credentials(), auth);
    writeFileSync(join(dir, '.DS_Store'), '');
    assert.deepEqual(credentials(), auth);
    for (const path of [dir, auth.keyPath, issuerPath]) {
        chmodSync(path, path === dir ? 0o755 : 0o640);
        assert.throws(credentials, /private directory/);
        chmodSync(path, path === dir ? 0o700 : 0o600);
    }
    writeFileSync(issuerPath, 'invalid');
    assert.throws(credentials, /issuer/);
    writeFileSync(issuerPath, auth.issuerId);
    writeFileSync(join(dir, 'AuthKey_TEST000002.p8'), '', { mode: 0o600 });
    assert.throws(credentials, /private directory/);
});

test('rejects symlinks, individual keys, repository paths and invalid signing material', t => {
    const { auth, issuerPath } = fixture(t);
    const individual = auth.keyPath.replace('AuthKey_', 'ApiKey_');
    renameSync(auth.keyPath, individual);
    assert.throws(credentials, /private directory/);
    rmSync(individual);
    symlinkSync(issuerPath, auth.keyPath);
    assert.throws(credentials, /private directory/);
    assert.throws(() => appleApi(auth), /P-256/);
    rmSync(auth.keyPath);
    writeFileSync(auth.keyPath, 'invalid', { mode: 0o600 });
    assert.throws(() => appleApi(auth), /P-256/);
    process.env.DOTNETRU_ASC_DIR = process.cwd();
    assert.throws(credentials, /outside the repository/);
});

test('signs short-lived ES256 team tokens, targets Apple only and wraps writes once', async t => {
    const { auth, publicKey } = fixture(t);
    const api = appleApi(auth);
    const request = t.mock.method(globalThis, 'fetch', async () => Response.json({ data: [] })).mock;
    await assert.rejects(api('https://example.com/'), /relative/);
    await assert.rejects(api('apps/../../v2/test'), /relative/);
    assert.deepEqual(await api(`apps/${APP_ID}`), { data: [] });
    const [url, options] = request.calls[0].arguments;
    assert.equal(String(url), 'https://api.appstoreconnect.apple.com/v1/apps/1293895734');
    assert.equal(options.redirect, 'error');
    assert.equal(options.method, 'GET');
    assert.equal(options.body, undefined);
    const [header, payload, signature] = options.headers.Authorization.slice(7).split('.');
    assert.ok(verify('sha256', Buffer.from(header + '.' + payload), { key: publicKey, dsaEncoding: 'ieee-p1363' },
        Buffer.from(signature, 'base64url')));
    const decode = part => JSON.parse(Buffer.from(part, 'base64url'));
    assert.deepEqual(decode(header), { alg: 'ES256', kid: auth.keyId, typ: 'JWT' });
    const { iat } = decode(payload);
    assert.deepEqual(decode(payload), { iat, exp: iat + 600, aud: 'appstoreconnect-v1', iss: auth.issuerId });
    request.mockImplementation(async () => new Response(null, { status: 204 }));
    assert.deepEqual(await api('builds/id', 'PATCH', { id: 'id' }), {});
    assert.equal(request.calls[1].arguments[1].body, '{"data":{"id":"id"}}');
});

test('keeps actionable HTTP status without exposing diagnostics or credentials', async t => {
    const { auth } = fixture(t);
    const api = appleApi(auth);
    const secret = 'private-server-diagnostic';
    const request = t.mock.method(globalThis, 'fetch', async () => { throw new Error(secret); }).mock;
    await assert.rejects(api('apps'), /connectivity/);
    request.mockImplementation(async () => new Response(secret));
    await assert.rejects(api('apps'), /Invalid App Store Connect response/);
    for (const status of [401, 403, 409]) {
        request.mockImplementation(async () => new Response(secret, { status }));
        await assert.rejects(api('apps'), error => error.status === status &&
            [secret, ...Object.values(auth)].every(value => !error.message.includes(value)));
    }
});

test('altool has explicit noninteractive modes and suppresses raw reports', t => {
    const { auth } = fixture(t);
    const ipa = '/tmp/Example App.ipa';
    const spawn = t.mock.method(childProcess, 'spawnSync', () => ({
        status: 0, stdout: 'Running altool...\n{"success-message":"ok","warnings":["warning"]}'
    })).mock;
    assert.throws(() => deliver(auth, ipa, 'submit'), /validate or upload/);
    for (const [mode, command] of [['validate', '--validate-app'], ['upload', '--upload-package']]) {
        assert.equal(deliver(auth, ipa, mode).warningCount, 1);
        const [binary, args, options] = spawn.calls.at(-1).arguments;
        assert.equal(binary, '/usr/bin/xcrun');
        assert.deepEqual(args, ['altool', command, ipa, '--platform', 'ios', '--apple-id', APP_ID,
            '--api-key', auth.keyId, '--api-issuer', auth.issuerId, '--p8-file-path', auth.keyPath, '--output-format', 'json']);
        assert.equal(options.stdio[0], 'ignore');
    }
    spawn.mockImplementation(() => ({ status: 1, stdout: '{"errors":["ENTITY_ERROR.ATTRIBUTE.INVALID.DUPLICATE"]}' }));
    assert.throws(() => deliver(auth, ipa, 'validate'), /already has this build/);
    for (const result of [
        { status: 0, stdout: '{"unknown":true}' },
        { status: 0, stdout: JSON.stringify({ 'product-errors': [auth] }) },
        { status: 0, stdout: 'Running altool...', stderr: JSON.stringify({ errors: auth }) },
        { status: 1, stderr: auth.keyPath }, { status: 0, stdout: 'unrecognized' }, { status: 0, stdout: '{}' }
    ]) {
        spawn.mockImplementation(() => result);
        assert.throws(() => deliver(auth, ipa, 'validate'), error =>
            error.message.includes('altool') && Object.values(auth).every(value => !error.message.includes(value)));
    }
});
