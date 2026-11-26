import * as THREE from 'three';
import { RoundedBoxGeometry } from 'three/examples/jsm/geometries/RoundedBoxGeometry.js';
import { mergeGeometries } from 'three/examples/jsm/utils/BufferGeometryUtils.js';
import { createGlobeTexture, createBookSpinesTexture } from './Textures';
import { mulberry32, TAU } from '../core/utils';
import type { Builder } from './Builder';
import type { Materials } from './Materials';

type Mat = THREE.Material;
type DetailLevel = 'low' | 'high';
let detailLevel: DetailLevel = 'low';
export function setDetailLevel(level: DetailLevel): void {
  detailLevel = level;
}
export function getDetailLevel(): DetailLevel {
  return detailLevel;
}
const lowDetail = () => detailLevel === 'low';
const segCount = (n: number) => (lowDetail() ? Math.max(6, Math.round(n * 0.55)) : n);

function pm(geo: THREE.BufferGeometry, mat: Mat, uvScale?: number): THREE.Mesh {
  const mesh = new THREE.Mesh(geo, mat);
  mesh.castShadow = true;
  mesh.receiveShadow = true;
  if (uvScale) mesh.userData.uvScale = uvScale;
  return mesh;
}

function box(w: number, h: number, d: number, mat: Mat, x: number, y: number, z: number, uv = 1.2): THREE.Mesh {
  const m = pm(new THREE.BoxGeometry(w, h, d), mat, uv);
  m.position.set(x, y, z);
  return m;
}

function rbox(w: number, h: number, d: number, r: number, mat: Mat, x: number, y: number, z: number, uv = 1.2): THREE.Mesh {
  const m = pm(new RoundedBoxGeometry(w, h, d, lowDetail() ? 1 : 3, Math.min(r, Math.min(w, h, d) / 2.2)), mat, uv);
  m.position.set(x, y, z);
  return m;
}

function cyl(rt: number, rb: number, h: number, mat: Mat, x: number, y: number, z: number, seg = 16): THREE.Mesh {
  const m = pm(new THREE.CylinderGeometry(rt, rb, h, segCount(seg)), mat);
  m.position.set(x, y, z);
  return m;
}

function sph(r: number, mat: Mat, x: number, y: number, z: number, seg = 20): THREE.Mesh {
  const m = pm(new THREE.SphereGeometry(r, segCount(seg), Math.max(6, Math.round(segCount(seg) / 2))), mat);
  m.position.set(x, y, z);
  return m;
}

function torus(r: number, tube: number, mat: Mat, x: number, y: number, z: number, rx = 0, ry = 0, rz = 0): THREE.Mesh {
  const m = pm(new THREE.TorusGeometry(r, tube, lowDetail() ? 5 : 8, segCount(28)), mat);
  m.position.set(x, y, z);
  m.rotation.set(rx, ry, rz);
  return m;
}

let _bookSpineMat: THREE.MeshStandardMaterial | null = null;
function bookSpineMaterial(): THREE.MeshStandardMaterial {
  if (_bookSpineMat) return _bookSpineMat;
  _bookSpineMat = new THREE.MeshStandardMaterial({ map: createBookSpinesTexture(), roughness: 0.85, envMapIntensity: 0.25 });
  _bookSpineMat.userData.baseColor = new THREE.Color(0x3a2a20);
  return _bookSpineMat;
}

function addStatic(b: Builder, g: THREE.Group, x: number, z: number, ry = 0): void {
  g.position.set(x, 0, z);
  g.rotation.y = ry;
  b.staticRoot.add(g);
}

function addDynamic(b: Builder, g: THREE.Group, x: number, z: number, ry = 0): void {
  g.position.set(x, 0, z);
  g.rotation.y = ry;
  b.dynamicRoot.add(g);
}

function localWorld(g: THREE.Group, lx: number, lz: number): { x: number; z: number } {
  const c = Math.cos(g.rotation.y);
  const s = Math.sin(g.rotation.y);
  return { x: g.position.x + lx * c + lz * s, z: g.position.z - lx * s + lz * c };
}

function col(b: Builder, g: THREE.Group, lx: number, ly: number, lz: number, w: number, h: number, d: number, tag?: string): void {
  const p = localWorld(g, lx, lz);
  b.addCollider(p.x, ly, p.z, w, h, d, g.rotation.y, tag);
}

function candleFlame(mat: Mat, x: number, y: number, z: number, scale = 1): THREE.Mesh {
  const m = new THREE.Mesh(new THREE.ConeGeometry(0.014 * scale, 0.07 * scale, 8), mat);
  m.position.set(x, y, z);
  m.castShadow = false;
  m.receiveShadow = false;
  return m;
}

function candle(mat: Mat, flameMat: Mat, x: number, y: number, z: number, h = 0.18): THREE.Group {
  const g = new THREE.Group();
  g.add(cyl(0.018, 0.02, h, mat, x, y + h / 2, z, 10));
  g.add(candleFlame(flameMat, x, y + h + 0.035, z));
  return g;
}

/* ------------------------------------------------------------------ */
/* Seating                                                             */
/* ------------------------------------------------------------------ */

export function chair(b: Builder, m: Materials, x: number, z: number, ry = 0, velvet: Mat = m.velvetRed): void {
  const g = new THREE.Group();
  g.add(rbox(0.46, 0.07, 0.46, 0.02, m.woodDark, 0, 0.45, 0));
  g.add(rbox(0.42, 0.06, 0.4, 0.02, velvet, 0, 0.5, 0.01));
  for (const [lx, lz] of [
    [-0.18, -0.18],
    [0.18, -0.18],
    [-0.18, 0.18],
    [0.18, 0.18],
  ]) {
    g.add(cyl(0.024, 0.032, 0.45, m.woodDark, lx, 0.225, lz, 8));
  }
  g.add(box(0.42, 0.035, 0.035, m.woodDark, 0, 0.16, 0.17));
  g.add(box(0.42, 0.035, 0.035, m.woodDark, 0, 0.16, -0.17));
  for (const lx of [-0.18, 0.18]) {
    g.add(cyl(0.022, 0.026, 0.58, m.woodDark, lx, 0.76, -0.2, 8));
  }
  g.add(rbox(0.46, 0.13, 0.055, 0.025, m.woodDark, 0, 1.03, -0.2));
  g.add(rbox(0.38, 0.42, 0.04, 0.02, velvet, 0, 0.79, -0.205));
  g.add(box(0.34, 0.02, 0.02, m.gold, 0, 0.58, -0.19));
  addStatic(b, g, x, z, ry);
  col(b, g, 0, 0.49, 0, 0.5, 0.12, 0.5, 'chair seat');
  col(b, g, 0, 0.79, -0.2, 0.46, 0.5, 0.1, 'chair back');
}

export function sofa(b: Builder, m: Materials, x: number, z: number, ry = 0, velvet: Mat = m.velvetGreen, width = 2.0): void {
  const g = new THREE.Group();
  g.add(rbox(width, 0.34, 0.9, 0.08, velvet, 0, 0.3, 0));
  const cushions = Math.max(2, Math.round(width / 0.72));
  const cw = (width - 0.2) / cushions;
  for (let i = 0; i < cushions; i++) {
    g.add(rbox(cw - 0.04, 0.16, 0.76, 0.06, velvet, -width / 2 + 0.1 + cw * (i + 0.5), 0.53, 0.03));
  }
  g.add(rbox(width, 0.62, 0.22, 0.09, velvet, 0, 0.78, -0.34));
  for (let i = 0; i < cushions; i++) {
    g.add(rbox(cw - 0.1, 0.46, 0.16, 0.07, velvet, -width / 2 + 0.1 + cw * (i + 0.5), 0.8, -0.24));
  }
  for (const s of [-1, 1]) {
    g.add(rbox(0.2, 0.58, 0.9, 0.08, velvet, (s * width) / 2, 0.55, 0));
    g.add(cyl(0.03, 0.04, 0.16, m.woodDark, s * (width / 2 - 0.1), 0.08, 0.34, 8));
    g.add(cyl(0.03, 0.04, 0.16, m.woodDark, s * (width / 2 - 0.1), 0.08, -0.34, 8));
  }
  addStatic(b, g, x, z, ry);
  col(b, g, 0, 0.48, 0, width + 0.1, 0.96, 1.0, 'sofa');
}

