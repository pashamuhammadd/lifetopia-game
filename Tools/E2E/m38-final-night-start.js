// Lifetopia World - M3.8 Final QA: day -> night music change, step 1 of 2 (Playwright MCP: browser_run_code_unsafe,
// filename). Serve a LOCAL build on 8765 first. Opens a NEW isolated context (fresh save, 1280x720) with
// "?audiodebug=1" (every cue is logged), starts the game with one click and leaves it running in place.
// A new game starts at 08:00 and 1 game minute = 1 real second, so night (19:00) begins after ~11 minutes.
// Run m38-final-night-check.js after that; the session is kept on the page object (__lifetopiaNight).
async (page) => {
  const ctx = await page.context().browser().newContext({ viewport: { width: 1280, height: 720 } });
  const p = await ctx.newPage();
  const s = { ctx, p, cues: [], errors: [], started: Date.now() };
  p.on('console', m => { const t = m.text(); if (m.type() === 'error') s.errors.push(t.slice(0, 200)); if (t.includes('[Lifetopia][audio]')) s.cues.push({ t: Math.round((Date.now() - s.started) / 1000), cue: t.replace(/.*\[Lifetopia\]\[audio\] /, '').trim() }); });
  p.on('pageerror', e => s.errors.push('pageerror: ' + String(e).slice(0, 200)));
  await p.goto('http://127.0.0.1:8765/?audiodebug=1');
  await p.waitForFunction(() => getComputedStyle(document.querySelector('#loading')).display === 'none', null, { timeout: 120000 });
  await p.waitForTimeout(2500);
  await p.mouse.click(640, 300); await p.waitForTimeout(3000);
  page.__lifetopiaNight = s;
  return { startedMusic: s.cues.filter(c => !c.cue.startsWith('sfx')), errors: s.errors };
}
