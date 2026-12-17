#!/usr/bin/env node
import { spawnSync } from 'node:child_process';
import { existsSync, mkdirSync, readFileSync, writeFileSync } from 'node:fs';
import { join, resolve } from 'node:path';
import { parseArgs } from 'node:util';
import { fileURLToPath } from 'node:url';
import { appleApi, credentials, deliver } from './apple.mjs';
import { runRelease } from './workflow.mjs';

const tools = fileURLToPath(new URL('.', import.meta.url));
const root = resolve(tools, '../..');
const usage = `node Tools/AppStore/release.mjs plan|status|build|verify|validate|upload|prepare|submit [X.Y.Z]
    --ipa PATH                Use a specific existing signed IPA
    --allow-xcode-mismatch    Skip the MAUI Xcode version check for a new build
The version and build come from the iOS project. Upload, prepare and submit require
the matching X.Y.Z argument. Only submit sends to App Review. Release stays manual.`;

function metadata(version) {
    const dir = join(root, 'AppStoreArtifacts/iOS/metadata');
    const read = name => readFileSync(join(dir, name + '.txt'), 'utf8').trim();
    if (read('version') !== version) {
        throw new Error('Review both release notes and reviewer instructions, then update metadata/version.txt.');
    }
    const notes = { 'en-US': read('en-US/release_notes'), ru: read('ru/release_notes'), review: read('review_notes') };
    if (Object.values(notes).some(text => !text || text.length > 4000)) {
        throw new Error('Each release and review note must have between 1 and 4000 characters.');
    }
    return notes;
}

async function main() {
    const { values, positionals: [action, target, ...extra] } = parseArgs({ options: {
        help: { type: 'boolean', short: 'h' }, ipa: { type: 'string' }, 'allow-xcode-mismatch': { type: 'boolean' }
    }, allowPositionals: true });
    if (values.help) return console.log(usage);
    if (!['plan', 'status', 'build', 'verify', 'validate', 'upload', 'prepare', 'submit'].includes(action) || extra.length ||
        (values.ipa !== undefined && (!values.ipa || ['build', 'status'].includes(action)))) throw new Error(usage);

    const current = spawnSync('python3', [join(tools, 'start.py'), '--current'], { encoding: 'utf8' });
    if (current.status !== 0 || !/^\d+\.\d+\.\d+ [1-9]\d*$/.test(current.stdout.trim())) {
        throw new Error('Cannot read the iOS project version. Check Python 3 and the project file.');
    }
    const [version, number] = current.stdout.trim().split(' ');
    if ((target !== undefined || ['upload', 'prepare', 'submit'].includes(action)) && target !== version) {
        throw new Error('Provide the exact iOS project version as the target argument (' + version + ').');
    }
    const output = join(root, '.migration', 'appstore', version + '-' + number);
    const ipa = values.ipa ? resolve(values.ipa) : join(output, 'DotNetRu-' + version + '-' + number + '.ipa');
    const notes = ['prepare', 'submit', 'plan'].includes(action) ? metadata(version) : undefined;
    if (action === 'plan') {
        console.log('DotNetRu iOS ' + version + ' (' + number + ') • en-US, ru and review notes • manual release');
        console.log(existsSync(ipa) ? 'Existing IPA available for verification.' : 'No local IPA found.');
        return;
    }
    function packageIpa(mode) {
        const args = [join(tools, 'package_ios.py'), mode, '--version', version, '--build', number, '--ipa', ipa];
        if (values['allow-xcode-mismatch']) args.push('--allow-xcode-mismatch');
        if (spawnSync('python3', args, { stdio: 'inherit' }).status !== 0) throw new Error('Packaging check failed.');
    }
    if (action === 'build' || action === 'verify') return packageIpa(action);

    const auth = credentials();
    function validate() {
        packageIpa(values.ipa || existsSync(ipa) ? 'verify' : 'build');
        console.log('Validating with Apple…');
        const result = deliver(auth, ipa, 'validate');
        console.log('Validation passed with ' + result.warningCount + ' warnings.');
    }
    if (action === 'validate') return validate();

    function upload() {
        const marker = join(output, 'upload-started');
        const uncertain = 'An upload was already attempted. Check Apple delivery history and run status before retrying.';
        if (existsSync(marker)) throw new Error(uncertain);
        validate();
        mkdirSync(output, { recursive: true, mode: 0o700 });
        // Reserve this build before starting delivery. A network timeout can hide a successful upload.
        try {
            writeFileSync(marker, new Date().toISOString() + '\n', { flag: 'wx', mode: 0o600 });
        } catch {
            throw new Error('Cannot reserve this upload. ' + uncertain);
        }
        console.log('Uploading the signed IPA to Apple…');
        const result = deliver(auth, ipa, 'upload');
        console.log('Upload finished with ' + result.warningCount + ' warnings.');
    }
    await runRelease({ action, version, number, notes, api: appleApi(auth), upload });
}

main().catch(error => {
    // OS errors can include private paths. Do not dump raw objects or stack traces.
    console.error(error.code ? 'Check the command arguments and required files. Run with --help for usage.' : error.message);
    process.exitCode = 1;
});
