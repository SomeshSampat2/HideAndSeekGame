import { chromium } from 'playwright';

const url = process.env.URL ?? 'http://localhost:5173/?debug=1';
const out = process.env.OUT ?? 'shots';
const browser = await chromium.launch({ channel: 'chrome', headless: true });
const page = await browser.newPage({ viewport: { width: 1440, height: 810 }, deviceScaleFactor: 1 });
page.setDefaultTimeout(120000);
const errors = [];
page.on('console', (msg) => {
  if (msg.type() === 'error') errors.push(msg.text());
});
page.on('pageerror', (err) => errors.push(String(err)));

const check = (ok, label, detail = '') => {
  if (!ok) throw new Error(`FAIL ${label}${detail ? ` — ${detail}` : ''}`);
  console.log(`ok ${label}`);
};

await page.goto(url, { waitUntil: 'networkidle' });
await page.waitForFunction(() => window.__gameReady === true, { timeout: 120000 });
await page.waitForTimeout(2600);

await page.screenshot({ path: `${out}/hunter-01-menu-hider.png` });
await page.click('#role-hunter');
await page.waitForTimeout(500);
const menu = await page.evaluate(() => ({
  role: window.__game.role,
  play: document.getElementById('btn-play-label')?.textContent,
  sub: document.getElementById('menu-sub')?.textContent,
  prep: document.getElementById('menu-prep')?.textContent,
  hunt: document.getElementById('menu-hunt')?.textContent,
  quarry: document.getElementById('menu-quarry-k')?.textContent,
  quarryCount: document.getElementById('menu-quarry-v')?.textContent,
  hunterHow: document.getElementById('how-hunter')?.hidden === false,
}));
check(menu.role === 'hunter', 'menu selects hunter');
check(menu.play === 'Become the Hunter', 'play button becomes hunter');
check(menu.prep === '20s' && menu.hunt === '150s', 'hunter timers on menu');
check(menu.quarry === 'HIDERS' && menu.quarryCount === '3', 'menu shows three hiders');
check(menu.hunterHow, 'hunter rules visible');
await page.screenshot({ path: `${out}/hunter-02-menu-hunter.png` });

await page.click('#btn-play');
await page.waitForTimeout(1800);
const prep = await page.evaluate(() => ({
  state: window.__game.state,
  phase: window.__game.phase,
  role: window.__game.role,
  ammo: window.__game.hunterStats.ammo,
  room: document.getElementById('room-name')?.textContent,
  phaseLabel: document.getElementById('phase-label')?.textContent,
  hunterGauge: getComputedStyle(document.querySelector('.hunter-gauge')).display,
  blendGauge: getComputedStyle(document.querySelector('.blend-gauge')).display,
  characterVisible: window.__game.debug.character.rig.root.visible,
  seekerVisible: window.__game.debug.seeker.rig.root.visible,
  hiders: window.__game.hiders,
}));
check(prep.state === 'prep' && prep.phase === 'prep', 'hunter prep starts');
check(prep.role === 'hunter', 'round keeps hunter role');
check(prep.ammo === 6, 'rifle loaded');
check(prep.room === 'The Entrance Hall', 'hunter waits in the entrance hall');
check(prep.phaseLabel === 'THE HOUSE IS CLOSING', 'hunter prep label');
check(prep.hunterGauge === 'flex' && prep.blendGauge === 'none', 'hunter HUD replaces blend gauge');
check(prep.characterVisible === false && prep.seekerVisible === true, 'hunter avatar replaces hider avatar');
check(prep.hiders.every((h) => h.alive), 'three hiders spawned');
await page.screenshot({ path: `${out}/hunter-03-prep.png` });

await page.evaluate(() => window.__game.skipToHunt());
await page.waitForTimeout(1200);
const hunt = await page.evaluate(() => ({
  state: window.__game.state,
  phase: window.__game.phase,
  hiders: window.__game.hiders,
  label: document.getElementById('phase-label')?.textContent,
  remaining: document.getElementById('remaining')?.textContent,
}));
check(hunt.state === 'hunt' && hunt.phase === 'hunt', 'hunter hunt starts');
check(hunt.hiders.every((h) => h.state === 'hide'), 'hiders settle before the hunt');
check(hunt.hiders.every((h) => h.paint !== '#E6E2D8'), 'hiders paint themselves');
check(hunt.remaining === '3', 'three hiders remain');
await page.screenshot({ path: `${out}/hunter-04-hunt.png` });

const first = hunt.hiders[0];
await page.evaluate(
  ([x, z, tx, tz]) => {
    const g = window.__game;
    g.setPhotoCamera(x, 1.25, z + 3.2, tx, 0.62, tz, 50);
    g.setUIVisible(false);
  },
  [first.x, first.z, first.x, first.z],
);
await page.waitForTimeout(600);
await page.screenshot({ path: `${out}/hunter-05-hidden-hider.png` });
await page.evaluate(() => {
  const g = window.__game;
  g.clearPhotoCamera();
  g.setUIVisible(true);
});

const approaches = [
  { x: -10.9, z: -17.0 },
  { x: 13.4, z: -11.6 },
  { x: 13.5, z: -2.7 },
];

await page.mouse.move(720, 405);
await page.waitForTimeout(80);