export function armchair(b: Builder, m: Materials, x: number, z: number, ry = 0, velvet: Mat = m.velvetBlue): void {
  const g = new THREE.Group();
  g.add(rbox(0.95, 0.3, 0.9, 0.08, velvet, 0, 0.3, 0));
  g.add(rbox(0.72, 0.16, 0.76, 0.06, velvet, 0, 0.51, 0.03));
  g.add(rbox(0.95, 0.62, 0.22, 0.09, velvet, 0, 0.78, -0.34));
  g.add(rbox(0.68, 0.5, 0.16, 0.07, velvet, 0, 0.8, -0.24));
  for (const s of [-1, 1]) {
    g.add(rbox(0.18, 0.52, 0.88, 0.08, velvet, s * 0.44, 0.55, 0));
    g.add(cyl(0.028, 0.036, 0.16, m.woodDark, s * 0.34, 0.08, 0.32, 8));
    g.add(cyl(0.028, 0.036, 0.16, m.woodDark, s * 0.34, 0.08, -0.32, 8));
  }
  addStatic(b, g, x, z, ry);
  col(b, g, 0, 0.48, 0, 1.0, 0.95, 1.0, 'armchair');
}

export function bench(b: Builder, m: Materials, x: number, z: number, ry = 0, velvet: Mat = m.velvetCream): void {
  const g = new THREE.Group();
  g.add(rbox(1.5, 0.14, 0.5, 0.05, velvet, 0, 0.46, 0));
  g.add(box(1.5, 0.06, 0.5, m.woodDark, 0, 0.38, 0));
  for (const lx of [-0.62, 0.62]) {
    for (const lz of [-0.18, 0.18]) {
      g.add(cyl(0.025, 0.03, 0.38, m.woodDark, lx, 0.19, lz, 8));
    }
  }
  addStatic(b, g, x, z, ry);
  col(b, g, 0, 0.3, 0, 1.55, 0.6, 0.55, 'bench');
}

/* ------------------------------------------------------------------ */
/* Tables                                                              */
/* ------------------------------------------------------------------ */

export function roundTable(b: Builder, m: Materials, x: number, z: number, cloth: Mat = m.velvetCream): void {
  const g = new THREE.Group();
  g.add(cyl(0.78, 0.82, 0.74, cloth, 0, 0.37, 0, 32));
  g.add(cyl(0.72, 0.72, 0.06, m.marbleCream, 0, 0.76, 0, 32));
  g.add(torus(0.73, 0.018, m.gold, 0, 0.79, 0, Math.PI / 2, 0, 0));
  g.add(cyl(0.14, 0.17, 0.1, m.ceramicWhite, 0, 0.83, 0, 16));
  for (let i = 0; i < 3; i++) {
    const a = (i / 3) * TAU;
    g.add(sph(0.055, i === 0 ? m.velvetRed : i === 1 ? m.velvetGreen : m.velvetBlue, Math.cos(a) * 0.1, 0.93, Math.sin(a) * 0.1, 10));
  }
  addStatic(b, g, x, z);
  col(b, g, 0, 0.4, 0, 1.6, 0.8, 1.6, 'table');
  for (let i = 0; i < 4; i++) {
    const a = (i / 4) * TAU + Math.PI / 4;
    chair(b, m, x + Math.cos(a) * 1.05, z + Math.sin(a) * 1.05, a + Math.PI, cloth === m.velvetCream ? m.velvetRed : m.velvetGreen);
  }
}

export function longTable(b: Builder, m: Materials, x: number, z: number, ry = 0, length = 4.2): void {
  const g = new THREE.Group();
  g.add(rbox(length, 0.08, 1.05, 0.03, m.woodWalnut, 0, 0.76, 0));
  g.add(box(length - 0.1, 0.14, 0.9, m.woodDark, 0, 0.66, 0));
  for (const lx of [-length / 2 + 0.18, length / 2 - 0.18]) {
    for (const lz of [-0.38, 0.38]) {
      g.add(cyl(0.04, 0.055, 0.72, m.woodDark, lx, 0.36, lz, 10));
    }
  }
  // runner
  const runner = pm(new THREE.PlaneGeometry(length - 0.5, 0.42), m.velvetCream);
  runner.rotation.x = -Math.PI / 2;
  runner.position.set(0, 0.805, 0);
  g.add(runner);
  // plates
  for (const side of [-1, 1]) {
    for (let i = -1; i <= 1; i++) {
      if (lowDetail() && i !== 0) continue;
      const px = i * (length / 3.4);
      g.add(cyl(0.13, 0.13, 0.014, m.ceramicWhite, px, 0.816, side * 0.3, 20));
      g.add(cyl(0.105, 0.105, 0.008, m.ceramicBlue, px, 0.824, side * 0.3, 20));
    }
  }
  // candelabra
  g.add(candelabra(b, m, 0, 0, 0, 0.85, 0, 0.0, true));
  addStatic(b, g, x, z, ry);
  col(b, g, 0, 0.4, 0, length, 0.8, 1.1, 'dining table');
  for (let i = -2; i <= 2; i++) {
    const px = (i * length) / 5.2;
    chair(b, m, x + Math.cos(ry) * px + Math.sin(ry) * 0.85, z - Math.sin(ry) * px + Math.cos(ry) * 0.85, ry + Math.PI, m.velvetRed);
    chair(b, m, x + Math.cos(ry) * px - Math.sin(ry) * 0.85, z - Math.sin(ry) * px - Math.cos(ry) * 0.85, ry, m.velvetRed);
  }
}

export function consoleTable(b: Builder, m: Materials, x: number, z: number, ry = 0, length = 1.3): void {
  const g = new THREE.Group();
  g.add(rbox(length, 0.06, 0.38, 0.02, m.marbleCream, 0, 0.85, 0));
  g.add(box(length - 0.08, 0.1, 0.3, m.woodDark, 0, 0.76, 0));
  for (const lx of [-length / 2 + 0.08, length / 2 - 0.08]) {
    g.add(cyl(0.035, 0.045, 0.75, m.woodDark, lx, 0.375, 0, 10));
  }
  g.add(box(length - 0.1, 0.04, 0.04, m.woodDark, 0, 0.18, 0));
  g.add(cyl(0.1, 0.13, 0.26, m.ceramicBlue, -length * 0.22, 1.0, 0, 16));
  g.add(cyl(0.06, 0.08, 0.18, m.ceramicWhite, length * 0.26, 0.97, 0, 16));
  addStatic(b, g, x, z, ry);
  col(b, g, 0, 0.86, 0, length, 0.08, 0.42, 'console top');
  col(b, g, -length / 2 + 0.08, 0.4, 0, 0.1, 0.78, 0.1, 'console leg');
  col(b, g, length / 2 - 0.08, 0.4, 0, 0.1, 0.78, 0.1, 'console leg');
}

export function sideboard(b: Builder, m: Materials, x: number, z: number, ry = 0, length = 1.8): void {
  const g = new THREE.Group();
  g.add(rbox(length, 0.82, 0.52, 0.03, m.woodWalnut, 0, 0.47, 0));
  g.add(rbox(length + 0.06, 0.05, 0.56, 0.02, m.marbleCream, 0, 0.9, 0));
  for (const s of [-1, 1]) {
    g.add(box(length * 0.3, 0.18, 0.02, m.woodDark, s * length * 0.23, 0.68, 0.265));
    g.add(cyl(0.012, 0.012, 0.12, m.brass, s * length * 0.23, 0.68, 0.285, 8).rotateZ(Math.PI / 2));
  }
  for (const lx of [-length / 2 + 0.08, length / 2 - 0.08]) {
    for (const lz of [-0.2, 0.2]) {
      g.add(cyl(0.03, 0.04, 0.12, m.woodDark, lx, 0.06, lz, 8));
    }
  }
  g.add(cyl(0.14, 0.17, 0.32, m.ceramicWhite, -length * 0.3, 1.08, 0, 16));
  addStatic(b, g, x, z, ry);
  col(b, g, 0, 0.47, 0, length, 0.94, 0.56, 'sideboard');
}

