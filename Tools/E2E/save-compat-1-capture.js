// Lifetopia World - save compatibility test, PHASE 1 (Playwright MCP: browser_run_code_unsafe, filename).
// 1. Serve the OLD build (e.g. M3.7):  python -I Tools/Web/serve_build.py Builds/Web/<OldBuild> 8765
// 2. Run this file. It uses Playwright's own browser on the TEST origin http://127.0.0.1:8765 only
//    (never play.lifetopiaworld.io, never a player's browser): clears that origin's Unity storage,
//    starts a new game, selects hotbar slot 3, waits for the auto-save and returns the save envelope.
// 3. Serve the NEW build on the same port and run save-compat-2-load.js (same origin = same storage).
async (page) => {
  const ORIGIN = 'http://127.0.0.1:8765';
  const errors = [], logs = [];
  // The raw version.json page makes the browser ask for /favicon.ico (404 on the test server): ignored.
  page.on('console', m => { const t = m.text(); if (m.type() === 'error' && !(m.location().url || '').endsWith('/favicon.ico')) errors.push(t.slice(0, 200)); if (t.includes('[Lifetopia]')) logs.push(t.slice(0, 160)); });
  // The same browser is reused across both phases: drop its HTTP cache so index.html of an earlier
  // build is never reused (IndexedDB, where the save lives, is not touched by this).
  const cdp = await page.context().newCDPSession(page);
  await cdp.send('Network.clearBrowserCache');
  await cdp.detach();
  await page.goto(ORIGIN + '/version.json');
  const oldVersion = JSON.parse(await page.evaluate(() => document.body.innerText));
  await page.evaluate(async () => {
    const del = n => new Promise(r => { const q = indexedDB.deleteDatabase(n); q.onsuccess = q.onerror = q.onblocked = () => r(); });
    await del('/idbfs'); await del('UnityCache');
  });
  await page.goto(ORIGIN + '/');
  await page.waitForFunction(() => getComputedStyle(document.querySelector('#loading')).display === 'none', null, { timeout: 120000 });
  await page.waitForTimeout(2500);
  await page.locator('#unity-canvas').click({ position: { x: 640, y: 360 } });
  await page.keyboard.press('3');          // hotbar slot 3 (index 2)
  await page.waitForTimeout(4000);         // quiet period 1.5 s + flush
  const save = await page.evaluate(async () => {
    const db = await new Promise((res, rej) => { const r = indexedDB.open('/idbfs'); r.onsuccess = () => res(r.result); r.onerror = () => rej(r.error); });
    const st = db.transaction('FILE_DATA', 'readonly').objectStore('FILE_DATA');
    const recs = await new Promise(res => { const acc = []; st.openCursor().onsuccess = e => { const c = e.target.result; if (!c) return res(acc); acc.push({ key: c.key, v: c.value }); c.continue(); }; });
    const pp = recs.find(r => r.key.endsWith('/PlayerPrefs'));
    if (!pp) return { error: 'no PlayerPrefs file' };
    const text = new TextDecoder('utf-8').decode(new Uint8Array(pp.v.contents));
    const at = text.indexOf('lifetopia.save.main');
    const env = /\{"format":"lifetopia-save-1","checksum":"[0-9a-f]+","body":"(?:[^"\\]|\\.)*"\}/g;
    env.lastIndex = Math.max(at, 0);
    const m = at >= 0 ? env.exec(text) : null;
    const envelope = m ? m[0] : null;
    let body = null; try { body = JSON.parse(JSON.parse(envelope).body); } catch (e) { }
    return { path: pp.key, bytes: pp.v.contents.length, envelope, body };
  });
  return {
    phase: 1, oldBuild: oldVersion.buildName, oldVersion: oldVersion.version, errors, logs,
    savePath: save.path, playerPrefsBytes: save.bytes,
    hotbarSelected: save.body && save.body.profile ? save.body.profile.selectedHotbarSlot : null,
    coins: save.body && save.body.profile ? save.body.profile.coins : null,
    clock: save.body ? save.body.clock : null,
    envelope: save.envelope,
  };
}
