import * as THREE from 'three';
import { ATLAS, PaintSystem, PARTS, remapUV, tileUV, type PartDef } from './PaintSystem';
import { clamp, damp, dampAngle, makeCanvas, TAU } from '../core/utils';

export type PoseName = 'stand' | 'crouch' | 'curl' | 'lie' | 'sit' | 'aim';

export type JointName =
  | 'spine'
  | 'chest'
  | 'head'
  | 'shoulderL'
  | 'elbowL'
  | 'shoulderR'
  | 'elbowR'
  | 'hipL'
  | 'kneeL'
  | 'ankleL'
  | 'hipR'
  | 'kneeR'
  | 'ankleR';

interface Pose {
  name: PoseName;
  label: string;
  height: number;
  bodyY: number;
  bodyRotX: number;
  bodyRotZ: number;
  joints: Partial<Record<JointName, [number, number, number]>>;
}

const POSE_DEFS: Record<PoseName, Pose> = {
  stand: {
    name: 'stand',
    label: 'Stand',
    height: 1.52,
    bodyY: 0,
    bodyRotX: 0,
    bodyRotZ: 0,
    joints: {
      shoulderL: [0, 0, 0.09],
      shoulderR: [0, 0, -0.09],
      elbowL: [-0.12, 0, 0],
      elbowR: [-0.12, 0, 0],
      kneeL: [0.04, 0, 0],
      kneeR: [0.04, 0, 0],
    },
  },
  crouch: {
    name: 'crouch',
    label: 'Crouch',
    height: 0.9,
    bodyY: -0.25,
    bodyRotX: 0.02,
    bodyRotZ: 0,
    joints: {
      spine: [0.24, 0, 0],
      chest: [0.08, 0, 0],
      head: [-0.22, 0, 0],
      hipL: [-1.15, 0, 0.03],
      hipR: [-1.15, 0, -0.03],
      kneeL: [1.72, 0, 0],
      kneeR: [1.72, 0, 0],
      ankleL: [-0.58, 0, 0],
      ankleR: [-0.58, 0, 0],
      shoulderL: [-0.4, 0, 0.14],
      shoulderR: [-0.4, 0, -0.14],
      elbowL: [-0.55, 0, 0],
      elbowR: [-0.55, 0, 0],
    },
  },
  curl: {
    name: 'curl',
    label: 'Curl',
    height: 0.66,
    bodyY: -0.42,
    bodyRotX: 0.12,
    bodyRotZ: 0,
    joints: {
      spine: [1.15, 0, 0],
      chest: [0.55, 0, 0],
      head: [0.65, 0, 0],
      hipL: [-2.0, 0, 0.08],
      hipR: [-2.0, 0, -0.08],
      kneeL: [2.4, 0, 0],
      kneeR: [2.4, 0, 0],
      ankleL: [0.3, 0, 0],
      ankleR: [0.3, 0, 0],
      shoulderL: [-1.6, 0, 0.18],
      shoulderR: [-1.6, 0, -0.18],
      elbowL: [1.9, 0, 0],
      elbowR: [1.9, 0, 0],
    },
  },
  lie: {
    name: 'lie',
    label: 'Lie Flat',
    height: 0.34,
    bodyY: 0.14,
    bodyRotX: Math.PI / 2,
    bodyRotZ: 0,
    joints: {
      spine: [0.04, 0, 0],
      chest: [0.02, 0, 0],
      head: [0.1, 0, 0],
      hipL: [0.03, 0, 0.03],
      hipR: [0.03, 0, -0.03],
      kneeL: [0.06, 0, 0],
      kneeR: [0.06, 0, 0],
      ankleL: [0.35, 0, 0],
      ankleR: [0.35, 0, 0],
      shoulderL: [0, 0, 0.16],
      shoulderR: [0, 0, -0.16],
      elbowL: [-0.1, 0, 0],
      elbowR: [-0.1, 0, 0],
    },
  },
  sit: {
    name: 'sit',
    label: 'Sit',
    height: 0.83,
    bodyY: -0.25,
    bodyRotX: 0,
    bodyRotZ: 0,
    joints: {
      hipL: [-1.5, 0, 0.04],
      hipR: [-1.5, 0, -0.04],
      kneeL: [1.6, 0, 0],
      kneeR: [1.6, 0, 0],
      ankleL: [-0.1, 0, 0],
      ankleR: [-0.1, 0, 0],
      spine: [0.1, 0, 0],
      shoulderL: [-0.55, 0, 0.12],
      shoulderR: [-0.55, 0, -0.12],
      elbowL: [-0.85, 0, 0],
      elbowR: [-0.85, 0, 0],
    },
  },
  aim: {
    name: 'aim',
    label: 'Aim',
    height: 1.52,
    bodyY: 0,
    bodyRotX: 0,
    bodyRotZ: 0,
    joints: {
      spine: [0.04, 0, 0],
      chest: [0.02, 0, 0],
      head: [-0.05, 0, 0],
      shoulderR: [-1.45, 0, -0.12],
      elbowR: [-0.18, 0, 0],
      shoulderL: [-0.65, 0, 0.16],
      elbowL: [-0.55, 0, 0],
      hipL: [0.02, 0, 0.03],
      hipR: [0.02, 0, -0.03],
      kneeL: [0.04, 0, 0],
      kneeR: [0.04, 0, 0],
    },
  },
};

