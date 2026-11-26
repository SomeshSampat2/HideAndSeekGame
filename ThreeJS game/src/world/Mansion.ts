import * as THREE from 'three';
import { Builder, type Collider } from './Builder';
import type { Materials } from './Materials';
import * as P from './Props';
import { NavGrid, type Rect } from '../core/NavGrid';
import { WorldQuery } from '../core/Collision';
import { createShaftTexture } from './Textures';
import { TAU, mulberry32 } from '../core/utils';

type Side = 'n' | 's' | 'e' | 'w';
type WallKind = 'wallpaper' | 'wood' | 'plaster';
type FloorKind = 'checker' | 'parquet' | 'marble' | 'oak';

interface RoomDef {
  name: string;
  label: string;
  x1: number;
  x2: number;
  z1: number;
  z2: number;
  h: number;
  wall: WallKind;
  floor: FloorKind;
}

interface Opening {
  start: number;
  end: number;
  bottom: number;
  top: number;
  kind: 'door' | 'window' | 'arch';
}

const ROOMS: RoomDef[] = [
  { name: 'ballroom', label: 'The Grand Ballroom', x1: -8, x2: 8, z1: -12, z2: 2, h: 7.5, wall: 'wood', floor: 'marble' },
  { name: 'hallway', label: 'The Green Hall', x1: -15, x2: -8, z1: -12, z2: 8, h: 3.9, wall: 'wallpaper', floor: 'checker' },
  { name: 'library', label: 'The Library', x1: -15, x2: -8, z1: -21, z2: -12, h: 4.5, wall: 'wood', floor: 'parquet' },
  { name: 'dining', label: 'The Dining Room', x1: 8, x2: 15, z1: -14, z2: -5, h: 4.6, wall: 'wallpaper', floor: 'parquet' },
  { name: 'parlor', label: 'The Blue Parlor', x1: 8, x2: 15, z1: -5, z2: 4, h: 4.3, wall: 'wallpaper', floor: 'oak' },
  { name: 'foyer', label: 'The Entrance Hall', x1: -8, x2: 8, z1: 2, z2: 9, h: 5.0, wall: 'plaster', floor: 'checker' },
];

const OPENINGS: Record<string, Partial<Record<Side, Opening[]>>> = {
  ballroom: {
    w: [
      { start: -9.5, end: -7.5, bottom: 0, top: 2.95, kind: 'arch' },
      { start: -1.0, end: 1.0, bottom: 0, top: 2.95, kind: 'arch' },
    ],
    e: [
      { start: -10, end: -8, bottom: 0, top: 2.95, kind: 'arch' },
      { start: -2, end: 0, bottom: 0, top: 2.95, kind: 'arch' },
    ],
    n: [
      { start: -5.5, end: -3.5, bottom: 3.2, top: 6.6, kind: 'window' },
      { start: -1.0, end: 1.0, bottom: 3.2, top: 6.6, kind: 'window' },
      { start: 3.5, end: 5.5, bottom: 3.2, top: 6.6, kind: 'window' },
    ],
    s: [{ start: -3.2, end: 3.2, bottom: 0, top: 4.0, kind: 'arch' }],
  },
  hallway: {
    e: [
      { start: -9.5, end: -7.5, bottom: 0, top: 2.95, kind: 'arch' },
      { start: -1.0, end: 1.0, bottom: 0, top: 2.95, kind: 'arch' },
      { start: 4.0, end: 6.0, bottom: 0, top: 2.95, kind: 'arch' },
    ],
    n: [{ start: -13, end: -10, bottom: 0, top: 3.0, kind: 'arch' }],
    w: [
      { start: -8, end: -6, bottom: 0.9, top: 3.2, kind: 'window' },
      { start: -2, end: 0, bottom: 0.9, top: 3.2, kind: 'window' },
      { start: 3, end: 5, bottom: 0.9, top: 3.2, kind: 'window' },
    ],
    s: [{ start: -13, end: -10, bottom: 0.9, top: 3.2, kind: 'window' }],
  },
  library: {
    s: [{ start: -13, end: -10, bottom: 0, top: 3.0, kind: 'arch' }],
    w: [
      { start: -19, end: -17, bottom: 1.0, top: 3.6, kind: 'window' },
      { start: -15, end: -13.5, bottom: 1.0, top: 3.6, kind: 'window' },
    ],
    n: [{ start: -13, end: -10, bottom: 1.0, top: 3.6, kind: 'window' }],
  },
  dining: {
    w: [{ start: -10, end: -8, bottom: 0, top: 2.95, kind: 'arch' }],
    s: [{ start: 10.5, end: 12.5, bottom: 0, top: 2.95, kind: 'arch' }],
    n: [{ start: 10, end: 13, bottom: 1.0, top: 3.4, kind: 'window' }],
    e: [{ start: -12, end: -10, bottom: 1.0, top: 3.4, kind: 'window' }],
  },
  parlor: {
    w: [
      { start: -2, end: 0, bottom: 0, top: 2.95, kind: 'arch' },
      { start: 2.4, end: 3.6, bottom: 0, top: 2.95, kind: 'arch' },
    ],
    n: [{ start: 10.5, end: 12.5, bottom: 0, top: 2.95, kind: 'arch' }],
    e: [{ start: 0, end: 2, bottom: 1.0, top: 3.4, kind: 'window' }],
    s: [{ start: 10, end: 13, bottom: 1.0, top: 3.4, kind: 'window' }],
  },
  foyer: {
    w: [{ start: 4, end: 6, bottom: 0, top: 2.95, kind: 'arch' }],
    e: [{ start: 2.4, end: 3.6, bottom: 0, top: 2.95, kind: 'arch' }],
    n: [{ start: -3.2, end: 3.2, bottom: 0, top: 4.0, kind: 'arch' }],
    s: [
      { start: -1.8, end: 1.8, bottom: 0, top: 3.2, kind: 'door' },
      { start: -6, end: -3, bottom: 1.0, top: 3.6, kind: 'window' },
      { start: 3, end: 6, bottom: 1.0, top: 3.6, kind: 'window' },
    ],
  },
};

