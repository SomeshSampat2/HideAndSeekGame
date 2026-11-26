import * as THREE from 'three';
import { canvasTexture, makeCanvas, mulberry32, TAU } from '../core/utils';
import { createWeaveNormal } from '../world/Textures';

export const ATLAS = 2048;
export const TILE = 512;
export const GRID = 4;
const PAD = 14;

export interface PartDef {
  col: number;
  row: number;
  /** Approximate texels per metre of body surface, so a brush size in cm paints the same size everywhere. */
  pxPerM: number;
}

/**
 * One tile per continuous body surface. The elbow, knee, shoulder and hip live
 * inside a single surface, so paint never breaks there.
 */
export const PARTS: Record<string, PartDef> = {
  head: { col: 0, row: 0, pxPerM: 700 },
  torso: { col: 1, row: 0, pxPerM: 460 },
  armL: { col: 2, row: 0, pxPerM: 1000 },
  handL: { col: 3, row: 0, pxPerM: 1800 },
  armR: { col: 0, row: 1, pxPerM: 1000 },
  handR: { col: 1, row: 1, pxPerM: 1800 },
  legL: { col: 2, row: 1, pxPerM: 850 },
  footL: { col: 3, row: 1, pxPerM: 1700 },
  legR: { col: 0, row: 2, pxPerM: 850 },
  footR: { col: 1, row: 2, pxPerM: 1700 },
};

export const TILE_PARTS: string[] = (() => {
  const list = new Array<string>(GRID * GRID).fill('torso');
  for (const [name, def] of Object.entries(PARTS)) list[def.row * GRID + def.col] = name;
  return list;
})();

/** Map an atlas UV back to the body part it belongs to. */
export function partFromUV(u: number, v: number): string {
  const col = Math.min(GRID - 1, Math.max(0, Math.floor(u * GRID)));
  const row = Math.min(GRID - 1, Math.max(0, Math.floor((1 - v) * GRID)));
  return TILE_PARTS[row * GRID + col] ?? 'torso';
}

export function tileUV(part: PartDef, u: number, v: number, out: THREE.Vector2, atlas = ATLAS): THREE.Vector2 {
  const tile = atlas / GRID;
  const pad = Math.max(2, Math.round((PAD * atlas) / ATLAS));
  const u0 = (part.col * tile + pad) / atlas;
  const u1 = ((part.col + 1) * tile - pad) / atlas;
  const v0 = 1 - ((part.row + 1) * tile - pad) / atlas;
  const v1 = 1 - (part.row * tile + pad) / atlas;
  return out.set(u0 + u * (u1 - u0), v0 + v * (v1 - v0));
}

export function remapUV(geo: THREE.BufferGeometry, part: PartDef, atlas = ATLAS): void {
  const uv = geo.getAttribute('uv');
  if (!uv) return;
  const tile = atlas / GRID;
  const pad = Math.max(2, Math.round((PAD * atlas) / ATLAS));
  const u0 = (part.col * tile + pad) / atlas;
  const u1 = ((part.col + 1) * tile - pad) / atlas;
  const v0 = 1 - ((part.row + 1) * tile - pad) / atlas;
  const v1 = 1 - (part.row * tile + pad) / atlas;
  for (let i = 0; i < uv.count; i++) {
    const u = uv.getX(i);
    const v = uv.getY(i);
    uv.setXY(i, u0 + u * (u1 - u0), v0 + v * (v1 - v0));
  }
  uv.needsUpdate = true;
}

const SPRITE = 128;

function transparent(color: string): string {
  if (color.startsWith('#')) {
    const r = parseInt(color.slice(1, 3), 16);
    const g = parseInt(color.slice(3, 5), 16);
    const b = parseInt(color.slice(5, 7), 16);
    return `rgba(${r},${g},${b},0)`;
  }
  const nums = color.match(/\d+/g);
  if (nums && nums.length >= 3) return `rgba(${nums[0]},${nums[1]},${nums[2]},0)`;
  return 'rgba(0,0,0,0)';
}

