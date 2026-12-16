import childProcess from 'node:child_process';
import { createPrivateKey, sign } from 'node:crypto';
import { lstatSync, readFileSync, readdirSync, realpathSync } from 'node:fs';
import { homedir } from 'node:os';
import { join, resolve, sep } from 'node:path';
import { fileURLToPath } from 'node:url';

export const APP_ID = '1293895734';
export const BUNDLE_ID = 'com.pfedotovsky.dotnetru';
const repo = realpathSync(fileURLToPath(new URL('../..', import.meta.url)));
const uuid = /^[0-9a-f]{8}-(?:[0-9a-f]{4}-){3}[0-9a-f]{12}$/i;

function privateEntry(path, directory = false) {
    const info = lstatSync(path);
    return info.uid === process.getuid() && !(info.mode & 0o077) &&
        (directory ? info.isDirectory() : info.isFile() && info.nlink === 1);
}

export function credentials() {
    try {
        const dir = resolve(process.env.DOTNETRU_ASC_DIR || join(homedir(), '.config/dotnetru/appstore'));
        if (dir === repo || dir.startsWith(repo + sep) || realpathSync(dir) !== dir || !privateEntry(dir, true)) {
            throw new Error();
        }
        const files = readdirSync(dir).filter(file => file !== '.DS_Store');
        const key = files.find(f => f.endsWith('.p8'))?.match(/^AuthKey_([A-Za-z0-9]{10})\.p8$/);
        if (!key || files.length !== 2 || !files.includes('issuer.txt')) throw new Error();
        const keyPath = join(dir, key[0]);
        const issuerPath = join(dir, 'issuer.txt');
        if (!privateEntry(keyPath) || !privateEntry(issuerPath)) throw new Error();
        const issuerId = readFileSync(issuerPath, 'utf8').trim();
        if (!uuid.test(issuerId)) throw new Error();
        return { keyId: key[1], issuerId, keyPath };
    } catch {
        throw new Error('Use a private directory outside the repository (700) with only AuthKey_<10-character ID>.p8 and issuer.txt (issuer UUID). Use regular files (600) and no symlinks.');
    }
}

function signingKey(path) {
    try {
        if (!privateEntry(path)) throw new Error();
        const key = createPrivateKey(readFileSync(path));
        if (key.asymmetricKeyDetails?.namedCurve !== 'prime256v1') throw new Error();
        return key;
    } catch {
        throw new Error('Check the App Store Connect team key. A private P-256 .p8 file is required.');
    }
}

const encode = value => Buffer.from(JSON.stringify(value)).toString('base64url');
const advice = {
    400: 'Check the request fields and filters.',
    401: 'Check the team key, issuer ID and system clock.',
    403: 'Check the team key role, app access and pending agreements.',
    404: 'Check the app, version or build and team access.',
    409: 'Check the current build, version and review state before retrying.',
    422: 'Check the required App Store fields and release metadata.',
    429: 'Wait for the rate limit to reset before retrying.'
};

export function appleApi({ keyId, issuerId, keyPath }) {
    const key = signingKey(keyPath);
    const header = encode({ alg: 'ES256', kid: keyId, typ: 'JWT' });
    return async function api(path, method = 'GET', data = null) {
        const url = new URL('https://api.appstoreconnect.apple.com/v1/' + path);
        if (!/^[a-zA-Z0-9]+(?:[/?]|$)/.test(path) || !url.pathname.startsWith('/v1/') || url.hash) {
            throw new Error('Expected a relative App Store Connect API path.');
        }
        const iat = Math.floor(Date.now() / 1000);
        const claims = encode({ iss: issuerId, iat, exp: iat + 600, aud: 'appstoreconnect-v1' });
        const input = header + '.' + claims;
        const signature = sign('sha256', Buffer.from(input), { key, dsaEncoding: 'ieee-p1363' });
        const headers = { Authorization: 'Bearer ' + input + '.' + signature.toString('base64url') };
        if (data !== null) headers['Content-Type'] = 'application/json';
        let response;
        try {
            response = await fetch(url, {
                method, headers, redirect: 'error', signal: AbortSignal.timeout(60000),
                body: data === null ? undefined : JSON.stringify({ data })
            });
        } catch {
            throw new Error('App Store Connect request failed. Check connectivity and the current state before retrying.');
        }
        const { status } = response;
        if (!response.ok) {
            const hint = advice[status] || 'Check App Store Connect status before retrying.';
            throw Object.assign(new Error(`App Store Connect HTTP ${status}. ${hint}`), { status });
        }
        if (status === 204) return {};
        try {
            return await response.json();
        } catch {
            throw new Error('Invalid App Store Connect response. Check the current state before retrying.');
        }
    };
}

function altoolReport({ stdout, stderr }) {
    // Xcode may prefix JSON with its executable path. Never expose raw diagnostics.
    for (const text of [stdout, stderr]) {
        if (!text?.includes('{')) continue;
        try {
            const report = JSON.parse(text.slice(text.indexOf('{'), text.lastIndexOf('}') + 1));
            if (Object.keys(report).length) return report;
        } catch {
            // Check the other stream.
        }
    }
    throw new Error('No valid altool report. Check Xcode and App Store Connect delivery history before retrying.');
}

export function deliver({ keyId, issuerId, keyPath }, ipa, mode) {
    if (mode !== 'validate' && mode !== 'upload') throw new Error('Choose validate or upload.');
    signingKey(keyPath);
    const command = mode === 'validate' ? '--validate-app' : '--upload-package';
    const result = childProcess.spawnSync('/usr/bin/xcrun', [
        'altool', command, resolve(ipa), '--platform', 'ios', '--apple-id', APP_ID,
        '--api-key', keyId, '--api-issuer', issuerId, '--p8-file-path', keyPath, '--output-format', 'json'
    ], { encoding: 'utf8', stdio: ['ignore', 'pipe', 'pipe'], timeout: 1200000 });
    const report = altoolReport(result);
    const failed = [report.error, report.errors, report['product-errors']].some(value =>
        Array.isArray(value) ? value.length > 0 : Boolean(value));
    if (result.status !== 0 || result.error || failed || report.success === false ||
        (!report['success-message'] && report.success !== true)) {
        if (/ENTITY_ERROR\.ATTRIBUTE\.INVALID\.DUPLICATE|previously uploaded|already been used/i.test(JSON.stringify(report))) {
            throw new Error('Apple already has this build number. Run status to check the existing build.');
        }
        throw new Error(`altool ${mode} failed. Check the team key, signed IPA and delivery history in App Store Connect.`);
    }
    const warnings = report.warnings || report['product-warnings'];
    return { warningCount: Array.isArray(warnings) ? warnings.length : Number(Boolean(warnings)) };
}