export const PLAYER_POSES: PoseName[] = ['stand', 'crouch', 'curl', 'lie', 'sit'];

export function poseHeight(name: PoseName): number {
  return POSE_DEFS[name].height;
}

export interface Rig {
  root: THREE.Group;
  bodyRoot: THREE.Group;
  joints: Record<JointName, THREE.Bone>;
  body: THREE.SkinnedMesh;
  headPivot: THREE.Bone;
  hipsPivot: THREE.Bone;
}

export interface RigOptions {
  materialFor: (part: string) => THREE.Material;
  scale?: number;
  atlasSize?: number;
}

/* ------------------------------------------------------------------ */
/* Skeleton                                                            */
/* ------------------------------------------------------------------ */

const BONE_ORDER = [
  'hips',
  'spine',
  'chest',
  'head',
  'shoulderL',
  'elbowL',
  'shoulderR',
  'elbowR',
  'hipL',
  'kneeL',
  'ankleL',
  'hipR',
  'kneeR',
  'ankleR',
] as const;

type BoneName = (typeof BONE_ORDER)[number];

const BONE_INDEX: Record<BoneName, number> = BONE_ORDER.reduce<Record<string, number>>((acc, name, i) => {
  acc[name] = i;
  return acc;
}, {}) as Record<BoneName, number>;

type Weights = [number, number][];

function makeBone(name: BoneName, parent: THREE.Object3D, x: number, y: number, z: number): THREE.Bone {
  const b = new THREE.Bone();
  b.name = name;
  b.position.set(x, y, z);
  parent.add(b);
  return b;
}

function smoothstep(a: number, b: number, x: number): number {
  const t = clamp((x - a) / (b - a), 0, 1);
  return t * t * (3 - 2 * t);
}

function mix(a: BoneName, b: BoneName, t: number): Weights {
  const w = clamp(t, 0, 1);
  return [
    [BONE_INDEX[a], 1 - w],
    [BONE_INDEX[b], w],
  ];
}

/* ------------------------------------------------------------------ */
/* Body surface                                                        */
/* ------------------------------------------------------------------ */

interface RingDef {
  t: number;
  cx: number;
  cy: number;
  cz: number;
  ra: number;
  rb: number;
  part: string;
  weights: Weights;
}

interface BodyGroup {
  start: number;
  count: number;
  part: string;
}

class BodyBuilder {
  private pos: number[] = [];
  private nrm: number[] = [];
  private uv: number[] = [];
  private si: number[] = [];
  private sw: number[] = [];
  private idx: number[] = [];
  readonly groups: BodyGroup[] = [];
  private groupStart = 0;
  private groupPart = '';

  vertexCount(): number {
    return this.pos.length / 3;
  }

  setPart(part: string): void {
    if (part === this.groupPart) return;
    const start = this.idx.length;
    if (this.groupPart && start > this.groupStart) {
      this.groups.push({ start: this.groupStart, count: start - this.groupStart, part: this.groupPart });
    }
    this.groupPart = part;
    this.groupStart = start;
  }

  close(): void {
    const start = this.idx.length;
    if (this.groupPart && start > this.groupStart) {
      this.groups.push({ start: this.groupStart, count: start - this.groupStart, part: this.groupPart });
    }
    this.groupPart = '';
  }