interface WallMats {
  wall: THREE.Material;
  wainscot: THREE.Material;
  trim: THREE.Material;
  wallUV: number;
}

export class Mansion {
  readonly builder: Builder;
  readonly query = new WorldQuery();
  readonly colliders: Collider[];
  readonly dynamicRoot: THREE.Group;
  nav!: NavGrid;
  mergedMeshes: THREE.Mesh[] = [];
  playerSpawn = new THREE.Vector3(0, 0, -3.2);
  seekerSpawn = new THREE.Vector3(0, 0, 7.0);
  waypoints: THREE.Vector3[] = [];

  private m: Materials;
  private scene: THREE.Scene;
  private barrier = new THREE.Group();
  private barrierColliders: Collider[] = [];
  private balloons: THREE.Group[] = [];
  private curtains: THREE.Mesh[] = [];
  private shafts: THREE.Mesh[] = [];
  private dust: THREE.Points[] = [];
  private dustMaterials: THREE.ShaderMaterial[] = [];
  private fireLight: THREE.PointLight | null = null;
  private moon: THREE.DirectionalLight | null = null;
  private spot: THREE.SpotLight | null = null;
  private shadowLevel: 'off' | 'low' | 'high' = 'high';
  private fireLight2: THREE.PointLight | null = null;
  private time = 0;
  private detail: 'low' | 'high' = 'low';

  constructor(materials: Materials, scene: THREE.Scene, detail: 'low' | 'high' = 'low') {
    this.m = materials;
    this.detail = detail;
    this.scene = scene;
    this.builder = new Builder(materials);
    this.colliders = this.builder.colliders;
    this.dynamicRoot = this.builder.dynamicRoot;
  }

  build(): void {
    P.setDetailLevel(this.detail);
    const m = this.m;
    const b = this.builder;

    for (const room of ROOMS) this.buildFloor(room);
    for (const room of ROOMS) this.buildWalls(room);
    for (const room of ROOMS) this.buildCeiling(room);

    // Ballroom inlay and medallion
    const med = new THREE.Mesh(new THREE.CircleGeometry(2.15, 64), m.marbleInlay);
    med.rotation.x = -Math.PI / 2;
    med.position.set(0, 0.014, -4.5);
    med.receiveShadow = true;
    b.staticRoot.add(med);
    const ring = new THREE.Mesh(new THREE.RingGeometry(2.15, 2.45, 64), m.marbleDark);
    ring.rotation.x = -Math.PI / 2;
    ring.position.set(0, 0.012, -4.5);
    ring.receiveShadow = true;
    b.staticRoot.add(ring);
    // border inlay
    for (const [x, z, w, d] of [
      [0, 1.72, 15.4, 0.36],
      [0, -11.72, 15.4, 0.36],
      [-7.72, -5, 0.36, 13.8],
      [7.72, -5, 0.36, 13.8],
    ] as const) {
      const strip = new THREE.Mesh(new THREE.BoxGeometry(w, 0.02, d), m.marbleDark);
      strip.position.set(x, 0.012, z);
      strip.receiveShadow = true;
      b.staticRoot.add(strip);
    }

    this.buildBallroomDetails();
    this.buildHallwayDetails();
    this.buildLibraryDetails();
    this.buildDiningDetails();
    this.buildParlorDetails();
    this.buildFoyerDetails();
    this.buildBarrier();
    this.buildLights();
    this.buildDust();
    this.buildShafts();
    this.buildWaypoints();

    const merged = b.mergeStatic(this.scene);
    this.mergedMeshes = merged.meshes;
    this.query.setMeshes(merged.meshes);
    this.scene.add(b.dynamicRoot);

    for (const room of ROOMS) {
      for (const [side, openings] of Object.entries(OPENINGS[room.name] ?? {}) as [Side, Opening[]][]) {
        for (const o of openings) {
          if (o.kind === 'window') this.addWindowDressing(room, side, o);
        }
      }
    }
    // Window dressings were added to the builder root after merge; rebuild once more for the static batch.
    const merged2 = b.mergeStatic(this.scene);
    this.mergedMeshes.push(...merged2.meshes);
    this.query.setMeshes(this.mergedMeshes);

    const bounds: Rect = { x1: -15.3, x2: 15.3, z1: -21.3, z2: 9.3 };
    this.nav = new NavGrid(bounds, ROOMS, this.colliders, 0.31, 1.7);

    // track dynamic decor
    b.dynamicRoot.traverse((o) => {
      if (o instanceof THREE.Group && o.userData.baseY !== undefined) this.balloons.push(o);
      if (o instanceof THREE.Mesh && o.userData.curtain) this.curtains.push(o);
    });
  }

  /* ------------------------------------------------------------------ */
  /* Architecture                                                        */
  /* ------------------------------------------------------------------ */

  private buildFloor(room: RoomDef): void {
    const b = this.builder;
    const m = this.m;
    const w = room.x2 - room.x1;
    const d = room.z2 - room.z1;
    const cx = (room.x1 + room.x2) / 2;
    const cz = (room.z1 + room.z2) / 2;
    let mat: THREE.Material;
    let uv: number;
    switch (room.floor) {
      case 'checker':
        mat = m.marbleChecker;
        uv = 6.4;
        break;
      case 'parquet':
        mat = m.woodFloor;
        uv = 2.4;
        break;
      case 'oak':
        mat = m.woodOak;
        uv = 2.2;
        break;
      default:
        mat = m.marbleCream;
        uv = 4.0;
    }
    const floor = new THREE.Mesh(new THREE.BoxGeometry(w, 0.12, d), mat);
    floor.position.set(cx, -0.06, cz);
    floor.receiveShadow = true;
    floor.userData.uvScale = uv;
    b.staticRoot.add(floor);

    // dark border strip
    const border = 0.22;
    const trim = m.marbleDark;
    for (const [bx, bz, bw, bd] of [
      [cx, room.z1 + border / 2, w, border],
      [cx, room.z2 - border / 2, w, border],
      [room.x1 + border / 2, cz, border, d],
      [room.x2 - border / 2, cz, border, d],
    ] as const) {
      const strip = new THREE.Mesh(new THREE.BoxGeometry(bw, 0.02, bd), trim);
      strip.position.set(bx, 0.005, bz);
      strip.receiveShadow = true;
      b.staticRoot.add(strip);
    }
  }