/** Pre-rendered soft brush tip. drawImage beats rebuilding a radial gradient per stamp. */
function makeTip(color: string): HTMLCanvasElement {
  const canvas = makeCanvas(SPRITE, SPRITE);
  const ctx = canvas.getContext('2d')!;
  const half = SPRITE / 2;
  const g = ctx.createRadialGradient(half, half, 0, half, half, half);
  g.addColorStop(0, color);
  g.addColorStop(0.55, color);
  g.addColorStop(1, transparent(color));
  ctx.fillStyle = g;
  ctx.fillRect(0, 0, SPRITE, SPRITE);
  return canvas;
}

export class PaintSystem {
  readonly atlas: number;
  readonly colorCanvas: HTMLCanvasElement;
  readonly roughCanvas: HTMLCanvasElement;
  readonly metalCanvas: HTMLCanvasElement;
  readonly colorTexture: THREE.CanvasTexture;
  readonly roughTexture: THREE.CanvasTexture;
  readonly metalTexture: THREE.CanvasTexture;
  readonly material: THREE.MeshPhysicalMaterial;

  brushColor = new THREE.Color();
  brushHex = '#C8B89A';
  brushSize = 0.05;
  brushOpacity = 0.55;
  roughness = 0.55;
  metalness = 0.0;
  strokeCount = 0;

  private cctx: CanvasRenderingContext2D;
  private rctx: CanvasRenderingContext2D;
  private mctx: CanvasRenderingContext2D;
  private dirty = false;
  private lastUpload = 0;
  private lastStamp = 0;
  private _color = new THREE.Color();
  private _uv = new THREE.Vector2();

  private colorTip: HTMLCanvasElement | null = null;
  private colorTipKey = '';
  private roughTip: HTMLCanvasElement | null = null;
  private roughTipKey = '';
  private metalTip: HTMLCanvasElement | null = null;
  private metalTipKey = '';

  constructor(atlas = ATLAS) {
    this.atlas = atlas;
    this.colorCanvas = makeCanvas(atlas, atlas);
    this.roughCanvas = makeCanvas(atlas / 2, atlas / 2);
    this.metalCanvas = makeCanvas(atlas / 2, atlas / 2);
    this.cctx = this.colorCanvas.getContext('2d', { willReadFrequently: true })!;
    this.rctx = this.roughCanvas.getContext('2d', { willReadFrequently: true })!;
    this.mctx = this.metalCanvas.getContext('2d', { willReadFrequently: true })!;
    this.brushColor.setStyle(this.brushHex, THREE.SRGBColorSpace);
    this.colorTexture = canvasTexture(this.colorCanvas, true);
    this.roughTexture = canvasTexture(this.roughCanvas, false);
    this.metalTexture = canvasTexture(this.metalCanvas, false);
    this.colorTexture.anisotropy = 8;
    this.roughTexture.anisotropy = 4;
    this.metalTexture.anisotropy = 4;
    // Roughness/metalness are low-frequency; skipping mips keeps stroke uploads cheap.
    this.roughTexture.generateMipmaps = false;
    this.metalTexture.generateMipmaps = false;

    this.reset();

    const weave = createWeaveNormal();
    this.material = new THREE.MeshPhysicalMaterial({
      map: this.colorTexture,
      roughnessMap: this.roughTexture,
      metalnessMap: this.metalTexture,
      normalMap: weave,
      normalScale: new THREE.Vector2(0.16, 0.16),
      color: 0xffffff,
      roughness: 1.0,
      metalness: 1.0,
      clearcoat: 0.12,
      clearcoatRoughness: 0.55,
      envMapIntensity: 0.55,
    });
    this.material.name = 'hider paint';
    this.material.userData.baseColor = new THREE.Color(0.85, 0.85, 0.82);
  }

  reset(): void {
    this.cctx.globalAlpha = 1;
    this.cctx.fillStyle = '#e6e2d8';
    this.cctx.fillRect(0, 0, this.atlas, this.atlas);
    this.rctx.globalAlpha = 1;
    this.rctx.fillStyle = '#8c8c8c';
    this.rctx.fillRect(0, 0, this.atlas / 2, this.atlas / 2);
    this.mctx.globalAlpha = 1;
    this.mctx.fillStyle = '#000000';
    this.mctx.fillRect(0, 0, this.atlas / 2, this.atlas / 2);

    // subtle suit grain so the body is not a flat plastic surface
    const img = this.cctx.getImageData(0, 0, this.atlas, this.atlas);
    const d = img.data;
    const rand = mulberry32(19);
    for (let i = 0; i < d.length; i += 4) {
      const n = (rand() - 0.5) * 5;
      d[i] = Math.max(0, Math.min(255, d[i] + n));
      d[i + 1] = Math.max(0, Math.min(255, d[i + 1] + n));
      d[i + 2] = Math.max(0, Math.min(255, d[i + 2] + n));
    }
    this.cctx.putImageData(img, 0, 0);
    this.strokeCount = 0;
    this.dirty = true;
    this.flush();
  }

