import { chromium } from 'playwright';
const browser = await chromium.launch({ channel: 'chrome', headless: true });
const page = await browser.newPage({ viewport: { width: 1280, height: 720 } });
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
for (let i = 0; i < 12; i++) {
  await page.waitForTimeout(500);
  const d = await page.evaluate(() => {
    const s = window.__game.debug.seeker;
    return {
      p: [s.position.x.toFixed(2), s.position.z.toFixed(2)],
      st: s.state,
      sus: +s.suspicion.toFixed(2),
      lk: [s.lastKnown.x.toFixed(2), s.lastKnown.z.toFixed(2)],
      path: s.path.map(q => [q.x.toFixed(1), q.z.toFixed(1)]),
      pi: s.pathIndex,
      wait: +s.waitTimer.toFixed(2),
      player: [window.__game.debug.player.position.x.toFixed(2), window.__game.debug.player.position.z.toFixed(2)],
    };
  });
  console.log(i, JSON.stringify(d));
}
await browser.close();
