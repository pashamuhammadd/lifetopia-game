// Lifetopia World - M3.8 Final QA: Microsoft Edge smoke (Playwright MCP: browser_run_code_unsafe, filename).
// Launches the INSTALLED Edge (channel "msedge", headless, its own temporary profile - never the user's Edge
// profile or saves) next to the MCP browser. Serve a LOCAL build on 8765 first.
// Checks: load, first-click audio start (music + ambience cues), walk with footsteps, hoe till saved once,
// Maya dialogue opens, 0 console errors. Screenshot for the visual check.
async (page) => {
  const edge = await page.context().browser().browserType().launch({ channel: 'msedge', headless: true });
  const ctx = await edge.newContext({ viewport: { width: 1280, height: 720 } });
  const p = await ctx.newPage();
  const errors = [], cues = [];
  p.on('console', m => { const t = m.text(); if (m.type() === 'error') errors.push(t.slice(0, 200)); if (t.includes('[Lifetopia][audio]')) cues.push(t.replace(/.*\[Lifetopia\]\[audio\] /, '').trim()); });
  p.on('pageerror', e => errors.push(String(e).slice(0, 200)));
  const hold = async (k, ms) => { await p.keyboard.down(k); await p.waitForTimeout(ms); await p.keyboard.up(k); await p.waitForTimeout(250); };
  const r = { version: edge.version() };
  const t0 = Date.now();
  await p.goto('http://127.0.0.1:8765/?audiodebug=1');
  await p.waitForFunction(() => getComputedStyle(document.querySelector('#loading')).display === 'none', null, { timeout: 120000 });
  r.loadMs = Date.now() - t0;
  await p.waitForTimeout(2500);
  r.cuesBeforeInput = cues.length;
  await p.mouse.click(640, 300); await p.waitForTimeout(1500);
  r.start = cues.filter(c => !c.startsWith('sfx'));
  await hold('a', 2350);
  r.steps = cues.filter(c => c.startsWith('sfx Step')).length;
  await p.keyboard.press('1'); await p.waitForTimeout(300); await p.keyboard.press('e'); await p.waitForTimeout(1200);
  r.till = cues.includes('sfx FarmTill');
  await hold('d', 3150); await hold('w', 380);
  await p.keyboard.press('e'); await p.waitForTimeout(700);
  r.dialogue = cues.includes('sfx NpcTalk');
  await p.screenshot({ path: 'Documentation/Progress/M3-08-final-qa-screenshots-local/edge_smoke.png' });
  r.errors = errors;
  await edge.close();
  r.pass = r.cuesBeforeInput === 0 && r.start.length >= 2 && r.steps > 0 && r.till && r.dialogue && errors.length === 0;
  return r;
}
