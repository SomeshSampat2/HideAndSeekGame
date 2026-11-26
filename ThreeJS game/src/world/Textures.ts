import * as THREE from 'three';
import { createNoise2D } from 'simplex-noise';
import { canvasTexture, makeCanvas, mulberry32, TAU } from '../core/utils';

type Noise2D = (x: number, y: number) => number;

function noiseFor(seed: number): Noise2D {
  return createNoise2D(mulberry32(seed));
}

function addGrain(ctx: CanvasRenderingContext2D, w: number, h: number, amount: number, seed: number): void {
  const img = ctx.getImageData(0, 0, w, h);
  const d = img.data;
  const rand = mulberry32(seed);
  for (let i = 0; i < d.length; i += 4) {
    const n = (rand() - 0.5) * 255 * amount;
    d[i] = Math.max(0, Math.min(255, d[i] + n));
    d[i + 1] = Math.max(0, Math.min(255, d[i + 1] + n));
    d[i + 2] = Math.max(0, Math.min(255, d[i + 2] + n));
  }
  ctx.putImageData(img, 0, 0);
}

function vignette(ctx: CanvasRenderingContext2D, w: number, h: number, strength = 0.35): void {
  const g = ctx.createRadialGradient(w / 2, h / 2, Math.min(w, h) * 0.2, w / 2, h / 2, Math.max(w, h) * 0.72);
  g.addColorStop(0, 'rgba(0,0,0,0)');
  g.addColorStop(1, `rgba(0,0,0,${strength})`);
  ctx.fillStyle = g;
  ctx.fillRect(0, 0, w, h);
}

export function luminanceToNormal(src: HTMLCanvasElement, strength = 2.2): THREE.CanvasTexture {
  const w = src.width;
  const h = src.height;
  const sctx = src.getContext('2d')!;
  const data = sctx.getImageData(0, 0, w, h).data;
  const out = makeCanvas(w, h);
  const octx = out.getContext('2d')!;
  const img = octx.createImageData(w, h);
  const lum = (x: number, y: number) => {
    const xx = ((x % w) + w) % w;
    const yy = ((y % h) + h) % h;
    const i = (yy * w + xx) * 4;
    return (data[i] * 0.299 + data[i + 1] * 0.587 + data[i + 2] * 0.114) / 255;
  };
  for (let y = 0; y < h; y++) {
    for (let x = 0; x < w; x++) {
      const dx = (lum(x + 1, y) - lum(x - 1, y)) * strength;
      const dy = (lum(x, y + 1) - lum(x, y - 1)) * strength;
      let nx = -dx;
      let ny = -dy;
      let nz = 1;
      const len = Math.hypot(nx, ny, nz) || 1;
      nx /= len;
      ny /= len;
      nz /= len;
      const i = (y * w + x) * 4;
      img.data[i] = (nx * 0.5 + 0.5) * 255;
      img.data[i + 1] = (ny * 0.5 + 0.5) * 255;
      img.data[i + 2] = (nz * 0.5 + 0.5) * 255;
      img.data[i + 3] = 255;
    }
  }
  octx.putImageData(img, 0, 0);
  return canvasTexture(out, false);
}

