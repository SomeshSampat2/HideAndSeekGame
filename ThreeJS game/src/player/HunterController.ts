import * as THREE from 'three';
import type { Input } from '../core/Input';
import type { WorldQuery } from '../core/Collision';
import { moveCapsule } from '../core/Collision';
import type { Collider } from '../world/Builder';
import type { Seeker } from '../ai/Seeker';
import type { Hider } from '../ai/Hider';
import { clamp, damp } from '../core/utils';

export interface HunterShot {
  hit: Hider | null;
  point: THREE.Vector3;
  dir: THREE.Vector3;
  distance: number;
}

export class HunterController {
  readonly camera: THREE.PerspectiveCamera;
  readonly seeker: Seeker;
  readonly position = new THREE.Vector3();
  readonly velocity = new THREE.Vector3();
  readonly eye = new THREE.Vector3();
  readonly forward = new THREE.Vector3();

  yaw = 0;
  pitch = 0.1;
  speed = 0;
  aiming = false;
  canFire = false;
  ammo = 6;
  readonly maxAmmo = 6;
  reloading = false;
  reloadTimer = 0;
  noise = 0;

  onFootstep: ((surface: string) => void) | null = null;
  onShot: ((shot: HunterShot) => void) | null = null;
  onReload: (() => void) | null = null;
  onReloaded: (() => void) | null = null;
  onEmpty: (() => void) | null = null;
  onBump: ((hider: Hider) => void) | null = null;

  private input: Input;
  private query: WorldQuery;
  private colliders: Collider[];
  private raycaster = new THREE.Raycaster();
  private moveColliders: Collider[] = [];
  private pivot = new THREE.Vector3();
  private smoothPivot = new THREE.Vector3();
  private desiredCam = new THREE.Vector3();
  private currentCam = new THREE.Vector3();
  private dir = new THREE.Vector3();
  private right = new THREE.Vector3();
  private wish = new THREE.Vector3();
  private _v = new THREE.Vector3();
  private _v2 = new THREE.Vector3();
  private cooldown = 0;
  private stepAccum = 0;
  private shake = 0;
  private wasLocked = false;
  private lockGrace = 0;
  private baseFov = 60;
  private cameraDistance = 3.4;

  constructor(camera: THREE.PerspectiveCamera, seeker: Seeker, input: Input, query: WorldQuery, colliders: Collider[]) {
    this.camera = camera;
    this.seeker = seeker;
    this.input = input;
    this.query = query;
    this.colliders = colliders;
  }

  spawn(pos: THREE.Vector3, yaw = 0): void {
    this.position.copy(pos);
    this.velocity.set(0, 0, 0);
    this.yaw = yaw;
    this.pitch = 0.1;
    this.speed = 0;
    this.noise = 0;
    this.aiming = false;
    this.canFire = false;
    this.ammo = this.maxAmmo;
    this.reloading = false;
    this.reloadTimer = 0;
    this.cooldown = 0;
    this.stepAccum = 0;
    this.shake = 0;
    this.wasLocked = this.input.pointerLocked;
    this.lockGrace = 0;
    this.seeker.possess(this._v.set(pos.x, 0, pos.z), Math.PI - yaw);
    this.updateCamera(0.016, true);
  }