  private buildCeiling(room: RoomDef): void {
    const b = this.builder;
    const m = this.m;
    const w = room.x2 - room.x1;
    const d = room.z2 - room.z1;
    const cx = (room.x1 + room.x2) / 2;
    const cz = (room.z1 + room.z2) / 2;
    const ceil = new THREE.Mesh(new THREE.BoxGeometry(w, 0.12, d), m.ceilingCream);
    ceil.position.set(cx, room.h + 0.06, cz);
    ceil.receiveShadow = true;
    b.staticRoot.add(ceil);

    if (room.name === 'ballroom') {
      for (const z of [-10.6, -7.6, -4.6, -1.6, 1.4]) {
        const beam = new THREE.Mesh(new THREE.BoxGeometry(w, 0.32, 0.26), m.woodDark);
        beam.position.set(cx, room.h - 0.16, z);
        beam.castShadow = true;
        beam.receiveShadow = true;
        beam.userData.uvScale = 1.2;
        b.staticRoot.add(beam);
      }
      for (const x of [-5.6, 0, 5.6]) {
        const beam = new THREE.Mesh(new THREE.BoxGeometry(0.26, 0.34, d), m.woodDark);
        beam.position.set(x, room.h - 0.17, cz);
        beam.castShadow = true;
        beam.receiveShadow = true;
        beam.userData.uvScale = 1.2;
        b.staticRoot.add(beam);
      }
      for (const [x, z] of [
        [0, -10.6],
        [0, -7.6],
        [0, -4.6],
        [0, -1.6],
        [-5.6, -7.6],
        [5.6, -7.6],
      ] as const) {
        const rose = new THREE.Mesh(new THREE.CylinderGeometry(0.16, 0.16, 0.05, 16), m.gold);
        rose.position.set(x, room.h - 0.34, z);
        b.staticRoot.add(rose);
      }
    } else if (room.name === 'library') {
      for (const z of [-18, -15, -13]) {
        const beam = new THREE.Mesh(new THREE.BoxGeometry(w, 0.26, 0.22), m.woodDark);
        beam.position.set(cx, room.h - 0.13, z);
        b.staticRoot.add(beam);
      }
    }
  }

  private wallMaterials(room: RoomDef): WallMats {
    const m = this.m;
    if (room.name === 'ballroom') {
      return { wall: m.woodDark, wainscot: m.woodWalnut, trim: m.woodDark, wallUV: 2.6 };
    }
    if (room.name === 'library') {
      return { wall: m.woodDark, wainscot: m.woodWalnut, trim: m.woodDark, wallUV: 2.2 };
    }
    if (room.wall === 'plaster') {
      return { wall: m.plasterCream, wainscot: m.woodWalnut, trim: m.woodDark, wallUV: 3.0 };
    }
    if (room.wall === 'wood') {
      return { wall: m.woodDark, wainscot: m.woodWalnut, trim: m.woodDark, wallUV: 2.2 };
    }
    const wp = room.name === 'parlor' ? m.wallpaperBlue : room.name === 'dining' ? m.wallpaperRed : m.wallpaperGreen;
    return { wall: wp, wainscot: m.woodWalnut, trim: m.woodDark, wallUV: 1.35 };
  }

  private buildWalls(room: RoomDef): void {
    const openings = OPENINGS[room.name] ?? {};
    const mats = this.wallMaterials(room);
    for (const side of ['n', 's', 'e', 'w'] as Side[]) {
      this.buildWall(room, side, openings[side] ?? [], mats);
    }
  }

