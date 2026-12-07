// Lifetopia World - M3.8-C: gapless loop check (Playwright MCP: browser_run_code_unsafe, filename).
// Serve a LOCAL build on 8765 first. Records every AudioBufferSourceNode start(when, offset) / stop(when) of
// the long loops (buffers > 20 s) and waits past one ambience hand-over (48 s). Expected per loop track:
// offset = skipped AAC priming (~0.0102 s), loop = false, next start == previous stop (same audio-clock time),
// spacing == one authored loop length (48.000 s ambience). Also measures, with an AnalyserNode on the output,
// whether the output level drops to near-silence around the hand-over.
async (page) => {
  const ctx = await page.context().browser().newContext({ viewport: { width: 1280, height: 720 } });
  await ctx.addInitScript(() => {
    window.__ev = []; window.__ctx = null; window.__minRms = [];
    const A = window.AudioContext;
    function W(...a) { const c = new A(...a); window.__ctx = c; return c; }
    W.prototype = A.prototype; window.AudioContext = W; window.webkitAudioContext = W;
    const st = AudioBufferSourceNode.prototype.start, sp = AudioBufferSourceNode.prototype.stop;
    let id = 0;
    AudioBufferSourceNode.prototype.start = function (when, offset, dur) {
      if (this.buffer && this.buffer.duration > 20) {
        this.__id = ++id;
        window.__ev.push({ t: 'start', id: this.__id, buf: +this.buffer.duration.toFixed(4), when: +(when || 0).toFixed(4), offset: +(offset || 0).toFixed(4), loop: this.loop, now: +this.context.currentTime.toFixed(4) });
      }
      return st.apply(this, arguments);
    };
    AudioBufferSourceNode.prototype.stop = function (when) {
      if (this.__id) window.__ev.push({ t: 'stop', id: this.__id, when: +(when || 0).toFixed(4), now: +this.context.currentTime.toFixed(4) });
      return sp.apply(this, arguments);
    };
    // Output level: tap whatever connects to the destination.
    const conn = AudioNode.prototype.connect;
    AudioNode.prototype.connect = function (dest, ...rest) {
      if (dest instanceof AudioDestinationNode && !dest.__tap) {
        const c = dest.context, an = c.createAnalyser(); an.fftSize = 512; dest.__tap = an; dest.__an = an;
        const buf = new Float32Array(512);
        setInterval(() => { an.getFloatTimeDomainData(buf); let s = 0; for (const v of buf) s += v * v; window.__minRms.push([+c.currentTime.toFixed(3), Math.sqrt(s / 512)]); }, 5);
      }
      if (dest instanceof AudioDestinationNode) conn.call(this, dest.__an);
      return conn.call(this, dest, ...rest);
    };
  });
  const p = await ctx.newPage();
  await p.goto('http://127.0.0.1:8765/');
  await p.waitForFunction(() => getComputedStyle(document.querySelector('#loading')).display === 'none', null, { timeout: 120000 });
  await p.waitForTimeout(3000);
  await p.mouse.click(640, 360);
  await p.waitForTimeout(53000); // past the first ambience hand-over (48 s after start)
  const r = await p.evaluate(() => {
    const ev = window.__ev;
    const starts = ev.filter(e => e.t === 'start');
    // level around each hand-over: lowest RMS within +-60 ms vs median level
    const lv = window.__minRms; const med = lv.map(x => x[1]).sort((a, b) => a - b)[Math.floor(lv.length / 2)];
    const handovers = starts.filter(s => s.when > s.now + 1).map(s => {
      const near = lv.filter(x => Math.abs(x[0] - s.when) < 0.06).map(x => x[1]);
      return { when: s.when, minRmsNear: near.length ? +Math.min(...near).toFixed(4) : null, samples: near.length };
    });
    return { starts, stops: ev.filter(e => e.t === 'stop'), medianRms: +med.toFixed(4), handovers };
  });
  await ctx.close();
  return r;
}
