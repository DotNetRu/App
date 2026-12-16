import { APP_ID } from './apple.mjs';

const draft = 'READY_FOR_REVIEW';
const sent = new Set(['WAITING_FOR_REVIEW', 'IN_REVIEW']);

function completeList(page) {
    if (!Array.isArray(page?.data) || page.links?.next || page.meta?.paging?.total > page.data.length) {
        throw new Error('Apple returned an incomplete review list. Check the submission in App Store Connect.');
    }
    return page.data;
}

function checkSubmission(submission) {
    if (submission?.type !== 'reviewSubmissions' || !submission.id || submission.attributes?.platform !== 'IOS') {
        throw new Error('Unable to verify the iOS review submission.');
    }
    return submission.attributes.state;
}

// The caller has already confirmed the version, build and intent to submit.
export async function submitReview(api, versionId) {
    if (typeof versionId !== 'string' || !versionId.trim()) {
        throw new Error('An App Store version ID is required.');
    }

    // Platform is optional on drafts. Do not hide unassigned drafts with a platform filter.
    const all = completeList(await api(`apps/${APP_ID}/reviewSubmissions?limit=200&fields[reviewSubmissions]=platform,state`));
    const open = all.filter(s => s?.attributes?.state !== 'COMPLETE' &&
        !['MAC_OS', 'TV_OS', 'VISION_OS'].includes(s?.attributes?.platform));
    if (open.length > 1) {
        throw new Error('Multiple open review submissions. Resolve them in App Store Connect first.');
    }

    const submission = open.length ? open[0] : (await api('reviewSubmissions', 'POST', {
        type: 'reviewSubmissions',
        attributes: { platform: 'IOS' },
        relationships: { app: { data: { type: 'apps', id: APP_ID } } }
    })).data;
    const state = checkSubmission(submission);
    if (state !== draft && !sent.has(state)) {
        throw new Error('The open iOS submission needs attention in App Store Connect.');
    }

    const { id } = submission;
    const path = `reviewSubmissions/${encodeURIComponent(id)}`;
    const readItems = async () => completeList(await api(`${path}/items?include=appStoreVersion&limit=2`));
    let items = await readItems();
    if (state === draft && items.length === 0) {
        await api('reviewSubmissionItems', 'POST', {
            type: 'reviewSubmissionItems',
            relationships: {
                reviewSubmission: { data: { type: 'reviewSubmissions', id } },
                appStoreVersion: { data: { type: 'appStoreVersions', id: versionId } }
            }
        });
        items = await readItems();
    }

    // PATCH sends the entire submission. Verify its live contents even after a successful POST.
    const [item] = items;
    const version = item?.relationships?.appStoreVersion?.data;
    if (items.length !== 1 || item?.type !== 'reviewSubmissionItems' ||
        version?.type !== 'appStoreVersions' || version.id !== versionId) {
        throw new Error('The submission must contain only the confirmed App Store version.');
    }
    if (sent.has(state)) {
        return { id, state };
    }
    if (item.attributes?.state !== draft) {
        throw new Error('The App Store version is not ready for review.');
    }

    await api(path, 'PATCH', { type: 'reviewSubmissions', id, attributes: { submitted: true } });
    const { data } = await api(path);
    const confirmed = checkSubmission(data);
    if (data.id !== id || !sent.has(confirmed)) {
        throw new Error('Apple has not confirmed submission. Check the review status before retrying.');
    }
    return { id, state: confirmed };
}
