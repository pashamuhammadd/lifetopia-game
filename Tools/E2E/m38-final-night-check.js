// Lifetopia World - M3.8 Final QA: day -> night music change, step 2 of 2 (Playwright MCP: browser_run_code_unsafe,
// filename). Run m38-final-night-start.js first and wait until the game clock is past 19:00 (~11-12 minutes).
// Returns every music/ambience cue with the second it happened, a screenshot of the HUD clock, the saved clock
// and console errors. Pass = a Night music cue (and night insects ambience) after the day music, 0 errors.
async (page) => {
  const s = page.__lifetopiaNight;
  if (!s) return { error: 'run m38-final-night-start.js first' };
  await s.p.screenshot({ path: 'Documentation/Progress/M3-08-final-qa-screenshots-local/night_hud.png' });
  const clock = await s.p.evaluate(async () => {
    const db = await new Promise((res, rej) => { const r = indexedDB.open('/idbfs'); r.onsuccess = () => res(r.result); r.onerror = () => rej(r.error); });
    const st = db.transaction('FILE_DATA', 'readonly').objectStore('FILE_DATA');
    const recs = await new Promise(res => { const acc = []; st.openCursor().onsuccess = e => { const c = e.target.result; if (!c) return res(acc); acc.push({ key: c.key, v: c.value }); c.continue(); }; });
    const pp = recs.find(r => r.key.endsWith('/PlayerPrefs')); const text = new TextDecoder('utf-8').decode(new Uint8Array(pp.v.contents));
    const env = /\{"format":"lifetopia-save-1","checksum":"[0-9a-f]+","body":"(?:[^"\\]|\\.)*"\}/g; env.lastIndex = text.indexOf('lifetopia.save.main');
    const b = JSON.parse(JSON.parse(env.exec(text)[0]).body); return b.clock;
  });
  const music = s.cues.filter(c => !c.cue.startsWith('sfx'));
  const night = music.some(c => /night/i.test(c.cue) && /bgm|music/i.test(c.cue));
  const out = { elapsedSeconds: Math.round((Date.now() - s.started) / 1000), clock, music, nightMusic: night, errors: s.errors };
  await s.ctx.close(); delete page.__lifetopiaNight;
  return out;
}
