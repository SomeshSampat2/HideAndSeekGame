import type { Collider } from '../world/Builder';
import { overlapsCapsule } from './Collision';

export interface Rect {
  x1: number;
  x2: number;
  z1: number;
  z2: number;
}

interface Node {
  i: number;
  f: number;
}

class MinHeap {
  private items: Node[] = [];

  push(node: Node): void {
    this.items.push(node);
    let i = this.items.length - 1;
    while (i > 0) {
      const p = (i - 1) >> 1;
      if (this.items[p].f <= this.items[i].f) break;
      [this.items[p], this.items[i]] = [this.items[i], this.items[p]];
      i = p;
    }
  }

  pop(): Node | undefined {
    if (!this.items.length) return undefined;
    const top = this.items[0];
    const last = this.items.pop()!;
    if (this.items.length) {
      this.items[0] = last;
      let i = 0;
      for (;;) {
        const l = i * 2 + 1;
        const r = l + 1;
        let m = i;
        if (l < this.items.length && this.items[l].f < this.items[m].f) m = l;
        if (r < this.items.length && this.items[r].f < this.items[m].f) m = r;
        if (m === i) break;
        [this.items[m], this.items[i]] = [this.items[i], this.items[m]];
        i = m;
      }
    }
    return top;
  }

  get size(): number {
    return this.items.length;
  }
}

export class NavGrid {
  readonly cell = 0.35;
  readonly minX: number;
  readonly minZ: number;
  readonly cols: number;
  readonly rows: number;
  readonly blocked: Uint8Array;
  private rects: Rect[];

  constructor(bounds: Rect, rects: Rect[], colliders: Collider[], radius = 0.3, height = 1.7) {
    this.minX = bounds.x1;
    this.minZ = bounds.z1;
    this.cols = Math.ceil((bounds.x2 - bounds.x1) / this.cell);
    this.rows = Math.ceil((bounds.z2 - bounds.z1) / this.cell);
    this.rects = rects;
    this.blocked = new Uint8Array(this.cols * this.rows);

    for (let r = 0; r < this.rows; r++) {
      for (let c = 0; c < this.cols; c++) {
        const x = this.minX + (c + 0.5) * this.cell;
        const z = this.minZ + (r + 0.5) * this.cell;
        let blocked = !this.insideRects(x, z);
        if (!blocked) {
          for (const col of colliders) {
            if (col.tag === 'player-barrier') continue;
            if (overlapsCapsule(x, 0.05, z, radius, height, col)) {
              blocked = true;
              break;
            }
          }
        }
        this.blocked[r * this.cols + c] = blocked ? 1 : 0;
      }
    }
  }

  private insideRects(x: number, z: number): boolean {
    for (const r of this.rects) {
      if (x >= r.x1 && x <= r.x2 && z >= r.z1 && z <= r.z2) return true;
    }
    return false;
  }

  toCell(x: number, z: number): { c: number; r: number } {
    return {
      c: Math.floor((x - this.minX) / this.cell),
      r: Math.floor((z - this.minZ) / this.cell),
    };
  }

  toWorld(c: number, r: number): { x: number; z: number } {
    return {
      x: this.minX + (c + 0.5) * this.cell,
      z: this.minZ + (r + 0.5) * this.cell,
    };
  }

  isFree(c: number, r: number): boolean {
    if (c < 0 || r < 0 || c >= this.cols || r >= this.rows) return false;
    return this.blocked[r * this.cols + c] === 0;
  }

  isFreeWorld(x: number, z: number): boolean {
    const { c, r } = this.toCell(x, z);
    return this.isFree(c, r);
  }

  nearestFree(x: number, z: number): { c: number; r: number } | null {
    const start = this.toCell(x, z);
    if (this.isFree(start.c, start.r)) return start;
    for (let radius = 1; radius < 16; radius++) {
      for (let dr = -radius; dr <= radius; dr++) {
        for (let dc = -radius; dc <= radius; dc++) {
          if (Math.abs(dr) !== radius && Math.abs(dc) !== radius) continue;
          const c = start.c + dc;
          const r = start.r + dr;
          if (this.isFree(c, r)) return { c, r };
        }
      }
    }
    return null;
  }

  lineWalkable(ax: number, az: number, bx: number, bz: number): boolean {
    const dist = Math.hypot(bx - ax, bz - az);
    const steps = Math.ceil(dist / (this.cell * 0.45));
    for (let i = 0; i <= steps; i++) {
      const t = steps === 0 ? 0 : i / steps;
      const x = ax + (bx - ax) * t;
      const z = az + (bz - az) * t;
      if (!this.isFreeWorld(x, z)) return false;
    }
    return true;
  }

  findPath(startX: number, startZ: number, goalX: number, goalZ: number): { x: number; z: number }[] {
    const s = this.nearestFree(startX, startZ);
    const g = this.nearestFree(goalX, goalZ);
    if (!s || !g) return [];

    const cols = this.cols;
    const startIdx = s.r * cols + s.c;
    const goalIdx = g.r * cols + g.c;
    if (startIdx === goalIdx) {
      const w = this.toWorld(g.c, g.r);
      return [w];
    }

    const total = this.cols * this.rows;
    const gScore = new Float32Array(total).fill(Infinity);
    const came = new Int32Array(total).fill(-1);
    const closed = new Uint8Array(total);
    const open = new MinHeap();
    const h = (c: number, r: number) => Math.hypot(c - g.c, r - g.r);
    gScore[startIdx] = 0;
    open.push({ i: startIdx, f: h(s.c, s.r) });

    const dirs = [
      [1, 0, 1],
      [-1, 0, 1],
      [0, 1, 1],
      [0, -1, 1],
      [1, 1, Math.SQRT2],
      [1, -1, Math.SQRT2],
      [-1, 1, Math.SQRT2],
      [-1, -1, Math.SQRT2],
    ];

    while (open.size) {
      const node = open.pop()!;
      if (closed[node.i]) continue;
      if (node.i === goalIdx) break;
      closed[node.i] = 1;
      const c = node.i % cols;
      const r = Math.floor(node.i / cols);
      for (const [dc, dr, cost] of dirs) {
        const nc = c + dc;
        const nr = r + dr;
        if (!this.isFree(nc, nr)) continue;
        if (dc !== 0 && dr !== 0) {
          if (!this.isFree(c + dc, r) || !this.isFree(c, r + dr)) continue;
        }
        const ni = nr * cols + nc;
        if (closed[ni]) continue;
        const ng = gScore[node.i] + cost;
        if (ng < gScore[ni]) {
          gScore[ni] = ng;
          came[ni] = node.i;
          open.push({ i: ni, f: ng + h(nc, nr) * 1.02 });
        }
      }
    }

    if (came[goalIdx] === -1 && startIdx !== goalIdx) return [];
    const path: { x: number; z: number }[] = [];
    let cur = goalIdx;
    while (cur !== -1) {
      const c = cur % cols;
      const r = Math.floor(cur / cols);
      path.push(this.toWorld(c, r));
      if (cur === startIdx) break;
      cur = came[cur];
    }
    path.reverse();

    // string-pull smoothing
    if (path.length > 2) {
      const out: { x: number; z: number }[] = [path[0]];
      let i = 0;
      while (i < path.length - 1) {
        let j = path.length - 1;
        for (; j > i + 1; j--) {
          if (this.lineWalkable(path[i].x, path[i].z, path[j].x, path[j].z)) break;
        }
        out.push(path[j]);
        i = j;
      }
      return out;
    }
    return path;
  }
}