export function coffeeTable(b: Builder, m: Materials, x: number, z: number, ry = 0): void {
  const g = new THREE.Group();
  g.add(rbox(1.25, 0.06, 0.65, 0.02, m.marbleCream, 0, 0.42, 0));
  g.add(box(1.1, 0.04, 0.5, m.woodDark, 0, 0.36, 0));
  for (const lx of [-0.52, 0.52]) {
    for (const lz of [-0.24, 0.24]) {
      g.add(cyl(0.022, 0.028, 0.36, m.woodDark, lx, 0.18, lz, 8));
    }
  }
  // books
  for (let i = 0; i < 3; i++) {
    g.add(box(0.3 - i * 0.02, 0.035, 0.22, m.books[(i * 3 + 1) % m.books.length], -0.22, 0.455 + i * 0.036, 0.02).rotateY(0.12 * i));
  }
  g.add(cyl(0.09, 0.11, 0.1, m.ceramicBlue, 0.28, 0.48, 0, 16));
  addStatic(b, g, x, z, ry);
  col(b, g, 0, 0.42, 0, 1.3, 0.08, 0.7, 'coffee table');
  col(b, g, -0.52, 0.18, 0, 0.08, 0.36, 0.08, 'coffee leg');
  col(b, g, 0.52, 0.18, 0, 0.08, 0.36, 0.08, 'coffee leg');
}

/* ------------------------------------------------------------------ */
/* Storage / decor                                                     */
/* ------------------------------------------------------------------ */

export function bookshelf(b: Builder, m: Materials, x: number, z: number, ry = 0, width = 2.4, height = 2.6): void {
  const g = new THREE.Group();
  const depth = 0.38;
  g.add(box(width, height, 0.04, m.woodDark, 0, height / 2, -depth / 2));
  for (const s of [-1, 1]) {
    g.add(box(0.08, height, depth, m.woodDark, s * (width / 2 - 0.04), height / 2, 0));
  }
  g.add(box(width, 0.08, depth, m.woodDark, 0, height - 0.04, 0));
  g.add(box(width, 0.1, depth + 0.04, m.woodDark, 0, 0.05, 0));
  g.add(box(width + 0.1, 0.06, depth + 0.06, m.woodDark, 0, height - 0.02, 0));
  g.add(box(width + 0.06, 0.05, depth + 0.04, m.woodDark, 0, height * 0.98, 0));
  const shelves = 4;
  const rand = mulberry32(Math.floor(x * 13 + z * 7 + 100));
  for (let s = 1; s <= shelves; s++) {
    const sy = 0.12 + (s / (shelves + 1)) * (height - 0.3);
    g.add(box(width - 0.18, 0.05, depth - 0.04, m.woodDark, 0, sy, 0));
    if (lowDetail()) {
      const gap = (height - 0.3) / (shelves + 1);
      const ph = gap - 0.08;
      const spine = new THREE.Mesh(new THREE.PlaneGeometry(width - 0.22, ph), bookSpineMaterial());
      spine.position.set(0, sy + 0.03 + ph / 2, -depth / 2 + 0.08);
      g.add(spine);
    } else {
      let bx = -width / 2 + 0.14;
      while (bx < width / 2 - 0.16) {
        const bw = 0.03 + rand() * 0.045;
        const bh = 0.2 + rand() * 0.16;
        const lean = rand() > 0.88 ? (rand() - 0.5) * 0.4 : 0;
        const book = box(bw, bh, 0.22 + rand() * 0.06, m.books[Math.floor(rand() * m.books.length)], bx + bw / 2, sy + 0.03 + bh / 2, 0.02);
        book.rotation.z = lean;
        g.add(book);
        bx += bw + 0.008 + rand() * 0.01;
        if (rand() > 0.93) bx += 0.08;
      }
    }
  }
  addStatic(b, g, x, z, ry);
  col(b, g, 0, height / 2, 0, width, height, depth + 0.04, 'bookshelf');
}

export function chinaCabinet(b: Builder, m: Materials, x: number, z: number, ry = 0): void {
  const g = new THREE.Group();
  g.add(rbox(1.5, 1.05, 0.5, 0.03, m.woodWalnut, 0, 0.55, 0));
  g.add(rbox(1.5, 1.0, 0.46, 0.03, m.woodDark, 0, 1.55, 0));
  const cabinetGlass = box(1.38, 0.9, 0.02, m.glass, 0, 1.55, 0.24);
  cabinetGlass.castShadow = false;
  g.add(cabinetGlass);
  for (let i = 0; i < 3; i++) {
    g.add(box(1.38, 0.03, 0.4, m.woodDark, 0, 1.18 + i * 0.34, 0));
    for (let k = 0; k < 4; k++) {
      g.add(cyl(0.09, 0.09, 0.012, k % 2 === 0 ? m.ceramicWhite : m.ceramicBlue, -0.48 + k * 0.32, 1.21 + i * 0.34, 0.02, 16));
    }
  }
  g.add(box(1.42, 0.05, 0.52, m.marbleCream, 0, 2.06, 0));
  for (const lx of [-0.62, 0.62]) {
    g.add(cyl(0.03, 0.04, 0.12, m.woodDark, lx, 0.06, 0, 8));
  }
  addStatic(b, g, x, z, ry);
  col(b, g, 0, 1.05, 0, 1.55, 2.1, 0.55, 'cabinet');
}

export function grandPiano(b: Builder, m: Materials, x: number, z: number, ry = 0): void {
  const g = new THREE.Group();
  const shape = new THREE.Shape();
  shape.moveTo(-0.78, -1.05);
  shape.lineTo(0.78, -1.05);
  shape.lineTo(0.78, 0.35);
  shape.bezierCurveTo(0.78, 0.9, 0.35, 1.15, -0.15, 1.1);
  shape.bezierCurveTo(-0.62, 1.05, -0.78, 0.65, -0.78, 0.35);
  shape.closePath();
  const bodyGeo = new THREE.ExtrudeGeometry(shape, { depth: 0.3, bevelEnabled: true, bevelSize: 0.02, bevelThickness: 0.02, bevelSegments: lowDetail() ? 1 : 2, curveSegments: lowDetail() ? 12 : 24 });
  bodyGeo.rotateX(-Math.PI / 2);
  const body = pm(bodyGeo, m.woodBlack, 1.0);
  body.position.y = 0.62;
  g.add(body);

  const lidGeo = new THREE.ExtrudeGeometry(shape, { depth: 0.035, bevelEnabled: true, bevelSize: 0.01, bevelThickness: 0.01, bevelSegments: 1, curveSegments: lowDetail() ? 10 : 20 });
  lidGeo.rotateX(-Math.PI / 2);
  const lid = pm(lidGeo, m.woodBlack, 1.0);
  lid.position.set(0, 1.02, -0.02);
  lid.rotation.x = 0.42;
  g.add(lid);
  // lid prop
  g.add(cyl(0.015, 0.02, 0.55, m.woodBlack, 0.4, 0.95, 0.1, 8).rotateZ(0.25));

  for (const [lx, lz] of [
    [-0.62, 0.82],
    [0.62, 0.82],
    [0.0, -0.82],
  ]) {
    g.add(cyl(0.055, 0.075, 0.64, m.woodBlack, lx, 0.32, lz, 12));
    g.add(cyl(0.08, 0.09, 0.04, m.brass, lx, 0.02, lz, 12));
  }
  // keyboard
  g.add(rbox(1.35, 0.09, 0.26, 0.02, m.woodBlack, 0, 0.72, 1.14));
  for (let i = 0; i < 22; i++) {
    g.add(box(0.052, 0.025, 0.24, m.ceramicWhite, -0.62 + i * 0.058, 0.78, 1.14, 0.5));
  }
  for (let i = 0; i < 15; i++) {
    if (i % 7 === 2 || i % 7 === 6) continue;
    g.add(box(0.032, 0.035, 0.14, m.woodBlack, -0.6 + i * 0.058, 0.79, 1.09, 0.5));
  }
  // music stand
  g.add(box(0.8, 0.02, 0.36, m.woodBlack, 0, 1.0, 0.82).rotateX(-0.9));
  // bench
  g.add(rbox(0.8, 0.12, 0.36, 0.04, m.velvetRed, 0, 0.46, 1.75));
  for (const lx of [-0.32, 0.32]) {
    for (const lz of [-0.14, 0.14]) {
      g.add(cyl(0.025, 0.03, 0.4, m.woodBlack, lx, 0.2, 1.75 + lz, 8));
    }
  }
  addStatic(b, g, x, z, ry);
  col(b, g, 0, 0.8, 0, 1.6, 0.4, 2.2, 'piano body');
  for (const [lx, lz] of [
    [-0.62, 0.82],
    [0.62, 0.82],
    [0.0, -0.82],
  ]) {
    col(b, g, lx, 0.3, lz, 0.16, 0.6, 0.16, 'piano leg');
  }
  col(b, g, 0, 0.46, 1.75, 0.85, 0.12, 0.4, 'piano bench');
}

