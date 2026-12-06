// Lifetopia World - M3.8-B revision: farm poses face the worked plot, from four sides, real keyboard input
// (Playwright MCP: browser_run_code_unsafe, filename). Serve a LOCAL build on 8765 first.
// Fresh save, 1280x720, speed 4 u/s, farm plots at x -12/-11/-10, y -1.5/-2.5, spawn (0,-2).
//   A. right of plot (-10,-2.5): hoe, seeds, watering can -> poses face LEFT;
//   B. above plot (-11,-1.5): hoe -> DOWN;   C. below plot (-11,-2.5): hoe -> UP;   D. left of plot (-12,-2.5): hoe -> RIGHT.
// Screenshots mid-pose (contact frame); pass = each E changed the save exactly once (tilled +1 per hoe,
// seeds -1 for planting), 0 console errors. Direction is checked on the screenshots.
async (page) => {
  const ORIGIN = 'http://127.0.0.1:8765';
  const SHOTS = 'Documentation/Progress/M3-08-B-screenshots-local/revision/';
  const ctx = await page.context().browser().newContext({ viewport: { width: 1280, height: 720 } });
  const p = await ctx.newPage();
  const errors = [];
  p.on('console', m => { if (m.type() === 'error') errors.push(m.text().slice(0, 200)); });
  p.on('pageerror', e => errors.push('pageerror: ' + String(e).slice(0, 200)));
  const hold = async (key, ms) => { await p.keyboard.down(key); await p.waitForTimeout(ms); await p.keyboard.up(key); await p.waitForTimeout(200); };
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
  const seeds = b => ((b && b.profile && b.profile.inventory) || []).filter(s => s.itemId === 'seed_tropical').reduce((a, s) => a + s.quantity, 0);
  const act = async (slot, name) => {
    await p.keyboard.press(String(slot)); await p.waitForTimeout(250);
    await p.keyboard.press('e'); await p.waitForTimeout(210); // contact frame of a 10 fps pose
    await p.screenshot({ path: SHOTS + 'e2e_farm_' + name + '.png' });
    await p.waitForTimeout(600);
  };

  await p.goto(ORIGIN + '/');
  await p.waitForFunction(() => getComputedStyle(document.querySelector('#loading')).display === 'none', null, { timeout: 120000 });
  await p.waitForTimeout(2500);
  await p.mouse.click(640, 300);
  const r = { start: null };
  await p.waitForTimeout(5500);
  let b = await body(); r.start = { tilled: tilled(b), seeds: seeds(b) };

  // A. right of plot (-10,-2.5): spawn (0,-2) -> (-9.4,-2)
  await hold('a', 2350);
  await act(1, 'A_hoe_left');
  await act(4, 'A_plant_left');
  await act(2, 'A_water_left');
  // B. above plot (-11,-1.5): up 1.4, left 1.6
  await hold('w', 350); await hold('a', 400);
  await act(1, 'B_hoe_down');
  // C. below plot (-11,-2.5): right, down 2.9, left back
  await hold('d', 450); await hold('s', 900); await hold('a', 450);
  await act(1, 'C_hoe_up');
  // D. left of plot (-12,-2.5): left 1.9 more
  await hold('w', 120); await hold('a', 475);
  await act(1, 'D_hoe_right');
  await p.waitForTimeout(5500);
  b = await body(); r.end = { tilled: tilled(b), seeds: seeds(b) };
  await ctx.close();
  r.errors = errors;
  r.pass = r.end.tilled === r.start.tilled + 4 && r.end.seeds === r.start.seeds - 1 && errors.length === 0;
  return r;
}
