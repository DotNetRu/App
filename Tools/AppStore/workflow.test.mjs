import assert from 'node:assert/strict';
import test from 'node:test';
import { runRelease } from './workflow.mjs';

const app = 'apps/1293895734';
const version = '2.5.0';
const number = '123';
const notes = { 'en-US': 'English update', ru: 'Обновление', review: 'Review instructions' };
const selection = 'appStoreVersions/v/relationships/build';

// Keep the mock store separate from the responses so an omitted write fails readback.
function fixture(options = {}) {
    const calls = [], writes = [], logs = [];
    const train = { type: 'preReleaseVersions', id: 'train', attributes: { platform: 'IOS', version } };
    const build = { type: 'builds', id: 'b', relationships: { preReleaseVersion: { data: train } },
        attributes: { version: number, processingState: 'VALID', expired: false,
            buildAudienceType: 'APP_STORE_ELIGIBLE', usesNonExemptEncryption: false } };
    const en = { type: 'appStoreVersionLocalizations', id: 'en', attributes: { locale: 'en-US' } };
    const ru = { type: 'appStoreVersionLocalizations', id: 'ru', attributes: { locale: 'ru' } };
    const detail = { type: 'appStoreReviewDetails', id: 'detail', attributes: { demoAccountRequired: false,
        contactFirstName: 'First', contactLastName: 'Last', contactPhone: '555', contactEmail: 'contact@example.test' } };
    const record = { type: 'appStoreVersions', id: 'v', relationships: { build: { data: null } },
        attributes: { platform: 'IOS', versionString: version, appVersionState: 'PREPARE_FOR_SUBMISSION', releaseType: 'AFTER_APPROVAL' } };
    const review = { type: 'reviewSubmissions', id: 'r', attributes: { platform: 'IOS', state: 'READY_FOR_REVIEW' } };
    const items = [];
    const store = { bundleId: 'com.pfedotovsky.dotnetru', build, train, record, detail, locales: [en, ru],
        listed: true, uploads: 0, polls: 0, ...options };

    async function api(path, method = 'GET', data) {
        const [route, query] = path.split('?');
        calls.push(method + ' ' + route);
        if (method !== 'GET') writes.push({ path, data: structuredClone(data) });
        if (path === store.ignoreWrite) return {};
        switch (method + ' ' + route) {
            case 'GET ' + app:
                return { data: { id: '1293895734', attributes: { bundleId: store.bundleId } } };
            case 'GET builds':
                assert.equal(new URLSearchParams(query).get('filter[app]'), '1293895734');
                return structuredClone({ data: store.build ? [store.build] : [], included: [train] });
            case 'GET ' + app + '/buildUploads':
                return { data: store.uploadState ? [{ attributes: { platform: 'IOS', cfBundleVersion: number,
                    cfBundleShortVersionString: version, state: { state: store.uploadState } } }] : [] };
            case 'GET ' + app + '/appStoreVersions':
                return structuredClone({ data: store.listed ? [record] : [] });
            case 'POST appStoreVersions':
                assert.equal(store.listed, false);
                store.listed = true;
                Object.assign(record.attributes, data.attributes);
                return { data: structuredClone(record) };
            case 'GET appStoreVersions/v/appStoreVersionLocalizations':
                return { data: structuredClone(store.locales) };
            case 'GET appStoreVersions/v/appStoreReviewDetail':
                return { data: structuredClone(detail) };
            case 'PATCH ' + selection:
                record.relationships.build.data = data;
                return {};
            case 'GET ' + app + '/reviewSubmissions': return { data: [] };
            case 'POST reviewSubmissions': return { data: structuredClone(review) };
            case 'GET reviewSubmissions/r/items': return { data: structuredClone(items) };
            case 'POST reviewSubmissionItems':
                items.push({ ...data, id: 'item', attributes: { state: 'READY_FOR_REVIEW' } });
                return { data: items[0] };
            case 'PATCH reviewSubmissions/r':
                assert.equal(data.attributes.submitted, true);
                review.attributes.state = 'WAITING_FOR_REVIEW';
                return { data: structuredClone(review) };
            case 'GET reviewSubmissions/r': return { data: review };
        }
        const row = [record, en, ru, detail].find(r => path === r.type + '/' + r.id);
        assert.ok(method === 'PATCH' && row, 'Unexpected request ' + method + ' ' + path);
        Object.assign(row.attributes, data.attributes);
        return {};
    }

    const run = (action, overrides) => runRelease({ action, version, number, notes, api,
        upload: () => store.uploads++, log: line => logs.push(line),
        pause: () => { assert.ok(++store.polls <= 2); store.build = build; }, ...overrides });
    return { run, calls, writes, logs, store };
}