export function foldingScreen(b: Builder, m: Materials, x: number, z: number, ry = 0): void {
  const g = new THREE.Group();
  for (let i = -1; i <= 1; i++) {
    const panel = new THREE.Group();
    panel.add(box(0.04, 1.9, 0.7, m.woodDark, 0, 0.95, 0));
    const insert = pm(new THREE.PlaneGeometry(0.62, 1.7), i === 0 ? m.wallpaperRed : m.velvetGreen, 0);
    insert.rotation.y = Math.PI / 2;
    insert.position.set(0.025, 0.95, 0);
    panel.add(insert);
    panel.position.set(i * 0.72, 0, Math.abs(i) * 0.16);
    panel.rotation.y = i * 0.42;
    g.add(panel);
  }
  addStatic(b, g, x, z, ry);
  col(b, g, 0, 0.95, 0.1, 2.2, 1.9, 0.8, 'screen');
}

export function vase(b: Builder, m: Materials, x: number, z: number, scale = 1, mat: Mat = m.ceramicWhite, withFlowers = false): void {
  const g = new THREE.Group();
  const profile = [
    new THREE.Vector2(0.0, 0),
    new THREE.Vector2(0.16, 0),
    new THREE.Vector2(0.2, 0.06),
    new THREE.Vector2(0.14, 0.2),
    new THREE.Vector2(0.1, 0.4),
    new THREE.Vector2(0.12, 0.55),
    new THREE.Vector2(0.19, 0.7),
    new THREE.Vector2(0.17, 0.8),
    new THREE.Vector2(0.11, 0.84),
    new THREE.Vector2(0.1, 0.8),
  ].map((p) => p.multiplyScalar(scale));
  const v = pm(new THREE.LatheGeometry(profile, segCount(24)), mat);
  g.add(v);
  g.add(torus(0.11 * scale, 0.012 * scale, m.gold, 0, 0.8 * scale, 0, Math.PI / 2, 0, 0));
  if (withFlowers) {
    const rand = mulberry32(Math.floor(x * 31 + z * 17));
    const flowers = lowDetail() ? 3 : 7;
    for (let i = 0; i < flowers; i++) {
      const a = rand() * TAU;
      const r = rand() * 0.12;
      const h = (0.8 + rand() * 0.45) * scale;
      const stem = cyl(0.005, 0.006, h, m.velvetGreen, Math.cos(a) * r, 0.8 * scale + h / 2, Math.sin(a) * r, 5);
      stem.rotation.z = (rand() - 0.5) * 0.35;
      g.add(stem);
      const head = sph(0.035 + rand() * 0.02, i % 2 === 0 ? m.velvetRed : m.velvetCream, Math.cos(a) * r * 1.5, 0.8 * scale + h, Math.sin(a) * r * 1.5, 8);
      g.add(head);
    }
  }
  addStatic(b, g, x, z);
  col(b, g, 0, 0.45 * scale, 0, 0.42 * scale, 0.9 * scale, 0.42 * scale, 'vase');
}

export function candelabra(b: Builder, m: Materials, x: number, z: number, ry = 0, baseY = 0, localX = 0, localZ = 0, inTable = false): THREE.Group {
  const g = new THREE.Group();
  g.add(cyl(0.09, 0.13, 0.05, m.brass, localX, baseY + 0.025, localZ, 16));
  g.add(cyl(0.025, 0.035, 0.36, m.brass, localX, baseY + 0.22, localZ, 10));
  for (const s of [-1, 0, 1]) {
    const ox = localX + s * 0.18;
    g.add(torus(0.1, 0.012, m.brass, localX, baseY + 0.34, localZ, Math.PI / 2, 0, 0));
    g.add(cyl(0.012, 0.012, 0.18, m.brass, ox, baseY + 0.4, localZ, 8));
    g.add(cyl(0.045, 0.055, 0.03, m.brass, ox, baseY + 0.49, localZ, 12));
    g.add(candle(m.candle, m.flame, ox, baseY + 0.51, localZ, 0.2));
  }
  if (!inTable) addStatic(b, g, x, z, ry);
  return g;
}

export function booksStack(b: Builder, m: Materials, x: number, z: number, ry = 0): void {
  const g = new THREE.Group();
  const rand = mulberry32(Math.floor(x * 5 + z * 11 + 4));
  const count = lowDetail() ? 3 : 5;
  for (let i = 0; i < count; i++) {
    const w = 0.28 + rand() * 0.12;
    const d = 0.2 + rand() * 0.1;
    g.add(box(w, 0.04, d, m.books[Math.floor(rand() * m.books.length)], (rand() - 0.5) * 0.04, 0.02 + i * 0.042, (rand() - 0.5) * 0.04).rotateY((rand() - 0.5) * 0.3));
  }
  addStatic(b, g, x, z, ry);
  col(b, g, 0, 0.1, 0, 0.42, 0.22, 0.32, 'books');
}

export function globe(b: Builder, m: Materials, x: number, z: number, ry = 0): void {
  const g = new THREE.Group();
  const globeMat = new THREE.MeshStandardMaterial({ map: createGlobeTexture(), roughness: 0.55, metalness: 0.05, envMapIntensity: 0.5 });
  globeMat.userData.baseColor = new THREE.Color(0x2a4a5a);
  const sphere = pm(new THREE.SphereGeometry(0.28, lowDetail() ? 16 : 32, lowDetail() ? 10 : 20), globeMat);
  sphere.position.set(0, 1.0, 0);
  sphere.rotation.z = 0.41;
  g.add(sphere);
  g.add(torus(0.32, 0.014, m.brass, 0, 1.0, 0, 0, 0, 0.41));
  g.add(cyl(0.03, 0.04, 0.62, m.woodDark, 0, 0.5, 0, 10));
  g.add(cyl(0.28, 0.3, 0.06, m.woodDark, 0, 0.18, 0, 20));
  for (let i = 0; i < 3; i++) {
    const a = (i / 3) * TAU;
    const leg = cyl(0.025, 0.035, 0.4, m.woodDark, Math.cos(a) * 0.18, 0.2, Math.sin(a) * 0.18, 8);
    leg.rotation.z = Math.cos(a) * 0.25;
    leg.rotation.x = Math.sin(a) * 0.25;
    g.add(leg);
  }
  addStatic(b, g, x, z, ry);
  col(b, g, 0, 0.55, 0, 0.65, 1.1, 0.65, 'globe');
}

export function plant(b: Builder, m: Materials, x: number, z: number, scale = 1, ry = 0): void {
  const g = new THREE.Group();
  const potProfile = [
    new THREE.Vector2(0, 0),
    new THREE.Vector2(0.2, 0),
    new THREE.Vector2(0.24, 0.06),
    new THREE.Vector2(0.28, 0.34),
    new THREE.Vector2(0.3, 0.36),
    new THREE.Vector2(0.28, 0.36),
  ].map((p) => p.multiplyScalar(scale));
  g.add(pm(new THREE.LatheGeometry(potProfile, segCount(20)), m.ceramicBlue));
  const rand = mulberry32(Math.floor(x * 9 + z * 23 + 3));
  const leaves = lowDetail() ? 5 : 9;
  for (let i = 0; i < leaves; i++) {
    const a = rand() * TAU;
    const tilt = 0.2 + rand() * 0.5;
    const h = (0.55 + rand() * 0.55) * scale;
    const stem = cyl(0.008, 0.012, h, m.velvetGreen, 0, 0.36 * scale + h / 2, 0, 5);
    stem.rotation.z = Math.cos(a) * tilt;
    stem.rotation.x = Math.sin(a) * tilt;
    g.add(stem);
    const leaf = pm(new THREE.PlaneGeometry(0.2 * scale, 0.38 * scale), m.velvetGreen, 0);
    leaf.position.set(Math.cos(a) * 0.16 * scale, 0.36 * scale + h, Math.sin(a) * 0.16 * scale);
    leaf.rotation.set(Math.sin(a) * tilt, a, Math.cos(a) * tilt);
    leaf.material = m.velvetGreen;
    g.add(leaf);
  }
  addStatic(b, g, x, z, ry);
  col(b, g, 0, 0.4 * scale, 0, 0.5 * scale, 0.8 * scale, 0.5 * scale, 'plant');
}

