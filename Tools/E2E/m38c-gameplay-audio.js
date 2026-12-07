// Lifetopia World - M3.8-C: gameplay sounds through real keyboard input (Playwright MCP: browser_run_code_unsafe,
// filename). Serve a LOCAL build on 8765 first. Uses "?audiodebug=1" (every cue is logged to the console) and
// counts live Web Audio buffer sources. Two fresh sessions (1280x720), routes from the M3.8-B E2E scripts:
//  A. farm till (hoe) -> Maya dialogue (talk + next) -> bag open/close.
//  B. walk to the dock (sand, wood footsteps; Beach music after the dwell) -> fishing: cancel during timing,
//     let the window run out (fail), focus loss during timing (window blur/focus events) -> the reel loop
//     stops every time; after focus returns the number of live sources is not higher than before.
// Pass criteria are checked by the caller from the returned cue lists.
async (page) => {
  const SHOTS = 'Documentation/Progress/M3-08-C-screenshots-local/';
  const session = async () => {
    const ctx = await page.context().browser().newContext({ viewport: { width: 1280, height: 720 } });
    await ctx.addInitScript(() => {
      window.__live = 0;
      const st = AudioBufferSourceNode.prototype.start;
      AudioBufferSourceNode.prototype.start = function (...a) { window.__live++; this.addEventListener('ended', () => window.__live--, { once: true }); return st.apply(this, a); };
    });
    const p = await ctx.newPage();
    const s = { ctx, p, cues: [], errors: [] };
    p.on('console', m => { const t = m.text(); if (m.type() === 'error') s.errors.push(t.slice(0, 200)); if (t.includes('[Lifetopia][audio]')) s.cues.push(t.replace(/.*\[Lifetopia\]\[audio\] /, '').trim()); });
    p.on('pageerror', e => s.errors.push(String(e).slice(0, 200)));
    await p.goto('http://127.0.0.1:8765/?audiodebug=1');
    await p.waitForFunction(() => getComputedStyle(document.querySelector('#loading')).display === 'none', null, { timeout: 120000 });
    await p.waitForTimeout(2500);
    await p.mouse.click(640, 300); await p.waitForTimeout(800);
    s.hold = async (key, ms) => { await p.keyboard.down(key); await p.waitForTimeout(ms); await p.keyboard.up(key); await p.waitForTimeout(250); };
    s.mark = () => s.cues.length;
    s.since = i => s.cues.slice(i);
    s.waitCue = async (prefix, ms) => { const t0 = Date.now(), i = s.cues.length; while (Date.now() - t0 < ms) { if (s.cues.slice(i).some(c => c.startsWith(prefix))) return true; await p.waitForTimeout(100); } return false; };
    s.live = () => p.evaluate(() => window.__live);
    return s;
  };
  const r = {};

  // A. farm, NPC, bag
  let s = await session();
  let i = s.mark();
  await s.hold('a', 2350);
  r.walkToFarm = s.since(i).filter(c => c.startsWith('sfx Step')).reduce((a, c) => (a[c] = (a[c] || 0) + 1, a), {});
  i = s.mark();
  await s.p.keyboard.press('1'); await s.p.waitForTimeout(300);
  await s.p.keyboard.press('e'); await s.p.waitForTimeout(1200);
  r.till = s.since(i);
  i = s.mark();
  await s.hold('d', 3150); await s.hold('w', 380);
  await s.p.keyboard.press('e'); await s.p.waitForTimeout(700);
  for (let k = 0; k < 3; k++) { await s.p.keyboard.press('e'); await s.p.waitForTimeout(400); }
  r.maya = s.since(i).filter(c => !c.startsWith('sfx Step'));
  i = s.mark();
  await s.p.keyboard.press('b'); await s.p.waitForTimeout(600);
  await s.p.screenshot({ path: SHOTS + 'gameplay_bag_open.png' });
  await s.p.keyboard.press('b'); await s.p.waitForTimeout(600);
  r.bag = s.since(i);
  r.errorsA = s.errors;
  await s.ctx.close();

  // B. beach, dock, fishing
  s = await session();
  i = s.mark();
  await s.hold('s', 2400); // spawn -> dock end
  await s.p.waitForTimeout(1500); // beach dwell (0.75 s) + sampling
  const walk = s.since(i);
  r.walkToDock = { steps: walk.filter(c => c.startsWith('sfx Step')).reduce((a, c) => (a[c] = (a[c] || 0) + 1, a), {}), music: walk.filter(c => !c.startsWith('sfx')) };
  await s.p.keyboard.press('3'); await s.p.waitForTimeout(400);
  const attempt = async (label, finish) => {
    const j = s.mark();
    await s.p.keyboard.press('e');
    const timing = await s.waitCue('loop start', 15000);
    if (!timing) { await s.p.keyboard.press('Escape'); await s.p.waitForTimeout(800); return { label, timing: false, cues: s.since(j) }; }
    await s.p.waitForTimeout(300);
    const extra = await finish();
    await s.p.waitForTimeout(1200);
    const res = { label, timing: true, cues: s.since(j), ...extra };
    await s.p.keyboard.press('Escape'); await s.p.waitForTimeout(900); // close the result panel if any
    return res;
  };
  r.cancel = await attempt('cancel', async () => { await s.p.keyboard.press('Escape'); return {}; });
  await s.p.waitForTimeout(1500);
  r.fail = await attempt('fail', async () => { await s.p.waitForTimeout(9000); return {}; });
  await s.p.waitForTimeout(1500);
  r.focus = await attempt('focus', async () => {
    const before = await s.live();
    const k = s.mark();
    await s.p.evaluate(() => window.dispatchEvent(new Event('blur')));
    await s.p.waitForTimeout(1500);
    const whileHidden = s.since(k);
    await s.p.keyboard.press('e'); // ignored by the game while focus is lost? (input is released) - no sound may queue
    await s.p.waitForTimeout(300);
    await s.p.evaluate(() => window.dispatchEvent(new Event('focus')));
    await s.p.waitForTimeout(1500);
    const after = await s.live();
    return { liveBefore: before, liveAfterReturn: after, cuesWhileHidden: whileHidden };
  });
  await s.p.screenshot({ path: SHOTS + 'gameplay_dock_after_fishing.png' });
  r.errorsB = s.errors;
  await s.ctx.close();
  return r;
}