  private buildWall(room: RoomDef, side: Side, openings: Opening[], mats: WallMats): void {
    const b = this.builder;
    const inset = 0.08;
    const thickness = 0.12;
    const horizontal = side === 'n' || side === 's';
    const start = horizontal ? room.x1 : room.z1;
    const end = horizontal ? room.x2 : room.z2;
    const fixed = side === 'w' ? room.x1 + inset : side === 'e' ? room.x2 - inset : side === 'n' ? room.z1 + inset : room.z2 - inset;
    const dir = side === 'w' ? 1 : side === 'e' ? -1 : side === 'n' ? 1 : -1;
    const h = room.h;

    const sorted = [...openings].sort((a, b2) => a.start - b2.start);
    const segments: { s: number; e: number }[] = [];
    let cursor = start;
    for (const o of sorted) {
      if (o.start > cursor) segments.push({ s: cursor, e: o.start });
      cursor = Math.max(cursor, o.end);
    }
    if (cursor < end) segments.push({ s: cursor, e: end });

    const addBox = (len: number, height: number, thick: number, along: number, y: number, offset: number, mat: THREE.Material, uv?: number, cast = true) => {
      const geo = new THREE.BoxGeometry(horizontal ? len : thick, height, horizontal ? thick : len);
      const mesh = new THREE.Mesh(geo, mat);
      if (horizontal) mesh.position.set(along, y, fixed + dir * offset);
      else mesh.position.set(fixed + dir * offset, y, along);
      mesh.castShadow = cast;
      mesh.receiveShadow = true;
      if (uv) mesh.userData.uvScale = uv;
      b.staticRoot.add(mesh);
      return mesh;
    };

    for (const seg of segments) {
      const len = seg.e - seg.s;
      const center = (seg.s + seg.e) / 2;
      addBox(len, h, thickness, center, h / 2, 0, mats.wall, mats.wallUV);
      if (horizontal) b.addColliderBounds(seg.s, seg.e, 0, h, fixed - thickness / 2, fixed + thickness / 2, 'wall');
      else b.addColliderBounds(fixed - thickness / 2, fixed + thickness / 2, 0, h, seg.s, seg.e, 'wall');

      // moldings on the room side
      addBox(len, 0.14, 0.06, center, 0.07, thickness / 2 + 0.03, mats.trim, 0.8);
      addBox(len, 0.8, 0.035, center, 0.51, thickness / 2 + 0.02, mats.wainscot, 1.2);
      addBox(len, 0.06, 0.07, center, 0.95, thickness / 2 + 0.035, mats.trim, 0.8);
      addBox(len, 0.16, 0.12, center, h - 0.1, thickness / 2 + 0.05, mats.trim, 0.8);
      if (h > 3.4) addBox(len, 0.035, 0.05, center, 2.65, thickness / 2 + 0.04, mats.trim, 0.8);
      if (room.name === 'ballroom') {
        // vertical pilasters
        const count = Math.max(1, Math.round(len / 3.2));
        for (let i = 0; i <= count; i++) {
          const p = seg.s + (len * i) / count;
          addBox(0.12, h - 0.2, 0.1, p, h / 2, thickness / 2 + 0.04, mats.trim, 0.8);
        }
      }
    }

    for (const o of sorted) {
      const len = o.end - o.start;
      const center = (o.start + o.end) / 2;
      // header
      if (o.top < h - 0.001) {
        addBox(len, h - o.top, thickness, center, (o.top + h) / 2, 0, mats.wall, mats.wallUV);
        if (horizontal) b.addColliderBounds(o.start, o.end, o.top, h, fixed - thickness / 2, fixed + thickness / 2, 'wall');
        else b.addColliderBounds(fixed - thickness / 2, fixed + thickness / 2, o.top, h, o.start, o.end, 'wall');
      }
      // sill for windows
      if (o.kind === 'window') {
        addBox(len, o.bottom, thickness, center, o.bottom / 2, 0, mats.wall, mats.wallUV);
        if (horizontal) b.addColliderBounds(o.start, o.end, 0, o.bottom, fixed - thickness / 2, fixed + thickness / 2, 'window sill');
        else b.addColliderBounds(fixed - thickness / 2, fixed + thickness / 2, 0, o.bottom, o.start, o.end, 'window sill');
      }
      // casing
      for (const s of [o.start, o.end]) {
        addBox(0.12, o.top, thickness + 0.06, s, o.top / 2, 0.0, mats.trim, 0.8);
      }
      addBox(len + 0.24, 0.13, thickness + 0.08, center, o.top, 0.0, mats.trim, 0.8);
      if (o.kind === 'door' || o.kind === 'arch') {
        // threshold
        addBox(len, 0.025, 0.5, center, 0.0125, 0.0, this.m.marbleDark, 0.8, false);
      }
    }
  }

  private addWindowDressing(room: RoomDef, side: Side, o: Opening): void {
    const len = o.end - o.start;
    const center = (o.start + o.end) / 2;
    const inset = 0.08;
    const thickness = 0.12;
    const dir = side === 'w' ? 1 : side === 'e' ? -1 : side === 'n' ? 1 : -1;
    const fixed = side === 'w' ? room.x1 + inset : side === 'e' ? room.x2 - inset : side === 'n' ? room.z1 + inset : room.z2 - inset;
    const h = o.top - o.bottom;
    const y = o.bottom;
    if (side === 'n' || side === 's') {
      P.windowDressing(this.builder, this.m, center, y, fixed + dir * (thickness / 2 + 0.01), side === 'n' ? 0 : Math.PI, len, h);
    } else {
      P.windowDressing(this.builder, this.m, fixed + dir * (thickness / 2 + 0.01), y, center, side === 'w' ? Math.PI / 2 : -Math.PI / 2, len, h);
    }
  }

  /* ------------------------------------------------------------------ */
  /* Room dressing                                                       */
  /* ------------------------------------------------------------------ */

  private buildBallroomDetails(): void {
    const m = this.m;
    const b = this.builder;
    P.staircase(b, m, 0, -8.3, 4.6);
    b.addCollider(0, 1.1, -10.1, 4.6, 2.2, 3.6, 0, 'staircase');
    P.sign(b, m, 0, -7.55, 'PRIVATE', Math.PI);

    P.chandelier(b, m, 0, 5.1, -6.2, 1.25);
    P.chandelier(b, m, -4.6, 5.7, -0.5, 0.95);
    P.chandelier(b, m, 4.6, 5.7, -0.5, 0.95);

    for (const [x, z] of [
      [-7.15, -11.2],
      [7.15, -11.2],
      [-7.15, 1.15],
      [7.15, 1.15],
    ] as const) {
      P.column(b, m, x, z, 6.9, 0.28);
    }

    P.grandPiano(b, m, -5.1, -1.9, 0.35);
    P.rug(b, m, -5.1, -1.9, 4.4, 3.6, m.rugRed, 0.35);

    P.roundTable(b, m, 4.9, -5.6, m.velvetCream);
    P.roundTable(b, m, 4.9, -0.7, m.velvetCream);
    P.roundTable(b, m, -4.9, 0.7, m.velvetCream);

    P.consoleTable(b, m, -7.35, -5.3, Math.PI / 2, 1.4);
    P.consoleTable(b, m, -7.35, 1.4, Math.PI / 2, 1.4);
    P.consoleTable(b, m, 7.35, -4.1, -Math.PI / 2, 1.4);
    P.consoleTable(b, m, 7.35, -6.5, -Math.PI / 2, 1.4);

    for (const [x, z] of [
      [-7.25, -6.9],
      [7.25, -2.9],
      [-7.25, -2.9],
      [7.25, -6.9],
    ] as const) {
      P.vase(b, m, x, z, 1.0, m.ceramicWhite, true);
    }

    P.painting(b, m, -7.8, 2.2, -6.9, Math.PI / 2, 1.1, 1.5, 0);
    P.painting(b, m, -7.8, 2.2, -3.0, Math.PI / 2, 1.0, 1.3, 1);
    P.painting(b, m, 7.8, 2.2, -6.9, -Math.PI / 2, 1.1, 1.5, 2);
    P.painting(b, m, 7.8, 2.2, -3.0, -Math.PI / 2, 1.0, 1.3, 3);
    P.mirror(b, m, 5.5, 2.0, 1.78, Math.PI, 1.6, 2.2);

    for (const [x, z] of [
      [-7.6, -5.8],
      [7.6, -5.8],
      [-7.6, 1.2],
      [7.6, 1.2],
    ] as const) {
      P.wallSconce(b, m, x, 3.0, z, x < 0 ? Math.PI / 2 : -Math.PI / 2);
    }

    P.statue(b, m, -6.8, -10.7, 0.2);
    P.grandfatherClock(b, m, 7.15, -10.9, -0.1);
    P.coatRack(b, m, -7.35, -10.9);
    P.foldingScreen(b, m, 6.35, 1.15, -0.4);
    P.plant(b, m, -7.25, 1.35, 1.0);
    P.plant(b, m, 7.25, 1.35, 1.0);

    P.balloonCluster(b, m, -3.2, 3.1, -8.0, 8, 0.45);
    P.balloonCluster(b, m, 3.2, 3.1, -8.0, 8, 0.45);
    P.balloonCluster(b, m, 0, 3.6, -9.6, 6, 0.55);

    P.bunting(b, m, -7.6, 5.4, -9.2, 7.6, 5.4, -9.2, 1.1, 22);
    P.bunting(b, m, -7.6, 5.0, 1.4, 7.6, 5.0, 1.4, 1.0, 22);
    P.bunting(b, m, -7.6, 4.6, -3.8, 7.6, 4.6, -3.8, 0.9, 22);
  }

