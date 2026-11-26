import { chromium } from 'playwright';
const browser = await chromium.launch({ channel: 'chrome', headless: true });
const page = await browser.newPage({ viewport: { width: 1440, height: 810 } });
page.setDefaultTimeout(90000);
await page.goto('http://localhost:5173/?debug=1', { waitUntil: 'networkidle' });
await page.waitForFunction(() => window.__gameReady === true, { timeout: 120000 });
await page.evaluate(() => window.__game.startRound());
await page.waitForTimeout(1500);
await page.evaluate(() => window.__game.skipToHunt());
await page.waitForTimeout(3600);
await page.evaluate(() => {
  const g = window.__game;
  g.teleport(0, 1.4);
  g.setPose('stand');
  g.debug.player.yaw = Math.PI;
  g.debug.player.resetCamera();
});
for (let i = 0; i < 8; i++) {
  await page.waitForTimeout(1000);
  const d = await page.evaluate(() => ({ state: window.__game.state, sus: +window.__game.debug.seeker.suspicion.toFixed(2), sstate: window.__game.debug.seeker.state, dist: +window.__game.debug.seeker.distanceToPlayer.toFixed(2) }));
  console.log(i, d);
  if (d.state !== 'hunt') break;
}
await page.screenshot({ path: 'shots/36-detected.png' });
await browser.close();