function drawDamaskMotif(ctx: CanvasRenderingContext2D, cx: number, cy: number, s: number, color: string, accent: string): void {
  ctx.save();
  ctx.translate(cx, cy);
  ctx.scale(s / 100, s / 100);
  ctx.fillStyle = color;
  ctx.strokeStyle = color;

  // Palmette body
  ctx.beginPath();
  ctx.moveTo(0, -54);
  ctx.bezierCurveTo(20, -40, 30, -14, 26, 8);
  ctx.bezierCurveTo(22, 30, 12, 40, 0, 48);
  ctx.bezierCurveTo(-12, 40, -22, 30, -26, 8);
  ctx.bezierCurveTo(-30, -14, -20, -40, 0, -54);
  ctx.fill();

  // inner leaf cut-outs
  ctx.globalCompositeOperation = 'destination-out';
  ctx.beginPath();
  ctx.moveTo(0, -44);
  ctx.bezierCurveTo(11, -26, 14, -4, 10, 12);
  ctx.bezierCurveTo(7, 26, 2, 34, 0, 38);
  ctx.bezierCurveTo(-2, 34, -7, 26, -10, 12);
  ctx.bezierCurveTo(-14, -4, -11, -26, 0, -44);
  ctx.fill();
  ctx.globalCompositeOperation = 'source-over';

  // side scrolls
  ctx.lineWidth = 5;
  ctx.lineCap = 'round';
  for (const dir of [-1, 1]) {
    ctx.beginPath();
    ctx.moveTo(dir * 4, 40);
    ctx.bezierCurveTo(dir * 34, 44, dir * 46, 24, dir * 40, 6);
    ctx.bezierCurveTo(dir * 36, -4, dir * 24, -4, dir * 22, 6);
    ctx.stroke();

    // small leaf buds
    ctx.beginPath();
    ctx.ellipse(dir * 30, -22, 9, 18, dir * 0.55, 0, TAU);
    ctx.fill();

    ctx.beginPath();
    ctx.ellipse(dir * 16, -42, 5, 11, dir * 0.35, 0, TAU);
    ctx.fill();
  }

  // crown dots
  ctx.fillStyle = accent;
  ctx.globalAlpha = 0.75;
  ctx.beginPath();
  ctx.arc(0, -58, 3.2, 0, TAU);
  ctx.fill();
  for (const dir of [-1, 1]) {
    ctx.beginPath();
    ctx.arc(dir * 10, -52, 2.1, 0, TAU);
    ctx.fill();
  }
  ctx.globalAlpha = 1;
  ctx.restore();
}

export function createDamaskTextures(opts: {
  base: string;
  ornament: string;
  accent: string;
  seed?: number;
  size?: number;
}): { map: THREE.CanvasTexture; normal: THREE.CanvasTexture } {
  const size = opts.size ?? 1024;
  const seed = opts.seed ?? 7;
  const canvas = makeCanvas(size, size);
  const ctx = canvas.getContext('2d')!;
  ctx.fillStyle = opts.base;
  ctx.fillRect(0, 0, size, size);

  const rand = mulberry32(seed);
  const cells = 4;
  const cell = size / cells;

  // subtle vertical striping
  for (let x = 0; x < size; x += cell / 2) {
    ctx.fillStyle = 'rgba(255,255,255,0.018)';
    ctx.fillRect(x, 0, cell / 4, size);
  }

  ctx.globalAlpha = 0.34;
  for (let j = 0; j < cells + 1; j++) {
    for (let i = 0; i < cells + 1; i++) {
      const offset = j % 2 === 0 ? 0 : cell / 2;
      const cx = i * cell + offset + cell / 2;
      const cy = j * cell + cell / 2;
      drawDamaskMotif(ctx, cx, cy, cell * 0.9, opts.ornament, opts.accent);
    }
  }

  // small diamond lattice between motifs
  ctx.globalAlpha = 0.2;
  ctx.strokeStyle = opts.accent;
  ctx.lineWidth = 1;
  for (let y = cell / 2; y < size; y += cell) {
    for (let x = cell / 2; x < size; x += cell) {
      ctx.beginPath();
      ctx.moveTo(x, y - 8);
      ctx.lineTo(x + 8, y);
      ctx.lineTo(x, y + 8);
      ctx.lineTo(x - 8, y);
      ctx.closePath();
      ctx.stroke();
    }
  }
  ctx.globalAlpha = 1;

  // woven texture
  const noise = noiseFor(seed + 1);
  const img = ctx.getImageData(0, 0, size, size);
  for (let y = 0; y < size; y++) {
    for (let x = 0; x < size; x++) {
      const i = (y * size + x) * 4;
      const weave = Math.sin(x * 1.7) * Math.sin(y * 1.7) * 2.4;
      const n = noise(x * 0.06, y * 0.06) * 5 + (rand() - 0.5) * 3;
      img.data[i] = Math.max(0, Math.min(255, img.data[i] + weave + n));
      img.data[i + 1] = Math.max(0, Math.min(255, img.data[i + 1] + weave + n));
      img.data[i + 2] = Math.max(0, Math.min(255, img.data[i + 2] + weave + n));
    }
  }
  ctx.putImageData(img, 0, 0);

  return {
    map: canvasTexture(canvas, true),
    normal: luminanceToNormal(canvas, 1.1),
  };
}