  private buildHallwayDetails(): void {
    const m = this.m;
    const b = this.builder;
    P.rug(b, m, -11.5, -1.5, 2.2, 15.5, m.rugRed);
    P.consoleTable(b, m, -14.25, -4.5, Math.PI / 2, 1.4);
    P.consoleTable(b, m, -14.25, 1.5, Math.PI / 2, 1.4);
    P.consoleTable(b, m, -14.25, 6.5, Math.PI / 2, 1.4);
    P.vase(b, m, -14.15, -4.5, 1.0, m.ceramicBlue, true);
    P.vase(b, m, -14.15, 1.5, 1.0, m.ceramicWhite, false);
    P.vase(b, m, -14.15, 6.5, 1.0, m.ceramicWhite, true);

    P.painting(b, m, -14.82, 2.1, -4.5, Math.PI / 2, 0.9, 1.2, 1);
    P.painting(b, m, -14.82, 2.1, 1.5, Math.PI / 2, 0.9, 1.2, 2);
    P.painting(b, m, -14.82, 2.1, 6.5, Math.PI / 2, 0.9, 1.2, 3);
    P.painting(b, m, -8.18, 2.1, -5.0, -Math.PI / 2, 0.9, 1.2, 4);
    P.painting(b, m, -8.18, 2.1, 2.0, -Math.PI / 2, 0.9, 1.2, 5);

    P.grandfatherClock(b, m, -14.3, 7.6, Math.PI / 2);
    P.coatRack(b, m, -14.2, 3.4);
    P.umbrellaStand(b, m, -14.2, 2.4);
    P.sideboard(b, m, -14.2, -10.6, Math.PI / 2, 1.6);
    P.statue(b, m, -9.2, -6.0, -0.3);
    P.plant(b, m, -9.1, 7.0, 0.9);

    for (const z of [-9, -5, 1, 6]) {
      P.wallSconce(b, m, -14.9, 2.55, z, Math.PI / 2);
    }
    P.balloonCluster(b, m, -9.2, 2.5, -8.3, 7, 0.4);
    P.balloonCluster(b, m, -9.2, 2.5, 0.6, 7, 0.4);
    P.bunting(b, m, -14.4, 3.35, -11.0, -14.4, 3.35, 7.0, 0.35, 20);
    P.bunting(b, m, -9.0, 3.35, -11.0, -9.0, 3.35, 7.0, 0.35, 20);
    P.booksStack(b, m, -14.0, -12.5);
  }

  private buildLibraryDetails(): void {
    const m = this.m;
    const b = this.builder;
    P.rug(b, m, -11.5, -16.4, 6.0, 7.4, m.rugGreen);
    P.bookshelf(b, m, -14.55, -19.4, Math.PI / 2, 2.4, 2.7);
    P.bookshelf(b, m, -14.55, -16.7, Math.PI / 2, 2.4, 2.7);
    P.bookshelf(b, m, -14.55, -14.0, Math.PI / 2, 2.4, 2.7);
    P.bookshelf(b, m, -13.2, -20.55, 0, 2.6, 2.7);
    P.bookshelf(b, m, -10.3, -20.55, 0, 2.6, 2.7);
    P.bookshelf(b, m, -8.55, -19.2, -Math.PI / 2, 2.2, 2.7);
    P.bookshelf(b, m, -8.55, -14.2, -Math.PI / 2, 2.2, 2.7);
    P.ladder(b, m, -14.1, -17.8, Math.PI / 2, 2.6);
    P.fireplace(b, m, -8.45, -16.5, -Math.PI / 2);
    P.roundTable(b, m, -11.4, -16.2, m.velvetGreen);
    P.armchair(b, m, -9.7, -18.6, -0.7, m.leatherGreen);
    P.armchair(b, m, -9.7, -14.2, 2.4, m.leatherBrown);
    P.globe(b, m, -13.7, -13.0, 0.3);
    P.booksStack(b, m, -13.6, -12.9);
    P.booksStack(b, m, -9.3, -20.0);
    P.vase(b, m, -8.6, -12.6, 0.9, m.ceramicBlue, false);
    P.painting(b, m, -8.2, 2.4, -16.5, -Math.PI / 2, 1.2, 1.4, 0);
    P.candelabra(b, m, -11.4, -16.2, 0, 0.8);
  }

