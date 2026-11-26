import { chromium } from 'playwright';

const url = process.env.URL ?? 'http://localhost:5173/?debug=1';
const out = process.env.OUT ?? 'shots';
const browser = await chromium.launch({ channel: 'chrome', headless: true });
const page = await browser.newPage({ viewport: { width: 1440, height: 810 }, deviceScaleFactor: 1 });
page.setDefaultTimeout(90000);
const errors = [];
page.on('console', (msg) => { if (msg.type() === 'error') errors.push(msg.text()); });
page.on('pageerror', (err) => errors.push(String(err)));

await page.goto(url, { waitUntil: 'networkidle' });
await page.waitForFunction(() => window.__gameReady === true, { timeout: 120000 });
await page.waitForTimeout(1400);
await page.screenshot({ path: `${out}/01-menu.png` });
console.log('menu', await page.evaluate(() => window.__game.state));

await page.evaluate(() => window.__game.startRound());
await page.waitForTimeout(2200);
await page.screenshot({ path: `${out}/02-prep.png` });

const goto = async (x, z, yaw, name, wait = 900) => {
  await page.evaluate(([x, z, yaw]) => {
    const g = window.__game;
    g.teleport(x, z);
    g.debug.player.yaw = yaw;
    g.debug.player.resetCamera();
  }, [x, z, yaw]);
  await page.waitForTimeout(wait);
  await page.screenshot({ path: `${out}/${name}.png` });
};

await goto(-11.5, 3.0, 0, '03-hallway');
await goto(12.5, -1.0, Math.PI / 2, '04-parlor');
await goto(-11.5, -16.5, 0, '05-library');
await goto(11.5, -9.5, 0, '06-dining');
await goto(0, -3.2, 0, '07-back-to-ballroom', 600);

await page.evaluate(() => window.__game.setPaintMode(true));
await page.waitForTimeout(900);
await page.screenshot({ path: `${out}/08-paint.png` });
await page.evaluate(() => window.__game.setPaintMode(false));

await page.evaluate(() => window.__game.skipToHunt());
await page.waitForTimeout(3600);
await page.evaluate(() => {
  const g = window.__game;
  g.teleport(0, -1);
  g.debug.player.yaw = Math.PI;
  g.debug.player.resetCamera();
});
await page.waitForTimeout(900);
await page.screenshot({ path: `${out}/09-seeker.png` });

await page.evaluate(() => window.__game.setPose('lie'));
await page.waitForTimeout(700);
await page.screenshot({ path: `${out}/10-lie.png` });

await page.evaluate(() => window.__game.lose());
await page.waitForTimeout(1200);
await page.screenshot({ path: `${out}/11-results.png` });

console.log('state', await page.evaluate(() => ({ state: window.__game.state, stats: window.__game.stats })));
console.log('errors', errors);
await browser.close();