export function createCheckerMarble(seed = 12): { map: THREE.CanvasTexture; rough: THREE.CanvasTexture } {
  const size = 2048;
  const canvas = makeCanvas(size, size);
  const ctx = canvas.getContext('2d')!;
  const rough = makeCanvas(1024, 1024);
  const rctx = rough.getContext('2d')!;
  const rand = mulberry32(seed);
  const cells = 8;
  const cell = size / cells;

  const cream = { r: 216, g: 208, b: 190 };
  const black = { r: 27, g: 28, b: 31 };

  rctx.fillStyle = '#565656';
  rctx.fillRect(0, 0, 1024, 1024);

  for (let j = 0; j < cells; j++) {
    for (let i = 0; i < cells; i++) {
      const light = (i + j) % 2 === 0;
      const base = light ? cream : black;
      const v = (rand() - 0.5) * 16;
      const col = `rgb(${Math.round(base.r + v)},${Math.round(base.g + v)},${Math.round(base.b + v)})`;
      ctx.fillStyle = col;
      ctx.fillRect(i * cell, j * cell, cell, cell);

      // broad mottling
      const g = ctx.createRadialGradient(
        i * cell + cell * (0.25 + rand() * 0.5),
        j * cell + cell * (0.25 + rand() * 0.5),
        cell * 0.02,
        i * cell + cell * 0.5,
        j * cell + cell * 0.5,
        cell * 0.8,
      );
      g.addColorStop(0, light ? 'rgba(255,255,255,0.16)' : 'rgba(120,120,130,0.10)');
      g.addColorStop(1, 'rgba(0,0,0,0)');
      ctx.fillStyle = g;
      ctx.fillRect(i * cell, j * cell, cell, cell);

      // veins
      const veins = 7 + Math.floor(rand() * 6);
      for (let k = 0; k < veins; k++) {
        const x0 = i * cell + rand() * cell;
        const y0 = j * cell + rand() * cell;
        const len = cell * (0.25 + rand() * 0.9);
        const angle = rand() * TAU;
        ctx.beginPath();
        ctx.moveTo(x0, y0);
        let x = x0;
        let y = y0;
        const steps = 5;
        for (let s = 1; s <= steps; s++) {
          const t = s / steps;
          x = x0 + Math.cos(angle + Math.sin(t * 5 + k) * 0.7) * len * t;
          y = y0 + Math.sin(angle + Math.sin(t * 4 + k) * 0.7) * len * t;
          ctx.lineTo(x, y);
        }
        ctx.strokeStyle = light
          ? `rgba(120,105,80,${0.05 + rand() * 0.1})`
          : `rgba(190,190,205,${0.04 + rand() * 0.08})`;
        ctx.lineWidth = 0.6 + rand() * 2.2;
        ctx.stroke();
      }

      // tile bevel edge
      ctx.strokeStyle = light ? 'rgba(90,84,72,0.35)' : 'rgba(0,0,0,0.5)';
      ctx.lineWidth = 3;
      ctx.strokeRect(i * cell + 1.5, j * cell + 1.5, cell - 3, cell - 3);

      // roughness tile
      const rc = light ? 88 : 62;
      rctx.fillStyle = `rgb(${rc},${rc},${rc})`;
      rctx.fillRect((i / cells) * 1024, (j / cells) * 1024, 1024 / cells, 1024 / cells);
      rctx.fillStyle = light ? 'rgba(255,255,255,0.10)' : 'rgba(0,0,0,0.15)';
      rctx.fillRect((i / cells) * 1024, (j / cells) * 1024, 1024 / cells, 1024 / cells);
    }
  }

  // grout lines
  ctx.strokeStyle = 'rgba(18,16,14,0.55)';
  ctx.lineWidth = 3;
  for (let i = 0; i <= cells; i++) {
    ctx.beginPath();
    ctx.moveTo(i * cell, 0);
    ctx.lineTo(i * cell, size);
    ctx.stroke();
    ctx.beginPath();
    ctx.moveTo(0, i * cell);
    ctx.lineTo(size, i * cell);
    ctx.stroke();
  }

  addGrain(ctx, size, size, 0.055, seed + 2);
  vignette(ctx, size, size, 0.12);
  addGrain(rctx, 1024, 1024, 0.08, seed + 3);

  return { map: canvasTexture(canvas, true), rough: canvasTexture(rough, false) };
}