  vertex(p: THREE.Vector3, n: THREE.Vector3, u: number, v: number, w: Weights): number {
    const index = this.pos.length / 3;
    this.pos.push(p.x, p.y, p.z);
    this.nrm.push(n.x, n.y, n.z);
    this.uv.push(u, v);
    let total = 0;
    for (const [, weight] of w) total += weight;
    if (total <= 0) total = 1;
    for (let k = 0; k < 4; k++) {
      if (k < w.length) {
        this.si.push(w[k][0]);
        this.sw.push(w[k][1] / total);
      } else {
        this.si.push(0);
        this.sw.push(0);
      }
    }
    return index;
  }

  tri(a: number, b: number, c: number): void {
    this.idx.push(a, b, c);
  }

  geometry(): THREE.BufferGeometry {
    this.close();
    const g = new THREE.BufferGeometry();
    g.setAttribute('position', new THREE.Float32BufferAttribute(this.pos, 3));
    g.setAttribute('normal', new THREE.Float32BufferAttribute(this.nrm, 3));
    g.setAttribute('uv', new THREE.Float32BufferAttribute(this.uv, 2));
    g.setAttribute('skinIndex', new THREE.Uint16BufferAttribute(this.si, 4));
    g.setAttribute('skinWeight', new THREE.Float32BufferAttribute(this.sw, 4));
    g.setIndex(this.idx);
    return g;
  }
}

const _v1 = new THREE.Vector3();
const _v2 = new THREE.Vector3();
const _v3 = new THREE.Vector3();
const _v4 = new THREE.Vector3();
const _uv = new THREE.Vector2();

function ringPoints(rings: RingDef[], radial: number, axis: 'y' | 'z'): THREE.Vector3[][] {
  const pts: THREE.Vector3[][] = [];
  for (const r of rings) {
    const row: THREE.Vector3[] = [];
    for (let j = 0; j < radial; j++) {
      const a = (j / radial) * TAU;
      const c = Math.cos(a);
      const s = Math.sin(a);
      if (axis === 'y') row.push(new THREE.Vector3(r.cx + c * r.ra, r.t, r.cz + s * r.rb));
      else row.push(new THREE.Vector3(r.cx + c * r.ra, r.cy + s * r.rb, r.t));
    }
    row.push(row[0].clone());
    pts.push(row);
  }
  return pts;
}

function ringNormals(rings: RingDef[], pts: THREE.Vector3[][], axis: 'y' | 'z'): THREE.Vector3[][] {
  const radial = pts[0].length - 1;
  const out: THREE.Vector3[][] = [];
  for (let i = 0; i < rings.length; i++) {
    const row: THREE.Vector3[] = [];
    for (let j = 0; j <= radial; j++) {
      const jj = j % radial;
      const jp = (jj + 1) % radial;
      const jm = (jj + radial - 1) % radial;
      _v1.copy(pts[i][jp]).sub(pts[i][jm]);
      const i0 = Math.max(0, i - 1);
      const i1 = Math.min(rings.length - 1, i + 1);
      _v2.copy(pts[i1][jj]).sub(pts[i0][jj]);
      _v3.crossVectors(_v1, _v2);
      if (axis === 'y') _v4.set(pts[i][jj].x - rings[i].cx, 0, pts[i][jj].z - rings[i].cz);
      else _v4.set(pts[i][jj].x - rings[i].cx, pts[i][jj].y - rings[i].cy, 0);
      if (_v3.lengthSq() < 1e-9) _v3.copy(_v4);
      if (_v3.lengthSq() < 1e-9) _v3.set(0, axis === 'y' ? -1 : 0, axis === 'y' ? 0 : 1);
      _v3.normalize();
      if (_v3.dot(_v4) < 0) _v3.negate();
      row.push(_v3.clone());
    }
    out.push(row);
  }
  return out;
}