export function statue(b: Builder, m: Materials, x: number, z: number, ry = 0): void {
  const g = new THREE.Group();
  g.add(box(0.9, 0.2, 0.9, m.marbleCream, 0, 0.1, 0));
  g.add(box(0.75, 0.8, 0.75, m.marbleCream, 0, 0.6, 0));
  g.add(box(0.85, 0.08, 0.85, m.marbleCream, 0, 1.04, 0));
  g.add(box(0.9, 0.06, 0.9, m.gold, 0, 1.09, 0));
  // figure
  const fig = new THREE.Group();
  fig.add(sph(0.19, m.whiteStatue, 0, 0.55, 0, 24));
  fig.add(pm(new THREE.CapsuleGeometry(0.2, 0.42, lowDetail() ? 4 : 8, lowDetail() ? 8 : 16), m.whiteStatue));
  fig.children[1].position.y = 0.18;
  for (const s of [-1, 1]) {
    const arm = pm(new THREE.CapsuleGeometry(0.07, 0.32, lowDetail() ? 3 : 6, lowDetail() ? 6 : 12), m.whiteStatue);
    arm.position.set(s * 0.27, 0.26, 0.02);
    arm.rotation.z = s * 0.25;
    fig.add(arm);
    const leg = pm(new THREE.CapsuleGeometry(0.085, 0.4, lowDetail() ? 3 : 6, lowDetail() ? 6 : 12), m.whiteStatue);
    leg.position.set(s * 0.11, -0.42, 0);
    fig.add(leg);
  }
  fig.position.y = 1.5;
  g.add(fig);
  addStatic(b, g, x, z, ry);
  col(b, g, 0, 0.9, 0, 0.95, 1.8, 0.95, 'statue');
}

export function coatRack(b: Builder, m: Materials, x: number, z: number, ry = 0): void {
  const g = new THREE.Group();
  g.add(cyl(0.03, 0.05, 1.8, m.woodDark, 0, 0.9, 0, 10));
  g.add(cyl(0.26, 0.3, 0.05, m.woodDark, 0, 0.03, 0, 20));
  for (let i = 0; i < 6; i++) {
    const a = (i / 6) * TAU;
    const hook = torus(0.08, 0.012, m.brass, Math.cos(a) * 0.1, 1.65, Math.sin(a) * 0.1, Math.PI / 2, a, 0);
    g.add(hook);
  }
  const coat = rbox(0.42, 0.8, 0.24, 0.08, m.velvetGreen, 0.05, 1.2, 0.02);
  coat.rotation.z = 0.06;
  g.add(coat);
  g.add(cyl(0.13, 0.13, 0.02, m.velvetGreen, 0.05, 1.64, 0.02, 16));
  addStatic(b, g, x, z, ry);
  col(b, g, 0, 0.9, 0, 0.55, 1.8, 0.55, 'coat rack');
}

export function umbrellaStand(b: Builder, m: Materials, x: number, z: number): void {
  const g = new THREE.Group();
  g.add(cyl(0.16, 0.14, 0.55, m.brass, 0, 0.275, 0, 20));
  for (let i = 0; i < 4; i++) {
    const cane = cyl(0.012, 0.014, 0.9, i % 2 ? m.woodBlack : m.woodDark, (i - 1.5) * 0.06, 0.5, 0, 6);
    cane.rotation.z = (i - 1.5) * 0.08;
    g.add(cane);
    g.add(torus(0.05, 0.012, m.brass, (i - 1.5) * 0.06 + 0.03, 0.95, 0, 0, 0, Math.PI / 2));
  }
  addStatic(b, g, x, z);
  col(b, g, 0, 0.3, 0, 0.35, 0.6, 0.35, 'umbrella stand');
}

export function gramophone(b: Builder, m: Materials, x: number, z: number, ry = 0): void {
  const g = new THREE.Group();
  g.add(rbox(0.6, 0.3, 0.5, 0.03, m.woodWalnut, 0, 0.5, 0));
  g.add(cyl(0.16, 0.16, 0.02, m.iron, 0, 0.66, 0, 20));
  const horn = pm(new THREE.ConeGeometry(0.34, 0.55, lowDetail() ? 12 : 24, 1, true), m.brass);
  horn.position.set(0.1, 1.02, 0);
  horn.rotation.z = -0.6;
  g.add(horn);
  g.add(cyl(0.05, 0.07, 0.2, m.brass, 0.06, 0.72, 0, 10));
  for (const lx of [-0.24, 0.24]) {
    for (const lz of [-0.18, 0.18]) {
      g.add(cyl(0.025, 0.03, 0.35, m.woodDark, lx, 0.175, lz, 8));
    }
  }
  addStatic(b, g, x, z, ry);
  col(b, g, 0, 0.45, 0, 0.65, 0.9, 0.55, 'gramophone');
}

export function grandfatherClock(b: Builder, m: Materials, x: number, z: number, ry = 0): void {
  const g = new THREE.Group();
  g.add(box(0.55, 2.1, 0.35, m.woodWalnut, 0, 1.05, 0));
  g.add(box(0.62, 0.18, 0.42, m.woodDark, 0, 0.09, 0));
  g.add(box(0.6, 0.5, 0.4, m.woodDark, 0, 2.0, 0));
  g.add(box(0.58, 0.06, 0.44, m.gold, 0, 2.26, 0));
  // face
  const face = new THREE.Mesh(new THREE.CircleGeometry(0.18, 32), clockFaceMaterial());
  face.position.set(0, 2.0, 0.201);
  g.add(face);
  // pendulum window
  g.add(box(0.3, 0.9, 0.01, m.glass, 0, 1.15, 0.181));
  g.add(cyl(0.012, 0.012, 0.7, m.brass, 0, 1.25, 0.17, 6));
  g.add(cyl(0.09, 0.09, 0.02, m.brass, 0, 0.95, 0.17, 16));
  addStatic(b, g, x, z, ry);
  col(b, g, 0, 1.1, 0, 0.65, 2.25, 0.45, 'clock');
}

let _clockMat: THREE.MeshStandardMaterial | null = null;
function clockFaceMaterial(): THREE.MeshStandardMaterial {
  if (_clockMat) return _clockMat;
  const c = document.createElement('canvas');
  c.width = 512;
  c.height = 512;
  const ctx = c.getContext('2d')!;
  ctx.fillStyle = '#e8ddc4';
  ctx.beginPath();
  ctx.arc(256, 256, 250, 0, TAU);
  ctx.fill();
  ctx.strokeStyle = '#b08a3e';
  ctx.lineWidth = 10;
  ctx.beginPath();
  ctx.arc(256, 256, 236, 0, TAU);
  ctx.stroke();
  ctx.fillStyle = '#241a12';
  for (let i = 0; i < 12; i++) {
    const a = (i / 12) * TAU;
    ctx.save();
    ctx.translate(256 + Math.cos(a) * 195, 256 + Math.sin(a) * 195);
    ctx.rotate(a + Math.PI / 2);
    ctx.fillRect(-6, -22, 12, 44);
    ctx.restore();
  }
  ctx.strokeStyle = '#241a12';
  ctx.lineWidth = 9;
  ctx.beginPath();
  ctx.moveTo(256, 256);
  ctx.lineTo(256 + Math.cos(-1.2) * 120, 256 + Math.sin(-1.2) * 120);
  ctx.stroke();
  ctx.lineWidth = 6;
  ctx.beginPath();
  ctx.moveTo(256, 256);
  ctx.lineTo(256 + Math.cos(1.8) * 160, 256 + Math.sin(1.8) * 160);
  ctx.stroke();
  const tex = new THREE.CanvasTexture(c);
  tex.colorSpace = THREE.SRGBColorSpace;
  _clockMat = new THREE.MeshStandardMaterial({ map: tex, roughness: 0.5, metalness: 0, envMapIntensity: 0.4 });
  return _clockMat;
}

/* ------------------------------------------------------------------ */
/* Wall art                                                            */
/* ------------------------------------------------------------------ */

