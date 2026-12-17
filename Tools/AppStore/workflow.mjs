import { setTimeout as sleep } from 'node:timers/promises';
import { APP_ID, BUNDLE_ID } from './apple.mjs';
import { submitReview } from './review.mjs';

const app = 'apps/' + APP_ID;
const submitted = new Set([
    'WAITING_FOR_REVIEW', 'IN_REVIEW', 'ACCEPTED', 'PENDING_APPLE_RELEASE',
    'PENDING_DEVELOPER_RELEASE', 'PROCESSING_FOR_DISTRIBUTION', 'READY_FOR_DISTRIBUTION',
    'PROCESSING_FOR_APP_STORE', 'READY_FOR_SALE', 'REPLACED_WITH_NEW_VERSION'
]);

function check(ok, message) {
    if (!ok) throw new Error(message);
}

function list(page) {
    check(Array.isArray(page?.data) && !page.links?.next && !(page.meta?.paging?.total > page.data.length),
        'Apple returned an incomplete list. Check App Store Connect.');
    return page.data;
}

function unique(page) {
    const rows = list(page);
    check(rows.length <= 1, 'Multiple matches in App Store Connect. Check the version and build.');
    return rows[0];
}

async function findVersion(api, version) {
    const record = unique(await api(app + '/appStoreVersions?filter[platform]=IOS' +
        '&filter[versionString]=' + version + '&include=build&limit=2'));
    if (!record) return { state: 'NO_VERSION' };
    const a = record.attributes;
    const build = record.relationships?.build?.data;
    check(record.id && a?.versionString === version && a.platform === 'IOS' &&
        (build === null || (build?.type === 'builds' && build.id)), 'Cannot confirm the iOS version or build selection.');
    return { id: record.id, state: a.appVersionState || a.appStoreState, release: a.releaseType, buildId: build?.id };
}

async function findBuild(api, version, number) {
    const page = await api('builds?filter[app]=' + APP_ID + '&filter[version]=' + number +
        '&filter[preReleaseVersion.version]=' + version + '&filter[preReleaseVersion.platform]=IOS' +
        '&include=preReleaseVersion&limit=2');
    const build = unique(page);
    if (build) {
        const train = build.relationships?.preReleaseVersion?.data;
        const match = page.included?.find(row => row.type === 'preReleaseVersions' && row.id === train?.id);
        check(build.id && build.attributes?.version === number && match?.attributes?.version === version &&
            match.attributes.platform === 'IOS', 'Apple returned an unexpected build or release train.');
        return { id: build.id, state: build.attributes.processingState, attributes: build.attributes };
    }
    const upload = unique(await api(app + '/buildUploads?filter[platform]=IOS&filter[cfBundleVersion]=' +
        number + '&filter[cfBundleShortVersionString]=' + version + '&limit=2'));
    if (!upload) return { state: 'NO_UPLOAD' };
    const a = upload.attributes;
    check(a?.platform === 'IOS' && a.cfBundleVersion === number && a.cfBundleShortVersionString === version &&
        a.state?.state, 'Cannot confirm the upload status.');
    return { state: a.state.state };
}

function checkSelection(record, build) {
    check(!record.buildId || record.buildId === build.id,
        'A different build is selected. Review the version in App Store Connect.');
    if (submitted.has(record.state)) {
        check(record.buildId, 'Cannot confirm which build was submitted.');
        return;
    }
    check(['NO_VERSION', 'PREPARE_FOR_SUBMISSION', 'READY_FOR_REVIEW'].includes(record.state),
        'This version needs attention in App Store Connect.');
}

async function metadataChanges(api, id, notes) {
    const path = 'appStoreVersions/' + id;
    const contact = ['contactFirstName', 'contactLastName', 'contactPhone', 'contactEmail'];
    const [page, { data: detail }] = await Promise.all([
        api(path + '/appStoreVersionLocalizations?limit=50&fields[appStoreVersionLocalizations]=locale,whatsNew'),
        api(path + '/appStoreReviewDetail?fields[appStoreReviewDetails]=' + contact.join(',') + ',demoAccountRequired,notes')
    ]);
    const locales = list(page);
    const changes = [];
    function update(row, field, value) {
        if (row.attributes[field]?.trim() !== value) {
            changes.push({ type: row.type, id: row.id, attributes: { [field]: value } });
        }
    }
    for (const locale of ['en-US', 'ru']) {
        const row = locales.find(l => l.attributes.locale === locale);
        check(row?.type === 'appStoreVersionLocalizations' && row.id, 'Missing the ' + locale + ' localization.');
        update(row, 'whatsNew', notes[locale]);
    }
    check(detail?.type === 'appStoreReviewDetails' && detail.id && detail.attributes.demoAccountRequired === false &&
        contact.every(k => detail.attributes[k]?.trim()), 'Check the review contact and demo account settings in App Store Connect.');
    update(detail, 'notes', notes.review);
    return changes;
}