  private buildDiningDetails(): void {
    const m = this.m;
    const b = this.builder;
    P.rug(b, m, 11.5, -9.5, 5.6, 6.4, m.rugRed);
    P.longTable(b, m, 11.5, -9.5, Math.PI / 2, 4.2);
    P.chinaCabinet(b, m, 14.35, -12.0, -Math.PI / 2);
    P.sideboard(b, m, 10.6, -13.5, 0, 1.8);
    P.chandelier(b, m, 11.5, 3.22, -9.5, 0.72);
    P.painting(b, m, 8.2, 2.3, -12.0, Math.PI / 2, 1.0, 1.3, 2);
    P.painting(b, m, 8.2, 2.3, -6.4, Math.PI / 2, 1.0, 1.3, 4);
    P.plant(b, m, 14.2, -6.0, 0.9);
    P.wallSconce(b, m, 14.85, 2.6, -6.2, -Math.PI / 2);
    P.wallSconce(b, m, 14.85, 2.6, -13.0, -Math.PI / 2);
  }

  private buildParlorDetails(): void {
    const m = this.m;
    const b = this.builder;
    P.rug(b, m, 11.7, -0.8, 5.2, 5.6, m.rugBlue);
    P.fireplace(b, m, 14.4, -0.5, -Math.PI / 2);
    P.sofa(b, m, 11.6, -3.3, 0, m.velvetBlue, 2.1);
    P.armchair(b, m, 9.8, -2.0, Math.PI / 2, m.velvetBlue);
    P.armchair(b, m, 9.8, 1.0, Math.PI / 2, m.velvetBlue);
    P.coffeeTable(b, m, 11.9, -0.4);
    P.bookshelf(b, m, 8.55, 1.0, Math.PI / 2, 2.0, 2.2);
    P.mirror(b, m, 12.5, 1.9, -4.88, 0, 1.2, 1.7);
    P.gramophone(b, m, 13.8, 3.1, -0.4);
    P.plant(b, m, 9.1, 3.3, 1.0);
    P.vase(b, m, 14.0, 2.8, 0.9, m.ceramicBlue, true);
    P.painting(b, m, 11.5, 2.2, 3.80, Math.PI, 1.0, 1.3, 1);
    P.painting(b, m, 14.82, 2.2, -3.3, -Math.PI / 2, 0.9, 1.2, 3);
    P.wallSconce(b, m, 8.2, 2.5, -3.0, Math.PI / 2);
    P.wallSconce(b, m, 8.2, 2.5, 2.0, Math.PI / 2);
  }

  private buildFoyerDetails(): void {
    const m = this.m;
    const b = this.builder;
    P.rug(b, m, 0, 5.6, 6.2, 4.2, m.rugRed);
    P.chandelier(b, m, 0, 3.55, 5.6, 0.76);
    P.doorPanel(b, m, -0.9, 8.86, 1.8, 3.2, 0);
    P.doorPanel(b, m, 0.9, 8.86, 1.8, 3.2, 0);
    b.addCollider(-0.9, 1.6, 8.86, 1.8, 3.2, 0.12, 0, 'door');
    b.addCollider(0.9, 1.6, 8.86, 1.8, 3.2, 0.12, 0, 'door');
    for (const s of [-1, 1]) {
      const handle = new THREE.Mesh(new THREE.CylinderGeometry(0.02, 0.02, 0.18, 8), m.brass);
      handle.position.set(s * 0.16, 1.5, 8.78);
      handle.rotation.x = Math.PI / 2;
      b.staticRoot.add(handle);
    }

    // transom above the entrance doors
    b.box(3.8, 0.12, 0.16, m.gold, 0, 3.3, 8.82, 0, { uvScale: 0.8 });
    b.box(3.8, 0.12, 0.16, m.gold, 0, 4.05, 8.82, 0, { uvScale: 0.8 });
    for (const x of [-1.85, 1.85]) b.box(0.12, 0.9, 0.16, m.gold, x, 3.67, 8.82, 0, { uvScale: 0.8 });
    for (const x of [-0.9, 0, 0.9]) b.box(0.05, 0.75, 0.1, m.gold, x, 3.67, 8.82, 0, { uvScale: 0.8 });
    b.plane(3.5, 0.75, m.glass, 0, 3.67, 8.84, 0, Math.PI, 0, { noUV: true, castShadow: false });
    b.box(4.0, 0.14, 0.2, m.gold, 0, 4.16, 8.82, 0, { uvScale: 0.8 });
    b.box(0.5, 0.1, 0.18, m.gold, 0, 4.26, 8.82, 0, { uvScale: 0.8 });

    P.consoleTable(b, m, 7.62, 5.0, -Math.PI / 2, 1.4);
    P.mirror(b, m, 7.88, 2.0, 5.0, -Math.PI / 2, 1.2, 1.8);
    P.coatRack(b, m, -7.4, 7.3, Math.PI / 2);
    P.bench(b, m, -3.2, 8.4, 0, m.velvetRed);
    P.plant(b, m, -7.2, 3.0, 1.15);
    P.plant(b, m, 7.2, 7.8, 1.15);
    P.umbrellaStand(b, m, -7.4, 8.25);
    P.painting(b, m, -7.8, 2.3, 2.8, Math.PI / 2, 1.0, 1.3, 5);
    P.painting(b, m, 7.8, 2.3, 7.4, -Math.PI / 2, 1.0, 1.3, 0);
    P.wallSconce(b, m, -7.9, 2.8, 3.8, Math.PI / 2);
    P.wallSconce(b, m, 7.9, 2.8, 6.4, -Math.PI / 2);
    P.wallSconce(b, m, -2.6, 2.7, 8.82, Math.PI);
    P.wallSconce(b, m, 2.6, 2.7, 8.82, Math.PI);
    P.balloonCluster(b, m, -2.5, 3.2, 7.8, 6, 0.4);
    P.balloonCluster(b, m, 2.5, 3.2, 7.8, 6, 0.4);
    P.bunting(b, m, -7.6, 4.4, 3.2, 7.6, 4.4, 3.2, 0.8, 20);
  }