export function painting(b: Builder, m: Materials, x: number, y: number, z: number, ry = 0, w = 1.1, h = 1.4, index = 0): void {
  const g = new THREE.Group();
  const frameW = 0.08;
  g.add(box(w + frameW * 2, frameW, 0.09, m.gold, 0, h / 2 + frameW / 2, 0, 1));
  g.add(box(w + frameW * 2, frameW, 0.09, m.gold, 0, -h / 2 - frameW / 2, 0, 1));
  g.add(box(frameW, h, 0.09, m.gold, -w / 2 - frameW / 2, 0, 0, 1));
  g.add(box(frameW, h, 0.09, m.gold, w / 2 + frameW / 2, 0, 0, 1));
  g.add(box(w + frameW * 1.2, h + frameW * 1.2, 0.04, m.woodDark, 0, 0, -0.03, 1));
  const canvas = pm(new THREE.PlaneGeometry(w, h), m.paintings[index % m.paintings.length], 0);
  canvas.position.set(0, 0, 0.03);
  g.add(canvas);
  // picture light
  g.add(box(0.34, 0.05, 0.14, m.brass, 0, h / 2 + 0.24, 0.12, 0.5));
  g.add(cyl(0.02, 0.02, 0.2, m.brass, 0, h / 2 + 0.12, 0.1, 6));
  g.position.set(x, y + h / 2, z);
  g.rotation.y = ry;
  b.staticRoot.add(g);
}

export function mirror(b: Builder, m: Materials, x: number, y: number, z: number, ry = 0, w = 1.2, h = 1.9): void {
  const g = new THREE.Group();
  const fw = 0.09;
  g.add(box(w + fw * 2, fw, 0.1, m.gold, 0, h / 2 + fw / 2, 0, 1));
  g.add(box(w + fw * 2, fw, 0.1, m.gold, 0, -h / 2 - fw / 2, 0, 1));
  g.add(box(fw, h, 0.1, m.gold, -w / 2 - fw / 2, 0, 0, 1));
  g.add(box(fw, h, 0.1, m.gold, w / 2 + fw / 2, 0, 0, 1));
  const glass = pm(new THREE.PlaneGeometry(w, h), m.mirror, 0);
  glass.position.z = 0.02;
  g.add(glass);
  g.position.set(x, y + h / 2, z);
  g.rotation.y = ry;
  b.staticRoot.add(g);
}

export function windowDressing(b: Builder, m: Materials, x: number, y: number, z: number, ry = 0, w = 2.2, h = 3.4): void {
  const g = new THREE.Group();
  // frame
  g.add(box(w + 0.3, 0.14, 0.18, m.woodDark, 0, h + 0.07, 0, 1));
  g.add(box(w + 0.3, 0.14, 0.26, m.marbleCream, 0, -0.07, 0.04, 1));
  g.add(box(0.16, h, 0.18, m.woodDark, -w / 2 - 0.08, h / 2, 0, 1));
  g.add(box(0.16, h, 0.18, m.woodDark, w / 2 + 0.08, h / 2, 0, 1));
  const glass = pm(new THREE.PlaneGeometry(w, h), m.glass, 0);
  glass.position.set(0, h / 2, 0);
  glass.castShadow = false;
  glass.receiveShadow = false;
  g.add(glass);
  // mullions
  for (const mx of [-w / 4, w / 4]) {
    g.add(box(0.04, h, 0.06, m.woodDark, mx, h / 2, 0.03, 1));
  }
  for (const my of [h / 3, (h * 2) / 3]) {
    g.add(box(w, 0.04, 0.06, m.woodDark, 0, my, 0.03, 1));
  }
  // drapes
  for (const s of [-1, 1]) {
    const drape = new THREE.Group();
    drape.position.set(s * (w / 2 + 0.24), 0, 0.16);
    const panel = new THREE.Mesh(new THREE.PlaneGeometry(0.55, h + 0.5, lowDetail() ? 4 : 12, lowDetail() ? 2 : 8), m.velvetRed);
    panel.position.y = (h + 0.5) / 2;
    panel.castShadow = true;
    drape.add(panel);
    drape.add(cyl(0.05, 0.05, 0.12, m.gold, 0, 1.4, 0, 12));
    g.add(drape);
  }
  // rod
  g.add(cyl(0.035, 0.035, w + 1.2, m.brass, 0, h + 0.4, 0.2, 10).rotateZ(Math.PI / 2));
  g.position.set(x, y, z);
  g.rotation.y = ry;
  b.staticRoot.add(g);
}

/* ------------------------------------------------------------------ */
/* Lighting fixtures                                                   */
/* ------------------------------------------------------------------ */

export function chandelier(b: Builder, m: Materials, x: number, y: number, z: number, scale = 1): void {
  const g = new THREE.Group();
  g.add(cyl(0.04, 0.04, 0.8 * scale, m.brass, 0, 0.4 * scale, 0, 10));
  g.add(cyl(0.18, 0.24, 0.1 * scale, m.brass, 0, 0.82 * scale, 0, 16));
  g.add(cyl(0.02, 0.02, 1.2 * scale, m.brass, 0, 1.4 * scale, 0, 6));
  // tiers
  for (let tier = 0; tier < 2; tier++) {
    const r = (0.78 - tier * 0.26) * scale;
    const ty = -0.15 * scale - tier * 0.38 * scale;
    g.add(torus(r, 0.018 * scale, m.brass, 0, ty, 0, Math.PI / 2, 0, 0));
    const count = 10 - tier * 3;
    for (let i = 0; i < count; i++) {
      const a = (i / count) * TAU;
      const cx = Math.cos(a) * r;
      const cz = Math.sin(a) * r;
      g.add(cyl(0.012 * scale, 0.012 * scale, 0.18 * scale, m.brass, cx * 0.6, ty + 0.05 * scale, cz * 0.6, 6).rotateZ(Math.PI / 2).rotateY(-a));
      g.add(cyl(0.045 * scale, 0.055 * scale, 0.04 * scale, m.brass, cx, ty + 0.04 * scale, cz, 10));
      g.add(candle(m.candle, m.flame, cx, ty + 0.07 * scale, cz, 0.16 * scale));
      // crystal drop
      if (!lowDetail()) {
        for (let k = 0; k < 2; k++) {
          const crystal = pm(new THREE.OctahedronGeometry(0.035 * scale, 0), m.silver);
          crystal.position.set(cx * (1.06 + k * 0.06), ty - 0.09 * scale - k * 0.08 * scale, cz * (1.06 + k * 0.06));
          crystal.scale.y = 2.2;
          g.add(crystal);
        }
      }
    }
  }
  // central crystal cluster
  if (!lowDetail()) {
    for (let i = 0; i < 14; i++) {
      const a = (i / 14) * TAU;
      const crystal = pm(new THREE.OctahedronGeometry(0.03 * scale, 0), m.silver);
      crystal.position.set(Math.cos(a) * 0.12 * scale, -0.55 * scale, Math.sin(a) * 0.12 * scale);
      crystal.scale.y = 2.4;
      g.add(crystal);
    }
  }
  // ceiling rose
  g.add(torus(0.36 * scale, 0.03 * scale, m.gold, 0, 1.92 * scale, 0, Math.PI / 2, 0, 0));
  g.add(cyl(0.34 * scale, 0.34 * scale, 0.03 * scale, m.gold, 0, 1.9 * scale, 0, 24));
  g.position.set(x, y, z);
  b.staticRoot.add(g);
}

export function wallSconce(b: Builder, m: Materials, x: number, y: number, z: number, ry = 0): void {
  const g = new THREE.Group();
  g.add(box(0.12, 0.22, 0.04, m.brass, 0, 0, 0.02, 1));
  g.add(cyl(0.015, 0.015, 0.24, m.brass, 0, 0.05, 0.12, 6).rotateX(Math.PI / 2));
  g.add(torus(0.09, 0.01, m.brass, 0, 0.16, 0.2, 0, Math.PI / 2, 0));
  g.add(cyl(0.05, 0.06, 0.04, m.brass, 0, 0.2, 0.2, 10));
  g.add(candle(m.candle, m.flame, 0, 0.22, 0.2, 0.14));
  g.add(cyl(0.14, 0.1, 0.16, m.velvetCream, 0, 0.38, 0.2, 14));
  g.position.set(x, y, z);
  g.rotation.y = ry;
  b.staticRoot.add(g);
}

/* ------------------------------------------------------------------ */
/* Architecture props                                                  */
/* ------------------------------------------------------------------ */

