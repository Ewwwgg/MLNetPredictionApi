// Optional: npm install playwright-core (outside this repo is fine); set CHROMIUM_PATH if needed.
const { chromium } = require('playwright-core');
const assert = require('node:assert/strict');
const path = require('node:path');
const base = (process.env.API_URL ?? 'http://localhost:5088').replace(/\/$/, '');
const target = path.join(__dirname, '..', 'Screenshots');
(async () => {
  const browser = await chromium.launch({executablePath: process.env.CHROMIUM_PATH ?? '/usr/bin/chromium',
    headless: true, args: ['--no-sandbox']});
  try {
    const page = await browser.newPage({ viewport:{width:1280,height:960} });
    await page.goto(base+'/swagger', {waitUntil:'networkidle'});
    await page.locator('.opblock-post').waitFor();
    assert.equal(await page.locator('.opblock-post .opblock-summary-path').innerText(), '/predict');
    await page.screenshot({path:path.join(target, '03-swagger.png'), fullPage:true});

    const post = page.locator('.opblock-post');
    await post.locator('.opblock-summary').click();
    await post.getByRole('button', {name:'Try it out'}).click();
    const postResponse = page.waitForResponse(r => r.url() === base+'/predict' && r.request().method() === 'POST');
    await post.getByRole('button', {name:'Execute'}).click();
    const prediction = await postResponse;
    assert.equal(prediction.status(), 200);
    const value = await prediction.json();
    assert.ok(Number.isFinite(value.predictedStrengthMpa) && value.historyId > 0);
    await post.locator('.live-responses-table').getByText('200',{exact:true}).waitFor();
    await page.screenshot({path:path.join(target, '04-predict.png'), fullPage:true});
    await post.locator('.opblock-summary').click();

    const history = page.locator('.opblock-get').filter({has:page.getByText('/history',{exact:true})});
    await history.locator('.opblock-summary').click();
    await history.getByRole('button', {name:'Try it out'}).click();
    const historyResponse = page.waitForResponse(r => r.url() === base+'/history' && r.request().method() === 'GET');
    await history.getByRole('button', {name:'Execute'}).click();
    const retrieved = await historyResponse;
    assert.equal(retrieved.status(), 200);
    const rows = await retrieved.json();
    assert.equal(rows.length, 10);
    assert.equal(rows[0].id, value.historyId);
    await history.locator('.live-responses-table').getByText('200',{exact:true}).waitFor();
    // Include Swagger's real response (a scrollable JSON area) with no secrets.
    await page.screenshot({path:path.join(target, '05-history.png'), fullPage:true});
    console.log('PASS interactive Swagger: POST /predict and GET /history');
  } finally {
    await browser.close();
  }
})().catch(e => { console.error(e); process.exitCode = 1; });
