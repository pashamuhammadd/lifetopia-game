// Lifetopia World - M3.8-B action poses through real keyboard input (Playwright MCP: browser_run_code_unsafe, filename).
// Serve a LOCAL build first: python -I Tools/Web/serve_build.py Builds/Web/<BuildName> 8765
// New isolated context on the test origin only (fresh save). Steps (1280x720, camera 6.05, speed 4 u/s):
// 1. walk left from spawn to the farm, select the hoe (1), press E -> screenshot mid-pose;
// 2. wait for the auto-save and check exactly one plot is tilled (the pose never repeats the action);
// 3. walk to Maya near the Welcome board, press E -> screenshot of the dialogue; E x3 closes it.
// Screenshots go to SHOTS (local, git-excluded). Pass = tilled plot saved, 0 console errors.
async (page) => {
  const ORIGIN = 'http://127.0.0.1:8765';
  const SHOTS = 'Documentation/Progress/M3-08-B-screenshots-local/browser/';
  const ctx = await page.context().browser().newContext({ viewport: { width: 1280, height: 720 } });
  const p = await ctx.newPage();
  const errors = [], logs = [];
  p.on('console', m => { const t = m.text(); if (m.type() === 'error') errors.push(t.slice(0, 200)); if (t.includes('[Lifetopia]')) logs.push(t.trim().slice(0, 160)); });
  p.on('pageerror', e => errors.push('pageerror: ' + String(e).slice(0, 200)));
  const hold = async (key, ms) => { await p.keyboard.down(key); await p.waitForTimeout(ms); await p.keyboard.up(key); await p.waitForTimeout(250); };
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
  const tilledCount = b => { const s = JSON.stringify(b && b.farm || {}); return (s.match(/"tilled":true/g) || []).length; };

  await p.goto(ORIGIN + '/');
  await p.waitForFunction(() => getComputedStyle(document.querySelector('#loading')).display === 'none', null, { timeout: 120000 });
  await p.waitForTimeout(2500);
  await p.mouse.click(640, 300);
  const start = await body();

  // 1. farm: spawn (0,-2) -> about (-9.2,-2)
  await hold('a', 2350);
  await p.keyboard.press('1'); await p.waitForTimeout(300);
  await p.keyboard.press('e'); await p.waitForTimeout(170);
  await p.screenshot({ path: SHOTS + '01_till_pose.png' });
  await p.waitForTimeout(800);
  await p.screenshot({ path: SHOTS + '02_after_till_idle.png' });
  await p.keyboard.press('e'); await p.waitForTimeout(200); // already tilled with the hoe: nothing to do, no pose
  await p.waitForTimeout(5000);
  const afterTill = await body();

  // 3. Maya: back right to about (3.2,-2), then up to about (3.2,-0.3)
  await hold('d', 3150);
  await hold('w', 380);
  await p.keyboard.press('e'); await p.waitForTimeout(600);
  await p.screenshot({ path: SHOTS + '03_maya_dialogue.png' });
  for (let i = 0; i < 3; i++) { await p.keyboard.press('e'); await p.waitForTimeout(400); }
  await p.screenshot({ path: SHOTS + '04_after_dialogue.png' });
  await ctx.close();

  const pass = !!afterTill && tilledCount(start) === 0 && tilledCount(afterTill) === 1 && errors.length === 0;
  return { pass, tilledBefore: tilledCount(start), tilledAfter: tilledCount(afterTill), farmKeys: afterTill && afterTill.farm ? Object.keys(afterTill.farm) : null, errors, logs: logs.slice(-8) };
}
