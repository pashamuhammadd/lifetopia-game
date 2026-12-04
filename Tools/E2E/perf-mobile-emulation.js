// Lifetopia World - EMULATED mobile load probe (Playwright MCP: browser_run_code_unsafe, filename).
// NOT a phone measurement: desktop Chromium with a landscape phone viewport (844x390, DPR 3, touch),
// CPU throttled 4x and network throttled to ~4 Mbit/s down / 3 Mbit/s up, 60 ms latency (CDP emulation).
// Useful to compare two builds with each other (download size / startup work), never to claim phone FPS.
// Serve the build first: python -I Tools/Web/serve_build.py Builds/Web/<BuildName> 8765
async (page) => {
  const URL = 'http://127.0.0.1:8765/';
  const RUNS = 2;
  const browser = page.context().browser();
  const results = [];
  for (let run = 1; run <= RUNS; run++) {
    const ctx = await browser.newContext({ viewport: { width: 844, height: 390 }, deviceScaleFactor: 3, hasTouch: true, isMobile: true });
    const p = await ctx.newPage();
    const cdp = await ctx.newCDPSession(p);
    await cdp.send('Network.enable');
    await cdp.send('Network.emulateNetworkConditions', { offline: false, latency: 60, downloadThroughput: 4e6 / 8, uploadThroughput: 3e6 / 8 });
    await cdp.send('Emulation.setCPUThrottlingRate', { rate: 4 });
    const errors = [];
    p.on('console', m => { if (m.type() === 'error') errors.push(m.text().slice(0, 200)); });
    p.on('pageerror', e => errors.push('pageerror: ' + String(e).slice(0, 200)));
    const t0 = Date.now();
    await p.goto(URL, { waitUntil: 'load', timeout: 180000 });
    await p.waitForFunction(() => {
      const l = document.querySelector('#loading');
      return l && getComputedStyle(l).display === 'none';
    }, null, { timeout: 240000, polling: 100 });
    const loadMs = Date.now() - t0;
    await p.waitForTimeout(3000);
    const fps = await p.evaluate(() => new Promise(res => {
      let n = 0; const start = performance.now();
      function f(now) { n++; if (now - start < 6000) requestAnimationFrame(f); else res(+(n * 1000 / (now - start)).toFixed(1)); }
      requestAnimationFrame(f);
    }));
    results.push({ run, loadMs, emulatedIdleFps: fps, errors });
    await ctx.close();
  }
  return { note: 'EMULATION ONLY (CPU 4x, ~4 Mbit/s, 844x390 DPR3) - not a real phone', runs: results };
}