  setColor(hex: string): void {
    this.brushHex = (hex.startsWith('#') ? hex : `#${hex}`).toUpperCase();
    this.brushColor.setStyle(this.brushHex, THREE.SRGBColorSpace);
  }

  getColorHex(): string {
    return this.brushHex;
  }

  setBrushSize(m: number): void {
    this.brushSize = Math.min(0.3, Math.max(0.005, m));
  }

  setOpacity(v: number): void {
    this.brushOpacity = v;
  }

  setRoughness(v: number): void {
    this.roughness = v;
  }

  setMetalness(v: number): void {
    this.metalness = v;
  }

  radiusPx(partName: string): number {
    const part = PARTS[partName] ?? PARTS.torso;
    return Math.max(3, this.brushSize * part.pxPerM * (this.atlas / ATLAS));
  }

  /** Paint one stamp at an atlas UV. */
  stamp(partName: string, uv: THREE.Vector2, alphaMul = 1): void {
    const part = PARTS[partName];
    if (!part) return;
    const x = uv.x * this.atlas;
    const y = (1 - uv.y) * this.atlas;
    const r = this.radiusPx(partName);
    const alpha = this.brushOpacity * alphaMul;
    this.stampCanvas(this.cctx, x, y, r, part, this.colorTipFor(), alpha);
    const rr = r / 2;
    const rough = Math.round(this.roughness * 255);
    const metal = Math.round(this.metalness * 255);
    this.stampCanvas(this.rctx, x / 2, y / 2, rr, part, this.roughTipFor(rough), alpha);
    this.stampCanvas(this.mctx, x / 2, y / 2, rr, part, this.metalTipFor(metal), alpha);
    this.lastStamp = performance.now();
    this.dirty = true;
    this.strokeCount++;
  }

  /** Paint a smooth stroke between two atlas UVs on the same part. */
  stroke(partName: string, from: THREE.Vector2, to: THREE.Vector2, alphaMul = 1): void {
    const part = PARTS[partName];
    if (!part) return;
    const r = this.radiusPx(partName);
    const ax = from.x * this.atlas;
    const ay = (1 - from.y) * this.atlas;
    const bx = to.x * this.atlas;
    const by = (1 - to.y) * this.atlas;
    const dist = Math.hypot(bx - ax, by - ay);
    if (dist > Math.max(280, r * 2.6)) {
      this.stamp(partName, to, alphaMul);
      return;
    }
    const step = Math.max(1.2, r * 0.16);
    const count = Math.max(1, Math.ceil(dist / step));
    for (let i = 0; i <= count; i++) {
      const t = count === 0 ? 0 : i / count;
      this._uv.set((ax + (bx - ax) * t) / this.atlas, 1 - (ay + (by - ay) * t) / this.atlas);
      this.stamp(partName, this._uv, alphaMul);
    }
  }

  private colorTipFor(): HTMLCanvasElement {
    if (!this.colorTip || this.colorTipKey !== this.brushHex) {
      this.colorTip = makeTip(this.brushHex);
      this.colorTipKey = this.brushHex;
    }
    return this.colorTip;
  }

  private roughTipFor(value: number): HTMLCanvasElement {
    const key = `rgb(${value},${value},${value})`;
    if (!this.roughTip || this.roughTipKey !== key) {
      this.roughTip = makeTip(key);
      this.roughTipKey = key;
    }
    return this.roughTip;
  }

  private metalTipFor(value: number): HTMLCanvasElement {
    const key = `rgb(${value},${value},${value})`;
    if (!this.metalTip || this.metalTipKey !== key) {
      this.metalTip = makeTip(key);
      this.metalTipKey = key;
    }
    return this.metalTip;
  }