/** Loft a tube through `rings`. Rings must run so the winding faces outward (top→bottom for y, heel→toe for z). */
function addLoft(b: BodyBuilder, rings: RingDef[], radial: number, axis: 'y' | 'z', atlas: number): void {
  const pts = ringPoints(rings, radial, axis);
  const nrm = ringNormals(rings, pts, axis);

  let start = 0;
  while (start < rings.length) {
    const part = rings[start].part;
    let end = start + 1;
    while (end < rings.length && rings[end].part === part) end++;

    // Duplicate the shared ring when the tile changes so the UVs never bridge two atlas tiles.
    const run: number[] = [];
    if (start > 0) run.push(start - 1);
    for (let i = start; i < end; i++) run.push(i);

    const def: PartDef = PARTS[part] ?? PARTS.torso;
    const cols = radial + 1;
    const base = b.vertexCount();
    b.setPart(part);
    for (let i = 0; i < run.length; i++) {
      const ri = run[i];
      const v = run.length === 1 ? 0 : i / (run.length - 1);
      for (let j = 0; j <= radial; j++) {
        tileUV(def, j / radial, v, _uv, atlas);
        b.vertex(pts[ri][j], nrm[ri][j], _uv.x, _uv.y, rings[ri].weights);
      }
    }
    for (let i = 0; i < run.length - 1; i++) {
      for (let j = 0; j < radial; j++) {
        const a = base + i * cols + j;
        const bb = base + i * cols + j + 1;
        const c = base + (i + 1) * cols + j + 1;
        const d = base + (i + 1) * cols + j;
        b.tri(a, bb, c);
        b.tri(a, c, d);
      }
    }
    start = end;
  }
}

/** Flat cap across a ring, used to close the crotch and the heel/toe. */
function addCap(
  b: BodyBuilder,
  center: THREE.Vector3,
  ring: THREE.Vector3[],
  normal: THREE.Vector3,
  part: string,
  weights: Weights,
  reverse: boolean,
  atlas: number,
): void {
  const def: PartDef = PARTS[part] ?? PARTS.torso;
  const cols = ring.length;
  const base = b.vertexCount();
  b.setPart(part);
  tileUV(def, 0.5, 0.5, _uv, atlas);
  b.vertex(center, normal, _uv.x, _uv.y, weights);
  for (let j = 0; j < cols; j++) {
    tileUV(def, j / cols, 0, _uv, atlas);
    b.vertex(ring[j], normal, _uv.x, _uv.y, weights);
  }
  for (let j = 0; j < cols; j++) {
    const j2 = (j + 1) % cols;
    if (reverse) b.tri(base, base + 1 + j2, base + 1 + j);
    else b.tri(base, base + 1 + j, base + 1 + j2);
  }
}

function appendGeometry(b: BodyBuilder, geo: THREE.BufferGeometry, part: string, weights: Weights): void {
  const pos = geo.getAttribute('position');
  const nor = geo.getAttribute('normal');
  const uvs = geo.getAttribute('uv');
  const index = geo.getIndex();
  b.setPart(part);
  const base = b.vertexCount();
  for (let i = 0; i < pos.count; i++) {
    _v1.set(pos.getX(i), pos.getY(i), pos.getZ(i));
    _v2.set(nor.getX(i), nor.getY(i), nor.getZ(i));
    b.vertex(_v1, _v2, uvs.getX(i), uvs.getY(i), weights);
  }
  if (index) {
    for (let i = 0; i < index.count; i += 3) {
      b.tri(base + index.getX(i), base + index.getX(i + 1), base + index.getX(i + 2));
    }
  } else {
    for (let i = 0; i < pos.count; i += 3) b.tri(base + i, base + i + 1, base + i + 2);
  }
}

function torsoWeights(y: number): Weights {
  if (y >= 1.3) return [[BONE_INDEX.chest, 1]];
  if (y >= 1.02) return mix('chest', 'spine', smoothstep(1.3, 1.02, y));
  if (y >= 0.86) return [[BONE_INDEX.spine, 1]];
  if (y >= 0.68) return mix('spine', 'hips', smoothstep(0.86, 0.68, y));
  return [[BONE_INDEX.hips, 1]];
}

function armWeights(y: number, side: 'L' | 'R'): Weights {
  const sh: BoneName = side === 'L' ? 'shoulderL' : 'shoulderR';
  const el: BoneName = side === 'L' ? 'elbowL' : 'elbowR';
  if (y >= 1.331) {
    return [
      [BONE_INDEX[sh], 0.55],
      [BONE_INDEX.chest, 0.45],
    ];
  }
  if (y >= 1.237) {
    const t = smoothstep(1.331, 1.237, y);
    return [
      [BONE_INDEX[sh], 0.55 + 0.45 * t],
      [BONE_INDEX.chest, 0.45 * (1 - t)],
    ];
  }
  if (y >= 1.15) return [[BONE_INDEX[sh], 1]];
  if (y >= 1.021) return mix(sh, el, smoothstep(1.15, 1.021, y));
  return [[BONE_INDEX[el], 1]];
}

