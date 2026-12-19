import assert from 'node:assert/strict';
const base = (process.env.API_URL ?? 'http://localhost:5088').replace(/\/$/, '');
const db = process.argv.includes('--with-history');
const restart = process.argv.includes('--after-restart');
const feature = {cement:300, blastFurnaceSlag:50, flyAsh:30, water:180, superplasticizer:5,
  coarseAggregate:1000, fineAggregate:780, age:28};
const post = (payload) => fetch(base + '/predict', {
  method:'POST', headers:{'Content-Type':'application/json'}, body: JSON.stringify(payload)
});
const history = async () => {
  const r = await fetch(base + '/history');
  assert.equal(r.status, db ? 200 : 503);
  return r.json();
};
if (restart) {
  assert.ok(db);
  const id = Number(process.env.EXPECTED_HISTORY_ID);
  assert.ok(Number.isSafeInteger(id) && id > 0, 'Set EXPECTED_HISTORY_ID');
  assert.ok((await history()).some(row => row.id === id), 'SQL history must survive restart');
  console.log('PASS persistence: same history row after restarting API');
  process.exit(0);
}
assert.equal((await fetch(base+'/health')).status, 200);
const doc = await (await fetch(base+'/swagger/v1/swagger.json')).json();
assert.ok(doc.paths['/predict'].post && doc.paths['/history'].get);
console.log('PASS health and both Swagger operations');

const before = await history();
const bad = await Promise.all([{...feature, age: 0}, {...feature, water:undefined}, {...feature, water:'invalid'}].map(post));
for (const r of bad) {
  assert.equal(r.status, 400);
  assert.ok((await r.json()).errors);
}
if (db) assert.deepEqual(await history(), before, 'Rejected requests must not write to history');
console.log('PASS validation and no storage for invalid requests');

const current = await Promise.all(Array.from({length:12}, () => post(feature)));
const rows = [];
for (const r of current) {
  assert.equal(r.status, 200, await r.clone().text());
  const b = await r.json();
  assert.ok(Number.isFinite(b.predictedStrengthMpa));
  assert.ok(Number.isFinite(Date.parse(b.createdAtUtc)));
  assert.equal(b.predictedStrengthMpa, rows[0]?.predictedStrengthMpa ?? b.predictedStrengthMpa);
  assert.ok(db ? Number.isSafeInteger(b.historyId) && b.historyId > 0 : b.historyId === null);
  rows.push(b);
}
console.log('PASS 12 parallel predictions: ' + rows[0].predictedStrengthMpa + ' MPa');
if (db) {
  const log = await history();
  assert.equal(new Set(rows.map(r => r.historyId)).size, 12);
  assert.equal(log.length, 10);
  const ids = new Set(rows.map(r => r.historyId));
  for (const [i, row] of log.entries()) {
    assert.ok(ids.has(row.id));
    assert.deepEqual(row.input, feature);
    assert.equal(row.predictedStrengthMpa, rows[0].predictedStrengthMpa);
    if (i) {
      const [prevTime, curTime] = [log[i-1].createdAtUtc, row.createdAtUtc];
      // Both UTC values may carry fractional-second precision beyond JS Date.
      const pad = t => t.replace(/(\.\d+)?\+00:00$/, (all, frac = '.0') => frac.padEnd(8, '0') + '+00:00');
      assert.ok(pad(prevTime) > pad(curTime) || (pad(prevTime) === pad(curTime) && log[i-1].id > row.id));
    }
  }
  console.log('PASS SQL history: at most 10 entries, correct inputs, newest first');
  console.log('EXPECTED_HISTORY_ID=' + log[0].id);
} else {
  assert.equal((await history()).status, 503);
  console.log('PASS prediction without storage; history disabled explicitly');
}
