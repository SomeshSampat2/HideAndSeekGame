import * as THREE from 'three';
import type { Input } from '../core/Input';
import type { WorldQuery } from '../core/Collision';
import { canStand, moveCapsule } from '../core/Collision';
import type { Collider } from '../world/Builder';
import { clamp, damp, dampAngle } from '../core/utils';
import { Character, poseHeight, type PoseName } from './Character';
import { partFromUV } from './PaintSystem';
import { PaintDrips } from './PaintDrips';

export class PlayerController {
  readonly camera: THREE.PerspectiveCamera;
  readonly character: Character;

  position = new THREE.Vector3(0, 0, -3.2);
  velocity = new THREE.Vector3();
  yaw = 0;
  pitch = 0.18;
  cameraDistance = 2.8;
  paintMode = false;
  eyedropper = false;
  speed = 0;

  onFootstep: ((surface: string) => void) | null = null;
  onEyedropper: ((ndcX: number, ndcY: number) => void) | null = null;
  /** Click on the room (not the body) to lift that colour. */
  onSample: ((ndcX: number, ndcY: number) => void) | null = null;
  onStrokeStart: (() => void) | null = null;
  onDrip: (() => void) | null = null;

  private input: Input;
  private query: WorldQuery;
  private colliders: Collider[];
  private canvas: HTMLCanvasElement;
  private pivot = new THREE.Vector3();
  private smoothPivot = new THREE.Vector3();
  private desiredCam = new THREE.Vector3();
  private currentCam = new THREE.Vector3();
  private lookDir = new THREE.Vector3();
  private raycaster = new THREE.Raycaster();
  private ring: THREE.Group;
  private ringMesh: THREE.Mesh;
  private lastHitPart: string | null = null;
  private lastUV = new THREE.Vector2();
  private painting = false;
  private stepAccum = 0;
  private shake = 0;
  private baseFov = 60;
  private paintYaw = 0;
  private paintPitch = 0.24;
  private paintDist = 2.05;
  private orbiting = false;
  private dragMode: 'none' | 'paint' | 'orbit' = 'none';
  private pressX = 0;
  private pressY = 0;
  private pressMoved = false;
  private dripTimer = 0;
  private dripSound = 0;
  private drips = new PaintDrips();
  private _uv = new THREE.Vector2();
  private _ndc = new THREE.Vector2();
  private _normal = new THREE.Vector3();
  private _v = new THREE.Vector3();
  private _right = new THREE.Vector3();
  private _wish = new THREE.Vector3();

  constructor(camera: THREE.PerspectiveCamera, character: Character, input: Input, query: WorldQuery, colliders: Collider[], canvas: HTMLCanvasElement) {
    this.camera = camera;
    this.character = character;
    this.input = input;
    this.query = query;
    this.colliders = colliders;
    this.canvas = canvas;

    const ringGeo = new THREE.RingGeometry(0.86, 1.0, 40);
    this.ringMesh = new THREE.Mesh(
      ringGeo,
      new THREE.MeshBasicMaterial({ color: 0xffffff, transparent: true, opacity: 0.95, side: THREE.DoubleSide, depthTest: false, toneMapped: false }),
    );
    const dot = new THREE.Mesh(
      new THREE.CircleGeometry(0.12, 16),
      new THREE.MeshBasicMaterial({ color: 0xffffff, transparent: true, opacity: 0.9, depthTest: false, toneMapped: false }),
    );
    this.ring = new THREE.Group();
    this.ring.add(this.ringMesh, dot);
    this.ring.visible = false;
    this.ring.renderOrder = 20;
    this.ringMesh.renderOrder = 20;
    dot.renderOrder = 20;
    this.character.rig.root.rotation.y = Math.PI;
  }

  addRingTo(scene: THREE.Scene): void {
    scene.add(this.ring);
  }

  addPaintFxTo(scene: THREE.Scene): void {
    scene.add(this.drips.mesh);
  }

  setPaintFxVisible(v: boolean): void {
    this.drips.mesh.visible = v;
  }

  clearPaintFx(): void {
    this.drips.clear();
    this.dragMode = 'none';
    this.painting = false;
    this.lastHitPart = null;
  }