export function createRug(palette: { field: string; border: string; accent: string; light: string }, seed = 4): { map: THREE.CanvasTexture; normal: THREE.CanvasTexture } {
  const w = 2048;
  const h = 1280;
  const canvas = makeCanvas(w, h);
  const ctx = canvas.getContext('2d')!;
  const rand = mulberry32(seed);

  ctx.fillStyle = palette.field;
  ctx.fillRect(0, 0, w, h);

  // border bands
  const bands = [
    { inset: 0, width: 74, color: palette.border },
    { inset: 74, width: 10, color: palette.accent },
    { inset: 84, width: 108, color: palette.field },
    { inset: 192, width: 10, color: palette.accent },
  ];
  for (const b of bands) {
    ctx.strokeStyle = b.color;
    ctx.lineWidth = b.width;
    ctx.strokeRect(b.inset + b.width / 2, b.inset + b.width / 2, w - b.inset * 2 - b.width, h - b.inset * 2 - b.width);
  }

  // border rosettes
  ctx.save();
  const drawRosette = (x: number, y: number, r: number) => {
    ctx.fillStyle = palette.accent;
    ctx.beginPath();
    for (let k = 0; k < 8; k++) {
      const a = (k / 8) * TAU;
      const px = x + Math.cos(a) * r;
      const py = y + Math.sin(a) * r;
      if (k === 0) ctx.moveTo(px, py);
      else ctx.lineTo(px, py);
    }
    ctx.closePath();
    ctx.fill();
    ctx.fillStyle = palette.light;
    ctx.beginPath();
    ctx.arc(x, y, r * 0.35, 0, TAU);
    ctx.fill();
    ctx.fillStyle = palette.border;
    ctx.beginPath();
    ctx.arc(x, y, r * 0.15, 0, TAU);
    ctx.fill();
  };
  for (let x = 150; x < w - 100; x += 190) {
    drawRosette(x, 138, 26);
    drawRosette(x, h - 138, 26);
  }
  for (let y = 330; y < h - 250; y += 190) {
    drawRosette(138, y, 26);
    drawRosette(w - 138, y, 26);
  }
  ctx.restore();

  // field lattice motifs
  ctx.globalAlpha = 0.22;
  for (let y = 260; y < h - 220; y += 96) {
    for (let x = 250; x < w - 220; x += 96) {
      const ox = (Math.floor(y / 96) % 2) * 48;
      ctx.strokeStyle = palette.accent;
      ctx.lineWidth = 2;
      ctx.beginPath();
      ctx.moveTo(x + ox, y - 18);
      ctx.lineTo(x + ox + 18, y);
      ctx.lineTo(x + ox, y + 18);
      ctx.lineTo(x + ox - 18, y);
      ctx.closePath();
      ctx.stroke();
      ctx.fillStyle = palette.light;
      ctx.beginPath();
      ctx.arc(x + ox, y, 3.2, 0, TAU);
      ctx.fill();
    }
  }
  ctx.globalAlpha = 1;

  // central medallion
  const cx = w / 2;
  const cy = h / 2;
  const med = ctx.createRadialGradient(cx, cy, 20, cx, cy, 330);
  med.addColorStop(0, palette.accent);
  med.addColorStop(0.35, palette.border);
  med.addColorStop(0.7, palette.field);
  med.addColorStop(1, 'rgba(0,0,0,0)');
  ctx.fillStyle = med;
  ctx.beginPath();
  ctx.ellipse(cx, cy, 360, 300, 0, 0, TAU);
  ctx.fill();

  ctx.strokeStyle = palette.light;
  ctx.lineWidth = 4;
  for (let k = 0; k < 3; k++) {
    ctx.beginPath();
    ctx.ellipse(cx, cy, 250 - k * 55, 200 - k * 44, 0, 0, TAU);
    ctx.stroke();
  }
  ctx.strokeStyle = palette.accent;
  ctx.lineWidth = 8;
  ctx.beginPath();
  ctx.ellipse(cx, cy, 300, 244, 0, 0, TAU);
  ctx.stroke();

  // corner spandrels
  ctx.fillStyle = palette.border;
  ctx.globalAlpha = 0.55;
  for (const [sx, sy] of [
    [1, 1],
    [-1, 1],
    [1, -1],
    [-1, -1],
  ]) {
    ctx.beginPath();
    ctx.moveTo(cx + sx * 560, cy + sy * 340);
    ctx.quadraticCurveTo(cx + sx * 760, cy + sy * 300, cx + sx * 760, cy + sy * 120);
    ctx.quadraticCurveTo(cx + sx * 620, cy + sy * 260, cx + sx * 560, cy + sy * 340);
    ctx.fill();
  }
  ctx.globalAlpha = 1;

  // fringe
  ctx.strokeStyle = 'rgba(235,225,200,0.5)';
  ctx.lineWidth = 2;
  for (let y = 0; y < h; y += 5) {
    ctx.beginPath();
    ctx.moveTo(4, y);
    ctx.lineTo(18 + rand() * 10, y);
    ctx.stroke();
    ctx.beginPath();
    ctx.moveTo(w - 4, y);
    ctx.lineTo(w - 18 - rand() * 10, y);
    ctx.stroke();
  }

  addGrain(ctx, w, h, 0.11, seed + 5);
  vignette(ctx, w, h, 0.28);

  return { map: canvasTexture(canvas, true), normal: luminanceToNormal(canvas, 0.55) };
}