test('submit uploads once, creates a manual version, verifies metadata and build, then confirms review', async () => {
    const { run, store, calls, writes, logs } = fixture({ listed: false, build: null });
    await run('submit');
    assert.equal(store.uploads, 1);
    assert.deepEqual(writes[0].data, { type: 'appStoreVersions',
        attributes: { platform: 'IOS', versionString: version, releaseType: 'MANUAL' },
        relationships: { app: { data: { type: 'apps', id: '1293895734' } } } });
    assert.deepEqual(store.locales.map(l => l.attributes.whatsNew), [notes['en-US'], notes.ru]);
    assert.equal(store.detail.attributes.notes, notes.review);
    assert.deepEqual(store.record.relationships.build.data, { type: 'builds', id: 'b' });
    const beforeReview = calls.slice(calls.indexOf('PATCH ' + selection) + 1, calls.indexOf('POST reviewSubmissions'));
    for (const path of [app + '/appStoreVersions', 'appStoreVersions/v/appStoreVersionLocalizations',
        'appStoreVersions/v/appStoreReviewDetail']) assert.ok(beforeReview.includes('GET ' + path));
    assert.equal(writes.find(w => w.path === 'reviewSubmissionItems').data.relationships.appStoreVersion.data.id, 'v');
    assert.match(logs.at(-1), /WAITING_FOR_REVIEW/);
    assert.doesNotMatch(logs.join(' '), /contact@example|Review instructions/);
});

test('prepare updates a draft once, preserves manual release and never starts review', async () => {
    const { run, store, writes, calls } = fixture();
    await run('prepare');
    assert.equal(store.record.attributes.releaseType, 'MANUAL');
    assert.equal(store.uploads, 0);
    const count = writes.length;
    await run('prepare');
    assert.equal(writes.length, count);
    assert.ok(!calls.some(path => path.includes('reviewSubmissions')));
});

test('status is read-only and upload resumes an existing delivery without preparing a version', async () => {
    const { run, store, writes } = fixture({ build: null });
    await run('status', { notes: null });
    assert.equal(store.polls, 0);
    store.uploadState = 'PROCESSING';
    await run('upload', { notes: null });
    assert.equal(store.polls, 1);
    assert.equal(store.uploads, 0);
    assert.deepEqual(writes, []);
});

test('invalid input or incomplete notes prevent even the initial upload', async () => {
    const { run, store, writes } = fixture({ listed: false, build: null });
    await assert.rejects(run('submit', { version: '2.x' }), /Invalid release target/);
    await assert.rejects(run('submit', { number: '0' }), /Invalid release target/);
    await assert.rejects(run('submit', { notes: { ...notes, ru: ' ' } }), /incomplete/);
    assert.equal(store.uploads, 0);
    assert.deepEqual(writes, []);
});

test('the same build already submitted is a no-op', async () => {
    const { run, store, writes } = fixture();
    store.record.attributes.appVersionState = 'WAITING_FOR_REVIEW';
    store.record.relationships.build.data = { type: 'builds', id: 'b' };
    await run('submit');
    assert.deepEqual(writes, []);
    assert.equal(store.uploads, 0);
});

test('wrong app, train, selection, metadata or ineligible builds block all writes', async () => {
    for (const [change, error] of [
        [s => s.bundleId = 'another.app', /Unexpected App Store/],
        [s => s.train.attributes.platform = 'MAC_OS', /release train/],
        [s => s.record.relationships.build.data = { type: 'builds', id: 'other' }, /different build/],
        [s => s.record.attributes.appVersionState = 'REJECTED', /needs attention/],
        [s => s.locales.pop(), /Missing the ru/],
        [s => s.detail.attributes.contactPhone = '', /review contact/],
        [s => s.build.attributes.processingState = 'INVALID', /did not accept/],
        [s => s.build.attributes.expired = true, /eligibility/],
        [s => s.build.attributes.usesNonExemptEncryption = true, /compliance/],
        [s => s.build.attributes.buildAudienceType = 'INTERNAL_ONLY', /eligibility/]
    ]) {
        const { run, store, writes } = fixture();
        change(store);
        await assert.rejects(run('submit'), error);
        assert.deepEqual(writes, []);
        assert.equal(store.uploads, 0);
    }
});

test('unconfirmed changes prevent review even if Apple acknowledged each PATCH', async () => {
    for (const ignoreWrite of [selection, 'appStoreVersions/v', 'appStoreVersionLocalizations/ru', 'appStoreReviewDetails/detail']) {
        const { run, calls } = fixture({ ignoreWrite });
        await assert.rejects(run('submit'), /has not confirmed/);
        assert.ok(!calls.some(path => path.includes('reviewSubmissions')));
    }
});