  resetCamera(): void {
    this.currentCam.set(0, 0, 0);
    this.smoothPivot.set(0, 0, 0);
    this.cameraDistance = 2.8;
    this.shake = 0;
    this.velocity.set(0, 0, 0);
  }

  setRingVisible(v: boolean): void {
    this.ring.visible = v;
  }

  get isPainting(): boolean {
    return this.painting;
  }

  addShake(amount: number): void {
    this.shake = Math.max(this.shake, amount);
  }

  teleport(x: number, z: number, yaw?: number): void {
    this.position.set(x, 0, z);
    this.velocity.set(0, 0, 0);
    if (yaw !== undefined) {
      this.yaw = yaw;
      this.character.rig.root.rotation.y = yaw;
    }
  }

  setPose(name: PoseName): boolean {
    const height = poseHeight(name);
    if (height > this.character.getHeight() + 0.01) {
      if (!canStand(this.position.x, 0, this.position.z, 0.27, height, this.colliders)) return false;
    }
    this.character.setPose(name);
    return true;
  }

  enterPaintMode(): void {
    this.paintMode = true;
    this.paintYaw = this.character.rig.root.rotation.y;
    this.paintPitch = 0.22;
    this.paintDist = 2.1;
    this.velocity.set(0, 0, 0);
    this.ring.visible = false;
    this.dragMode = 'none';
    this.pressMoved = false;
  }

  exitPaintMode(): void {
    this.paintMode = false;
    this.ring.visible = false;
    this.painting = false;
    this.eyedropper = false;
    this.dragMode = 'none';
    this.yaw = this.paintYaw + Math.PI;
    this.pitch = 0.18;
    this.cameraDistance = 2.8;
  }

  update(dt: number): void {
    const input = this.input;
    const height = this.character.getHeight();

    if (!this.paintMode) {
      if (input.pointerLocked) {
        const sens = 0.0022 * input.sensitivity;
        this.yaw += input.mouseDX * sens;
        this.pitch += (input.invertY ? -1 : 1) * input.mouseDY * sens;
        this.pitch = clamp(this.pitch, -0.45, 1.05);
      }

      const forward = this._v.set(Math.sin(this.yaw), 0, -Math.cos(this.yaw));
      const right = this._right.set(Math.cos(this.yaw), 0, Math.sin(this.yaw));
      let wx = 0;
      let wz = 0;
      if (input.isDown('KeyW')) wz += 1;
      if (input.isDown('KeyS')) wz -= 1;
      if (input.isDown('KeyD')) wx += 1;
      if (input.isDown('KeyA')) wx -= 1;
      this._wish.set(0, 0, 0).addScaledVector(forward, wz).addScaledVector(right, wx);
      if (this._wish.lengthSq() > 0) this._wish.normalize();

      const pose = this.character.getPose();
      const maxSpeed = pose === 'stand' ? 2.6 : pose === 'crouch' ? 1.35 : pose === 'sit' ? 0 : pose === 'lie' ? 0.6 : 0.5;
      const target = this._wish.multiplyScalar(maxSpeed);
      this.velocity.x = damp(this.velocity.x, target.x, 12, dt);
      this.velocity.z = damp(this.velocity.z, target.z, 12, dt);
      if (Math.abs(this.velocity.x) < 0.005) this.velocity.x = 0;
      if (Math.abs(this.velocity.z) < 0.005) this.velocity.z = 0;

      const dx = this.velocity.x * dt;
      const dz = this.velocity.z * dt;
      if (dx !== 0 || dz !== 0) {
        const moved = moveCapsule(this.position.x, this.position.z, dx, dz, 0, 0.27, height, this.colliders);
        this.position.x = moved.x;
        this.position.z = moved.z;
        if (moved.hitX) this.velocity.x = 0;
        if (moved.hitZ) this.velocity.z = 0;
      }

      this.speed = Math.hypot(this.velocity.x, this.velocity.z);
      if (this.speed > 0.08) {
        const targetYaw = Math.atan2(this.velocity.x, this.velocity.z);
        this.character.rig.root.rotation.y = dampAngle(this.character.rig.root.rotation.y, targetYaw, 12, dt);
        this.stepAccum += this.speed * dt;
        const stride = pose === 'crouch' ? 0.55 : pose === 'lie' ? 0.45 : 0.85;
        if (this.stepAccum > stride) {
          this.stepAccum = 0;
          this.onFootstep?.(this.surfaceAt(this.position.x, this.position.z));
        }
      }
    } else {
      this.speed = 0;
      this.updatePaintMode(dt);
    }

    this.character.rig.root.position.copy(this.position);
    this.character.update(dt, this.speed, performance.now() * 0.001);
    this.drips.update(dt);

    this.updateCamera(dt, height);
  }