function legWeights(y: number, side: 'L' | 'R'): Weights {
  const hp: BoneName = side === 'L' ? 'hipL' : 'hipR';
  const kn: BoneName = side === 'L' ? 'kneeL' : 'kneeR';
  const an: BoneName = side === 'L' ? 'ankleL' : 'ankleR';
  if (y >= 0.734) {
    return [
      [BONE_INDEX[hp], 0.6],
      [BONE_INDEX.hips, 0.4],
    ];
  }
  if (y >= 0.465) return [[BONE_INDEX[hp], 1]];
  if (y >= 0.298) return mix(hp, kn, smoothstep(0.465, 0.298, y));
  if (y >= 0.189) return [[BONE_INDEX[kn], 1]];
  return mix(kn, an, smoothstep(0.189, 0.11, y));
}

const TORSO_RADIAL = 12;
const LIMB_RADIAL = 8;

const TORSO_PROFILE: [number, number, number][] = [
  // y, half-width, half-depth
  [1.452, 0.076, 0.074],
  [1.412, 0.094, 0.088],
  [1.376, 0.205, 0.126],
  [1.344, 0.254, 0.146],
  [1.308, 0.258, 0.156],
  [1.252, 0.252, 0.158],
  [1.176, 0.238, 0.158],
  [1.086, 0.216, 0.148],
  [0.986, 0.196, 0.14],
  [0.886, 0.196, 0.146],
  [0.786, 0.212, 0.156],
  [0.706, 0.212, 0.152],
  [0.636, 0.17, 0.124],
  [0.58, 0.096, 0.078],
];

const ARM_PROFILE: [number, number, string][] = [
  // y, radius, part
  [1.342, 0.016, 'arm'],
  [1.33, 0.036, 'arm'],
  [1.316, 0.054, 'arm'],
  [1.3, 0.066, 'arm'],
  [1.232, 0.062, 'arm'],
  [1.16, 0.057, 'arm'],
  [1.09, 0.054, 'arm'],
  [1.01, 0.049, 'arm'],
  [0.93, 0.045, 'arm'],
  [0.892, 0.044, 'arm'],
  [0.856, 0.049, 'hand'],
  [0.81, 0.054, 'hand'],
  [0.756, 0.042, 'hand'],
  [0.712, 0.014, 'hand'],
];

const LEG_PROFILE: [number, number][] = [
  [0.79, 0.056],
  [0.756, 0.078],
  [0.71, 0.084],
  [0.646, 0.084],
  [0.57, 0.078],
  [0.494, 0.072],
  [0.43, 0.068],
  [0.38, 0.066],
  [0.32, 0.062],
  [0.25, 0.057],
  [0.18, 0.052],
  [0.115, 0.048],
  [0.06, 0.045],
];

const FOOT_PROFILE: [number, number, number][] = [
  // z, half-width, half-height (centred on cy)
  [-0.058, 0.018, 0.021],
  [-0.036, 0.038, 0.043],
  [0.0, 0.048, 0.052],
  [0.045, 0.052, 0.052],
  [0.095, 0.05, 0.045],
  [0.14, 0.045, 0.036],
  [0.18, 0.036, 0.025],
  [0.205, 0.018, 0.013],
];

const FOOT_CY = 0.07;
const FOOT_CZ = 0.02;

