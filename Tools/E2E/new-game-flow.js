// Lifetopia World - New Game flow through real clicks (Playwright MCP: browser_run_code_unsafe, filename).
// Serve a build first: python -I Tools/Web/serve_build.py Builds/Web/<BuildName> 8765
// Uses a NEW isolated browser context on the test origin only (never a player's browser or save).
// Steps: new game -> select hotbar 3 -> wait for the auto-save -> Menu -> New Game -> Delete & Restart
// -> the scene reloads with a fresh save (backup removed) -> page reload loads that fresh save.
// Click positions are for the 1280x720 viewport and the M3.8-A menu layout (HUD 0.8x); if the UI layout
// changes, take a screenshot and update MENU / NEW_GAME / CONFIRM.
async (page) => {
  const ORIGIN = 'http://127.0.0.1:8765';
  // M3.8-A final polish: menu icon button; Resume / Controls / New Game stacked; Cancel | Delete & Restart.
  const MENU = { x: 897, y: 40 }, NEW_GAME = { x: 640, y: 470 }, CONFIRM = { x: 743, y: 467 };
  const ctx = await page.context().browser().newContext({ viewport: { width: 1280, height: 720 } });
  const p = await ctx.newPage();
  const errors = [], logs = [];
  p.on('console', m => { const t = m.text(); if (m.type() === 'error') errors.push(t.slice(0, 200)); if (t.includes('[Lifetopia]')) logs.push(t.trim().slice(0, 160)); });
  p.on('pageerror', e => errors.push('pageerror: ' + String(e).slice(0, 200)));
  const ready = async () => {
    await p.waitForFunction(() => getComputedStyle(document.querySelector('#loading')).display === 'none', null, { timeout: 120000 });
    await p.waitForTimeout(2500);
  };
  const read = () => p.evaluate(async () => {
    const db = await new Promise((res, rej) => { const r = indexedDB.open('/idbfs'); r.onsuccess = () => res(r.result); r.onerror = () => rej(r.error); });
    if (!db.objectStoreNames.contains('FILE_DATA')) return { main: null, backup: null };
    const st = db.transaction('FILE_DATA', 'readonly').objectStore('FILE_DATA');
    const recs = await new Promise(res => { const acc = []; st.openCursor().onsuccess = e => { const c = e.target.result; if (!c) return res(acc); acc.push({ key: c.key, v: c.value }); c.continue(); }; });
    const pp = recs.find(r => r.key.endsWith('/PlayerPrefs'));
    const text = pp ? new TextDecoder('utf-8').decode(new Uint8Array(pp.v.contents)) : '';
    const env = /\{"format":"lifetopia-save-1","checksum":"[0-9a-f]+","body":"(?:[^"\\]|\\.)*"\}/g;
    const pick = k => { const at = text.indexOf(k); if (at < 0) return null; env.lastIndex = at; const m = env.exec(text); try { return JSON.parse(JSON.parse(m[0]).body); } catch (e) { return null; } };
    const s = b => b && { saveCount: b.saveCount, hotbar: b.profile.selectedHotbarSlot, coins: b.profile.coins, minute: Math.round(b.clock.minuteOfDay) };
    return { main: s(pick('lifetopia.save.main')), backup: s(pick('lifetopia.save.backup')) };
  });
  await p.goto(ORIGIN + '/'); await ready();
  await p.mouse.click(640, 360); await p.keyboard.press('3'); await p.waitForTimeout(4000);
  await p.keyboard.press('3'); await p.keyboard.press('2'); await p.keyboard.press('3'); await p.waitForTimeout(4000); // second write -> backup exists
  const before = await read();
  await p.mouse.click(MENU.x, MENU.y); await p.waitForTimeout(700);
  await p.mouse.click(NEW_GAME.x, NEW_GAME.y); await p.waitForTimeout(700);
  await p.mouse.click(CONFIRM.x, CONFIRM.y); await p.waitForTimeout(6000);
  const afterRestart = await read();
  await p.reload(); await ready();
  const afterReload = await read();
  await ctx.close();
  const pass = !!before.main && before.main.hotbar === 2 && !!before.backup
    && !!afterRestart.main && afterRestart.main.hotbar === 0 && afterRestart.main.saveCount === 1 && afterRestart.backup === null
    && !!afterReload.main && afterReload.main.hotbar === 0
    && logs.some(l => l.includes('Save loaded')) && errors.length === 0;
  return { pass, before, afterRestart, afterReload, errors, logs };
}