  private surfaceAt(x: number, z: number): string {
    if (z > 2 && Math.abs(x) < 8) return 'marble';
    if (x < -8) return 'marble';
    return 'wood';
  }

  private updatePaintMode(dt: number): void {
    const input = this.input;

    this.character.rig.root.position.copy(this.position);

    const meshes = this.character.getMeshes();
    this.raycaster.setFromCamera(this._ndc.set(input.ndcX, input.ndcY), this.camera);
    const hits = this.raycaster.intersectObjects(meshes, false);
    const el = document.elementFromPoint(input.mouseX, input.mouseY);
    const overCanvas = el === this.canvas;
    const overBody = overCanvas && hits.length > 0;

    if (this.eyedropper) {
      this.ring.visible = false;
      this.painting = false;
      this.lastHitPart = null;
      this.dragMode = 'none';
      if (overCanvas && input.leftPressed) this.onEyedropper?.(input.ndcX, input.ndcY);
      return;
    }

    // A drag means one thing for its whole length: body = paint, empty room = orbit.
    if (input.leftPressed && overCanvas && !input.rightDown && this.dragMode === 'none') {
      this.pressMoved = false;
      if (overBody) {
        this.dragMode = 'paint';
      } else {
        this.dragMode = 'orbit';
        this.pressX = input.mouseX;
        this.pressY = input.mouseY;
      }
    }

    if (this.dragMode === 'orbit' && input.leftDown) {
      if (Math.abs(input.mouseX - this.pressX) + Math.abs(input.mouseY - this.pressY) > 5) this.pressMoved = true;
    }

    const orbiting = input.rightDown || (input.leftDown && this.dragMode === 'orbit');
    this.orbiting = orbiting;
    if (orbiting) {
      this.paintYaw -= input.mouseDX * 0.004;
      this.paintPitch += input.mouseDY * 0.003;
      this.paintPitch = clamp(this.paintPitch, -1.15, 1.35);
    }
    if (input.wheel !== 0) {
      this.paintDist = clamp(this.paintDist + input.wheel * 0.002, 0.8, 4.0);
    }

    const painting = this.dragMode === 'paint' && !input.rightDown && overBody;

    if (!overBody) {
      this.ring.visible = false;
    } else {
      const hit = hits[0];
      const uv = hit.uv ? this._uv.copy(hit.uv) : this._uv.set(0.5, 0.5);
      const part = (hit.object.userData.partName as string) || partFromUV(uv.x, uv.y);
      this._normal.copy(hit.face?.normal ?? new THREE.Vector3(0, 0, 1)).transformDirection(hit.object.matrixWorld);

      this.ring.visible = true;
      this.ring.position.copy(hit.point).addScaledVector(this._normal, 0.006);
      this.ring.quaternion.setFromUnitVectors(new THREE.Vector3(0, 0, 1), this._normal);
      const r = this.character.paint.brushSize;
      this.ring.scale.setScalar(r);
      const col = this.character.paint.brushColor;
      (this.ringMesh.material as THREE.MeshBasicMaterial).color.copy(col);
      (this.ring.children[1] as THREE.Mesh).material = this.ringMesh.material;

      if (painting) {
        if (!this.painting || this.lastHitPart !== part) {
          this.character.paint.stamp(part, uv, 0.85);
          this.painting = true;
          this.lastHitPart = part;
          this.onStrokeStart?.();
          this.drips.spawn(hit.point, this._normal, this.character.paint.brushColor, 3);
          this.dripTimer = 0;
        } else {
          this.character.paint.stroke(part, this.lastUV, uv, 1.0);
          this.dripTimer += dt;
          if (this.dripTimer > 0.045) {
            this.dripTimer = 0;
            this.drips.spawn(hit.point, this._normal, this.character.paint.brushColor, 2);
          }
        }
        this.lastUV.copy(uv);

        this.dripSound += dt;
        if (this.dripSound > 0.22) {
          this.dripSound = 0;
          this.onDrip?.();
        }
      }
    }

    if (!painting) {
      this.painting = false;
      this.lastHitPart = null;
    }

    // Release. Also catches a click that went down and up between two frames.
    if (!input.leftDown && this.dragMode !== 'none') {
      if (this.dragMode === 'orbit' && !this.pressMoved && overCanvas) {
        this.onSample?.(input.ndcX, input.ndcY);
      }
      this.dragMode = 'none';
      this.painting = false;
      this.lastHitPart = null;
    }
  }