function buildBody(atlas: number): { geo: THREE.BufferGeometry; groups: BodyGroup[] } {
  const b = new BodyBuilder();

  // torso: neck → chest → waist → hips → crotch, one continuous surface
  const torsoRings: RingDef[] = TORSO_PROFILE.map(([y, ra, rb]) => ({
    t: y,
    cx: 0,
    cy: 0,
    cz: 0,
    ra,
    rb,
    part: 'torso',
    weights: torsoWeights(y),
  }));
  addLoft(b, torsoRings, TORSO_RADIAL, 'y', atlas);
  const torsoPts = ringPoints(torsoRings, TORSO_RADIAL, 'y');
  addCap(
    b,
    new THREE.Vector3(0, 0.554, 0),
    torsoPts[torsoPts.length - 1].slice(0, TORSO_RADIAL),
    new THREE.Vector3(0, -1, 0),
    'torso',
    [[BONE_INDEX.hips, 1]],
    false,
    atlas,
  );

  for (const side of ['L', 'R'] as const) {
    const sx = side === 'L' ? 1 : -1;

    const armRings: RingDef[] = ARM_PROFILE.map(([y, r, kind]) => ({
      t: y,
      cx: sx * 0.208,
      cy: 0,
      cz: 0,
      ra: r,
      rb: r * 0.97,
      part: `${kind}${side}`,
      weights: armWeights(y, side),
    }));
    addLoft(b, armRings, LIMB_RADIAL, 'y', atlas);

    const legRings: RingDef[] = LEG_PROFILE.map(([y, r]) => ({
      t: y,
      cx: sx * 0.118,
      cy: 0,
      cz: 0,
      ra: r,
      rb: r * 0.98,
      part: `leg${side}`,
      weights: legWeights(y, side),
    }));
    addLoft(b, legRings, LIMB_RADIAL, 'y', atlas);

    const footRings: RingDef[] = FOOT_PROFILE.map(([z, ra, rb]) => ({
      t: FOOT_CZ + z,
      cx: sx * 0.125,
      cy: FOOT_CY,
      cz: 0,
      ra,
      rb,
      part: `foot${side}`,
      weights: [[BONE_INDEX[side === 'L' ? 'ankleL' : 'ankleR'], 1]],
    }));
    addLoft(b, footRings, LIMB_RADIAL, 'z', atlas);
    const footPts = ringPoints(footRings, LIMB_RADIAL, 'z');
    addCap(
      b,
      new THREE.Vector3(sx * 0.118, FOOT_CY, FOOT_CZ - 0.058),
      footPts[0].slice(0, LIMB_RADIAL),
      new THREE.Vector3(0, 0, -1),
      `foot${side}`,
      footRings[0].weights,
      true,
      atlas,
    );
    addCap(
      b,
      new THREE.Vector3(sx * 0.118, FOOT_CY, FOOT_CZ + 0.205),
      footPts[footPts.length - 1].slice(0, LIMB_RADIAL),
      new THREE.Vector3(0, 0, 1),
      `foot${side}`,
      footRings[footRings.length - 1].weights,
      false,
      atlas,
    );
  }

  // head: one low-poly sphere seated into the neck, no separate joint seam
  const head = new THREE.SphereGeometry(0.17, 12, 9);
  head.scale(1, 1.04, 0.98);
  head.translate(0, 1.51, 0);
  remapUV(head, PARTS.head, atlas);
  appendGeometry(b, head, 'head', [[BONE_INDEX.head, 1]]);
  head.dispose();

  const geo = b.geometry();
  // Explicit tangents keep the fabric normal map continuous across the tube UV seam.
  geo.computeTangents();
  return { geo, groups: b.groups.slice() };
}

/* ------------------------------------------------------------------ */
/* Rig                                                                 */
/* ------------------------------------------------------------------ */

export function createRig(opts: RigOptions): Rig {
  const root = new THREE.Group();
  root.name = 'rig';
  const bodyRoot = new THREE.Group();
  bodyRoot.name = 'bodyRoot';
  bodyRoot.scale.setScalar(opts.scale ?? 0.9);
  root.add(bodyRoot);

  const hipsPivot = makeBone('hips', bodyRoot, 0, 0.72, 0);
  const spine = makeBone('spine', hipsPivot, 0, 0.1, 0);
  const chest = makeBone('chest', spine, 0, 0.42, 0);
  const headPivot = makeBone('head', chest, 0, 0.14, 0);

  const shoulderL = makeBone('shoulderL', chest, 0.208, 0.1, 0);
  const elbowL = makeBone('elbowL', shoulderL, 0, -0.25, 0);
  const shoulderR = makeBone('shoulderR', chest, -0.208, 0.1, 0);
  const elbowR = makeBone('elbowR', shoulderR, 0, -0.25, 0);

  const hipL = makeBone('hipL', hipsPivot, 0.118, -0.02, 0);
  const kneeL = makeBone('kneeL', hipL, 0, -0.32, 0);
  const ankleL = makeBone('ankleL', kneeL, 0, -0.3, 0);
  const hipR = makeBone('hipR', hipsPivot, -0.118, -0.02, 0);
  const kneeR = makeBone('kneeR', hipR, 0, -0.32, 0);
  const ankleR = makeBone('ankleR', kneeR, 0, -0.3, 0);

  const joints: Record<JointName, THREE.Bone> = {
    spine,
    chest,
    head: headPivot,
    shoulderL,
    elbowL,
    shoulderR,
    elbowR,
    hipL,
    kneeL,
    ankleL,
    hipR,
    kneeR,
    ankleR,
  };

  const built = buildBody(opts.atlasSize ?? ATLAS);
  const materials: THREE.Material[] = [];
  const materialIndex = new Map<string, number>();
  for (const group of built.groups) {
    const mat = opts.materialFor(group.part);
    let idx = materialIndex.get(mat.uuid);
    if (idx === undefined) {
      idx = materials.length;
      materialIndex.set(mat.uuid, idx);
      materials.push(mat);
    }
    built.geo.addGroup(group.start, group.count, idx);
  }

  const bones = BONE_ORDER.map((name) => (name === 'hips' ? hipsPivot : joints[name as JointName]));
  bodyRoot.updateMatrixWorld(true);
  const skeleton = new THREE.Skeleton(bones);

  const body = new THREE.SkinnedMesh(built.geo, materials.length === 1 ? materials[0] : materials);
  body.name = 'body';
  body.castShadow = true;
  body.receiveShadow = true;
  body.frustumCulled = false;
  bodyRoot.add(body);
  body.bind(skeleton);

  // Generous bind-space sphere so the paint raycast never early-outs on a posed body.
  body.boundingSphere = new THREE.Sphere(new THREE.Vector3(0, 0.8, 0), 1.45);

  return { root, bodyRoot, joints, body, headPivot, hipsPivot };
}