export function createPortrait(seed: number, clothing = '#24352c'): THREE.CanvasTexture {
  const w = 512;
  const h = 640;
  const canvas = makeCanvas(w, h);
  const ctx = canvas.getContext('2d')!;
  const rand = mulberry32(seed);

  const bg = ctx.createRadialGradient(w * 0.45, h * 0.3, 20, w * 0.5, h * 0.5, h * 0.8);
  bg.addColorStop(0, '#3b2a1c');
  bg.addColorStop(0.6, '#241a12');
  bg.addColorStop(1, '#0d0907');
  ctx.fillStyle = bg;
  ctx.fillRect(0, 0, w, h);

  // shoulders
  ctx.fillStyle = clothing;
  ctx.beginPath();
  ctx.moveTo(40, h);
  ctx.lineTo(120, 470);
  ctx.quadraticCurveTo(256, 408, 392, 470);
  ctx.lineTo(472, h);
  ctx.closePath();
  ctx.fill();

  // collar
  ctx.fillStyle = '#d9cdb4';
  ctx.beginPath();
  ctx.moveTo(206, 452);
  ctx.lineTo(256, 520);
  ctx.lineTo(306, 452);
  ctx.lineTo(282, 440);
  ctx.lineTo(256, 476);
  ctx.lineTo(230, 440);
  ctx.closePath();
  ctx.fill();

  // neck
  ctx.fillStyle = '#9c7155';
  ctx.fillRect(222, 390, 68, 90);

  // head
  const headGrad = ctx.createRadialGradient(226, 270, 12, 256, 300, 140);
  headGrad.addColorStop(0, '#d3a883');
  headGrad.addColorStop(0.6, '#b0825f');
  headGrad.addColorStop(1, '#6d4a35');
  ctx.fillStyle = headGrad;
  ctx.beginPath();
  ctx.ellipse(256, 300, 92, 118, 0, 0, TAU);
  ctx.fill();

  // hair
  ctx.fillStyle = '#1b120c';
  ctx.beginPath();
  ctx.ellipse(256, 216, 100, 72, 0, Math.PI, TAU);
  ctx.fill();
  ctx.beginPath();
  ctx.ellipse(164, 276, 24, 70, 0.18, 0, TAU);
  ctx.fill();
  ctx.beginPath();
  ctx.ellipse(348, 276, 24, 70, -0.18, 0, TAU);
  ctx.fill();

  // facial shadows
  ctx.fillStyle = 'rgba(60,36,24,0.35)';
  ctx.beginPath();
  ctx.ellipse(212, 322, 26, 40, -0.12, 0, TAU);
  ctx.fill();

  // eyes
  ctx.fillStyle = '#2a1b12';
  for (const ex of [218, 294]) {
    ctx.beginPath();
    ctx.ellipse(ex, 294, 13, 7, 0, 0, TAU);
    ctx.fill();
    ctx.fillStyle = '#efe6d4';
    ctx.beginPath();
    ctx.arc(ex + 2, 293, 2.2, 0, TAU);
    ctx.fill();
    ctx.fillStyle = '#2a1b12';
  }
  // brows
  ctx.strokeStyle = '#2a1b12';
  ctx.lineWidth = 5;
  ctx.beginPath();
  ctx.moveTo(196, 274);
  ctx.quadraticCurveTo(218, 264, 240, 272);
  ctx.stroke();
  ctx.beginPath();
  ctx.moveTo(272, 272);
  ctx.quadraticCurveTo(294, 264, 316, 274);
  ctx.stroke();

  // nose and mouth
  ctx.strokeStyle = 'rgba(90,56,38,0.55)';
  ctx.lineWidth = 4;
  ctx.beginPath();
  ctx.moveTo(256, 310);
  ctx.lineTo(250, 350);
  ctx.lineTo(266, 352);
  ctx.stroke();
  ctx.strokeStyle = '#7c3f3a';
  ctx.lineWidth = 4;
  ctx.beginPath();
  ctx.moveTo(232, 380);
  ctx.quadraticCurveTo(256, 390, 280, 380);
  ctx.stroke();

  // craquelure
  ctx.strokeStyle = 'rgba(20,12,8,0.22)';
  ctx.lineWidth = 1;
  for (let i = 0; i < 90; i++) {
    const x = rand() * w;
    const y = rand() * h;
    ctx.beginPath();
    ctx.moveTo(x, y);
    ctx.lineTo(x + (rand() - 0.5) * 60, y + (rand() - 0.5) * 60);
    ctx.lineTo(x + (rand() - 0.5) * 90, y + (rand() - 0.5) * 90);
    ctx.stroke();
  }

  // brush texture
  addGrain(ctx, w, h, 0.09, seed + 11);
  vignette(ctx, w, h, 0.55);
  return canvasTexture(canvas, true);
}

