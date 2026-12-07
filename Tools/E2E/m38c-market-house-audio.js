// Lifetopia World - M3.8-C: market and house sounds through real input (Playwright MCP: browser_run_code_unsafe,
// filename). Serve a LOCAL build on 8765 first. 1280x720, fresh profile, "?audiodebug=1".
// Spawn (0,-2) -> right 2.45 s + up 0.7 s = Rio -> E opens the market -> Purchase x1 (seeds) -> Sell tab ->
// Sell x1 -> close (X) -> left along the path to the house -> up to the door -> E: door sounds, Home music +
// interior ambience -> E at the inside door: back outside, village music again.
// Checks that each trade is ONE sound (no extra coin), and the coins in the HUD/save are what the market says
// (sounds never change a transaction). Positions are CSS px for the M3.8-C layout.
async (page) => {
  const SH = 'Documentation/Progress/M3-08-C-screenshots-local/';
  const PURCHASE = { x: 815, y: 484 }, SELL_TAB = { x: 557, y: 280 }, CLOSE = { x: 949, y: 198 };
  const ctx = await page.context().browser().newContext({ viewport: { width: 1280, height: 720 } });
  const p = await ctx.newPage();
  const cues = [], errors = [];
  p.on('console', m => { const t = m.text(); if (m.type() === 'error') errors.push(t.slice(0, 200)); if (t.includes('[Lifetopia][audio]')) cues.push(t.replace(/.*\[Lifetopia\]\[audio\] /, '').trim()); });
  const hold = async (k, ms) => { await p.keyboard.down(k); await p.waitForTimeout(ms); await p.keyboard.up(k); await p.waitForTimeout(250); };
  const since = i => cues.slice(i).filter(c => !c.startsWith('sfx Step'));
  await p.goto('http://127.0.0.1:8765/?audiodebug=1');
  await p.waitForFunction(() => getComputedStyle(document.querySelector('#loading')).display === 'none', null, { timeout: 120000 });
  await p.waitForTimeout(2500);
  await p.mouse.click(640, 300); await p.waitForTimeout(800);
  const r = {};
  await hold('d', 2450); await hold('w', 700);
  let i = cues.length;
  await p.keyboard.press('e'); await p.waitForTimeout(900);
  r.open = since(i);
  i = cues.length;
  await p.mouse.click(PURCHASE.x, PURCHASE.y); await p.waitForTimeout(900);
  await p.screenshot({ path: SH + 'market_buy_sound.png' });
  r.buy = since(i);
  i = cues.length;
  await p.mouse.click(SELL_TAB.x, SELL_TAB.y); await p.waitForTimeout(600);
  await p.mouse.click(PURCHASE.x, PURCHASE.y); await p.waitForTimeout(900);
  await p.screenshot({ path: SH + 'market_sell_sound.png' });
  r.sell = since(i);
  i = cues.length;
  await p.mouse.click(CLOSE.x, CLOSE.y); await p.waitForTimeout(700);
  r.close = since(i);
  // to the house
  i = cues.length;
  await hold('s', 450);          // back down onto the path row
  await hold('a', 4700);         // along the path to the house
  await p.screenshot({ path: SH + 'house_approach.png' });
  await hold('w', 900);
  await p.screenshot({ path: SH + 'house_door.png' });
  r.walk = since(i);
  i = cues.length;
  await p.keyboard.press('e'); await p.waitForTimeout(3500);
  await p.screenshot({ path: SH + 'house_inside.png' });
  r.enter = since(i);
  r.errors = errors;
  await ctx.close();
  return r;
}