/* ------------------------------------------------------------------ */
/* Animation                                                           */
/* ------------------------------------------------------------------ */

export class Animator {
  readonly rig: Rig;
  pose: PoseName = 'stand';
  private phase = 0;
  private swing = 0;

  constructor(rig: Rig) {
    this.rig = rig;
  }

  setPose(name: PoseName): void {
    this.pose = name;
  }

  getPose(): PoseName {
    return this.pose;
  }

  getHeight(): number {
    return POSE_DEFS[this.pose].height;
  }

  update(dt: number, speed: number, elapsed: number): void {
    const pose = POSE_DEFS[this.pose];
    const f = clamp(speed / 2.6, 0, 1);
    this.swing = damp(this.swing, f, 8, dt);
    this.phase += dt * (1.6 + speed * 2.6);
    const s = this.swing;

    const base = pose.joints;
    const joints = this.rig.joints;
    const walk = this.pose === 'stand' || this.pose === 'crouch' || this.pose === 'sit' || this.pose === 'aim';
    const sin = Math.sin(this.phase);

    for (const name of Object.keys(joints) as JointName[]) {
      const b = base[name] ?? [0, 0, 0];
      let x = b[0];
      let y = b[1];
      let z = b[2];

      if (walk && s > 0.01) {
        if (name === 'hipL') x += sin * 0.5 * s;
        if (name === 'hipR') x += -sin * 0.5 * s;
        if (name === 'kneeL') x += Math.max(0, -sin) * 0.55 * s;
        if (name === 'kneeR') x += Math.max(0, sin) * 0.55 * s;
        if (name === 'ankleL') x += Math.max(0, -sin) * 0.12 * s;
        if (name === 'ankleR') x += Math.max(0, sin) * 0.12 * s;
        if (name === 'shoulderL') x += -sin * 0.32 * s;
        if (name === 'shoulderR') x += sin * 0.32 * s;
        if (name === 'elbowL') x += Math.max(0, -sin) * 0.12 * s;
        if (name === 'elbowR') x += Math.max(0, sin) * 0.12 * s;
        if (name === 'spine') y += sin * 0.05 * s;
        if (name === 'chest') y += sin * 0.035 * s;
      }

      if (this.pose === 'lie' && s > 0.01) {
        if (name === 'shoulderL') x += sin * 0.22 * s;
        if (name === 'shoulderR') x += -sin * 0.22 * s;
        if (name === 'hipL') x += sin * 0.1 * s;
        if (name === 'hipR') x += -sin * 0.1 * s;
      }

      if (this.pose === 'curl') {
        z += Math.sin(elapsed * 1.2) * 0.012;
      }

      if (name === 'head') {
        z += Math.sin(elapsed * 0.63) * 0.02;
        y += Math.sin(elapsed * 0.41) * 0.03;
      }

      const j = joints[name];
      j.rotation.x = dampAngle(j.rotation.x, x, 12, dt);
      j.rotation.y = dampAngle(j.rotation.y, y, 12, dt);
      j.rotation.z = dampAngle(j.rotation.z, z, 12, dt);
    }

    const bob = walk ? Math.abs(Math.sin(this.phase * 2)) * 0.014 * s : 0;
    const breathe = Math.sin(elapsed * 1.35) * 0.006;
    this.rig.bodyRoot.position.y = damp(this.rig.bodyRoot.position.y, pose.bodyY + bob + breathe, 11, dt);
    this.rig.bodyRoot.rotation.x = dampAngle(this.rig.bodyRoot.rotation.x, pose.bodyRotX, 10, dt);
    this.rig.bodyRoot.rotation.z = dampAngle(this.rig.bodyRoot.rotation.z, pose.bodyRotZ + (this.pose === 'curl' ? Math.sin(elapsed * 1.1) * 0.02 : 0), 10, dt);
    const squash = this.pose === 'lie' ? 0.62 : this.pose === 'curl' ? 0.88 : 1;
    this.rig.bodyRoot.scale.z = damp(this.rig.bodyRoot.scale.z, this.rig.bodyRoot.scale.x * squash, 8, dt);
    this.rig.headPivot.position.y = 0.14 + Math.sin(elapsed * 1.35) * 0.002;
  }
}

