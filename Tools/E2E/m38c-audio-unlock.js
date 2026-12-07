// Lifetopia World - M3.8-C: audio unlock, music/ambience start, decoded loop seams (Playwright MCP:
// browser_run_code_unsafe, filename). Serve a LOCAL build on 8765 first. Desktop Chromium 1280x720.
// Web Audio is instrumented before the game loads: AudioContext state, every decoded buffer (duration, leading
// near-silence, seam jump last->first sample) and the number of buffer sources started/stopped.
// Chromium in automation may allow autoplay; the check that matters is that the GAME starts nothing before
// the first input (no source started), whatever the context state is.
async (page) => {
  const SHOTS = 'Documentation/Progress/M3-08-C-screenshots-local/';
  const ctx = await page.context().browser().newContext({ viewport: { width: 1280, height: 720 } });
  await ctx.addInitScript(() => {
    const A = window.AudioContext || window.webkitAudioContext;
    window.__au = { contexts: [], decoded: [], started: 0, stopped: 0, live: 0 };
    const Orig = A;
    function Wrapped(...a) { const c = new Orig(...a); window.__au.contexts.push(c); return c; }
    Wrapped.prototype = Orig.prototype;
    window.AudioContext = Wrapped; window.webkitAudioContext = Wrapped;
    const dec = Orig.prototype.decodeAudioData;
    Orig.prototype.decodeAudioData = function (buf, ok, err) {
      const done = b => {
        try {
          const ch = b.getChannelData(0), n = ch.length;
          let lead = 0; while (lead < n && Math.abs(ch[lead]) < 1e-4) lead++;
          let peak = 0; for (let i = 0; i < n; i += 7) peak = Math.max(peak, Math.abs(ch[i]));
          let seam = 0; for (let c = 0; c < b.numberOfChannels; c++) { const d = b.getChannelData(c); seam = Math.max(seam, Math.abs(d[n - 1] - d[0])); }
          // typical sample-to-sample step inside the clip, to judge the seam jump against
          let step = 0, k = 0; for (let i = 1000; i < n; i += 97) { step += Math.abs(ch[i] - ch[i - 1]); k++; }
          window.__au.decoded.push({ dur: +b.duration.toFixed(3), ch: b.numberOfChannels, rate: b.sampleRate, lead, peak: +peak.toFixed(3), seam: +seam.toFixed(4), meanStep: +(step / Math.max(1, k)).toFixed(4) });
        } catch (e) { }
        return b;
      };
      const p = dec.call(this, buf, b => { done(b); ok && ok(b); }, err);
      return p && p.then ? p.then(done) : p;
    };
    const st = AudioBufferSourceNode.prototype.start, sp = AudioBufferSourceNode.prototype.stop;
    AudioBufferSourceNode.prototype.start = function (...a) {
      window.__au.started++; window.__au.live++;
      this.addEventListener('ended', () => { window.__au.live--; }, { once: true });
      return st.apply(this, a);
    };
    AudioBufferSourceNode.prototype.stop = function (...a) { window.__au.stopped++; return sp.apply(this, a); };
  });
  const p = await ctx.newPage();
  const errors = [], audioLog = [];
  p.on('console', m => { const t = m.text(); if (m.type() === 'error') errors.push(t.slice(0, 200)); if (t.includes('[Lifetopia][audio]')) audioLog.push(t.replace(/.*\[Lifetopia\]\[audio\] /, '')); });
  p.on('pageerror', e => errors.push(String(e).slice(0, 200)));
  await p.goto('http://127.0.0.1:8765/?audiodebug=1');
  await p.waitForFunction(() => getComputedStyle(document.querySelector('#loading')).display === 'none', null, { timeout: 120000 });
  await p.waitForTimeout(4000);
  const au = () => p.evaluate(() => ({ states: window.__au.contexts.map(c => c.state), started: window.__au.started, live: window.__au.live, decoded: window.__au.decoded.length }));
  const r = { beforeGesture: await au(), cuesBeforeGesture: audioLog.length };
  await p.mouse.click(640, 360); // first gesture (also focuses the canvas)
  await p.waitForTimeout(3000);
  r.afterGesture = await au();
  r.cuesAfterGesture = audioLog.slice();
  await p.screenshot({ path: SHOTS + 'audio_01_after_first_click.png' });
  // walk a little (footsteps), then idle
  await p.keyboard.down('ArrowLeft'); await p.waitForTimeout(1500); await p.keyboard.up('ArrowLeft');
  await p.waitForTimeout(500);
  r.steps = audioLog.filter(l => l.startsWith('sfx Step')).length;
  r.liveAfterWalk = (await au()).live;
  r.loops = await p.evaluate(() => window.__au.decoded.filter(d => d.dur > 20));
  r.errors = errors;
  await ctx.close();
  return r;
}
