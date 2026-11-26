import { clamp, TAU } from '../core/utils';

function hsvToRgb(h: number, s: number, v: number): [number, number, number] {
  const c = v * s;
  const hp = (h % 1) * 6;
  const x = c * (1 - Math.abs((hp % 2) - 1));
  let r = 0;
  let g = 0;
  let b = 0;
  if (hp < 1) [r, g, b] = [c, x, 0];
  else if (hp < 2) [r, g, b] = [x, c, 0];
  else if (hp < 3) [r, g, b] = [0, c, x];
  else if (hp < 4) [r, g, b] = [0, x, c];
  else if (hp < 5) [r, g, b] = [x, 0, c];
  else [r, g, b] = [c, 0, x];
  const m = v - c;
  return [r + m, g + m, b + m];
}

function rgbToHsv(r: number, g: number, b: number): [number, number, number] {
  const max = Math.max(r, g, b);
  const min = Math.min(r, g, b);
  const d = max - min;
  let h = 0;
  if (d !== 0) {
    if (max === r) h = ((g - b) / d) % 6;
    else if (max === g) h = (b - r) / d + 2;
    else h = (r - g) / d + 4;
    h /= 6;
    if (h < 0) h += 1;
  }
  const s = max === 0 ? 0 : d / max;
  return [h, s, max];
}

export class ColorWheel {
  hue = 0.1;
  sat = 0.22;
  val = 0.78;
  private canvas: HTMLCanvasElement;
  private ctx: CanvasRenderingContext2D;
  private base: HTMLCanvasElement;
  private onChange: (hex: string) => void;
  private dragging = false;
  private size: number;

  constructor(canvas: HTMLCanvasElement, onChange: (hex: string) => void) {
    this.canvas = canvas;
    this.ctx = canvas.getContext('2d')!;
    this.onChange = onChange;
    this.size = canvas.width;
    this.base = document.createElement('canvas');
    this.base.width = this.size;
    this.base.height = this.size;
    this.drawBase();
    this.draw();

    canvas.addEventListener('pointerdown', (e) => {
      this.dragging = true;
      canvas.setPointerCapture(e.pointerId);
      this.pick(e);
    });
    canvas.addEventListener('pointermove', (e) => {
      if (this.dragging) this.pick(e);
    });
    canvas.addEventListener('pointerup', (e) => {
      this.dragging = false;
      try {
        canvas.releasePointerCapture(e.pointerId);
      } catch {
        /* noop */
      }
    });
    canvas.addEventListener('pointercancel', () => {
      this.dragging = false;
    });
  }

  private drawBase(): void {
    const size = this.size;
    const bctx = this.base.getContext('2d')!;
    const img = bctx.createImageData(size, size);
    const r = size / 2;
    for (let y = 0; y < size; y++) {
      for (let x = 0; x < size; x++) {
        const dx = x - r;
        const dy = y - r;
        const dist = Math.hypot(dx, dy);
        const i = (y * size + x) * 4;
        if (dist > r - 1) {
          img.data[i + 3] = 0;
          continue;
        }
        const h = (Math.atan2(dy, dx) / TAU + 1) % 1;
        const s = Math.min(1, dist / (r - 1));
        const [rr, gg, bb] = hsvToRgb(h, s, 1);
        img.data[i] = rr * 255;
        img.data[i + 1] = gg * 255;
        img.data[i + 2] = bb * 255;
        img.data[i + 3] = 255;
      }
    }
    bctx.putImageData(img, 0, 0);
  }

  draw(): void {
    const size = this.size;
    const ctx = this.ctx;
    const r = size / 2;
    ctx.clearRect(0, 0, size, size);
    ctx.save();
    ctx.beginPath();
    ctx.arc(r, r, r - 1, 0, TAU);
    ctx.clip();
    ctx.drawImage(this.base, 0, 0);
    if (this.val < 0.995) {
      ctx.globalAlpha = 1 - this.val;
      ctx.fillStyle = '#000';
      ctx.fillRect(0, 0, size, size);
      ctx.globalAlpha = 1;
    }
    ctx.restore();

    // marker
    const angle = this.hue * TAU;
    const dist = this.sat * (r - 1);
    const mx = r + Math.cos(angle) * dist;
    const my = r + Math.sin(angle) * dist;
    ctx.beginPath();
    ctx.arc(mx, my, 8, 0, TAU);
    ctx.strokeStyle = 'rgba(0,0,0,0.6)';
    ctx.lineWidth = 3;
    ctx.stroke();
    ctx.beginPath();
    ctx.arc(mx, my, 7, 0, TAU);
    ctx.strokeStyle = '#fff';
    ctx.lineWidth = 2;
    ctx.stroke();
  }

  private pick(e: PointerEvent): void {
    const rect = this.canvas.getBoundingClientRect();
    const x = ((e.clientX - rect.left) / rect.width) * this.size;
    const y = ((e.clientY - rect.top) / rect.height) * this.size;
    const r = this.size / 2;
    const dx = x - r;
    const dy = y - r;
    const dist = Math.hypot(dx, dy);
    if (dist > r) return;
    this.hue = (Math.atan2(dy, dx) / TAU + 1) % 1;
    this.sat = clamp(dist / (r - 1), 0, 1);
    this.draw();
    this.emit();
  }

  setValue(v: number): void {
    this.val = clamp(v, 0, 1);
    this.draw();
    this.emit();
  }

  setColor(hex: string): void {
    const c = hex.replace('#', '');
    const r = parseInt(c.slice(0, 2), 16) / 255;
    const g = parseInt(c.slice(2, 4), 16) / 255;
    const b = parseInt(c.slice(4, 6), 16) / 255;
    const [h, s, v] = rgbToHsv(r, g, b);
    this.hue = h;
    this.sat = s;
    this.val = v;
    this.draw();
  }

  getHex(): string {
    const [r, g, b] = hsvToRgb(this.hue, this.sat, this.val);
    const to = (n: number) => Math.round(clamp(n, 0, 1) * 255).toString(16).padStart(2, '0');
    return `#${to(r)}${to(g)}${to(b)}`.toUpperCase();
  }

  private emit(): void {
    this.onChange(this.getHex());
  }
}
