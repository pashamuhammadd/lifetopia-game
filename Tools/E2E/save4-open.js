// Lifetopia World - SAVE-4 (rollback compatibility) step: open the save that is already in the test origin's
// storage with whichever build is now served on http://127.0.0.1:8765 (Playwright MCP: browser_run_code_unsafe,
// filename). Does NOT clear IndexedDB (that is where the save lives); only the HTTP cache, so the new build's
// files are used. Never run against play.lifetopiaworld.io or a player's browser.
// Returns: the build that ran, the save read right after loading (before any input), save-related log lines,
// console errors, and a screenshot path. Then presses hotbar 3 -> 1 to force one write by this build and
// returns the save it wrote (format/checksum written by THIS build).
async (page) => {
  const ORIGIN = 'http://127.0.0.1:8765';
  const SHOT = 'Builds/Web/_save4/';
  const errors = [], logs = [];
  page.removeAllListeners('console');
  page.on('console', m => { const t = m.text(); if (m.type() === 'error' && !(m.location().url || '').endsWith('/favicon.ico')) errors.push(t.slice(0, 200)); if (/save|Save|reject|checksum|quest|Quest/.test(t)) logs.push(t.trim().slice(0, 200)); });
  const read = () => page.evaluate(async () => {
    const db = await new Promise((res, rej) => { const r = indexedDB.open('/idbfs'); r.onsuccess = () => res(r.result); r.onerror = () => rej(r.error); });
    if (!db.objectStoreNames.contains('FILE_DATA')) return null;
    const st = db.transaction('FILE_DATA', 'readonly').objectStore('FILE_DATA');
    const recs = await new Promise(res => { const acc = []; st.openCursor().onsuccess = e => { const c = e.target.result; if (!c) return res(acc); acc.push({ key: c.key, v: c.value }); c.continue(); }; });
    const pp = recs.find(r => r.key.endsWith('/PlayerPrefs'));
    const text = pp ? new TextDecoder('utf-8').decode(new Uint8Array(pp.v.contents)) : '';
    const env = /\{"format":"lifetopia-save-1","checksum":"[0-9a-f]+","body":"(?:[^"\\]|\\.)*"\}/g;
    const pick = k => { const at = text.indexOf(k); if (at < 0) return null; env.lastIndex = at; const m = env.exec(text); return m ? m[0] : null; };
    const main = pick('lifetopia.save.main');
    let body = null; try { body = JSON.parse(JSON.parse(main).body); } catch (e) { }
    return { checksum: main && JSON.parse(main).checksum, body };
  });
  const cdp = await page.context().newCDPSession(page); await cdp.send('Network.clearBrowserCache'); await cdp.detach();
  await page.setViewportSize({ width: 1280, height: 720 });
  await page.goto(ORIGIN + '/version.json');
  const v = JSON.parse(await page.evaluate(() => document.body.innerText));
  const beforeLoad = await read();
  await page.goto(ORIGIN + '/');
  await page.waitForFunction(() => getComputedStyle(document.querySelector('#loading')).display === 'none', null, { timeout: 120000 });
  await page.waitForTimeout(3000);
  const afterLoad = await read();
  await page.screenshot({ path: SHOT + v.buildName + '_loaded.png' });
  await page.mouse.click(640, 300); await page.waitForTimeout(500);
  await page.keyboard.press('3'); await page.waitForTimeout(600); await page.keyboard.press('1'); await page.waitForTimeout(5000);
  const afterWrite = await read();
  await page.screenshot({ path: SHOT + v.buildName + '_after_write.png' });
  return { build: v.buildName, milestone: v.milestone, beforeLoad, afterLoad, afterWrite, logs, errors };
}