for (let i = 0; i < 3; i++) {
  const hider = await page.evaluate((idx) => window.__game.hiders[idx], i);
  const a = approaches[i];
  await page.evaluate(
    ([ax, az, hx, hz]) => {
      const g = window.__game;
      g.teleport(ax, az);
      g.aimAt(hx, 0.35, hz);
    },
    [a.x, a.z, hider.x, hider.z],
  );
  await page.waitForTimeout(90);
  await page.mouse.down();
  await page.mouse.up();
  await page.waitForTimeout(520);
  const result = await page.evaluate(() => ({ stats: window.__game.hunterStats, hiders: window.__game.hiders }));
  check(result.stats.hits === i + 1, `shot ${i + 1} finds a hider`, JSON.stringify(result.stats));
  check(result.hiders[i].alive === false, `hider ${i + 1} eliminated`);
  if (i === 0) await page.screenshot({ path: `${out}/hunter-06-hit.png` });
}

await page.waitForTimeout(1600);
const win = await page.evaluate(() => ({
  state: window.__game.state,
  title: document.getElementById('result-title')?.textContent,
  kicker: document.getElementById('result-kicker')?.textContent,
  grade: document.getElementById('grade')?.textContent,
  gradeLabel: document.getElementById('grade-label')?.textContent,
  labels: ['stat-time-label', 'stat-blend-label', 'stat-poses-label', 'stat-close-label'].map((id) => document.getElementById(id)?.textContent),
  values: ['stat-time', 'stat-blend', 'stat-poses', 'stat-close'].map((id) => document.getElementById(id)?.textContent),
  retry: document.getElementById('btn-retry-label')?.textContent,
  stats: window.__game.hunterStats,
}));
check(win.state === 'results', 'hunter win reaches results');
check(win.title === 'You found them all.', 'hunter win title');
check(win.kicker === 'THE HOUSE IS CLEAR', 'hunter win kicker');
check(win.stats.found === 3 && win.stats.hits === 3, 'all three hiders found');
check(win.gradeLabel === 'HUNT RATING', 'hunter grade label');
check(win.labels[0] === 'Time taken' && win.labels[3] === 'Hiders found', 'hunter stat labels');
check(win.values[3] === '3/3', 'hunter found count');
check(win.retry === 'Hunt again', 'hunter retry label');
await page.screenshot({ path: `${out}/hunter-07-results-win.png` });

await page.click('#btn-retry');
await page.waitForTimeout(1600);
const retry = await page.evaluate(() => ({ state: window.__game.state, phase: window.__game.phase, role: window.__game.role, hiders: window.__game.hiders }));
check(retry.state === 'prep' && retry.phase === 'prep', 'hunter retry restarts prep');
check(retry.role === 'hunter', 'retry keeps hunter role');
check(retry.hiders.every((h) => h.alive), 'retry revives all hiders');

await page.evaluate(() => window.__game.skipToHunt());
await page.waitForTimeout(800);
await page.evaluate(() => window.__game.setTime(0.1));
await page.waitForTimeout(1000);
const lose = await page.evaluate(() => ({
  state: window.__game.state,
  title: document.getElementById('result-title')?.textContent,
  kicker: document.getElementById('result-kicker')?.textContent,
  grade: document.getElementById('grade')?.textContent,
  labels: ['stat-time-label', 'stat-blend-label', 'stat-poses-label', 'stat-close-label'].map((id) => document.getElementById(id)?.textContent),
  values: ['stat-time', 'stat-blend', 'stat-poses', 'stat-close'].map((id) => document.getElementById(id)?.textContent),
}));
check(lose.state === 'results', 'hunter timeout reaches results');
check(lose.title === 'They outlasted you.', 'hunter timeout title');
check(lose.kicker === 'THE HUNT IS OVER', 'hunter timeout kicker');
check(lose.labels[0] === 'Time', 'hunter timeout stat label');
check(lose.values[3] === '0/3', 'hunter timeout found count');
await page.screenshot({ path: `${out}/hunter-08-results-loss.png` });

await page.click('#btn-menu');
await page.waitForTimeout(1200);
await page.click('#role-hider');
await page.waitForTimeout(300);
await page.click('#btn-play');
await page.waitForTimeout(1800);
const hiderPrep = await page.evaluate(() => ({
  state: window.__game.state,
  role: window.__game.role,
  characterVisible: window.__game.debug.character.rig.root.visible,
  seekerVisible: window.__game.debug.seeker.rig.root.visible,
  blendGauge: getComputedStyle(document.querySelector('.blend-gauge')).display,
  hunterGauge: getComputedStyle(document.querySelector('.hunter-gauge')).display,
}));
check(hiderPrep.state === 'prep' && hiderPrep.role === 'hider', 'switching back starts a hider round');
check(hiderPrep.characterVisible && !hiderPrep.seekerVisible, 'hider avatar returns');
check(hiderPrep.blendGauge !== 'none' && hiderPrep.hunterGauge === 'none', 'hider HUD returns');
await page.screenshot({ path: `${out}/hunter-09-hider-prep.png` });

await page.evaluate(() => window.__game.skipToHunt());
await page.waitForTimeout(1000);
const hiderHunt = await page.evaluate(() => ({
  state: window.__game.state,
  seekerActive: window.__game.debug.seeker.active,
  hidersAlive: window.__game.hiders.filter((h) => h.alive).length,
}));
check(hiderHunt.state === 'hunt', 'hider hunt still starts');
check(hiderHunt.seekerActive, 'seeker AI still runs in hider mode');
check(hiderHunt.hidersAlive === 0, 'hiders stay out of hider mode');
await page.screenshot({ path: `${out}/hunter-10-hider-hunt.png` });

check(errors.length === 0, 'no console errors', errors.join(' | '));
console.log('hunter verification complete');
await browser.close();