  private stampCanvas(
    ctx: CanvasRenderingContext2D,
    x: number,
    y: number,
    r: number,
    part: PartDef,
    tip: HTMLCanvasElement,
    alpha: number,
  ): void {
    const size = ctx.canvas.width / GRID;
    const x0 = part.col * size;
    const y0 = part.row * size;
    const draw = (px: number, py: number) => {
      if (px + r < x0 || px - r > x0 + size || py + r < y0 || py - r > y0 + size) return;
      const edge = px - r < x0 + 2 || px + r > x0 + size - 2 || py - r < y0 + 2 || py + r > y0 + size - 2;
      if (edge) {
        ctx.save();
        ctx.beginPath();
        ctx.rect(x0 + 2, y0 + 2, size - 4, size - 4);
        ctx.clip();
      }
      ctx.globalAlpha = Math.min(1, alpha);
      ctx.drawImage(tip, px - r, py - r, r * 2, r * 2);
      if (edge) ctx.restore();
    };
    draw(x, y);
    // wrap across the capsule UV seam within the tile
    if (x - x0 < r) draw(x + size, y);
    if (x0 + size - x < r) draw(x - size, y);
    if (y - y0 < r) draw(x, y + size);
    if (y0 + size - y < r) draw(x, y - size);
  }

  sampleColor(uv: THREE.Vector2): THREE.Color {
    const x = Math.max(0, Math.min(this.atlas - 1, Math.floor(uv.x * this.atlas)));
    const y = Math.max(0, Math.min(this.atlas - 1, Math.floor((1 - uv.y) * this.atlas)));
    const d = this.cctx.getImageData(x, y, 1, 1).data;
    this._color.setRGB(d[0] / 255, d[1] / 255, d[2] / 255, THREE.SRGBColorSpace);
    return this._color.clone();
  }

  fillBody(hex: string): void {
    this.setColor(hex);
    this.cctx.globalAlpha = 1;
    this.cctx.fillStyle = hex;
    this.cctx.fillRect(0, 0, this.atlas, this.atlas);
    const rough = Math.round(this.roughness * 255);
    const metal = Math.round(this.metalness * 255);
    this.rctx.fillStyle = `rgb(${rough},${rough},${rough})`;
    this.rctx.fillRect(0, 0, this.atlas / 2, this.atlas / 2);
    this.mctx.fillStyle = `rgb(${metal},${metal},${metal})`;
    this.mctx.fillRect(0, 0, this.atlas / 2, this.atlas / 2);
    this.flush();
  }

  /** Fill one body part's tile, leaving the atlas padding untouched. */
  fillPart(partName: string, hex: string): void {
    const part = PARTS[partName];
    if (!part) return;
    const tile = this.atlas / GRID;
    const pad = Math.max(2, Math.round((PAD * this.atlas) / ATLAS));
    const x = part.col * tile + pad;
    const y = part.row * tile + pad;
    const w = tile - pad * 2;
    this.cctx.globalAlpha = 1;
    this.cctx.fillStyle = hex;
    this.cctx.fillRect(x, y, w, w);
    const rough = Math.round(this.roughness * 255);
    const metal = Math.round(this.metalness * 255);
    this.rctx.globalAlpha = 1;
    this.rctx.fillStyle = `rgb(${rough},${rough},${rough})`;
    this.rctx.fillRect(x / 2, y / 2, w / 2, w / 2);
    this.mctx.globalAlpha = 1;
    this.mctx.fillStyle = `rgb(${metal},${metal},${metal})`;
    this.mctx.fillRect(x / 2, y / 2, w / 2, w / 2);
    this.lastStamp = performance.now();
    this.dirty = true;
    this.strokeCount++;
  }

  markDirty(): void {
    this.dirty = true;
  }

  flush(full = true): void {
    this.colorTexture.needsUpdate = true;
    if (full) {
      this.roughTexture.needsUpdate = true;
      this.metalTexture.needsUpdate = true;
    }
    this.lastUpload = performance.now();
    if (full) this.dirty = false;
  }

  update(): void {
    if (!this.dirty) return;
    const now = performance.now();
    if (now - this.lastUpload < 80) return;
    const settled = now - this.lastStamp > 160;
    this.flush(settled);
  }
}