  private buildBarrier(): void {
    const m = this.m;
    const g = this.barrier;
    for (const s of [-1, 1]) {
      const post = new THREE.Mesh(new THREE.CylinderGeometry(0.04, 0.05, 1.05, 10), m.brass);
      post.position.set(s * 3.0, 0.525, 0);
      post.castShadow = true;
      g.add(post);
      const cap = new THREE.Mesh(new THREE.SphereGeometry(0.07, 12, 8), m.brass);
      cap.position.set(s * 3.0, 1.07, 0);
      g.add(cap);
    }
    const curve = new THREE.CatmullRomCurve3([
      new THREE.Vector3(-3.0, 1.02, 0),
      new THREE.Vector3(0, 0.72, 0),
      new THREE.Vector3(3.0, 1.02, 0),
    ]);
    const rope = new THREE.Mesh(new THREE.TubeGeometry(curve, 24, 0.035, 8), m.velvetRed);
    rope.castShadow = true;
    g.add(rope);
    g.position.set(0, 0, 2.02);
    this.scene.add(g);
    this.barrierColliders.push({ minX: -3.15, maxX: 3.15, minY: 0, maxY: 1.2, minZ: 1.9, maxZ: 2.14, tag: 'player-barrier' });
    this.colliders.push(...this.barrierColliders);
  }

  removeBarrier(): void {
    this.barrier.visible = false;
    for (const c of this.barrierColliders) {
      const i = this.colliders.indexOf(c);
      if (i >= 0) this.colliders.splice(i, 1);
    }
  }

  resetBarrier(): void {
    this.barrier.visible = true;
    for (const c of this.barrierColliders) {
      if (!this.colliders.includes(c)) this.colliders.push(c);
    }
  }

  setShadowQuality(level: 'off' | 'low' | 'high'): void {
    this.shadowLevel = level;
    const size = level === 'high' ? 2048 : 1024;
    const apply = (light: THREE.DirectionalLight | THREE.SpotLight | null, on: boolean) => {
      if (!light) return;
      light.castShadow = on;
      if (on && light.shadow.mapSize.x !== size) {
        light.shadow.mapSize.set(size, size);
        light.shadow.map?.dispose();
        light.shadow.map = null;
      }
    };
    apply(this.moon, level !== 'off');
    apply(this.spot, level === 'high');
  }

  setAtmosphere(on: boolean): void {
    for (const d of this.dust) d.visible = on;
    for (const s of this.shafts) s.visible = on;
  }

  get shadowSetting(): 'off' | 'low' | 'high' {
    return this.shadowLevel;
  }

  /* ------------------------------------------------------------------ */
  /* Lighting and atmosphere                                             */
  /* ------------------------------------------------------------------ */

  private buildLights(): void {
    const scene = this.scene;

    scene.fog = new THREE.FogExp2(0x0a0908, 0.0085);

    const hemi = new THREE.HemisphereLight(0x2a3550, 0x1a120c, 0.08);
    scene.add(hemi);

    const moon = new THREE.DirectionalLight(0x9db8ff, 0.6);
    moon.position.set(1.5, 13, -26);
    moon.target.position.set(0, 1.2, -5);
    moon.castShadow = true;
    moon.shadow.mapSize.set(2048, 2048);
    moon.shadow.camera.near = 2;
    moon.shadow.camera.far = 50;
    moon.shadow.camera.left = -17;
    moon.shadow.camera.right = 17;
    moon.shadow.camera.top = 17;
    moon.shadow.camera.bottom = -17;
    moon.shadow.bias = -0.0004;
    moon.shadow.normalBias = 0.02;
    scene.add(moon, moon.target);
    this.moon = moon;

    const spot = new THREE.SpotLight(0xffd2a0, 90, 20, 1.15, 0.94, 1.6);
    spot.position.set(0, 7.1, -6.2);
    spot.target.position.set(0, 0, -6.2);
    spot.castShadow = true;
    spot.shadow.mapSize.set(2048, 2048);
    spot.shadow.camera.near = 0.5;
    spot.shadow.camera.far = 22;
    spot.shadow.bias = -0.0005;
    spot.shadow.normalBias = 0.02;
    scene.add(spot, spot.target);
    this.spot = spot;

    const addPoint = (x: number, y: number, z: number, intensity: number, distance: number, color = 0xffcf9a) => {
      const p = new THREE.PointLight(color, intensity, distance, 1.8);
      p.position.set(x, y, z);
      scene.add(p);
      return p;
    };

    addPoint(-4.6, 5.0, -0.5, 8, 10);
    addPoint(4.6, 5.0, -0.5, 8, 10);
    addPoint(0, 4.2, 5.6, 26, 13);
    addPoint(-11.5, 2.9, -3.0, 10, 9);
    addPoint(-11.5, 3.1, -16.5, 12, 10);
    addPoint(11.5, 3.4, -9.5, 11, 10);
    addPoint(11.7, 2.9, -0.6, 8, 8, 0xffb070);
    this.fireLight = addPoint(14.0, 1.0, -0.5, 3, 6, 0xff7a30);
    this.fireLight2 = addPoint(-8.8, 1.0, -16.5, 2, 5, 0xff7a30);
  }

  private buildShafts(): void {
    const tex = createShaftTexture();
    const mat = new THREE.MeshBasicMaterial({
      map: tex,
      color: 0xbfd4ff,
      transparent: true,
      opacity: 0.07,
      blending: THREE.AdditiveBlending,
      depthWrite: false,
      side: THREE.DoubleSide,
      toneMapped: false,
    });
    for (const x of [-4.5, 0, 4.5]) {
      for (const ry of [0, Math.PI / 2]) {
        const mesh = new THREE.Mesh(new THREE.PlaneGeometry(2.0, 7.6), mat);
        mesh.position.set(x, 3.2, -9.2);
        mesh.rotation.x = -0.9;
        mesh.rotation.y = ry;
        this.scene.add(mesh);
        this.shafts.push(mesh);
      }
    }
  }