  update(dt: number, hiders: Hider[]): void {
    const input = this.input;

    if (input.pointerLocked && !this.wasLocked) this.lockGrace = 0.25;
    this.wasLocked = input.pointerLocked;
    this.lockGrace = Math.max(0, this.lockGrace - dt);

    if (input.pointerLocked) {
      const sens = 0.0022 * input.sensitivity;
      this.yaw += input.mouseDX * sens;
      this.pitch += (input.invertY ? -1 : 1) * input.mouseDY * sens;
      this.pitch = clamp(this.pitch, -0.55, 0.95);
    }

    this.aiming = input.rightDown;
    this.cooldown = Math.max(0, this.cooldown - dt);

    if (this.reloading) {
      this.reloadTimer -= dt;
      if (this.reloadTimer <= 0) {
        this.reloading = false;
        this.ammo = this.maxAmmo;
        this.onReloaded?.();
      }
    }

    const sprint = input.isDown('ShiftLeft') || input.isDown('ShiftRight');
    const maxSpeed = this.aiming ? 1.35 : sprint ? 3.75 : 2.7;
    const forward = this._v.set(Math.sin(this.yaw), 0, -Math.cos(this.yaw));
    const right = this.right.set(Math.cos(this.yaw), 0, Math.sin(this.yaw));
    let wx = 0;
    let wz = 0;
    if (input.isDown('KeyW')) wz += 1;
    if (input.isDown('KeyS')) wz -= 1;
    if (input.isDown('KeyD')) wx += 1;
    if (input.isDown('KeyA')) wx -= 1;
    this.wish.set(0, 0, 0).addScaledVector(forward, wz).addScaledVector(right, wx);
    if (this.wish.lengthSq() > 0) this.wish.normalize();

    this.velocity.x = damp(this.velocity.x, this.wish.x * maxSpeed, 13, dt);
    this.velocity.z = damp(this.velocity.z, this.wish.z * maxSpeed, 13, dt);
    if (Math.abs(this.velocity.x) < 0.005) this.velocity.x = 0;
    if (Math.abs(this.velocity.z) < 0.005) this.velocity.z = 0;

    const dx = this.velocity.x * dt;
    const dz = this.velocity.z * dt;
    if (dx !== 0 || dz !== 0) {
      this.buildColliders(hiders);
      const moved = moveCapsule(this.position.x, this.position.z, dx, dz, 0, 0.3, 1.58, this.moveColliders);
      this.position.x = moved.x;
      this.position.z = moved.z;
      if (moved.hitX) this.velocity.x = 0;
      if (moved.hitZ) this.velocity.z = 0;
    }

    this.speed = Math.hypot(this.velocity.x, this.velocity.z);
    this.noise = clamp(this.speed / 3.75, 0, 1);

    if (this.speed > 0.08) {
      this.stepAccum += this.speed * dt;
      const stride = sprint ? 1.05 : 0.9;
      if (this.stepAccum > stride) {
        this.stepAccum = 0;
        this.onFootstep?.(this.surfaceAt(this.position.x, this.position.z));
      }
    }

    for (const hider of hiders) {
      if (!hider.alive) continue;
      const d = Math.hypot(hider.position.x - this.position.x, hider.position.z - this.position.z);
      if (d < 0.62) {
        hider.startle();
        this.onBump?.(hider);
      }
    }

    this.eye.set(this.position.x, 1.55, this.position.z);
    this.forward.set(Math.sin(this.yaw) * Math.cos(this.pitch), -Math.sin(this.pitch), -Math.cos(this.yaw) * Math.cos(this.pitch));

    this.seeker.position.copy(this.position);
    this.seeker.yaw = Math.PI - this.yaw;
    this.seeker.setAim(this.aiming, this.pitch);
    this.seeker.setReloading(this.reloading);
    this.seeker.rig.root.position.copy(this.position);
    this.seeker.rig.root.rotation.y = this.seeker.yaw;

    if (this.canFire && input.pointerLocked && input.leftPressed && this.lockGrace <= 0) this.tryFire(hiders);

    this.seeker.updateVisualOnly(dt, this.speed);
    this.updateCamera(dt);
  }

  reload(): void {
    if (this.reloading || this.ammo >= this.maxAmmo) return;
    this.reloading = true;
    this.reloadTimer = 1.35;
    this.onReload?.();
  }

  fireNow(hiders: Hider[]): void {
    this.cooldown = 0;
    this.reloading = false;
    this.ammo = Math.max(1, this.ammo);
    this.tryFire(hiders, true);
  }

  aimAt(target: THREE.Vector3): void {
    this.shake = 0;
    for (let i = 0; i < 6; i++) {
      this.snapCamera();
      this._v2.copy(target).sub(this.camera.position);
      const len = this._v2.length();
      if (len < 0.01) return;
      this.yaw = Math.atan2(this._v2.x, -this._v2.z);
      this.pitch = clamp(-Math.asin(clamp(this._v2.y / len, -1, 1)), -0.55, 0.95);
    }
    this.snapCamera();
    this.eye.set(this.position.x, 1.55, this.position.z);
    this.forward.set(Math.sin(this.yaw) * Math.cos(this.pitch), -Math.sin(this.pitch), -Math.cos(this.yaw) * Math.cos(this.pitch));
    this.seeker.position.copy(this.position);
    this.seeker.yaw = Math.PI - this.yaw;
    this.seeker.setAim(this.aiming, this.pitch);
    this.seeker.setReloading(this.reloading);
    this.seeker.updateVisualOnly(0.016, 0);
  }