export function createMarbleInlay(seed = 22): THREE.CanvasTexture {
  const size = 1024;
  const canvas = makeCanvas(size, size);
  const ctx = canvas.getContext('2d')!;
  const rand = mulberry32(seed);
  const cx = size / 2;
  const cy = size / 2;

  ctx.clearRect(0, 0, size, size);
  const ring = ctx.createRadialGradient(cx, cy, 0, cx, cy, size / 2);
  ring.addColorStop(0, '#d9d0bb');
  ring.addColorStop(0.52, '#cfc5ae');
  ring.addColorStop(0.56, '#16171a');
  ring.addColorStop(0.64, '#1c1d21');
  ring.addColorStop(0.68, '#b99a4e');
  ring.addColorStop(0.71, '#2a2318');
  ring.addColorStop(0.78, '#1a1b1e');
  ring.addColorStop(0.82, '#c9a74f');
  ring.addColorStop(0.85, '#202124');
  ring.addColorStop(1, 'rgba(20,20,22,0)');
  ctx.fillStyle = ring;
  ctx.beginPath();
  ctx.arc(cx, cy, size / 2, 0, TAU);
  ctx.fill();

  // compass rose
  ctx.save();
  ctx.translate(cx, cy);
  ctx.strokeStyle = 'rgba(201,167,79,0.85)';
  ctx.lineWidth = 3;
  for (let i = 0; i < 16; i++) {
    const a = (i / 16) * TAU;
    ctx.beginPath();
    ctx.moveTo(Math.cos(a) * 60, Math.sin(a) * 60);
    ctx.lineTo(Math.cos(a) * 230, Math.sin(a) * 230);
    ctx.stroke();
  }
  ctx.strokeStyle = 'rgba(20,20,22,0.7)';
  ctx.lineWidth = 6;
  for (let i = 0; i < 8; i++) {
    const a = (i / 8) * TAU;
    ctx.beginPath();
    ctx.moveTo(0, 0);
    ctx.lineTo(Math.cos(a) * 150, Math.sin(a) * 150);
    ctx.lineTo(Math.cos(a + 0.22) * 70, Math.sin(a + 0.22) * 70);
    ctx.closePath();
    ctx.stroke();
  }
  ctx.restore();

  // veins
  for (let i = 0; i < 40; i++) {
    const a = rand() * TAU;
    const r = rand() * 200;
    ctx.strokeStyle = `rgba(110,95,72,${0.05 + rand() * 0.12})`;
    ctx.lineWidth = 0.8 + rand() * 1.6;
    ctx.beginPath();
    ctx.moveTo(cx + Math.cos(a) * r, cy + Math.sin(a) * r);
    ctx.bezierCurveTo(
      cx + Math.cos(a + 0.4) * (r + 40),
      cy + Math.sin(a + 0.4) * (r + 40),
      cx + Math.cos(a - 0.3) * (r + 80),
      cy + Math.sin(a - 0.3) * (r + 80),
      cx + Math.cos(a + 0.1) * (r + 120),
      cy + Math.sin(a + 0.1) * (r + 120),
    );
    ctx.stroke();
  }

  addGrain(ctx, size, size, 0.05, seed + 4);
  return canvasTexture(canvas, true);
}

