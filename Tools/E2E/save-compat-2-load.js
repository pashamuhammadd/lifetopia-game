// Lifetopia World - save compatibility test, PHASE 2 (Playwright MCP: browser_run_code_unsafe, filename).
// Run after save-compat-1-capture.js in the SAME Playwright browser, with the NEW build now served on
// the same test origin http://127.0.0.1:8765 (same origin = same IndexedDB = the old build's save).
// Does NOT clear storage. Expects: "[Lifetopia] Save loaded", no "rejected"/"No usable save" warning,
// hotbar slot 3 still selected, and the save rewritten by the new build in a readable envelope.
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
  const newVersion = JSON.parse(await page.evaluate(() => document.body.innerText));
  const readSave = () => page.evaluate(async () => {
    const db = await new Promise((res, rej) => { const r = indexedDB.open('/idbfs'); r.onsuccess = () => res(r.result); r.onerror = () => rej(r.error); });
    if (!db.objectStoreNames.contains('FILE_DATA')) return { error: 'no FILE_DATA store' };
    const st = db.transaction('FILE_DATA', 'readonly').objectStore('FILE_DATA');
    const recs = await new Promise(res => { const acc = []; st.openCursor().onsuccess = e => { const c = e.target.result; if (!c) return res(acc); acc.push({ key: c.key, v: c.value }); c.continue(); }; });
    const pp = recs.find(r => r.key.endsWith('/PlayerPrefs'));
    if (!pp) return { error: 'no PlayerPrefs file' };
    const text = new TextDecoder('utf-8').decode(new Uint8Array(pp.v.contents));
    const env = /\{"format":"lifetopia-save-1","checksum":"[0-9a-f]+","body":"(?:[^"\\]|\\.)*"\}/g;
    const pick = key => { const at = text.indexOf(key); if (at < 0) return null; env.lastIndex = at; const m = env.exec(text); return m ? m[0] : null; };
    const parse = env => { try { const e = JSON.parse(env); return { checksum: e.checksum, body: JSON.parse(e.body) }; } catch (x) { return null; } };
    const main = parse(pick('lifetopia.save.main')), backup = parse(pick('lifetopia.save.backup'));
    return { path: pp.key, main, backup };
  });
  const before = await readSave();
  await page.goto(ORIGIN + '/');
  await page.waitForFunction(() => getComputedStyle(document.querySelector('#loading')).display === 'none', null, { timeout: 120000 });
  await page.waitForTimeout(2500);
  await page.locator('#unity-canvas').click({ position: { x: 640, y: 360 } });
  await page.keyboard.press('2');          // a change, so the new build writes the save
  await page.waitForTimeout(4000);
  const after = await readSave();
  const hot = s => s && s.main && s.main.body.profile ? s.main.body.profile.selectedHotbarSlot : null;
  const coins = s => s && s.main && s.main.body.profile ? s.main.body.profile.coins : null;
  const loaded = logs.some(l => l.includes('Save loaded'));
  const rejected = logs.some(l => l.includes('rejected') || l.includes('No usable save'));
  return {
    phase: 2, newBuild: newVersion.buildName, newVersion: newVersion.version, errors, logs,
    before: { checksum: before.main && before.main.checksum, hotbar: hot(before), coins: coins(before) },
    after: { checksum: after.main && after.main.checksum, hotbar: hot(after), coins: coins(after),
             backupChecksum: after.backup && after.backup.checksum, saveCount: after.main && after.main.body.saveCount },
    pass: loaded && !rejected && hot(before) === 2 && hot(after) === 1 && coins(after) === coins(before) && errors.length === 0,
  };
}