  private tryFire(hiders: Hider[], force = false): void {
    if (!force && (!this.canFire || this.reloading || this.cooldown > 0)) return;
    if (this.ammo <= 0) {
      if (!force) this.onEmpty?.();
      return;
    }

    this.ammo--;
    this.cooldown = 0.45;
    this.shake = 0.045;

    const spread = force ? 0 : this.aiming ? 0.0022 : 0.007;
    this.dir
      .set(
        Math.sin(this.yaw) * Math.cos(this.pitch),
        -Math.sin(this.pitch),
        -Math.cos(this.yaw) * Math.cos(this.pitch),
      )
      .normalize();
    this.dir.x += (Math.random() - 0.5) * spread;
    this.dir.y += (Math.random() - 0.5) * spread;
    this.dir.z += (Math.random() - 0.5) * spread;
    this.dir.normalize();
    this.pitch = clamp(this.pitch - (0.012 + Math.random() * 0.008), -0.55, 0.95);

    const origin = this.camera.position;
    let hitHider: Hider | null = null;
    let hitPoint: THREE.Vector3 | null = null;
    let hitDistance = Infinity;

    this.raycaster.set(origin, this.dir);
    this.raycaster.near = 0.05;
    this.raycaster.far = 45;
    for (const hider of hiders) {
      const meshes = hider.getMeshes();
      if (!meshes.length) continue;
      const hits = this.raycaster.intersectObjects(meshes, false);
      if (!hits.length) continue;
      const hit = hits[0];
      if (hit.distance >= hitDistance) continue;
      // Check the shot from the hunter's own shoulder, not from the camera behind him.
      this._v2.copy(hit.point).sub(this.eye);
      const shotLength = this._v2.length();
      if (shotLength > 0.01 && this.query.firstHit(this.eye, this._v2.divideScalar(shotLength), shotLength - 0.05)) continue;
      hitHider = hider;
      hitPoint = hit.point.clone();
      hitDistance = hit.distance;
    }

    let endpoint: THREE.Vector3;
    if (hitHider && hitPoint) {
      endpoint = hitPoint;
    } else {
      const wall = this.query.firstHit(origin, this.dir, 35);
      endpoint = wall ? wall.point.clone() : origin.clone().addScaledVector(this.dir, 30);
    }

    this.seeker.kick(0.055);
    this.seeker.shotVisual(endpoint);
    this.onShot?.({
      hit: hitHider,
      point: endpoint,
      dir: this.dir.clone(),
      distance: hitHider ? hitDistance : 0,
    });

    if (this.ammo <= 0 && this.canFire) this.reload();
  }

  private buildColliders(hiders: Hider[]): void {
    this.moveColliders.length = 0;
    for (const c of this.colliders) this.moveColliders.push(c);
    for (const hider of hiders) {
      const c = hider.getCollider();
      if (c) this.moveColliders.push(c);
    }
  }

  private snapCamera(): void {
    this.updateCamera(0.016, true);
  }

  private updateCamera(dt: number, snap = false): void {
    this.right.set(Math.cos(this.yaw), 0, Math.sin(this.yaw));
    const shoulder = this.aiming ? 0.45 : 0.42;
    const baseY = this.aiming ? 1.44 : 1.46;
    const shoulderHit = this.query.firstHit(
      this._v.set(this.position.x, baseY, this.position.z),
      this.right,
      shoulder + 0.25,
    );
    const offset = shoulderHit ? Math.max(0, shoulderHit.distance - 0.18) : shoulder;
    this.pivot.set(this.position.x, baseY, this.position.z).addScaledVector(this.right, offset);

    if (snap || this.smoothPivot.lengthSq() === 0) {
      this.smoothPivot.copy(this.pivot);
    } else {
      this.smoothPivot.x = damp(this.smoothPivot.x, this.pivot.x, 20, dt);
      this.smoothPivot.y = damp(this.smoothPivot.y, this.pivot.y, 14, dt);
      this.smoothPivot.z = damp(this.smoothPivot.z, this.pivot.z, 20, dt);
    }

    const dist = this.aiming ? 1.7 : this.cameraDistance;
    this.dir
      .set(
        Math.sin(this.yaw) * Math.cos(this.pitch),
        -Math.sin(this.pitch),
        -Math.cos(this.yaw) * Math.cos(this.pitch),
      )
      .normalize();
    this.desiredCam.copy(this.smoothPivot).addScaledVector(this.dir, -dist);

    const toCam = this._v.copy(this.desiredCam).sub(this.smoothPivot);
    const len = toCam.length();
    toCam.normalize();
    const hit = this.query.firstHit(this.smoothPivot, toCam, len + 0.2);
    let pulled = dist;
    if (hit) pulled = Math.max(0.55, hit.distance - 0.18);
    this.desiredCam.copy(this.smoothPivot).addScaledVector(this.dir, -pulled);

    if (snap || this.currentCam.lengthSq() === 0) {
      this.currentCam.copy(this.desiredCam);
    } else {
      this.currentCam.x = damp(this.currentCam.x, this.desiredCam.x, 24, dt);
      this.currentCam.y = damp(this.currentCam.y, this.desiredCam.y, 24, dt);
      this.currentCam.z = damp(this.currentCam.z, this.desiredCam.z, 24, dt);
    }

    this.camera.position.copy(this.currentCam);
    this.camera.lookAt(this._v2.copy(this.currentCam).addScaledVector(this.dir, 10));

    const fov = this.aiming ? 48 : this.speed > 3 ? 66 : this.baseFov;
    this.camera.fov = damp(this.camera.fov, fov, 8, dt);
    this.camera.updateProjectionMatrix();

    if (this.shake > 0.0001) {
      this.camera.position.x += (Math.random() - 0.5) * this.shake;
      this.camera.position.y += (Math.random() - 0.5) * this.shake;
      this.camera.position.z += (Math.random() - 0.5) * this.shake;
      this.shake = damp(this.shake, 0, 16, dt);
    }
    this.camera.updateMatrixWorld();
  }

  private surfaceAt(x: number, z: number): string {
    if (z > 2 && Math.abs(x) < 8) return 'marble';
    if (x < -8) return 'marble';
    return 'wood';
  }
}