export function createWeaveNormal(): THREE.CanvasTexture {
  const size = 256;
  const canvas = makeCanvas(size, size);
  const ctx = canvas.getContext('2d')!;
  const img = ctx.createImageData(size, size);
  const noise = noiseFor(9);
  for (let y = 0; y < size; y++) {
    for (let x = 0; x < size; x++) {
      const h = Math.sin(x * 1.3) * 0.5 + Math.sin(y * 1.3) * 0.5 + noise(x * 0.05, y * 0.05) * 0.6;
      const dx = Math.cos(x * 1.3) * 0.5;
      const dy = Math.cos(y * 1.3) * 0.5;
      let nx = -dx * 0.35;
      let ny = -dy * 0.35;
      let nz = 1 + h * 0.1;
      const len = Math.hypot(nx, ny, nz);
      const i = (y * size + x) * 4;
      img.data[i] = (nx / len * 0.5 + 0.5) * 255;
      img.data[i + 1] = (ny / len * 0.5 + 0.5) * 255;
      img.data[i + 2] = (nz / len * 0.5 + 0.5) * 255;
      img.data[i + 3] = 255;
    }
  }
  ctx.putImageData(img, 0, 0);
  const tex = canvasTexture(canvas, false);
  tex.repeat.set(6, 6);
  return tex;
}

export function createBrushedMetalNormal(): THREE.CanvasTexture {
  const size = 256;
  const canvas = makeCanvas(size, size);
  const ctx = canvas.getContext('2d')!;
  const img = ctx.createImageData(size, size);
  const rand = mulberry32(31);
  for (let y = 0; y < size; y++) {
    const line = rand();
    for (let x = 0; x < size; x++) {
      const i = (y * size + x) * 4;
      const n = (line - 0.5) * 0.5 + (rand() - 0.5) * 0.12;
      img.data[i] = (0.5 + n * 0.4) * 255;
      img.data[i + 1] = 128;
      img.data[i + 2] = 255;
      img.data[i + 3] = 255;
    }
  }
  ctx.putImageData(img, 0, 0);
  return canvasTexture(canvas, false);
}

export function createDustSprite(): THREE.CanvasTexture {
  const size = 64;
  const canvas = makeCanvas(size, size);
  const ctx = canvas.getContext('2d')!;
  const g = ctx.createRadialGradient(size / 2, size / 2, 0, size / 2, size / 2, size / 2);
  g.addColorStop(0, 'rgba(255,244,220,1)');
  g.addColorStop(0.35, 'rgba(255,240,210,0.55)');
  g.addColorStop(1, 'rgba(255,240,210,0)');
  ctx.fillStyle = g;
  ctx.fillRect(0, 0, size, size);
  return canvasTexture(canvas, true);
}

export function createShaftTexture(): THREE.CanvasTexture {
  const w = 128;
  const h = 512;
  const canvas = makeCanvas(w, h);
  const ctx = canvas.getContext('2d')!;
  const img = ctx.createImageData(w, h);
  const noise = noiseFor(41);
  for (let y = 0; y < h; y++) {
    for (let x = 0; x < w; x++) {
      const nx = Math.abs(x / w - 0.5) * 2;
      const edge = Math.pow(Math.max(0, 1 - nx), 2.2);
      const fade = Math.pow(1 - y / h, 1.35);
      const n = 0.75 + noise(x * 0.04, y * 0.01) * 0.25;
      const a = edge * fade * n;
      const i = (y * w + x) * 4;
      img.data[i] = 255;
      img.data[i + 1] = 238;
      img.data[i + 2] = 205;
      img.data[i + 3] = a * 210;
    }
  }
  ctx.putImageData(img, 0, 0);
  return canvasTexture(canvas, true);
}

