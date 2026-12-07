// Lifetopia World - SAVE-4 helper (Playwright MCP: browser_run_code_unsafe, filename). Reads the main and backup
// save envelopes of the CURRENT test page (origin http://127.0.0.1:8765 only) without changing them.
async (page) => {
  return page.evaluate(async () => {
    const db = await new Promise((res, rej) => { const r = indexedDB.open('/idbfs'); r.onsuccess = () => res(r.result); r.onerror = () => rej(r.error); });
    if (!db.objectStoreNames.contains('FILE_DATA')) return null;
    const st = db.transaction('FILE_DATA', 'readonly').objectStore('FILE_DATA');
    const recs = await new Promise(res => { const acc = []; st.openCursor().onsuccess = e => { const c = e.target.result; if (!c) return res(acc); acc.push({ key: c.key, v: c.value }); c.continue(); }; });
    const pp = recs.find(r => r.key.endsWith('/PlayerPrefs'));
    const text = pp ? new TextDecoder('utf-8').decode(new Uint8Array(pp.v.contents)) : '';
    const env = /\{"format":"lifetopia-save-1","checksum":"[0-9a-f]+","body":"(?:[^"\\]|\\.)*"\}/g;
    const pick = k => { const at = text.indexOf(k); if (at < 0) return null; env.lastIndex = at; const m = env.exec(text); return m ? m[0] : null; };
    const main = pick('lifetopia.save.main'), backup = pick('lifetopia.save.backup');
    let body = null; try { body = JSON.parse(JSON.parse(main).body); } catch (e) { }
    return { checksum: main && JSON.parse(main).checksum, backupChecksum: backup && JSON.parse(backup).checksum, body, envelope: main };
  });
}