async function prepare(api, version, build, notes) {
    let record = await findVersion(api, version);
    checkSelection(record, build);
    if (!record.id) {
        await api('appStoreVersions', 'POST', {
            type: 'appStoreVersions',
            attributes: { platform: 'IOS', versionString: version, releaseType: 'MANUAL' },
            relationships: { app: { data: { type: 'apps', id: APP_ID } } }
        });
        record = await findVersion(api, version);
        checkSelection(record, build);
        check(record.id, 'Apple has not listed the new version yet. Retry after processing.');
    }
    if (submitted.has(record.state)) return record;
    const { id } = record;
    const changes = await metadataChanges(api, id, notes);
    if (record.release !== 'MANUAL') {
        changes.push({ type: 'appStoreVersions', id, attributes: { releaseType: 'MANUAL' } });
    }
    for (const change of changes) await api(change.type + '/' + change.id, 'PATCH', change);
    if (!record.buildId) {
        await api('appStoreVersions/' + id + '/relationships/build', 'PATCH', { type: 'builds', id: build.id });
    }
    const saved = await findVersion(api, version);
    checkSelection(saved, build);
    check(saved.id === id && saved.release === 'MANUAL' && saved.buildId === build.id &&
        !(await metadataChanges(api, id, notes)).length,
        'Apple has not confirmed the build, manual release and metadata. Check the draft before retrying.');
    return saved;
}

// Only the explicit submit command can send a review. All resume decisions use live Apple state.
export async function runRelease({ action, version, number, notes, api, upload, pause = sleep, log = console.log }) {
    check(['status', 'upload', 'prepare', 'submit'].includes(action), 'Unknown release action.');
    check(/^\d+\.\d+\.\d+$/.test(version) && /^[1-9]\d*$/.test(number), 'Invalid release target.');
    const { data } = await api(app + '?fields[apps]=bundleId');
    check(data?.id === APP_ID && data.attributes.bundleId === BUNDLE_ID, 'Unexpected App Store application.');
    let build = await findBuild(api, version, number);
    const record = await findVersion(api, version);
    const selection = !record.buildId ? 'no build selected' :
        record.buildId === build.id ? 'target build selected' : 'different build selected';
    log('iOS ' + version + ' (' + number + ') • ' + build.state + ' • ' + record.state +
        ' • ' + selection + (record.release ? ' • ' + record.release : ''));
    if (action === 'status') return;
    if (action !== 'upload') {
        checkSelection(record, build);
        if (submitted.has(record.state)) return;
        check(notes && ['en-US', 'ru', 'review'].every(k => notes[k]?.trim()), 'Release notes are incomplete.');
    }
    if (build.state === 'NO_UPLOAD') {
        await upload();
    }
    const deadline = Date.now() + 30 * 60 * 1000;
    while (build.state !== 'VALID') {
        check(['NO_UPLOAD', 'AWAITING_UPLOAD', 'PROCESSING', 'COMPLETE'].includes(build.state),
            'Apple did not accept the build. Check the delivery in App Store Connect.');
        check(Date.now() < deadline, 'Still processing after 30 minutes. Use status before resuming.');
        log('Waiting for Apple to process the build (' + build.state + ')…');
        await pause(30000);
        build = await findBuild(api, version, number);
    }
    check(build.id && build.attributes.expired === false && build.attributes.buildAudienceType === 'APP_STORE_ELIGIBLE' &&
        build.attributes.usesNonExemptEncryption === false, 'Check build eligibility, expiration and export compliance.');
    log('Apple confirmed a valid App Store build.');
    if (action === 'upload') return;
    const saved = await prepare(api, version, build, notes);
    if (submitted.has(saved.state)) return log('Already submitted • ' + saved.state);
    log('Verified both localizations, review notes, selected build and manual release.');
    if (action === 'submit') {
        const result = await submitReview(api, saved.id);
        log('App Review • ' + result.state + ' • https://appstoreconnect.apple.com/apps/' +
            APP_ID + '/distribution/reviewsubmissions/details/' + result.id);
    }
}