  private buildDust(): void {
    const make = (count: number, box: { x1: number; x2: number; y1: number; y2: number; z1: number; z2: number }, seed: number) => {
      const rand = mulberry32(seed);
      const pos = new Float32Array(count * 3);
      const phase = new Float32Array(count);
      const size = new Float32Array(count);
      for (let i = 0; i < count; i++) {
        pos[i * 3] = box.x1 + rand() * (box.x2 - box.x1);
        pos[i * 3 + 1] = box.y1 + rand() * (box.y2 - box.y1);
        pos[i * 3 + 2] = box.z1 + rand() * (box.z2 - box.z1);
        phase[i] = rand() * TAU;
        size[i] = 1.2 + rand() * 2.6;
      }
      const geo = new THREE.BufferGeometry();
      geo.setAttribute('position', new THREE.BufferAttribute(pos, 3));
      geo.setAttribute('aPhase', new THREE.BufferAttribute(phase, 1));
      geo.setAttribute('aSize', new THREE.BufferAttribute(size, 1));
      const mat = new THREE.ShaderMaterial({
        uniforms: { uTime: { value: 0 } },
        transparent: true,
        depthWrite: false,
        blending: THREE.AdditiveBlending,
        vertexShader: `
          uniform float uTime;
          attribute float aPhase;
          attribute float aSize;
          varying float vA;
          void main() {
            vec3 p = position;
            p.x += sin(uTime * 0.11 + aPhase) * 0.4;
            p.y += sin(uTime * 0.19 + aPhase * 1.7) * 0.28;
            p.z += cos(uTime * 0.09 + aPhase) * 0.32;
            vec4 mv = modelViewMatrix * vec4(p, 1.0);
            gl_PointSize = aSize * (8.0 / max(0.4, -mv.z));
            gl_Position = projectionMatrix * mv;
            vA = 0.22;
          }
        `,
        fragmentShader: `
          varying float vA;
          void main() {
            float d = length(gl_PointCoord - vec2(0.5));
            if (d > 0.5) discard;
            float a = smoothstep(0.5, 0.05, d) * vA;
            gl_FragColor = vec4(1.0, 0.92, 0.78, a);
          }
        `,
      });
      const points = new THREE.Points(geo, mat);
      points.frustumCulled = false;
      this.scene.add(points);
      this.dust.push(points);
      this.dustMaterials.push(mat);
    };
    make(900, { x1: -7.5, x2: 7.5, y1: 0.3, y2: 7.0, z1: -11.5, z2: 1.5 }, 3);
    make(280, { x1: -14.5, x2: -8.5, y1: 0.3, y2: 3.6, z1: -11.5, z2: 7.5 }, 7);
    make(200, { x1: 8.5, x2: 14.5, y1: 0.3, y2: 4.0, z1: -13.5, z2: 3.5 }, 11);
  }

  private buildWaypoints(): void {
    const pts: [number, number][] = [
      [0, 7.0],
      [0, 4.2],
      [0, 2.6],
      [0, -1.0],
      [0, -5.0],
      [-4.8, -4.5],
      [-6.8, -5.5],
      [-9.8, -6.0],
      [-11.5, -3.0],
      [-11.5, 2.0],
      [-11.5, 6.0],
      [-11.5, -1.0],
      [-11.5, -8.5],
      [-11.5, -13.5],
      [-11.5, -17.0],
      [-10.0, -19.5],
      [-13.5, -14.5],
      [-11.5, -10.0],
      [-9.8, -6.0],
      [-6.8, -5.5],
      [0, -4.0],
      [4.8, -4.5],
      [6.8, -8.5],
      [9.8, -9.0],
      [11.5, -9.5],
      [11.5, -12.5],
      [11.5, -6.5],
      [11.5, -4.2],
      [11.5, -1.0],
      [11.5, 2.5],
      [9.8, 3.0],
      [6.8, 3.0],
      [3.5, 4.5],
      [0, 6.0],
    ];
    this.waypoints = pts.map(([x, z]) => new THREE.Vector3(x, 0, z));
  }

  /* ------------------------------------------------------------------ */
  /* Runtime                                                             */
  /* ------------------------------------------------------------------ */

  update(dt: number, elapsed: number): void {
    this.time = elapsed;
    for (const mat of this.dustMaterials) mat.uniforms.uTime.value = elapsed;
    for (const b of this.balloons) {
      b.position.y = (b.userData.baseY as number) + Math.sin(elapsed * 0.55 + (b.userData.phase as number)) * 0.06;
      b.rotation.y = Math.sin(elapsed * 0.2 + (b.userData.phase as number)) * 0.05;
    }
    for (const c of this.curtains) {
      c.rotation.z = Math.sin(elapsed * 0.35 + c.position.x) * 0.004;
    }
    const flicker = 0.85 + Math.sin(elapsed * 13.1) * 0.08 + Math.sin(elapsed * 7.3 + 1.2) * 0.06;
    if (this.fireLight) this.fireLight.intensity = 3 * flicker;
    if (this.fireLight2) this.fireLight2.intensity = 2 * flicker;
    const fm = this.m.flame;
    fm.color.setRGB(1.0, 0.66, 0.32).multiplyScalar(2.0 + flicker * 0.4);
    this.m.ember.color.setRGB(1.0, 0.32, 0.08).multiplyScalar(1.3 + flicker * 0.4);
  }

  roomAt(x: number, z: number): RoomDef | null {
    for (const r of ROOMS) {
      if (x >= r.x1 && x <= r.x2 && z >= r.z1 && z <= r.z2) return r;
    }
    return null;
  }
}
