// Lifetopia World - M3.8 Final QA: responsive HUD screenshots (Playwright MCP: browser_run_code_unsafe, filename).
// Serve a build on 8765 first. One fresh context per viewport (desktop and emulated touch landscape; NOT a phone
// measurement). After the first input, opens the Menu once and takes a screenshot of HUD and Menu.
// Pass = 0 console errors in every viewport; layout (no overlap/clipping) is checked on the screenshots.
async (page) => {
  const D = 'Documentation/Progress/M3-08-final-qa-screenshots-local/';
  const views = [
    { name: 'desktop_1920x1080', viewport: { width: 1920, height: 1080 } },
    { name: 'desktop_1366x768', viewport: { width: 1366, height: 768 } },
    { name: 'desktop_1024x768', viewport: { width: 1024, height: 768 } },
    { name: 'touch_844x390', viewport: { width: 844, height: 390 }, deviceScaleFactor: 2, hasTouch: true, isMobile: true },
    { name: 'touch_667x375', viewport: { width: 667, height: 375 }, deviceScaleFactor: 2, hasTouch: true, isMobile: true },
    { name: 'touch_portrait_390x844', viewport: { width: 390, height: 844 }, deviceScaleFactor: 2, hasTouch: true, isMobile: true },
  ];
  const out = [];
  for (const v of views) {
    const { name, ...opts } = v;
    const ctx = await page.context().browser().newContext(opts);
    const p = await ctx.newPage();
    const errors = [];
    p.on('console', m => { if (m.type() === 'error') errors.push(m.text().slice(0, 200)); });
    p.on('pageerror', e => errors.push(String(e).slice(0, 200)));
    await p.goto('http://127.0.0.1:8765/');
    await p.waitForFunction(() => getComputedStyle(document.querySelector('#loading')).display === 'none', null, { timeout: 120000 });
    await p.waitForTimeout(3000);
    const cx = opts.viewport.width / 2, cy = opts.viewport.height / 3;
    if (opts.hasTouch) await p.touchscreen.tap(cx, cy); else await p.mouse.click(cx, cy);
    await p.waitForTimeout(1200);
    await p.screenshot({ path: D + 'responsive_' + name + '.png' });
    await p.keyboard.press('Escape'); await p.waitForTimeout(700);
    await p.screenshot({ path: D + 'responsive_' + name + '_menu.png' });
    out.push({ name, errors });
    await ctx.close();
  }
  return { views: out, pass: out.every(o => o.errors.length === 0) };
}