  private updateCamera(dt: number, height: number): void {
    const input = this.input;
    if (this.paintMode) {
      const targetY = height * 0.62;
      this.pivot.set(this.position.x, targetY, this.position.z);
      const dir = this.lookDir.set(
        Math.sin(this.paintYaw) * Math.cos(this.paintPitch),
        -Math.sin(this.paintPitch),
        -Math.cos(this.paintYaw) * Math.cos(this.paintPitch),
      );
      this.desiredCam.copy(this.pivot).addScaledVector(dir, -this.paintDist);
      const hit = this.query.firstHit(this.pivot, this._v.copy(this.desiredCam).sub(this.pivot).normalize(), this.paintDist + 0.2);
      let dist = this.paintDist;
      if (hit) dist = Math.max(0.9, hit.distance - 0.18);
      this.desiredCam.copy(this.pivot).addScaledVector(dir, -dist);
      this.currentCam.lerp(this.desiredCam, 1 - Math.exp(-14 * dt));
      this.camera.position.copy(this.currentCam);
      this.camera.lookAt(this.pivot);
      this.camera.fov = damp(this.camera.fov, 44, 8, dt);
      this.camera.updateProjectionMatrix();
      this.applyShake(dt);
      return;
    }

    const targetY = height * 0.66;
    this.pivot.set(this.position.x, targetY, this.position.z);
    if (this.smoothPivot.lengthSq() === 0) this.smoothPivot.copy(this.pivot);
    this.smoothPivot.x = damp(this.smoothPivot.x, this.pivot.x, 18, dt);
    this.smoothPivot.y = damp(this.smoothPivot.y, this.pivot.y, 12, dt);
    this.smoothPivot.z = damp(this.smoothPivot.z, this.pivot.z, 18, dt);

    if (input.wheel !== 0) this.cameraDistance = clamp(this.cameraDistance + input.wheel * 0.0025, 1.6, 4.8);

    const dir = this.lookDir.set(
      Math.sin(this.yaw) * Math.cos(this.pitch),
      -Math.sin(this.pitch),
      -Math.cos(this.yaw) * Math.cos(this.pitch),
    );
    this.desiredCam.copy(this.smoothPivot).addScaledVector(dir, -this.cameraDistance);
    const toCam = this._v.copy(this.desiredCam).sub(this.smoothPivot);
    const len = toCam.length();
    toCam.normalize();
    const hit = this.query.firstHit(this.smoothPivot, toCam, len + 0.2);
    let dist = this.cameraDistance;
    if (hit) dist = Math.max(0.8, hit.distance - 0.22);
    this.desiredCam.copy(this.smoothPivot).addScaledVector(dir, -dist);

    if (this.currentCam.lengthSq() === 0) this.currentCam.copy(this.desiredCam);
    this.currentCam.x = damp(this.currentCam.x, this.desiredCam.x, 20, dt);
    this.currentCam.y = damp(this.currentCam.y, this.desiredCam.y, 20, dt);
    this.currentCam.z = damp(this.currentCam.z, this.desiredCam.z, 20, dt);
    this.camera.position.copy(this.currentCam);
    this.camera.lookAt(this.smoothPivot);
    this.camera.fov = damp(this.camera.fov, this.baseFov, 8, dt);
    this.camera.updateProjectionMatrix();
    this.applyShake(dt);
  }

  private applyShake(dt: number): void {
    if (this.shake <= 0.0001) return;
    const s = this.shake;
    this.camera.position.x += (Math.random() - 0.5) * s;
    this.camera.position.y += (Math.random() - 0.5) * s;
    this.camera.position.z += (Math.random() - 0.5) * s;
    this.shake = damp(this.shake, 0, 14, dt);
  }
}
