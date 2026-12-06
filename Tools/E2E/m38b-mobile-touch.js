// Lifetopia World - M3.8-B: EMULATED mobile landscape + touch (Playwright MCP: browser_run_code_unsafe, filename).
// NOT a phone measurement. Desktop Chromium, 844x390, DPR 2, touch. Serve a LOCAL build on 8765 first.
// Two fresh sessions, each starting at the fixed spawn (0,-2), because the emulated joystick distance varies a
// little per run and only walls/ends give an exact position:
//   A. fishing: joystick down until the dock end blocks, tap the rod slot, tap Interact (cast, side pose),
//      tap Cancel -> no line/bobber, no fish;
//   B. farming: joystick left along the path to the farm (the plot row is 3 plots wide, so a small overshoot
//      still leaves a plot in reach), tap the hoe slot, tap Interact -> exactly one tilled plot.
// Positions are CSS px for 844x390 and the M3.8-A HUD; update them if the layout changes.
async (page) => {
  const SHOTS = 'Documentation/Progress/M3-08-B-screenshots-local/revision/';
  const STICK = { x: 88, y: 302 }, INTERACT = { x: 766, y: 313 }, ROD = { x: 421, y: 357 }, HOE = { x: 334, y: 357 }, CANCEL = { x: 510, y: 362 };
  const errors = [];
  const session = async () => {
    const ctx = await page.context().browser().newContext({ viewport: { width: 844, height: 390 }, deviceScaleFactor: 2, hasTouch: true, isMobile: true });
    const p = await ctx.newPage();
    p.on('console', m => { if (m.type() === 'error') errors.push(m.text().slice(0, 200)); });
    p.on('pageerror', e => errors.push(String(e).slice(0, 200)));
    await p.goto('http://127.0.0.1:8765/');
    await p.waitForFunction(() => getComputedStyle(document.querySelector('#loading')).display === 'none', null, { timeout: 120000 });
    await p.waitForTimeout(3000);
    const cdp = await ctx.newCDPSession(p);
    const touch = (type, x, y) => cdp.send('Input.dispatchTouchEvent', { type, touchPoints: type === 'touchEnd' ? [] : [{ x, y, id: 7 }] });
    const stick = async (dx, dy, ms) => { // drag the joystick knob by (dx,dy) px and hold
      await touch('touchStart', STICK.x, STICK.y);
      for (let i = 1; i <= 6; i++) { await touch('touchMove', STICK.x + dx * i / 6, STICK.y + dy * i / 6); await p.waitForTimeout(16); }
      await p.waitForTimeout(ms); await touch('touchEnd'); await p.waitForTimeout(350);
    };
    await p.touchscreen.tap(560, 250); await p.waitForTimeout(800); // first touch shows the touch controls
    const body = () => p.evaluate(async () => {
      const db = await new Promise((res, rej) => { const r = indexedDB.open('/idbfs'); r.onsuccess = () => res(r.result); r.onerror = () => rej(r.error); });
      if (!db.objectStoreNames.contains('FILE_DATA')) return null;
      const st = db.transaction('FILE_DATA', 'readonly').objectStore('FILE_DATA');
      const recs = await new Promise(res => { const acc = []; st.openCursor().onsuccess = e => { const c = e.target.result; if (!c) return res(acc); acc.push({ key: c.key, v: c.value }); c.continue(); }; });
      const pp = recs.find(r => r.key.endsWith('/PlayerPrefs'));
      const text = pp ? new TextDecoder('utf-8').decode(new Uint8Array(pp.v.contents)) : '';
      const at = text.indexOf('lifetopia.save.main'); if (at < 0) return null;
      const env = /\{"format":"lifetopia-save-1","checksum":"[0-9a-f]+","body":"(?:[^"\\]|\\.)*"\}/g; env.lastIndex = at;
      const m = env.exec(text); try { return JSON.parse(JSON.parse(m[0]).body); } catch (e) { return null; }
    });
    return { ctx, p, stick, body };
  };
  const tilled = b => (JSON.stringify(b && b.farm || {}).match(/"tilled":true/g) || []).length;
  const fish = b => ((b && b.profile && b.profile.inventory) || []).filter(s => s.itemId === 'fish_reef').reduce((a, s) => a + s.quantity, 0);
  const r = {};

  // A. fishing
  let s = await session();
  await s.stick(0, 48, 3200);
  await s.p.touchscreen.tap(ROD.x, ROD.y); await s.p.waitForTimeout(400);
  await s.p.screenshot({ path: SHOTS + 'mobile_dock.png' });
  await s.p.touchscreen.tap(INTERACT.x, INTERACT.y); await s.p.waitForTimeout(1300);
  await s.p.screenshot({ path: SHOTS + 'mobile_fish_panel.png' });
  await s.p.touchscreen.tap(CANCEL.x, CANCEL.y); await s.p.waitForTimeout(500);
  await s.p.screenshot({ path: SHOTS + 'mobile_fish_cancel.png' });
  await s.p.waitForTimeout(5500);
  r.fishAfterCancel = fish(await s.body());
  await s.ctx.close();

  // B. farming
  s = await session();
  const t0 = tilled(await s.body());
  await s.stick(-48, 0, 2750); // path y -2 runs between the two plot rows; anywhere along x -12..-9.5 is in reach
  await s.p.touchscreen.tap(HOE.x, HOE.y); await s.p.waitForTimeout(400);
  await s.p.touchscreen.tap(INTERACT.x, INTERACT.y); await s.p.waitForTimeout(220);
  await s.p.screenshot({ path: SHOTS + 'mobile_farm_hoe.png' });
  await s.p.waitForTimeout(5500);
  r.tilledBefore = t0; r.tilledAfter = tilled(await s.body());
  await s.ctx.close();

  r.pass = r.fishAfterCancel === 0 && r.tilledAfter === r.tilledBefore + 1 && errors.length === 0;
  return { r, errors };
}