export function column(b: Builder, m: Materials, x: number, z: number, h = 6, r = 0.28): void {
  const g = new THREE.Group();
  g.add(box(r * 2.6, 0.18, r * 2.6, m.marbleCream, 0, 0.09, 0, 1.5));
  g.add(box(r * 2.3, 0.12, r * 2.3, m.marbleCream, 0, 0.24, 0, 1.5));
  g.add(cyl(r, r * 1.08, h - 0.7, m.marbleCream, 0, h / 2, 0, 24));
  g.add(box(r * 2.4, 0.12, r * 2.4, m.marbleCream, 0, h - 0.32, 0, 1.5));
  g.add(box(r * 2.8, 0.16, r * 2.8, m.marbleCream, 0, h - 0.18, 0, 1.5));
  g.add(box(r * 3.0, 0.08, r * 3.0, m.gold, 0, h - 0.08, 0, 1.5));
  addStatic(b, g, x, z);
  col(b, g, 0, h / 2, 0, r * 2.8, h, r * 2.8, 'column');
}

export function fireplace(b: Builder, m: Materials, x: number, z: number, ry = 0): void {
  const g = new THREE.Group();
  g.add(box(2.1, 1.5, 0.4, m.marbleCream, 0, 0.75, 0, 1.5));
  g.add(box(1.4, 1.0, 0.1, m.iron, 0, 0.6, 0.16, 1));
  g.add(box(1.2, 0.8, 0.3, m.blackFabric, 0, 0.55, 0.02, 1));
  g.add(box(2.3, 0.12, 0.55, m.marbleCream, 0, 1.55, 0.05, 1.5));
  g.add(box(1.7, 0.06, 0.8, m.marbleCream, 0, 0.03, 0.3, 1.5));
  for (const s of [-1, 1]) {
    g.add(cyl(0.07, 0.09, 0.8, m.woodDark, s * 0.24, 0.25, 0.12, 8).rotateZ(Math.PI / 2));
  }
  for (let i = 0; i < 5; i++) {
    const e = new THREE.Mesh(new THREE.SphereGeometry(0.03 + Math.random() * 0.03, 6, 4), m.ember);
    e.position.set((Math.random() - 0.5) * 0.7, 0.15 + Math.random() * 0.2, 0.2 + Math.random() * 0.15);
    g.add(e);
  }
  g.add(box(0.5, 0.06, 0.18, m.woodDark, 0, 1.63, 0.12, 1));
  const mantelClock = new THREE.Mesh(new THREE.CircleGeometry(0.1, 24), clockFaceMaterial());
  mantelClock.position.set(0, 1.72, 0.17);
  g.add(mantelClock);
  // candlesticks
  for (const s of [-1, 1]) {
    g.add(cyl(0.02, 0.03, 0.22, m.brass, s * 0.85, 1.72, 0.12, 8));
    g.add(candle(m.candle, m.flame, s * 0.85, 1.83, 0.12, 0.12));
  }
  addStatic(b, g, x, z, ry);
  col(b, g, 0, 0.8, 0, 2.3, 1.6, 0.55, 'fireplace');
}

export function doorPanel(b: Builder, m: Materials, x: number, z: number, w: number, h: number, ry = 0, open = false): void {
  const g = new THREE.Group();
  g.add(box(w, h, 0.08, m.woodWalnut, 0, h / 2, 0, 1));
  for (const s of [-1, 1]) {
    for (const [py, ph] of [[0.72, 0.3], [0.28, 0.28]] as const) {
      g.add(box(w * 0.32, h * ph, 0.035, m.woodDark, s * w * 0.22, h * py, -0.052, 1));
      // gold inlay border
      g.add(box(w * 0.34, 0.018, 0.04, m.gold, s * w * 0.22, h * py + h * ph * 0.5, -0.055, 0.5));
      g.add(box(w * 0.34, 0.018, 0.04, m.gold, s * w * 0.22, h * py - h * ph * 0.5, -0.055, 0.5));
      g.add(box(0.018, h * ph, 0.04, m.gold, s * w * 0.22 - w * 0.17, h * py, -0.055, 0.5));
      g.add(box(0.018, h * ph, 0.04, m.gold, s * w * 0.22 + w * 0.17, h * py, -0.055, 0.5));
    }
  }
  // push bar and kick plate on the room-facing side
  g.add(box(w * 0.78, 0.035, 0.04, m.brass, 0, h * 0.44, -0.075, 0.5));
  g.add(box(w * 0.78, 0.12, 0.02, m.gold, 0, 0.15, -0.06, 0.5));
  g.position.set(x, 0, z);
  g.rotation.y = ry + (open ? 1.2 : 0);
  b.staticRoot.add(g);
}

export function staircase(b: Builder, m: Materials, x: number, z: number, width = 4.6): void {
  const g = new THREE.Group();
  const steps = 10;
  const rise = 0.22;
  const run = 0.3;
  for (let i = 0; i < steps; i++) {
    const sy = i * rise;
    const sz = -i * run;
    g.add(box(width, rise, run, m.marbleCream, 0, sy + rise / 2, sz, 1.2));
    // runner
    g.add(box(1.7, 0.012, run + 0.01, m.velvetRed, 0, sy + rise + 0.006, sz, 0.8));
    // brass rod
    g.add(cyl(0.012, 0.012, 1.7, m.brass, 0, sy + rise + 0.012, sz + run / 2, 8).rotateZ(Math.PI / 2));
    // balusters
    for (const s of [-1, 1]) {
      g.add(cyl(0.025, 0.025, 0.9, m.woodDark, s * (width / 2 - 0.1), sy + rise + 0.45, sz, 8));
      g.add(sph(0.04, m.brass, s * (width / 2 - 0.1), sy + rise + 0.9, sz, 8));
    }
  }
  // handrails
  for (const s of [-1, 1]) {
    const rail = box(0.09, 0.09, steps * run + 0.3, m.woodDark, s * (width / 2 - 0.1), (steps - 1) * rise * 0.5 + 0.95, -((steps - 1) * run) / 2, 1);
    rail.rotation.x = Math.atan2((steps - 1) * rise, (steps - 1) * run);
    g.add(rail);
  }
  // landing / balcony against the north wall
  g.add(box(width, 0.18, 0.7, m.marbleCream, 0, steps * rise + 0.09, -steps * run - 0.28, 1.5));
  g.add(box(1.7, 0.012, 0.7, m.velvetRed, 0, steps * rise + 0.19, -steps * run - 0.28, 0.8));
  for (const s of [-1, 1]) {
    g.add(cyl(0.025, 0.025, 1.0, m.woodDark, s * (width / 2 - 0.1), steps * rise + 0.55, -steps * run - 0.6, 8));
  }
  g.add(box(width + 0.2, 0.1, 0.12, m.woodDark, 0, steps * rise + 1.08, -steps * run - 0.6, 1));
  // velvet rope at the bottom
  const rope = new THREE.Group();
  for (const s of [-1, 1]) {
    rope.add(cyl(0.04, 0.05, 1.0, m.brass, s * 2.1, 0.5, 0.1, 10));
    rope.add(sph(0.07, m.brass, s * 2.1, 1.02, 0.1, 10));
  }
  const ropeCurve = new THREE.CatmullRomCurve3([
    new THREE.Vector3(-2.1, 1.0, 0.1),
    new THREE.Vector3(0, 0.72, 0.1),
    new THREE.Vector3(2.1, 1.0, 0.1),
  ]);
  const ropeMesh = pm(new THREE.TubeGeometry(ropeCurve, 20, 0.035, 8), m.velvetRed);
  rope.add(ropeMesh);
  g.add(rope);
  g.position.set(x, 0, z);
  b.staticRoot.add(g);
  col(b, g, 0, 0.9, 0.1, 4.8, 1.8, 0.4, 'stair rope');
}

export function rug(b: Builder, m: Materials, x: number, z: number, w: number, d: number, mat: Mat, ry = 0): void {
  const mesh = pm(new THREE.PlaneGeometry(w, d), mat, 0);
  mesh.rotation.x = -Math.PI / 2;
  mesh.rotation.z = ry;
  mesh.position.set(x, 0.008, z);
  mesh.receiveShadow = true;
  mesh.castShadow = false;
  b.staticRoot.add(mesh);
}

