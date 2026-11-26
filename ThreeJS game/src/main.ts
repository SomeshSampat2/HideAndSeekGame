import './styles.css';
import { Game } from './core/Game';

const canvas = document.getElementById('game') as HTMLCanvasElement;
const game = new Game(canvas);

game.init().catch((err) => {
  console.error(err);
  const label = document.getElementById('load-label');
  const pct = document.getElementById('load-pct');
  if (label) label.textContent = 'The mansion failed to open — check the console.';
  if (pct) pct.textContent = 'ERROR';
});
