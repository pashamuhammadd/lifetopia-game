// Lifetopia World - repeatable browser performance probe (Playwright MCP: browser_run_code_unsafe, filename).
// Serve the build first:  python -I Tools/Web/serve_build.py Builds/Web/<BuildName> 8765
// Every run uses a NEW isolated browser context (empty cache, empty IndexedDB), so no real player save
// is read or written. Measures: cold load time (navigation -> loading screen hidden), transferred bytes,
// WebGL renderer, requestAnimationFrame FPS while idle and while walking, console errors.
// Desktop numbers only describe this machine/browser; they are not phone measurements.
// Before running, leave the Playwright default page on about:blank: a game still running in another tab
// shares the GPU and lowered the result to ~47 FPS / ~3.9 s load in one M3.8-D run.
async (page) => {
  const URL = 'http://127.0.0.1:8765/';
  const RUNS = 3;
  const browser = page.context().browser();
  const results = [];
  for (let run = 1; run <= RUNS; run++) {
    const ctx = await browser.newContext({ viewport: { width: 1280, height: 720 } });
    const p = await ctx.newPage();
    const errors = [];
    const lifetopiaLogs = [];
    p.on('console', m => {
      const t = m.text();
      if (m.type() === 'error') errors.push(t.slice(0, 200));
      if (t.includes('[Lifetopia]')) lifetopiaLogs.push(t.slice(0, 160));
    });
    p.on('pageerror', e => errors.push('pageerror: ' + String(e).slice(0, 200)));
    const t0 = Date.now();
    await p.goto(URL, { waitUntil: 'load' });
    await p.waitForFunction(() => {
      const l = document.querySelector('#loading');
      return l && getComputedStyle(l).display === 'none';
    }, null, { timeout: 120000, polling: 50 });
    const loadMs = Date.now() - t0;
    const info = await p.evaluate(() => {
      const gl = document.createElement('canvas').getContext('webgl2');
      const dbg = gl && gl.getExtension('WEBGL_debug_renderer_info');
      const res = performance.getEntriesByType('resource').filter(r => r.name.includes('/Build/'));
      return {
        renderer: dbg ? gl.getParameter(dbg.UNMASKED_RENDERER_WEBGL) : 'unknown',
        s3tc: !!(gl && gl.getExtension('WEBGL_compressed_texture_s3tc')),
        astc: !!(gl && gl.getExtension('WEBGL_compressed_texture_astc')),
        etc: !!(gl && gl.getExtension('WEBGL_compressed_texture_etc')),
        buildTransferBytes: res.reduce((a, r) => a + (r.transferSize || 0), 0),
        buildEncodedBytes: res.reduce((a, r) => a + (r.encodedBodySize || 0), 0),
        dpr: window.devicePixelRatio,
      };
    });
    await p.waitForTimeout(3000); // let the first scene settle
    const fpsOver = (ms) => p.evaluate((dur) => new Promise(res => {
      let n = 0, worst = 0, last = performance.now(); const start = last;
      function f(now) { n++; worst = Math.max(worst, now - last); last = now;
        if (now - start < dur) requestAnimationFrame(f); else res({ fps: +(n * 1000 / (now - start)).toFixed(1), worstFrameMs: +worst.toFixed(1) }); }
      requestAnimationFrame(f);
    }), ms);
    const idle = await fpsOver(8000);
    await p.locator('#unity-canvas').click({ position: { x: 640, y: 360 } }).catch(() => {});
    await p.keyboard.down('d');
    const walk = await fpsOver(4000);
    await p.keyboard.up('d');
    results.push({ run, loadMs, ...info, idle, walk, errors, lifetopiaLogs: lifetopiaLogs.slice(0, 6) });
    await ctx.close();
  }
  const med = a => a.slice().sort((x, y) => x - y)[Math.floor(a.length / 2)];
  return {
    url: URL,
    medianLoadMs: med(results.map(r => r.loadMs)),
    medianIdleFps: med(results.map(r => r.idle.fps)),
    medianWalkFps: med(results.map(r => r.walk.fps)),
    totalErrors: results.reduce((a, r) => a + r.errors.length, 0),
    runs: results,
  };
}
