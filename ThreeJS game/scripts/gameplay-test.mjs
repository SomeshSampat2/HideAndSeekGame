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
await page.evaluate(() => window.__game.startRound());
await page.waitForTimeout(1800);

// paint mode + paint a stroke
await page.evaluate(() => { window.__game.setPaintMode(true); window.__game.setPaintColor('#1C3A2A'); });
await page.waitForTimeout(800);
await page.mouse.move(720, 380);
await page.mouse.down();
await page.mouse.move(760, 410, { steps: 18 });
await page.mouse.up();
await page.waitForTimeout(500);
console.log('stroke count', await page.evaluate(() => window.__game.debug.character.paint.strokeCount));
await shot('12-painted');

// eyedropper on the wall
await page.click('#btn-eyedropper');
await page.waitForTimeout(250);
const beforeHex = await page.textContent('#hex-value');
await page.mouse.click(920, 300);
await page.waitForTimeout(600);
const afterHex = await page.textContent('#hex-value');
console.log('eyedropper', beforeHex, '->', afterHex);
await shot('13-eyedropper');
await page.evaluate(() => window.__game.setPaintMode(false));

// AI chase + shoot
await page.evaluate(() => window.__game.skipToHunt());
await page.waitForTimeout(3600);
await page.evaluate(() => {
  const g = window.__game;
  g.teleport(0, -1);
  g.debug.player.yaw = Math.PI;
  g.debug.player.resetCamera();
});
await page.waitForTimeout(600);
await page.evaluate(() => window.__game.forceAlert());
await page.waitForTimeout(2400);
console.log('after alert', await page.evaluate(() => ({ state: window.__game.state, stats: window.__game.stats })));
await shot('14-caught');
await page.waitForTimeout(1600);
await shot('15-lost-results');
console.log('results', await page.evaluate(() => window.__game.state));

// win flow
await page.evaluate(() => window.__game.startRound());
await page.waitForTimeout(1400);
await page.evaluate(() => window.__game.skipToHunt());
await page.waitForTimeout(1400);
await page.evaluate(() => window.__game.setTime(0.15));
await page.waitForTimeout(1200);
console.log('win', await page.evaluate(() => ({ state: window.__game.state, title: document.getElementById('result-title').textContent })));
await shot('16-win-results');

// pause flow
await page.evaluate(() => window.__game.startRound());
await page.waitForTimeout(1500);
await page.keyboard.press('Escape');
await page.waitForTimeout(500);
console.log('pause visible', await page.evaluate(() => document.getElementById('pause').classList.contains('visible')));
await shot('17-pause');
await page.click('#btn-resume');
await page.waitForTimeout(500);

// photo mode beauty shots
await page.evaluate(() => { window.__game.setUIVisible(false); window.__game.setPhotoCamera(7.2, 3.6, 1.4, -1.5, 1.6, -8.5, 55); });
await page.waitForTimeout(500);
await shot('20-ballroom-wide');
await page.evaluate(() => window.__game.setPhotoCamera(8.6, 2.4, -6.2, 11.8, 0.8, -10.5, 55));
await page.waitForTimeout(500);
await shot('21-dining');
await page.evaluate(() => window.__game.setPhotoCamera(0, 2.3, 3.0, 0, 1.4, 8.6, 55));
await page.waitForTimeout(500);
await shot('22-foyer');
await page.evaluate(() => window.__game.setPhotoCamera(-8.9, 2.2, -12.8, -12.5, 1.0, -18.5, 55));
await page.waitForTimeout(500);
await shot('23-library');
await page.evaluate(() => window.__game.setPhotoCamera(9.0, 2.3, 3.2, 13.0, 0.9, -2.0, 55));
await page.waitForTimeout(500);
await shot('24-parlor');
await page.evaluate(() => window.__game.setPhotoCamera(-8.8, 2.0, 7.4, -12.5, 1.2, -10.0, 55));
await page.waitForTimeout(500);
await shot('25-hallway');
await page.evaluate(() => { window.__game.clearPhotoCamera(); window.__game.setUIVisible(true); });

console.log('errors', errors);
await browser.close();
