import * as THREE from 'three';
import { Character, type PoseName } from '../player/Character';
import { PARTS, tileUV } from '../player/PaintSystem';
import type { NavGrid } from '../core/NavGrid';
import type { WorldQuery } from '../core/Collision';
import { moveCapsule } from '../core/Collision';
import type { Collider } from '../world/Builder';
import { clamp, dampAngle } from '../core/utils';

export type HiderState = 'move' | 'hide' | 'flee' | 'dying' | 'dead';

export interface HidingSpot {
  x: number;
  z: number;
  yaw: number;
  pose: PoseName;
}

export interface HiderPlan {
  spawn: { x: number; z: number };
  spot: HidingSpot;
}

export const HIDER_ATLAS = 1024;

export const HIDER_PLANS: HiderPlan[] = [
  { spawn: { x: -11.5, z: -16.5 }, spot: { x: -10.5, z: -19.3, yaw: 0, pose: 'curl' } },
  { spawn: { x: 9.2, z: -9.0 }, spot: { x: 13.8, z: -13.4, yaw: 0, pose: 'curl' } },
  { spawn: { x: 10.8, z: 2.0 }, spot: { x: 14.0, z: -4.3, yaw: 0, pose: 'curl' } },
];

const ALT_SPOTS: HidingSpot[] = [
  { x: -9.0, z: -13.6, yaw: -Math.PI / 2, pose: 'lie' },
  { x: -13.9, z: -8.0, yaw: Math.PI / 2, pose: 'curl' },
  { x: -13.9, z: -1.5, yaw: Math.PI / 2, pose: 'curl' },
  { x: 8.9, z: -13.4, yaw: 0, pose: 'curl' },
  { x: 13.2, z: -5.8, yaw: -Math.PI / 2, pose: 'lie' },
  { x: 12.9, z: 3.4, yaw: Math.PI, pose: 'lie' },
  { x: 6.3, z: -11.4, yaw: 0, pose: 'curl' },
  { x: -5.8, z: -11.4, yaw: 0, pose: 'curl' },
];

const _v = new THREE.Vector3();
const _dir = new THREE.Vector3();
const _chest = new THREE.Vector3();
const _hunter = new THREE.Vector3();
const _uv = new THREE.Vector2();

function hexOf(color: THREE.Color): string {
  return `#${color.getHexString().toUpperCase()}`;
}

export class Hider {
  readonly character: Character;
  readonly index: number;
  readonly position = new THREE.Vector3();
  yaw = 0;
  state: HiderState = 'move';
  alive = true;
  tension = 0;
  paintHex = '#E6E2D8';

  onBreath: ((at: THREE.Vector3, volume: number) => void) | null = null;
  onFootstep: ((at: THREE.Vector3, volume: number) => void) | null = null;
  onBolt: (() => void) | null = null;

  private nav: NavGrid;
  private colliders: Collider[];
  private query: WorldQuery;
  private spot: HidingSpot = HIDER_PLANS[0].spot;
  private path: { x: number; z: number }[] = [];
  private pathIndex = 0;
  private speed = 0;
  private time = 0;
  private stepAccum = 0;
  private breathTimer = 2;
  private deathTimer = 0;
  private paintColor = new THREE.Color(0xe6e2d8);

  constructor(scene: THREE.Scene, nav: NavGrid, colliders: Collider[], query: WorldQuery, index: number) {
    this.nav = nav;
    this.colliders = colliders;
    this.query = query;
    this.index = index;
    this.character = new Character(HIDER_ATLAS);
    this.character.rig.root.visible = false;
    this.character.rig.root.userData.hider = this;
    scene.add(this.character.rig.root);
  }