export function createSplatTexture(): THREE.CanvasTexture {
  const size = 256;
  const canvas = makeCanvas(size, size);
  const ctx = canvas.getContext('2d')!;
  const rand = mulberry32(55);
  ctx.clearRect(0, 0, size, size);
  ctx.fillStyle = 'rgba(120,26,24,0.95)';
  for (let i = 0; i < 26; i++) {
    const a = rand() * TAU;
    const r = rand() * 78;
    const x = size / 2 + Math.cos(a) * r;
    const y = size / 2 + Math.sin(a) * r;
    const rr = 8 + rand() * 42 * (1 - r / 110);
    ctx.beginPath();
    ctx.arc(x, y, rr, 0, TAU);
    ctx.fill();
  }
  ctx.beginPath();
  ctx.arc(size / 2, size / 2, 62, 0, TAU);
  ctx.fill();
  // drips
  for (let i = 0; i < 6; i++) {
    const x = size / 2 + (rand() - 0.5) * 110;
    const y = size / 2 + 40 + rand() * 40;
    ctx.fillRect(x, y, 3 + rand() * 5, 20 + rand() * 60);
  }
  return canvasTexture(canvas, true);
}

export function createGlobeTexture(seed = 8): THREE.CanvasTexture {
  const w = 1024;
  const h = 512;
  const canvas = makeCanvas(w, h);
  const ctx = canvas.getContext('2d')!;
  const noise = noiseFor(seed);
  ctx.fillStyle = '#1d3a4a';
  ctx.fillRect(0, 0, w, h);
  // abstract land masses
  ctx.fillStyle = '#8f7c4e';
  for (let i = 0; i < 22; i++) {
    const cx = Math.random() * w;
    const cy = 60 + Math.random() * (h - 120);
    ctx.beginPath();
    for (let k = 0; k <= 18; k++) {
      const a = (k / 18) * TAU;
      const r = 25 + Math.random() * 60 + noise(Math.cos(a) * 2 + i, Math.sin(a) * 2) * 20;
      const x = cx + Math.cos(a) * r * 1.6;
      const y = cy + Math.sin(a) * r * 0.8;
      if (k === 0) ctx.moveTo(x, y);
      else ctx.lineTo(x, y);
    }
    ctx.closePath();
    ctx.fill();
  }
  ctx.strokeStyle = 'rgba(220,205,160,0.15)';
  ctx.lineWidth = 1;
  for (let y = 0; y < h; y += 32) {
    ctx.beginPath();
    ctx.moveTo(0, y);
    ctx.lineTo(w, y);
    ctx.stroke();
  }
  addGrain(ctx, w, h, 0.06, seed);
  return canvasTexture(canvas, true);
}

export function createBookSpinesTexture(seed = 77): THREE.CanvasTexture {
  const w = 1024;
  const h = 256;
  const canvas = makeCanvas(w, h);
  const ctx = canvas.getContext('2d')!;
  const rand = mulberry32(seed);
  ctx.fillStyle = '#140e09';
  ctx.fillRect(0, 0, w, h);
  const palette = ['#5a1c1c', '#1d3a2c', '#1c2c4a', '#5a4420', '#2a1a12', '#6b2e2a', '#243b34', '#3a2a4a', '#7a5a2a', '#2a2418'];
  let x = 6;
  while (x < w - 10) {
    const bw = 12 + rand() * 26;
    const bh = h * (0.55 + rand() * 0.33);
    const y = h - bh - 12;
    const color = palette[Math.floor(rand() * palette.length)];
    ctx.fillStyle = color;
    ctx.fillRect(x, y, bw, bh);
    // spine bands and title lines
    ctx.fillStyle = 'rgba(225, 205, 160, 0.28)';
    ctx.fillRect(x + 2, y + 8, bw - 4, 2);
    ctx.fillRect(x + 2, y + bh - 14, bw - 4, 2);
    ctx.fillStyle = 'rgba(225, 205, 160, 0.18)';
    for (let k = 0; k < 3; k++) ctx.fillRect(x + 4, y + 24 + k * 10, bw - 8, 1.5);
    ctx.fillStyle = 'rgba(0,0,0,0.35)';
    ctx.fillRect(x + bw - 3, y, 3, bh);
    x += bw + 2 + rand() * 5;
    if (rand() > 0.9) x += 8;
  }
  ctx.fillStyle = '#2a1a12';
  ctx.fillRect(0, h - 12, w, 12);
  addGrain(ctx, w, h, 0.08, seed + 2);
  const tex = canvasTexture(canvas, true);
  tex.anisotropy = 8;
  return tex;
}
