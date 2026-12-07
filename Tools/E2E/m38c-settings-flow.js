// Lifetopia World - M3.8-C: audio Settings through real clicks/keys (Playwright MCP: browser_run_code_unsafe,
// filename). Serve a LOCAL build on 8765 first. Desktop Chromium 1280x720, fresh browser profile.
// Menu -> Settings: drag Music to ~30 %, Mute All on -> stored in "lifetopia.settings.audio" (PlayerPrefs in
// IndexedDB) -> reload: values kept, muted, no cue plays -> Mute off: sliders unchanged -> Reset to Default ->
// 65/45/80, unmuted -> set Ambience ~20 % -> New Game from the menu -> audio preferences still there.
// Escape inside Settings returns to the Menu. Positions are CSS px for the M3.8-C layout at 1280x720.
async (page) => {
  const SHOTS = 'Documentation/Progress/M3-08-C-screenshots-local/';
  const MENU = { x: 897, y: 40 }, SETTINGS = { x: 566, y: 406 }, NEW_GAME = { x: 640, y: 470 }, CONFIRM = { x: 743, y: 467 };
  const TRACK = { x0: 609, x1: 793 }, MUSIC_Y = 236, AMB_Y = 308, MUTE = { x: 813, y: 452 }, RESET = { x: 531, y: 523 }, BACK = { x: 748, y: 523 };
  const ctx = await page.context().browser().newContext({ viewport: { width: 1280, height: 720 } });
  const p = await ctx.newPage();
  const errors = [], cues = [];
  p.on('console', m => { const t = m.text(); if (m.type() === 'error') errors.push(t.slice(0, 200)); if (t.includes('[Lifetopia][audio]')) cues.push(t.replace(/.*\[Lifetopia\]\[audio\] /, '').trim()); });
  p.on('pageerror', e => errors.push(String(e).slice(0, 200)));
  const load = async () => {
    await p.goto('http://127.0.0.1:8765/?audiodebug=1');
    await p.waitForFunction(() => getComputedStyle(document.querySelector('#loading')).display === 'none', null, { timeout: 120000 });
    await p.waitForTimeout(3000);
  };
  const prefs = () => p.evaluate(async () => {
    const db = await new Promise((res, rej) => { const r = indexedDB.open('/idbfs'); r.onsuccess = () => res(r.result); r.onerror = () => rej(r.error); });
    if (!db.objectStoreNames.contains('FILE_DATA')) return null;
    const st = db.transaction('FILE_DATA', 'readonly').objectStore('FILE_DATA');
    const recs = await new Promise(res => { const acc = []; st.openCursor().onsuccess = e => { const c = e.target.result; if (!c) return res(acc); acc.push({ key: c.key, v: c.value }); c.continue(); }; });
    const pp = recs.find(r => r.key.endsWith('/PlayerPrefs'));
    const text = pp ? new TextDecoder('utf-8').decode(new Uint8Array(pp.v.contents)) : '';
    const at = text.indexOf('lifetopia.settings.audio'); if (at < 0) return null;
    const m = /\{"version":\d+,"music":[^}]*\}/.exec(text.slice(at)); return m ? JSON.parse(m[0]) : null;
  });
  const openSettings = async () => { await p.mouse.click(MENU.x, MENU.y); await p.waitForTimeout(600); await p.mouse.click(SETTINGS.x, SETTINGS.y); await p.waitForTimeout(700); };
  const r = {};

  await load();
  r.prefsFresh = await prefs();
  await p.mouse.click(640, 360); await p.waitForTimeout(800);
  await openSettings();
  // drag the Music thumb (at 65 %) to ~30 %
  const from = TRACK.x0 + 0.65 * (TRACK.x1 - TRACK.x0), to = TRACK.x0 + 0.30 * (TRACK.x1 - TRACK.x0);
  await p.mouse.move(from, MUSIC_Y); await p.mouse.down();
  for (let i = 1; i <= 8; i++) { await p.mouse.move(from + (to - from) * i / 8, MUSIC_Y); await p.waitForTimeout(30); }
  await p.mouse.up(); await p.waitForTimeout(300);
  await p.mouse.click(MUTE.x, MUTE.y); await p.waitForTimeout(1500);
  await p.screenshot({ path: SHOTS + 'settings_02_music30_muted.png' });
  r.prefsAfterEdit = await prefs();
  await p.keyboard.press('Escape'); await p.waitForTimeout(500);
  await p.screenshot({ path: SHOTS + 'settings_03_escape_back_to_menu.png' });
  await p.keyboard.press('Escape'); await p.waitForTimeout(500);

  // reload: kept and muted
  cues.length = 0;
  await load();
  await p.mouse.click(640, 360); await p.waitForTimeout(1500);
  r.cuesAfterReloadMuted = cues.slice();
  await openSettings();
  await p.screenshot({ path: SHOTS + 'settings_04_after_reload.png' });
  r.prefsAfterReload = await prefs();
  await p.mouse.click(MUTE.x, MUTE.y); await p.waitForTimeout(1500);
  r.prefsUnmuted = await prefs();
  await p.mouse.click(RESET.x, RESET.y); await p.waitForTimeout(1500);
  await p.screenshot({ path: SHOTS + 'settings_05_reset_to_default.png' });
  r.prefsReset = await prefs();
  // Ambience ~20 %, then New Game
  await p.mouse.click(TRACK.x0 + 0.2 * (TRACK.x1 - TRACK.x0), AMB_Y); await p.waitForTimeout(1500);
  r.prefsBeforeNewGame = await prefs();
  await p.mouse.click(BACK.x, BACK.y); await p.waitForTimeout(500);
  await p.mouse.click(NEW_GAME.x, NEW_GAME.y); await p.waitForTimeout(700);
  await p.mouse.click(CONFIRM.x, CONFIRM.y); await p.waitForTimeout(6000);
  r.prefsAfterNewGame = await prefs();
  cues.length = 0;
  await p.waitForTimeout(500);
  await openSettings();
  await p.screenshot({ path: SHOTS + 'settings_06_after_new_game.png' });
  r.cuesInSettings = cues.slice();
  r.errors = errors;
  await ctx.close();
  return r;
}