  reset(planIndex: number): void {
    const plan = HIDER_PLANS[planIndex % HIDER_PLANS.length];
    this.alive = true;
    this.state = 'move';
    this.tension = 0;
    this.speed = 0;
    this.deathTimer = 0;
    this.stepAccum = 0;
    this.breathTimer = 1.5 + Math.random() * 2;
    this.paintHex = '#E6E2D8';
    this.paintColor.setStyle(this.paintHex, THREE.SRGBColorSpace);

    const mat = this.character.paint.material;
    mat.transparent = false;
    mat.opacity = 1;
    mat.needsUpdate = true;
    this.character.shadow.visible = true;
    this.character.paint.reset();
    this.character.setPose('stand');

    const spawn = this.resolve(plan.spawn.x, plan.spawn.z);
    this.position.set(spawn.x, 0, spawn.z);
    this.spot = { ...plan.spot, ...this.resolve(plan.spot.x, plan.spot.z) };
    this.yaw = plan.spot.yaw;
    this.character.rig.root.visible = true;
    this.character.rig.root.position.copy(this.position);
    this.character.rig.root.rotation.y = this.yaw;
    this.path = this.nav.findPath(this.position.x, this.position.z, this.spot.x, this.spot.z);
    this.pathIndex = 0;
    if (this.path.length === 0) this.settle();
  }

  resetForMenu(): void {
    this.alive = false;
    this.state = 'dead';
    this.character.rig.root.visible = false;
  }

  beginHunt(): void {
    if (!this.alive) return;
    if (this.state !== 'hide') this.settle();
    this.tension = 0;
  }

  getMeshes(): THREE.Mesh[] {
    return this.alive ? this.character.getMeshes() : [];
  }

  getCollider(): Collider | null {
    if (!this.alive) return null;
    const r = 0.3;
    return {
      minX: this.position.x - r,
      maxX: this.position.x + r,
      minY: 0,
      maxY: this.character.getHeight(),
      minZ: this.position.z - r,
      maxZ: this.position.z + r,
      tag: 'hider',
    };
  }

  getPaintColor(): THREE.Color {
    return this.paintColor;
  }

  startle(): void {
    if (!this.alive || this.state !== 'hide') return;
    this.tension = 1.1;
    this.bolt();
  }

  hit(): boolean {
    if (!this.alive) return false;
    this.alive = false;
    this.state = 'dying';
    this.deathTimer = 0.9;
    this.speed = 0;
    this.character.setPose('lie');
    const mat = this.character.paint.material;
    mat.transparent = true;
    mat.opacity = 1;
    mat.needsUpdate = true;
    this.character.shadow.visible = false;
    return true;
  }

  update(
    dt: number,
    hunterPos: THREE.Vector3,
    hunterEye: THREE.Vector3,
    hunterForward: THREE.Vector3,
    huntActive: boolean,
  ): void {
    this.time += dt;

    if (this.state === 'dead') return;

    if (this.state === 'dying') {
      this.deathTimer -= dt;
      const t = clamp(this.deathTimer / 0.9, 0, 1);
      this.character.paint.material.opacity = t;
      this.character.rig.root.position.y = -(1 - t) * 0.35;
      this.character.update(dt * 0.6, 0, this.time);
      if (this.deathTimer <= 0) {
        this.state = 'dead';
        this.character.rig.root.visible = false;
      }
      return;
    }

    _hunter.copy(hunterPos);
    const dx = hunterPos.x - this.position.x;
    const dz = hunterPos.z - this.position.z;
    const dist = Math.hypot(dx, dz);

    if (this.state === 'move' || this.state === 'flee') {
      const arrived = this.followPath(dt, this.state === 'flee' ? 3.05 : 2.35);
      if (arrived) this.settle();
    } else if (this.state === 'hide') {
      if (huntActive) {
        const looking = this.hunterLooking(hunterForward);
        _chest.set(this.position.x, this.character.getHeight() * 0.55, this.position.z);
        const los = !this.query.blocked(hunterEye, _chest, 0.12);
        if (los && dist < 3.3) {
          const pressure = clamp(1 - dist / 3.3, 0, 1);
          if (looking || dist < 1.15) this.tension += dt * (0.45 + pressure * 1.9);
        } else {
          this.tension -= dt * 0.55;
        }
        this.tension = clamp(this.tension, 0, 1.2);
        if (this.tension > 1) this.bolt();
      } else {
        this.tension = 0;
      }

      this.breathTimer -= dt;
      if (this.breathTimer <= 0 && dist < 8) {
        this.breathTimer = 2.1 + Math.random() * 2.6;
        this.onBreath?.(this.position, clamp(1 - dist / 8, 0.08, 1));
      }
    }

    this.character.rig.root.position.copy(this.position);
    this.character.rig.root.rotation.y = this.yaw;
    this.character.update(dt, this.speed, this.time);
  }

