import assert from 'node:assert/strict';
import test from 'node:test';
import { submitReview } from './review.mjs';

const draft = { type: 'reviewSubmissions', id: 'review', attributes: { platform: 'IOS', state: 'READY_FOR_REVIEW' } };
const item = {
    type: 'reviewSubmissionItems', id: 'item', attributes: { state: 'READY_FOR_REVIEW' },
    relationships: { appStoreVersion: { data: { type: 'appStoreVersions', id: 'version' } } }
};
const waiting = { ...draft, attributes: { platform: 'IOS', state: 'WAITING_FOR_REVIEW' } };
const success = { id: 'review', state: 'WAITING_FOR_REVIEW' };

// Each response corresponds to exactly one expected request. Never contact Apple in these tests.
function mock(...responses) {
    const calls = [];
    async function api(path, method = 'GET', data = null) {
        calls.push({ path, method, data });
        assert.ok(responses.length, `Unexpected ${method} ${path}`);
        const response = responses.shift();
        if (response instanceof Error) throw response;
        return response;
    }
    return { api, calls, writes: () => calls.filter(c => c.method !== 'GET') };
}

test('creates an iOS submission, checks its sole version before sending, then reads the state', async () => {
    const { api, calls, writes } = mock(
        { data: [{ ...draft, attributes: { platform: 'IOS', state: 'COMPLETE' } }] },
        { data: draft }, { data: [] }, { data: item }, { data: [item] }, { data: waiting }, { data: waiting }
    );
    assert.deepEqual(await submitReview(api, 'version'), success);
    assert.match(calls[0].path, /^apps\/1293895734\/reviewSubmissions\?/);
    assert.match(calls[2].path, /^reviewSubmissions\/review\/items\?include=appStoreVersion/);
    assert.deepEqual(calls[4], calls[2]);
    assert.deepEqual(calls[6], { path: 'reviewSubmissions/review', method: 'GET', data: null });
    assert.deepEqual(writes(), [
        { path: 'reviewSubmissions', method: 'POST', data: {
            type: 'reviewSubmissions', attributes: { platform: 'IOS' },
            relationships: { app: { data: { type: 'apps', id: '1293895734' } } }
        } },
        { path: 'reviewSubmissionItems', method: 'POST', data: {
            type: 'reviewSubmissionItems', relationships: {
                reviewSubmission: { data: { type: 'reviewSubmissions', id: 'review' } },
                appStoreVersion: { data: { type: 'appStoreVersions', id: 'version' } }
            }
        } },
        { path: 'reviewSubmissions/review', method: 'PATCH', data: {
            type: 'reviewSubmissions', id: 'review', attributes: { submitted: true }
        } }
    ]);
});

test('resumes empty and populated drafts without duplicating submissions or items', async () => {
    const empty = mock({ data: [draft] }, { data: [] }, { data: item }, { data: [item] }, {}, { data: waiting });
    assert.deepEqual(await submitReview(empty.api, 'version'), success);
    assert.deepEqual(empty.writes().map(c => c.method), ['POST', 'PATCH']);

    const ready = mock({ data: [draft] }, { data: [item] }, {}, { data: waiting });
    assert.deepEqual(await submitReview(ready.api, 'version'), success);
    assert.deepEqual(ready.writes().map(c => c.method), ['PATCH']);
});

test('retries after an uncertain submission do not resend the version', async () => {
    const interrupted = mock({ data: [draft] }, { data: [item] }, new Error('Timeout'));
    await assert.rejects(submitReview(interrupted.api, 'version'), /Timeout/);
    for (const state of ['WAITING_FOR_REVIEW', 'IN_REVIEW']) {
        const sent = mock({ data: [{ ...draft, attributes: { platform: 'IOS', state } }] }, { data: [item] });
        assert.deepEqual(await submitReview(sent.api, 'version'), { id: 'review', state });
        assert.deepEqual(sent.writes(), []);
    }
});

test('refuses incomplete, ambiguous or blocked review lists without writing', async () => {
    for (const page of [
        {}, { data: [], links: { next: 'more' } }, { data: [draft, waiting] },
        { data: [{ ...draft, attributes: { state: 'READY_FOR_REVIEW' } }] },
        { data: [{ ...draft, attributes: { platform: 'IOS', state: 'UNRESOLVED_ISSUES' } }] }
    ]) {
        const { api, writes } = mock(page);
        await assert.rejects(submitReview(api, 'version'), /incomplete|Multiple|verify|needs attention/);
        assert.deepEqual(writes(), []);
    }
});

test('rejects other, unidentifiable, additional or inactive items', async () => {
    for (const page of [
        { data: [item, item] }, { data: [item], meta: { paging: { total: 2 } } },
        { data: [{ ...item, relationships: {} }] }, { data: [{ ...item, attributes: { state: 'REMOVED' } }] },
        { data: [{ ...item, relationships: { appStoreVersion: { data: { type: 'appStoreVersions', id: 'other' } } } }] }
    ]) {
        const { api, writes } = mock({ data: [draft] }, page);
        await assert.rejects(submitReview(api, 'version'), /incomplete|only the confirmed|not ready/);
        assert.deepEqual(writes(), []);
    }
});

test('a concurrent extra item blocks the final PATCH', async () => {
    const { api, writes } = mock({ data: [draft] }, { data: [] }, { data: item }, { data: [item, { id: 'extra' }] });
    await assert.rejects(submitReview(api, 'version'), /only the confirmed/);
    assert.deepEqual(writes().map(c => c.path), ['reviewSubmissionItems']);
});

test('a successful PATCH alone is insufficient without matching readback', async () => {
    for (const data of [draft, { ...waiting, id: 'different' }]) {
        const { api } = mock({ data: [draft] }, { data: [item] }, { data: waiting }, { data });
        await assert.rejects(submitReview(api, 'version'), /has not confirmed/);
    }
});
