// Lifetopia World - M3.8-B revision: EMULATED mobile landscape + touch (Playwright MCP: browser_run_code_unsafe, filename).
// NOT a phone measurement. Desktop Chromium, 844x390, DPR 2, touch. Serve a LOCAL build on 8765 first.
// Fresh save. Tap once (touch controls appear), drag the joystick down to the dock end (CDP touch events),
// tap the rod hotbar slot, tap Interact (cast) -> wait screenshot; tap Interact when the marker is in the
// green zone is NOT attempted here (timing is covered by m38b-fishing-flow.js); tap Cancel instead (no fish).
// Then walk up/left to the farm with the joystick and tap Interact with the hoe (one tilled plot).
// Positions are CSS px for 844x390 and the M3.8-A HUD; update them if the layout changes.
async (page) => {
  const SHOTS = 'Documentation/Progress/M3-08-B-screenshots-local/revision/';
  const STICK = { x: 88, y: 302 }, INTERACT = { x: 766, y: 313 }, ROD = { x: 421, y: 357 }, HOE = { x: 334, y: 357 };
  const ctx = await page.context().browser().newContext({ viewport: { width: 844, height: 390 }, deviceScaleFactor: 2, hasTouch: true, isMobile: true });
  const p = await ctx.newPage();
  const errors = [];
  p.on('console', m => { if (m.type() === 'error') errors.push(m.text().slice(0, 200)); });
  p.on('pageerror', e => errors.push(String(e).slice(0, 200)));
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
  const tilled = b => (JSON.stringify(b && b.farm || {}).match(/"tilled":true/g) || []).length;
  const fish = b => ((b && b.profile && b.profile.inventory) || []).filter(s => s.itemId === 'fish_reef').reduce((a, s) => a + s.quantity, 0);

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
  const r = {};
  await stick(0, 48, 2350);                                         // down to the dock end
  await p.touchscreen.tap(ROD.x, ROD.y); await p.waitForTimeout(400);
  await p.screenshot({ path: SHOTS + 'mobile_dock.png' });
  await p.touchscreen.tap(INTERACT.x, INTERACT.y); await p.waitForTimeout(900);
  await p.screenshot({ path: SHOTS + 'mobile_fish_wait.png' });
  await p.waitForTimeout(400);
  await p.screenshot({ path: SHOTS + 'mobile_fish_panel.png' });
  const CANCEL = { x: 510, y: 362 };
  await p.touchscreen.tap(CANCEL.x, CANCEL.y); await p.waitForTimeout(500);
  await p.screenshot({ path: SHOTS + 'mobile_fish_cancel.png' });
  await p.waitForTimeout(800);
  // farm: back up to the path, left to the right side of plot (-10,-2.5), hoe, Interact
  const t0 = tilled(await body());
  await stick(0, -48, 2350); await stick(-48, 0, 2350);
  await p.touchscreen.tap(HOE.x, HOE.y); await p.waitForTimeout(400);
  await p.touchscreen.tap(INTERACT.x, INTERACT.y); await p.waitForTimeout(220);
  await p.screenshot({ path: SHOTS + 'mobile_farm_hoe.png' });
  await p.waitForTimeout(5500);
  const b = await body();
  r.tilledBefore = t0; r.tilledAfter = tilled(b); r.fish = fish(b);
  await ctx.close();
  r.pass = r.tilledAfter === r.tilledBefore + 1 && r.fish === 0 && errors.length === 0;
  return { r, errors };
}
