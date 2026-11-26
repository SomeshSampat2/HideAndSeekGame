import { chromium } from 'playwright';

const browser = await chromium.launch({ channel: 'chrome', headless: true });
const page = await browser.newPage({ viewport: { width: 1440, height: 810 }, deviceScaleFactor: 1 });
page.setDefaultTimeout(90000);
const errors = [];
page.on('console', (m) => { if (m.type() === 'error') errors.push(m.text()); });
page.on('pageerror', (e) => errors.push(String(e)));
const shot = async (name) => page.screenshot({ path: `shots/${name}.png` });

await page.goto('http://localhost:5173/?debug=1', { waitUntil: 'networkidle' });
await page.waitForFunction(() => window.__gameReady === true, { timeout: 120000 });
await page.waitForTimeout(1200);

// how-to panel
await page.click('#btn-how');
await page.waitForTimeout(500);
await shot('30-howto');
await page.click('[data-close="how-panel"]');
await page.waitForTimeout(300);

await page.evaluate(() => window.__game.startRound());
await page.waitForTimeout(1800);
console.log('scene', await page.evaluate(() => window.__game.sceneStats));
await page.waitForTimeout(2200);
console.log('fps', await page.evaluate(() => window.__game.fps));

// clean beauty shots
await page.evaluate(() => { window.__game.setUIVisible(false); window.__game.setPhotoCamera(0, 2.3, 3.0, 0, 1.4, 8.6, 55); });
await page.waitForTimeout(500);
await shot('31-foyer-new');
await page.evaluate(() => window.__game.setPhotoCamera(7.2, 3.6, 1.4, -1.5, 1.6, -8.5, 55));
await page.waitForTimeout(500);
await shot('32-ballroom-moon');
await page.evaluate(() => { window.__game.clearPhotoCamera(); window.__game.setUIVisible(true); });

// pose wheel
await page.keyboard.down('KeyR');
await page.waitForTimeout(450);
await shot('33-pose-wheel');
await page.mouse.move(720, 400);
await page.mouse.move(820, 400, { steps: 8 });
await page.waitForTimeout(300);
await page.keyboard.up('KeyR');
await page.waitForTimeout(500);
console.log('pose', await page.textContent('#pose-name'));

// pause + settings
await page.keyboard.press('Escape');
await page.waitForTimeout(400);
await page.click('#btn-pause-settings');
await page.waitForTimeout(400);
await shot('34-settings');
await page.selectOption('#set-quality-2', 'low');
await page.waitForTimeout(800);
console.log('quality', await page.evaluate(() => window.__game.debug.renderer.quality));
await page.selectOption('#set-quality-2', 'high');
await page.waitForTimeout(800);
await page.click('#btn-settings-close');
await page.waitForTimeout(300);
await page.click('#btn-resume');
await page.waitForTimeout(500);

// natural detection (no force alert)
await page.evaluate(() => window.__game.skipToHunt());
await page.waitForTimeout(3600);
await page.evaluate(() => {
  const g = window.__game;
  g.teleport(0, -1);
  g.debug.player.yaw = Math.PI;
  g.debug.player.resetCamera();
});
await page.waitForTimeout(6500);
console.log('natural', await page.evaluate(() => ({ state: window.__game.state, stats: window.__game.stats, suspicion: window.__game.debug.seeker.suspicion, seekerState: window.__game.debug.seeker.state })));
await shot('35-natural-detection');

console.log('errors', errors);
await browser.close();
