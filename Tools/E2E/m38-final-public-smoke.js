// Lifetopia World - M3.8 Final QA: Public (placeholder) build smoke (Playwright MCP: browser_run_code_unsafe,
// filename). Serve the PUBLIC build on 8765 first. Fresh context, 1280x720, "?audiodebug=1".
// Checks: version.json content=public-placeholder and audio.present=false; the game loads and starts with one
// click; walking and the hotbar work; no audio buffer is decoded (the system runs silent without clips);
// 0 console errors. Screenshot for the visual check (placeholder shapes, no original art).
async (page) => {
  const ctx = await page.context().browser().newContext({ viewport: { width: 1280, height: 720 } });
  await ctx.addInitScript(() => {
    window.__decoded = 0;
    const A = window.AudioContext || window.webkitAudioContext;
    if (A) { const d = A.prototype.decodeAudioData; A.prototype.decodeAudioData = function (...a) { window.__decoded++; return d.apply(this, a); }; }
  });
  const p = await ctx.newPage();
  const errors = [], logs = [];
  p.on('console', m => { const t = m.text(); if (m.type() === 'error') errors.push(t.slice(0, 200)); if (t.includes('[Lifetopia]')) logs.push(t.trim().slice(0, 160)); });
  p.on('pageerror', e => errors.push(String(e).slice(0, 200)));
  await p.goto('http://127.0.0.1:8765/version.json');
  const v = JSON.parse(await p.evaluate(() => document.body.innerText));
  const t0 = Date.now();
  await p.goto('http://127.0.0.1:8765/?audiodebug=1');
  await p.waitForFunction(() => getComputedStyle(document.querySelector('#loading')).display === 'none', null, { timeout: 120000 });
  const loadMs = Date.now() - t0;
  await p.waitForTimeout(2500);
  await p.mouse.click(640, 300); await p.waitForTimeout(800);
  for (const k of ['a', 'd', 's', 'w']) { await p.keyboard.down(k); await p.waitForTimeout(700); await p.keyboard.up(k); }
  await p.keyboard.press('3'); await p.waitForTimeout(300); await p.keyboard.press('1'); await p.waitForTimeout(1500);
  await p.screenshot({ path: 'Documentation/Progress/M3-08-final-qa-screenshots-local/public_smoke.png' });
  const decoded = await p.evaluate(() => window.__decoded);
  await ctx.close();
  const r = { build: v.buildName, content: v.contentMode, audio: v.audio, loadMs, decodedAudioBuffers: decoded, errors, logs: logs.slice(0, 8) };
  r.pass = v.contentMode === 'public-placeholder' && v.audio && v.audio.present === false && decoded === 0 && errors.length === 0;
  return r;
}