export function sign(b: Builder, m: Materials, x: number, z: number, text: string, ry = 0): void {
  const c = document.createElement('canvas');
  c.width = 512;
  c.height = 256;
  const ctx = c.getContext('2d')!;
  ctx.fillStyle = '#e8dcc0';
  ctx.fillRect(0, 0, 512, 256);
  ctx.strokeStyle = '#7a5a32';
  ctx.lineWidth = 8;
  ctx.strokeRect(10, 10, 492, 236);
  ctx.fillStyle = '#241a12';
  ctx.font = 'bold 52px Georgia, serif';
  ctx.textAlign = 'center';
  ctx.textBaseline = 'middle';
  ctx.fillText(text, 256, 132);
  const tex = new THREE.CanvasTexture(c);
  tex.colorSpace = THREE.SRGBColorSpace;
  const mat = new THREE.MeshStandardMaterial({ map: tex, roughness: 0.85, envMapIntensity: 0.3 });
  mat.userData.baseColor = new THREE.Color(0xd8ccb0);
  const g = new THREE.Group();
  const board = pm(new THREE.BoxGeometry(0.72, 0.36, 0.03), mat, 0);
  board.position.y = 1.05;
  g.add(board);
  for (const s of [-1, 1]) {
    g.add(cyl(0.018, 0.02, 1.05, m.woodDark, s * 0.28, 0.52, 0, 8));
  }
  addStatic(b, g, x, z, ry);
  col(b, g, 0, 0.55, 0, 0.8, 1.2, 0.3, 'sign');
}

export function ceilingRose(b: Builder, m: Materials, x: number, y: number, z: number, r = 0.7): void {
  const g = new THREE.Group();
  g.add(cyl(r, r, 0.04, m.ceilingCream, 0, 0, 0, 32));
  g.add(torus(r * 0.82, 0.025, m.gold, 0, -0.02, 0, Math.PI / 2, 0, 0));
  for (let i = 0; i < 8; i++) {
    const a = (i / 8) * TAU;
    const petal = box(r * 0.35, 0.02, r * 0.14, m.gold, Math.cos(a) * r * 0.45, -0.03, Math.sin(a) * r * 0.45, 0.5);
    petal.rotation.y = -a;
    g.add(petal);
  }
  g.position.set(x, y, z);
  b.staticRoot.add(g);
}

export function bunting(b: Builder, m: Materials, x1: number, y1: number, z1: number, x2: number, y2: number, z2: number, sag = 0.8, count = 18): void {
  const p1 = new THREE.Vector3(x1, y1, z1);
  const p2 = new THREE.Vector3(x2, y2, z2);
  const mid = p1.clone().add(p2).multiplyScalar(0.5);
  mid.y -= sag;
  const curve = new THREE.QuadraticBezierCurve3(p1, mid, p2);
  const tube = pm(new THREE.TubeGeometry(curve, 32, 0.012, 4), m.blackFabric);
  b.staticRoot.add(tube);
  const total = lowDetail() ? Math.round(count * 0.6) : count;
  for (let i = 0; i < total; i++) {
    const t = (i + 0.5) / total;
    const p = curve.getPoint(t);
    const tangent = curve.getTangent(t);
    const size = 0.17;
    const geo = new THREE.BufferGeometry();
    const verts = new Float32Array([-size / 2, 0, 0, size / 2, 0, 0, 0, -size * 1.3, 0]);
    geo.setAttribute('position', new THREE.BufferAttribute(verts, 3));
    geo.computeVertexNormals();
    const flag = pm(geo, m.bunting[i % m.bunting.length]);
    flag.position.copy(p);
    flag.rotation.y = Math.atan2(tangent.x, tangent.z);
    flag.rotation.z = (Math.random() - 0.5) * 0.12;
    b.staticRoot.add(flag);
  }
}

export function balloonCluster(b: Builder, m: Materials, x: number, y: number, z: number, count = 8, spread = 0.5): void {
  const g = new THREE.Group();
  const rand = mulberry32(Math.floor(x * 7 + z * 13 + 9));
  const geos: THREE.BufferGeometry[] = [];
  const anchors: THREE.Vector3[] = [];
  const total = lowDetail() ? Math.max(3, Math.round(count * 0.6)) : count;
  for (let i = 0; i < total; i++) {
    const bx = (rand() - 0.5) * spread * 2;
    const bz = (rand() - 0.5) * spread * 2;
    const by = rand() * 0.9;
    const r = 0.16 + rand() * 0.06;
    const mat = m.balloons[Math.floor(rand() * m.balloons.length)];
    const geo = new THREE.SphereGeometry(r, 16, 12);
    geo.scale(1, 1.18, 1);
    geo.translate(bx, by, bz);
    const colors = new Float32Array(geo.getAttribute('position').count * 3);
    for (let v = 0; v < colors.length / 3; v++) {
      colors[v * 3] = mat.color.r;
      colors[v * 3 + 1] = mat.color.g;
      colors[v * 3 + 2] = mat.color.b;
    }
    geo.setAttribute('color', new THREE.BufferAttribute(colors, 3));
    geos.push(geo);
    const knot = new THREE.CylinderGeometry(0.02, 0.035, 0.04, 8);
    knot.translate(bx, by - r * 1.2, bz);
    const kc = new Float32Array(knot.getAttribute('position').count * 3);
    for (let v = 0; v < kc.length / 3; v++) {
      kc[v * 3] = mat.color.r;
      kc[v * 3 + 1] = mat.color.g;
      kc[v * 3 + 2] = mat.color.b;
    }
    knot.setAttribute('color', new THREE.BufferAttribute(kc, 3));
    geos.push(knot);
    anchors.push(new THREE.Vector3(bx, by, bz));
  }
  const merged = mergeGeometries(geos, false);
  if (merged) {
    const mat = new THREE.MeshPhysicalMaterial({
      vertexColors: true,
      color: 0xffffff,
      roughness: 0.13,
      metalness: 0.03,
      clearcoat: 1,
      clearcoatRoughness: 0.05,
      envMapIntensity: 1.25,
    });
    const mesh = new THREE.Mesh(merged, mat);
    mesh.castShadow = true;
    mesh.receiveShadow = true;
    g.add(mesh);
  }
  const pts: number[] = [];
  for (const a of anchors) {
    pts.push(a.x, a.y - 0.2, a.z, a.x * 0.5, -0.2, a.z * 0.5);
  }
  const lineGeo = new THREE.BufferGeometry();
  lineGeo.setAttribute('position', new THREE.Float32BufferAttribute(pts, 3));
  const lines = new THREE.LineSegments(lineGeo, new THREE.LineBasicMaterial({ color: 0x222222, transparent: true, opacity: 0.5 }));
  g.add(lines);
  g.position.set(x, y, z);
  b.dynamicRoot.add(g);
  g.userData.baseY = y;
  g.userData.phase = rand() * TAU;
}

export function curtain(b: Builder, m: Materials, x: number, y: number, z: number, w: number, h: number, ry = 0, mat: Mat = m.velvetRed): THREE.Mesh {
  const geo = new THREE.PlaneGeometry(w, h, lowDetail() ? 8 : 24, lowDetail() ? 4 : 12);
  const pos = geo.getAttribute('position');
  for (let i = 0; i < pos.count; i++) {
    const px = pos.getX(i);
    const py = pos.getY(i);
    const wave = Math.sin((px / w) * Math.PI * 7) * 0.055 + Math.sin((px / w) * Math.PI * 3 + 1.2) * 0.035;
    pos.setZ(i, wave * (0.6 + 0.4 * (py / h + 0.5)));
  }
  geo.computeVertexNormals();
  const mesh = new THREE.Mesh(geo, mat);
  mesh.position.set(x, y + h / 2, z);
  mesh.rotation.y = ry;
  mesh.castShadow = true;
  mesh.receiveShadow = true;
  mesh.userData.curtain = true;
  b.dynamicRoot.add(mesh);
  return mesh;
}

export function ladder(b: Builder, m: Materials, x: number, z: number, ry = 0, height = 2.5): void {
  const g = new THREE.Group();
  for (const s of [-1, 1]) {
    const rail = box(0.05, height, 0.05, m.woodDark, s * 0.24, height / 2, 0, 1);
    g.add(rail);
  }
  for (let i = 0; i < 8; i++) {
    g.add(cyl(0.022, 0.022, 0.5, m.woodDark, 0, 0.22 + i * 0.28, 0, 8).rotateZ(Math.PI / 2));
  }
  g.add(box(0.55, 0.05, 0.05, m.brass, 0, height - 0.1, 0, 1));
  g.position.set(x, 0, z);
  g.rotation.y = ry;
  g.rotation.x = 0.12;
  b.staticRoot.add(g);
  col(b, g, 0, height / 2, 0, 0.6, height, 0.4, 'ladder');
}