  private hunterLooking(forward: THREE.Vector3): boolean {
    const fx = forward.x;
    const fz = forward.z;
    const len = Math.hypot(fx, fz);
    if (len < 1e-6) return false;
    const dx = this.position.x - _hunter.x;
    const dz = this.position.z - _hunter.z;
    const dist = Math.hypot(dx, dz);
    if (dist < 0.001) return true;
    return ((dx / dist) * fx + (dz / dist) * fz) / len > 0.18;
  }

  private followPath(dt: number, speed: number): boolean {
    if (this.pathIndex >= this.path.length) return true;
    const target = this.path[this.pathIndex];
    _v.set(target.x - this.position.x, 0, target.z - this.position.z);
    const dist = _v.length();
    if (dist < 0.25) {
      this.pathIndex++;
      if (this.pathIndex >= this.path.length) return true;
      return false;
    }
    _v.divideScalar(dist);
    this.yaw = dampAngle(this.yaw, Math.atan2(_v.x, _v.z), 9, dt);
    const moved = moveCapsule(
      this.position.x,
      this.position.z,
      _v.x * speed * dt,
      _v.z * speed * dt,
      0,
      0.26,
      1.52,
      this.colliders,
    );
    this.position.x = moved.x;
    this.position.z = moved.z;
    this.speed = speed;
    if (moved.hitX || moved.hitZ) {
      this.pathIndex = Math.min(this.path.length, this.pathIndex + 1);
    }
    this.stepAccum += speed * dt;
    if (this.stepAccum > 0.72) {
      this.stepAccum = 0;
      this.onFootstep?.(this.position, 0.9);
    }
    return false;
  }

  private settle(): void {
    this.position.set(this.spot.x, 0, this.spot.z);
    this.yaw = this.spot.yaw;
    this.speed = 0;
    this.state = 'hide';
    this.tension = 0;
    this.pathIndex = this.path.length;
    this.character.setPose(this.spot.pose);
    this.character.rig.root.position.copy(this.position);
    this.character.rig.root.rotation.y = this.yaw;
    this.paintForSpot();
  }

  private bolt(): void {
    const chosen = this.pickEscapeSpot();
    if (!chosen) {
      this.tension = 0;
      return;
    }
    this.spot = chosen;
    this.state = 'flee';
    this.tension = 0;
    this.character.setPose('stand');
    this.path = this.nav.findPath(this.position.x, this.position.z, chosen.x, chosen.z);
    this.pathIndex = 0;
    this.onBolt?.();
    if (this.path.length === 0) this.settle();
  }

  private pickEscapeSpot(): HidingSpot | null {
    let best: HidingSpot | null = null;
    let bestScore = -Infinity;
    for (const raw of ALT_SPOTS) {
      const p = this.resolve(raw.x, raw.z);
      const dHunter = Math.hypot(p.x - _hunter.x, p.z - _hunter.z);
      const dSelf = Math.hypot(p.x - this.position.x, p.z - this.position.z);
      if (dHunter < 5.5 || dSelf < 3.5) continue;
      const score = dSelf * 0.35 + dHunter * 0.65 + Math.random() * 1.5;
      if (score > bestScore) {
        bestScore = score;
        best = { ...raw, ...p };
      }
    }
    return best;
  }

