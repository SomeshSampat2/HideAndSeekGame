import { chromium } from 'playwright';
const browser = await chromium.launch({ channel: 'chrome', headless: true });
const page = await browser.newPage({ viewport: { width: 1440, height: 810 } });
page.setDefaultTimeout(90000);
const errors = [];
page.on('console', m => { if (m.type() === 'error') errors.push(m.text()); });
page.on('pageerror', e => errors.push(String(e)));
await page.goto('http://localhost:5173/?debug=1', { waitUntil: 'networkidle' });
await page.waitForFunction(() => window.__gameReady === true, { timeout: 120000 });
await page.waitForTimeout(1000);
await page.click('#btn-settings');
await page.waitForTimeout(400);
await page.screenshot({ path: 'shots/50-graphics-panel.png' });

const read = () => page.evaluate(() => ({ graphics: window.__game.graphics, shadow: window.__game.debug.mansion.shadowSetting, quality: window.__game.debug.renderer.quality }));

await page.selectOption('#set-quality', 'low');
await page.waitForTimeout(900);
console.log('low', await read());
await page.screenshot({ path: 'shots/51-graphics-low.png' });

await page.selectOption('#set-quality', 'high');
await page.waitForTimeout(900);
console.log('high', await read());

await page.selectOption('#set-shadows', 'off');
await page.waitForTimeout(600);
console.log('shadows off', await read());

await page.uncheck('#set-ssao');
await page.waitForTimeout(600);
console.log('ssao off', await read());

await page.evaluate(() => {
  const el = document.getElementById('set-scale');
  el.value = '60';
  el.dispatchEvent(new Event('input', { bubbles: true }));
});
await page.waitForTimeout(600);
console.log('scale 60', await read());

await page.evaluate(() => window.__game.startRound());
await page.waitForTimeout(1800);
await page.waitForTimeout(1500);
console.log('fps low/custom', await page.evaluate(() => window.__game.fps));
await page.screenshot({ path: 'shots/52-graphics-ingame-low.png' });
console.log('errors', errors);
await browser.close();