/* ------------------------------------------------------------------ */
/* Character                                                           */
/* ------------------------------------------------------------------ */

const SAMPLE_JOINTS: JointName[] = [
  'head',
  'chest',
  'spine',
  'hipL',
  'hipR',
  'kneeL',
  'kneeR',
  'ankleL',
  'ankleR',
  'shoulderL',
  'elbowL',
  'shoulderR',
  'elbowR',
];

export class Character {
  readonly rig: Rig;
  readonly animator: Animator;
  readonly paint: PaintSystem;
  readonly shadow: THREE.Mesh;

  constructor(atlasSize = ATLAS) {
    this.paint = new PaintSystem(atlasSize);
    this.rig = createRig({
      materialFor: () => this.paint.material,
      scale: 0.9,
      atlasSize,
    });
    this.animator = new Animator(this.rig);

    const shadowCanvas = makeCanvas(128, 128);
    const sctx = shadowCanvas.getContext('2d')!;
    const g = sctx.createRadialGradient(64, 64, 4, 64, 64, 62);
    g.addColorStop(0, 'rgba(0,0,0,0.62)');
    g.addColorStop(0.45, 'rgba(0,0,0,0.32)');
    g.addColorStop(1, 'rgba(0,0,0,0)');
    sctx.fillStyle = g;
    sctx.fillRect(0, 0, 128, 128);
    const shadowTex = new THREE.CanvasTexture(shadowCanvas);
    shadowTex.colorSpace = THREE.SRGBColorSpace;
    this.shadow = new THREE.Mesh(
      new THREE.PlaneGeometry(1.5, 1.5),
      new THREE.MeshBasicMaterial({ map: shadowTex, transparent: true, depthWrite: false, opacity: 0.6 }),
    );
    this.shadow.rotation.x = -Math.PI / 2;
    this.shadow.position.y = 0.012;
    this.shadow.renderOrder = 1;
    this.rig.root.add(this.shadow);
  }

  setPose(name: PoseName): void {
    this.animator.setPose(name);
    const scale = name === 'lie' ? 1.35 : name === 'curl' ? 0.9 : name === 'crouch' || name === 'sit' ? 1.08 : 1.0;
    this.shadow.scale.setScalar(scale);
  }

  getPose(): PoseName {
    return this.animator.getPose();
  }

  getHeight(): number {
    return this.animator.getHeight();
  }

  update(dt: number, speed: number, elapsed: number): void {
    this.animator.update(dt, speed, elapsed);
    this.paint.update();
  }

  getMeshes(): THREE.Mesh[] {
    return [this.rig.body];
  }

  /** World-space points inside the body used to score camouflage from a viewpoint. */
  getSamplePoints(): THREE.Vector3[] {
    const out: THREE.Vector3[] = [];
    for (const name of SAMPLE_JOINTS) out.push(this.rig.joints[name].getWorldPosition(new THREE.Vector3()));
    out.push(this.rig.hipsPivot.getWorldPosition(new THREE.Vector3()));
    const chest = this.rig.joints.chest;
    out.push(chest.localToWorld(new THREE.Vector3(0.13, 0.06, 0.02)));
    out.push(chest.localToWorld(new THREE.Vector3(-0.13, 0.06, 0.02)));
    out.push(chest.localToWorld(new THREE.Vector3(0, -0.14, 0.02)));
    return out;
  }
}
