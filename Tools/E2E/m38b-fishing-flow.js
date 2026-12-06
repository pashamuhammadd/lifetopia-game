// Lifetopia World - M3.8-B revision: side-facing fishing through real keyboard input (Playwright MCP: browser_run_code_unsafe, filename).
// Serve a LOCAL build first: python -I Tools/Web/serve_build.py Builds/Web/<BuildName> 8765
// New isolated context (fresh save), 1280x720. Walk from spawn down the dock, select the rod (3), then:
//   1. cast (E) -> wait -> cancel (Esc): no line/bobber left, the attempt closes;
//   2. cast -> wait for the bite -> press E when the marker is inside the green zone -> catch (+1 Reef Fish);
//   3. cast -> let the timing window run out -> fail ("Too late").
// The marker is read from screenshots of the timing bar (decoded in the page, no extra packages).
// Pass = exactly one fish added to the save after the catch, none after cancel / fail, 0 console errors.
async (page) => {
  const ORIGIN = 'http://127.0.0.1:8765';
  const SHOTS = 'Documentation/Progress/M3-08-B-screenshots-local/revision/';
  const BAR = { x: 410, y: 618, width: 460, height: 36 }; // timing bar of the fishing panel at 1280x720
  const ctx = await page.context().browser().newContext({ viewport: { width: 1280, height: 720 } });
  const p = await ctx.newPage();
  const errors = [], logs = [];
  p.on('console', m => { const t = m.text(); if (m.type() === 'error') errors.push(t.slice(0, 200)); if (t.includes('[Lifetopia]')) logs.push(t.trim().slice(0, 160)); });
  p.on('pageerror', e => errors.push('pageerror: ' + String(e).slice(0, 200)));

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
  // Reef fish in the saved inventory (profile.inventory = [{itemId, quantity}]).
  const fishCount = b => ((b && b.profile && b.profile.inventory) || []).filter(s => s.itemId === 'fish_reef').reduce((a, s) => a + s.quantity, 0);
  const readBar = async () => {
    const b64 = (await p.screenshot({ clip: BAR })).toString('base64');
    return p.evaluate(async (src) => {
      const img = await createImageBitmap(await (await fetch('data:image/png;base64,' + src)).blob());
      const c = new OffscreenCanvas(img.width, img.height); const g = c.getContext('2d'); g.drawImage(img, 0, 0);
      const d = g.getImageData(0, 0, img.width, img.height).data;
      let gMin = 1e9, gMax = -1, best = -1, bestDark = 0;
      for (let x = 0; x < img.width; x++) {
        let dark = 0, green = 0;
        for (let y = 4; y < img.height - 4; y++) {
          const i = (y * img.width + x) * 4, r = d[i], gg = d[i + 1], b = d[i + 2];
          if (r + gg + b < 240) dark++;
          if (gg > r + 25 && gg > b + 25 && gg > 120) green++;
        }
        if (green > 6) { gMin = Math.min(gMin, x); gMax = Math.max(gMax, x); }
        if (dark > bestDark) { bestDark = dark; best = x; }
      }
      return { marker: bestDark >= 12 ? best : -1, gMin, gMax };
    }, b64);
  };
  const waitTiming = async (ms) => { // marker leaves the left edge once the bite starts the timing window
    const t0 = Date.now(); let first = null;
    while (Date.now() - t0 < ms) { const r = await readBar(); if (r.marker < 0) continue; if (first === null) first = r.marker; if (r.marker > first + 8) return r; }
    return null;
  };

  await p.goto(ORIGIN + '/');
  await p.waitForFunction(() => getComputedStyle(document.querySelector('#loading')).display === 'none', null, { timeout: 120000 });
  await p.waitForTimeout(2500);
  await p.mouse.click(640, 300);
  await p.keyboard.down('s'); await p.waitForTimeout(2400); await p.keyboard.up('s'); // spawn (0,-2) -> dock end
  await p.waitForTimeout(300);
  await p.keyboard.press('3'); await p.waitForTimeout(300);
  await p.waitForTimeout(5500);
  const start = fishCount(await body());
  const result = { start };

  // 1. cancel
  await p.keyboard.press('e'); await p.waitForTimeout(800);
  await p.keyboard.press('Escape'); await p.waitForTimeout(300);
  await p.screenshot({ path: SHOTS + 'e2e_1_cancel.png' });
  await p.waitForTimeout(800);

  // 2. catch
  let caught = false;
  for (let attempt = 0; attempt < 3 && !caught; attempt++) {
    await p.keyboard.press('e'); await p.waitForTimeout(120);
    await p.screenshot({ path: SHOTS + 'e2e_2_cast.png' });
    await p.waitForTimeout(500);
    await p.screenshot({ path: SHOTS + 'e2e_2_wait.png' });
    const t = await waitTiming(15000);
    if (!t) { result.noBite = (result.noBite || 0) + 1; await p.keyboard.press('Escape'); await p.waitForTimeout(800); continue; }
    await p.screenshot({ path: SHOTS + 'e2e_2_reel.png' });
    let prev = t.marker, pressed = false; const t0 = Date.now();
    while (!pressed && Date.now() - t0 < 7500) {
      const r = await readBar(); if (r.marker < 0) continue;
      const v = r.marker - prev; prev = r.marker;
      const next = r.marker + v; // where it will be after one more read
      if (r.marker > r.gMin + 4 && r.marker < r.gMax - 4 && next > r.gMin + 2 && next < r.gMax - 2) { await p.keyboard.press('e'); pressed = true; }
    }
    await p.waitForTimeout(200);
    await p.screenshot({ path: SHOTS + 'e2e_2_result_' + attempt + '.png' });
    result['attempt' + attempt] = pressed ? 'pressed' : 'no window';
    await p.waitForTimeout(5500); // auto-save
    const n = fishCount(await body());
    caught = n === start + 1;
    result['fishAfterAttempt' + attempt] = n;
    await p.keyboard.press('Escape'); await p.waitForTimeout(800);
  }
  result.caught = caught;
  const afterCatch = fishCount(await body());

  // 3. fail: let the window run out
  await p.keyboard.press('e'); await p.waitForTimeout(400);
  const t = await waitTiming(15000);
  if (t) { await p.waitForTimeout(8800); await p.screenshot({ path: SHOTS + 'e2e_3_fail.png' }); }
  result.failWindow = !!t;
  await p.keyboard.press('Escape'); await p.waitForTimeout(6000);
  const afterFail = fishCount(await body());
  await p.screenshot({ path: SHOTS + 'e2e_4_after.png' });
  await ctx.close();

  result.afterCatch = afterCatch; result.afterFail = afterFail;
  result.pass = caught && afterCatch === start + 1 && afterFail === afterCatch && errors.length === 0;
  result.errors = errors; result.logs = logs.slice(-8);
  return result;
}