  private paintForSpot(): void {
    const wall = this.sampleSurface('wall');
    const low = this.sampleSurface('low');
    const floor = this.sampleSurface('floor');
    const wallHex = hexOf(wall);
    const lowHex = hexOf(low);
    const floorHex = hexOf(floor);
    const p = this.character.paint;

    p.reset();
    p.setRoughness(0.82);
    p.setMetalness(0);
    p.setOpacity(0.9);
    p.fillBody(wallHex);

    p.setRoughness(0.64);
    p.fillPart('legL', lowHex);
    p.fillPart('legR', lowHex);

    p.setRoughness(0.48);
    p.fillPart('footL', floorHex);
    p.fillPart('footR', floorHex);

    p.setBrushSize(0.08);
    this.mottle('torso', wall, 12);
    this.mottle('head', wall, 4);
    this.mottle('armL', wall, 3);
    this.mottle('armR', wall, 3);
    this.mottle('legL', low, 4);
    this.mottle('legR', low, 4);
    p.setOpacity(0.55);
    p.setBrushSize(0.05);
    p.flush();

    this.paintHex = wallHex;
    this.paintColor.setStyle(wallHex, THREE.SRGBColorSpace);
  }

  private mottle(partName: string, base: THREE.Color, count: number): void {
    const part = PARTS[partName];
    if (!part) return;
    const p = this.character.paint;
    const hsl = { h: 0, s: 0, l: 0 };
    base.getHSL(hsl);
    for (let i = 0; i < count; i++) {
      const c = new THREE.Color().setHSL(
        (hsl.h + (Math.random() - 0.5) * 0.02 + 1) % 1,
        clamp(hsl.s + (Math.random() - 0.5) * 0.08, 0, 1),
        clamp(hsl.l + (Math.random() - 0.5) * 0.1, 0.02, 0.98),
      );
      p.setColor(hexOf(c));
      p.setBrushSize(0.04 + Math.random() * 0.08);
      p.setOpacity(0.12 + Math.random() * 0.18);
      p.stamp(partName, tileUV(part, 0.2 + Math.random() * 0.6, 0.2 + Math.random() * 0.6, _uv, p.atlas), 1);
    }
  }

  private sampleSurface(kind: 'wall' | 'low' | 'floor'): THREE.Color {
    const y = kind === 'floor' ? 0.9 : kind === 'low' ? 0.5 : 1.05;
    const origin = new THREE.Vector3(this.position.x, y, this.position.z);
    if (kind === 'floor') {
      const hit = this.query.firstHit(origin, _dir.set(0, -1, 0), 1.5);
      const c = this.colorOf(hit);
      if (c) return c;
      return new THREE.Color(0x3a3228);
    }

    const back = new THREE.Vector3(-Math.sin(this.spot.yaw), 0, -Math.cos(this.spot.yaw));
    for (const angle of [0, 0.5, -0.5, 1.0, -1.0, 1.55, -1.55]) {
      _dir.copy(back).applyAxisAngle(THREE.Object3D.DEFAULT_UP, angle).normalize();
      const hit = this.query.firstHit(origin, _dir, 3.2);
      const c = this.colorOf(hit);
      if (c) return c;
    }
    return new THREE.Color(kind === 'low' ? 0x2a2620 : 0x33302a);
  }

  private colorOf(hit: THREE.Intersection | null): THREE.Color | null {
    if (!hit) return null;
    const mat = hit.object instanceof THREE.Mesh ? (hit.object.material as THREE.Material) : null;
    const c = mat?.userData?.baseColor as THREE.Color | undefined;
    return c ? c.clone() : null;
  }

  private resolve(x: number, z: number): { x: number; z: number } {
    const cell = this.nav.nearestFree(x, z);
    if (!cell) return { x, z };
    return this.nav.toWorld(cell.c, cell.r);
  }
}
