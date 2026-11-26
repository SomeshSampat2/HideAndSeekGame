import * as THREE from 'three';
import { createRig, Animator, type Rig } from '../player/Character';
import type { Character } from '../player/Character';
import type { PaintSystem } from '../player/PaintSystem';
import { Camouflage } from './Camouflage';
import type { NavGrid } from '../core/NavGrid';
import type { WorldQuery } from '../core/Collision';
import { moveCapsule } from '../core/Collision';
import type { Collider } from '../world/Builder';
import { createWeaveNormal } from '../world/Textures';
import { clamp, damp, dampAngle, lerp, makeCanvas, TAU } from '../core/utils';

export type SeekerState = 'patrol' | 'investigate' | 'chase' | 'aim' | 'return';

/** `curator` is the NPC in the tailcoat. `player` is the hunter the player controls. */
export type SeekerForm = 'curator' | 'player';

const DOWN = new THREE.Vector3(0, -1, 0);
const ARM_UPPER = 0.25;
const ARM_LOWER = 0.37;
const CARRY_PITCH_OFFSET = 0.3;
const CARRY_YAW = -0.45;
const GUN_REST = new THREE.Vector3(-0.22, 1.3, 0.26);

const _grip = new THREE.Vector3();
const _fore = new THREE.Vector3();
const _sPos = new THREE.Vector3();
const _d = new THREE.Vector3();
const _pole = new THREE.Vector3();
const _upper = new THREE.Vector3();
const _lower = new THREE.Vector3();
const _elbow = new THREE.Vector3();
const _qBody = new THREE.Quaternion();
const _qChest = new THREE.Quaternion();
const _qChestWorld = new THREE.Quaternion();
const _qInv = new THREE.Quaternion();
const _qShoulder = new THREE.Quaternion();
const _poleR = new THREE.Vector3(-0.8, -0.6, -0.15);
const _poleL = new THREE.Vector3(0.7, -0.7, 0.1);

export class Seeker {
  readonly root: THREE.Group;
  readonly rig: Rig;
  readonly animator: Animator;
  position = new THREE.Vector3(0, 0, 7);
  yaw = Math.PI;
  active = false;
  state: SeekerState = 'patrol';
  suspicion = 0;
  danger = 0;
  distanceToPlayer = 99;
  lastCamo = 0;
  form: SeekerForm = 'curator';
  aiming = false;
  aimPitch = 0;
  reloading = false;

  onFootstep: ((distance: number) => void) | null = null;
  onAlert: (() => void) | null = null;
  onShot: ((from: THREE.Vector3, to: THREE.Vector3, hit: boolean) => void) | null = null;
  onCaught: (() => void) | null = null;

  private scene: THREE.Scene;
  private nav: NavGrid;
  private colliders: Collider[];
  private query: WorldQuery;
  private waypoints: THREE.Vector3[];
  private waypointIndex = 1;
  private path: { x: number; z: number }[] = [];
  private pathIndex = 0;
  private lastKnown = new THREE.Vector3();
  private lastSeen = -99;
  private time = 0;
  private grace = 0;
  private speed = 0;
  private waitTimer = 0;
  private scanBase = 0;
  private aimTimer = 0;
  private repathTimer = 0;
  private camoTimer = 0;
  private stepAccum = 0;
  private shotCooldown = 0;
  private flashTimer = 0;
  private tracerTimer = 0;
  private visibleNow = false;
  private lastExposure = 0;
  private camo = new Camouflage();
  private lantern: THREE.Group;
  private gun: THREE.Group;
  private gunPivot: THREE.Group;
  private bodyMaterials: THREE.Material[];
  private playerMaterials: THREE.Material[];
  private dress: THREE.Object3D[] = [];
  private shadow: THREE.Mesh;
  private aimWeight = 0;
  private reloadWeight = 0;
  private gunKick = 0;
  private gunRaise = 0;
  private muzzleFlash: THREE.Mesh;
  private muzzleLight: THREE.PointLight;
  private spot: THREE.SpotLight;
  private spotTarget: THREE.Object3D;
  private tracer: THREE.Line;
  private tracerGeo: THREE.BufferGeometry;
  private eye = new THREE.Vector3();
  private forward = new THREE.Vector3();
  private toPlayer = new THREE.Vector3();
  private _v = new THREE.Vector3();
  private _v2 = new THREE.Vector3();
  private _target = new THREE.Vector3();

  constructor(scene: THREE.Scene, nav: NavGrid, colliders: Collider[], query: WorldQuery, waypoints: THREE.Vector3[]) {
    this.scene = scene;
    this.nav = nav;
    this.colliders = colliders;
    this.query = query;
    this.waypoints = waypoints;

    const porcelain = new THREE.MeshPhysicalMaterial({ color: 0xe6e0d2, roughness: 0.34, clearcoat: 0.25, clearcoatRoughness: 0.45, envMapIntensity: 0.7 });
    const coat = new THREE.MeshStandardMaterial({ color: 0x15171b, roughness: 0.78, envMapIntensity: 0.45 });
    const trousers = new THREE.MeshStandardMaterial({ color: 0x101114, roughness: 0.85, envMapIntensity: 0.35 });
    const boots = new THREE.MeshStandardMaterial({ color: 0x0a0a0c, roughness: 0.5, metalness: 0.1, envMapIntensity: 0.5 });
    const velvet = new THREE.MeshPhysicalMaterial({ color: 0x1e3a2a, roughness: 0.65, sheen: 0.5, sheenColor: new THREE.Color(0x7fbf94), envMapIntensity: 0.5 });
    const brass = new THREE.MeshStandardMaterial({ color: 0xb08a3e, metalness: 1, roughness: 0.28, envMapIntensity: 1.2 });
    const wood = new THREE.MeshStandardMaterial({ color: 0x5a3420, roughness: 0.5, envMapIntensity: 0.5 });
    const iron = new THREE.MeshStandardMaterial({ color: 0x1c1c1f, metalness: 0.9, roughness: 0.35, envMapIntensity: 0.8 });
    const glassMat = new THREE.MeshPhysicalMaterial({ color: 0xffd9a0, transparent: true, opacity: 0.22, roughness: 0.1, metalness: 0, envMapIntensity: 1.2, side: THREE.DoubleSide });
    const glow = new THREE.MeshBasicMaterial({ color: new THREE.Color(0xffb45c).multiplyScalar(3.4), toneMapped: false });
    // The player-controlled hunter is the same blank figure as the hider, not the Curator.
    const cloth = new THREE.MeshPhysicalMaterial({
      color: 0xe6e2d8,
      roughness: 0.55,
      metalness: 0,
      normalMap: createWeaveNormal(),
      normalScale: new THREE.Vector2(0.16, 0.16),
      clearcoat: 0.12,
      clearcoatRoughness: 0.55,
      envMapIntensity: 0.55,
    });

    this.rig = createRig({
      materialFor: (part) => {
        if (part === 'head' || part === 'handL' || part === 'handR') return porcelain;
        if (part === 'legL' || part === 'legR') return trousers;
        if (part === 'footL' || part === 'footR') return boots;
        return coat;
      },
      scale: 0.98,
    });
    this.animator = new Animator(this.rig);
    this.root = this.rig.root;
    this.root.visible = false;
    this.scene.add(this.root);
    this.bodyMaterials = Array.isArray(this.rig.body.material)
      ? (this.rig.body.material as THREE.Material[]).slice()
      : [this.rig.body.material as THREE.Material];
    this.playerMaterials = [cloth, cloth, cloth, cloth];

    // blob shadow so the hunter reads as grounded like the hider
    const shadowCanvas = makeCanvas(128, 128);
    const sctx = shadowCanvas.getContext('2d')!;
    const sg = sctx.createRadialGradient(64, 64, 4, 64, 64, 62);
    sg.addColorStop(0, 'rgba(0,0,0,0.62)');
    sg.addColorStop(0.45, 'rgba(0,0,0,0.32)');
    sg.addColorStop(1, 'rgba(0,0,0,0)');
    sctx.fillStyle = sg;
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
    this.shadow.visible = false;
    this.root.add(this.shadow);

    // top hat
    const hat = new THREE.Group();
    const brim = new THREE.Mesh(new THREE.CylinderGeometry(0.29, 0.29, 0.018, 28), coat);
    brim.position.y = 0.3;
    const crown = new THREE.Mesh(new THREE.CylinderGeometry(0.165, 0.18, 0.28, 24), coat);
    crown.position.y = 0.445;
    const band = new THREE.Mesh(new THREE.CylinderGeometry(0.183, 0.183, 0.05, 24), velvet);
    band.position.y = 0.34;
    hat.add(brim, crown, band);
    hat.children.forEach((c) => {
      c.castShadow = true;
    });
    this.rig.headPivot.add(hat);
    this.dress.push(hat);

    // tailcoat skirt and tails
    const skirt = new THREE.Mesh(new THREE.CylinderGeometry(0.24, 0.34, 0.62, 20, 1, true), coat);
    skirt.position.y = -0.18;
    skirt.castShadow = true;
    this.rig.hipsPivot.add(skirt);
    this.dress.push(skirt);
    for (const s of [-1, 1]) {
      const tail = new THREE.Mesh(new THREE.BoxGeometry(0.15, 0.55, 0.035), coat);
      tail.position.set(s * 0.13, -0.38, -0.2);
      tail.rotation.z = s * 0.05;
      tail.castShadow = true;
      this.rig.hipsPivot.add(tail);
      this.dress.push(tail);
    }

    // shirt, vest, bow tie, carnation
    const shirt = new THREE.Mesh(new THREE.BoxGeometry(0.15, 0.32, 0.02), porcelain);
    shirt.position.set(0, 0.17, 0.197);
    this.rig.joints.chest.add(shirt);
    this.dress.push(shirt);
    for (const s of [-1, 1]) {
      const vest = new THREE.Mesh(new THREE.BoxGeometry(0.13, 0.38, 0.02), velvet);
      vest.position.set(s * 0.115, 0.15, 0.188);
      vest.rotation.z = s * 0.12;
      this.rig.joints.chest.add(vest);
      this.dress.push(vest);
    }
    const bow = new THREE.Mesh(new THREE.BoxGeometry(0.1, 0.04, 0.02), coat);
    bow.position.set(0, 0.35, 0.205);
    this.rig.joints.chest.add(bow);
    this.dress.push(bow);
    const flower = new THREE.Mesh(new THREE.SphereGeometry(0.022, 8, 6), new THREE.MeshStandardMaterial({ color: 0x8c1f24, roughness: 0.6 }));
    flower.position.set(0.13, 0.28, 0.205);
    this.rig.joints.chest.add(flower);
    this.dress.push(flower);

    // lantern in the left hand
    this.lantern = new THREE.Group();
    this.lantern.position.set(0, -0.3, 0.02);
    const handle = new THREE.Mesh(new THREE.TorusGeometry(0.075, 0.01, 6, 16, Math.PI), brass);
    handle.position.y = 0.02;
    this.lantern.add(handle);
    const cage = new THREE.Mesh(new THREE.CylinderGeometry(0.07, 0.08, 0.17, 12, 1, true), brass);
    cage.position.y = -0.12;
    this.lantern.add(cage);
    const glass = new THREE.Mesh(new THREE.CylinderGeometry(0.062, 0.07, 0.15, 12, 1, true), glassMat);
    glass.position.y = -0.12;
    this.lantern.add(glass);
    const core = new THREE.Mesh(new THREE.SphereGeometry(0.042, 12, 8), glow);
    core.position.y = -0.12;
    this.lantern.add(core);
    const top = new THREE.Mesh(new THREE.ConeGeometry(0.09, 0.07, 12), brass);
    top.position.y = -0.02;
    this.lantern.add(top);
    const bottom = new THREE.Mesh(new THREE.CylinderGeometry(0.085, 0.085, 0.02, 12), brass);
    bottom.position.y = -0.21;
    this.lantern.add(bottom);
    this.rig.joints.elbowL.add(this.lantern);
    this.dress.push(this.lantern);

    // rifle. In curator form it sits in the elbow; in player form the gun pivot drives it.
    this.gun = new THREE.Group();
    const stock = new THREE.Mesh(new THREE.BoxGeometry(0.075, 0.11, 0.32), wood);
    stock.position.set(0, 0, -0.12);
    this.gun.add(stock);
    const receiver = new THREE.Mesh(new THREE.BoxGeometry(0.085, 0.095, 0.2), iron);
    receiver.position.set(0, 0.01, 0.06);
    this.gun.add(receiver);
    const barrel = new THREE.Mesh(new THREE.CylinderGeometry(0.02, 0.022, 0.58, 10), iron);
    barrel.rotation.x = Math.PI / 2;
    barrel.position.set(0, 0.02, 0.4);
    this.gun.add(barrel);
    const scope = new THREE.Mesh(new THREE.CylinderGeometry(0.028, 0.028, 0.18, 12), brass);
    scope.rotation.x = Math.PI / 2;
    scope.position.set(0, 0.085, 0.1);
    this.gun.add(scope);
    for (let i = 0; i < 5; i++) {
      const splat = new THREE.Mesh(
        new THREE.SphereGeometry(0.018 + Math.random() * 0.014, 6, 4),
        new THREE.MeshStandardMaterial({ color: [0xc23a3a, 0x2f7a4a, 0x2f5fa8, 0xd9c04a, 0x8a4aa8][i], roughness: 0.7 }),
      );
      splat.position.set((Math.random() - 0.5) * 0.06, 0.06 + Math.random() * 0.03, -0.2 + Math.random() * 0.3);
      splat.scale.z = 0.4;
      this.gun.add(splat);
    }
    this.gun.traverse((o) => {
      if (o instanceof THREE.Mesh) o.castShadow = true;
    });
    this.rig.joints.elbowR.add(this.gun);
    this.gun.position.set(0, -0.3, 0);
    this.gun.rotation.x = Math.PI / 2;

    // player-form rifle mount, aimed straight down the camera axis
    this.gunPivot = new THREE.Group();
    this.gunPivot.name = 'gunPivot';
    this.gunPivot.position.copy(GUN_REST);
    this.gunPivot.rotation.set(CARRY_PITCH_OFFSET, CARRY_YAW, 0);
    this.rig.bodyRoot.add(this.gunPivot);

    this.muzzleFlash = new THREE.Mesh(new THREE.ConeGeometry(0.05, 0.18, 8), new THREE.MeshBasicMaterial({ color: new THREE.Color(0xffc060).multiplyScalar(5), toneMapped: false }));
    this.muzzleFlash.rotation.x = Math.PI / 2;
    this.muzzleFlash.position.set(0, 0.02, 0.74);
    this.muzzleFlash.visible = false;
    this.gun.add(this.muzzleFlash);
    this.muzzleLight = new THREE.PointLight(0xffc060, 0, 7, 2);
    this.muzzleLight.position.set(0, 0.02, 0.74);
    this.gun.add(this.muzzleLight);

    // lantern spotlight
    this.spot = new THREE.SpotLight(0xffd9a0, 55, 15, 0.52, 0.6, 1.5);
    this.spot.castShadow = false;
    this.spotTarget = new THREE.Object3D();
    this.scene.add(this.spot, this.spotTarget);
    this.spot.target = this.spotTarget;
    this.spot.visible = false;

    // tracer
    this.tracerGeo = new THREE.BufferGeometry().setFromPoints([new THREE.Vector3(), new THREE.Vector3()]);
    this.tracer = new THREE.Line(
      this.tracerGeo,
      new THREE.LineBasicMaterial({ color: 0xffd9a0, transparent: true, opacity: 0.85, blending: THREE.AdditiveBlending }),
    );
    this.tracer.visible = false;
    this.scene.add(this.tracer);
  }

  /**
   * Swap between the NPC Curator and the player-controlled hunter. The player form is the
   * same blank body as the hider: no coat, no hat, no lantern, rifle carried in both hands.
   */
  setForm(form: SeekerForm): void {
    if (this.form === form) return;
    this.form = form;
    const player = form === 'player';

    for (const part of this.dress) part.visible = !player;
    this.rig.body.material = player ? this.playerMaterials : this.bodyMaterials;
    this.rig.bodyRoot.scale.setScalar(player ? 0.9 : 0.98);
    this.shadow.visible = player;
    this.spot.visible = !player && this.active && this.root.visible;

    if (player) {
      this.gunPivot.add(this.gun);
      this.gun.position.set(0, 0, 0);
      this.gun.rotation.set(0, 0, 0);
      this.gunPivot.position.copy(GUN_REST);
      this.gunPivot.rotation.set(CARRY_PITCH_OFFSET, CARRY_YAW, 0);
      this.aiming = false;
      this.reloading = false;
      this.aimWeight = 0;
      this.reloadWeight = 0;
      this.gunKick = 0;
      this.gunRaise = 0;
      this.animator.setPose('stand');
    } else {
      this.rig.joints.elbowR.add(this.gun);
      this.gun.position.set(0, -0.3, 0);
      this.gun.rotation.set(Math.PI / 2, 0, 0);
    }
  }

  /** Player hunter: true while aiming down the sights, with the camera pitch in radians. */
  setAim(aiming: boolean, pitch: number): void {
    this.aiming = aiming;
    this.aimPitch = pitch;
    if (this.form === 'player') this.animator.setPose(aiming ? 'aim' : 'stand');
  }

  /** Tilt the rifle while the hunter works the bolt. */
  setReloading(reloading: boolean): void {
    this.reloading = reloading;
  }

  /** Rifle recoil, purely visual: the arms follow the gun. */
  kick(amount: number): void {
    this.gunKick = Math.min(0.1, this.gunKick + amount);
    this.gunRaise = 0.22;
  }

  start(spawn: THREE.Vector3, yaw = Math.PI): void {
    this.setForm('curator');
    this.position.copy(spawn);
    this.yaw = yaw;
    this.active = true;
    this.root.visible = true;
    this.spot.visible = true;
    this.suspicion = 0;
    this.danger = 0;
    this.state = 'patrol';
    this.waypointIndex = 1;
    this.path = [];
    this.pathIndex = 0;
    this.grace = 2.6;
    this.aimTimer = 0;
    this.lastSeen = -99;
    this.animator.setPose('stand');
    this.rig.root.position.copy(this.position);
    this.rig.root.rotation.y = this.yaw;
  }

  forceAlert(pos: THREE.Vector3): void {
    this.suspicion = 1;
    this.lastKnown.copy(pos);
    this.lastSeen = this.time;
    this.state = 'chase';
    this.repathTimer = 0;
    this.setPath(pos.x, pos.z);
  }

  /** Show the hunter on the menu without running a patrol. */
  preview(pos: THREE.Vector3, yaw = 0): void {
    this.setForm('player');
    this.active = false;
    this.root.visible = true;
    this.spot.visible = false;
    this.position.copy(pos);
    this.yaw = yaw;
    this.animator.setPose('stand');
    this.animator.update(0.016, 0, this.time);
    this.rig.root.position.copy(this.position);
    this.rig.root.rotation.y = this.yaw;
    this.updatePlayerRig(0.016);
  }

  /** Hand the hunter to the player. Patrol stays off; visuals keep updating. */
  possess(pos: THREE.Vector3, yaw = 0): void {
    this.setForm('player');
    this.active = false;
    this.root.visible = true;
    this.spot.visible = false;
    this.position.copy(pos);
    this.yaw = yaw;
    this.suspicion = 0;
    this.danger = 0;
    this.speed = 0;
    this.aiming = false;
    this.aimPitch = 0;
    this.reloading = false;
    this.aimWeight = 0;
    this.reloadWeight = 0;
    this.gunKick = 0;
    this.gunRaise = 0;
    this.animator.setPose('stand');
    this.flashTimer = 0;
    this.tracerTimer = 0;
    this.tracer.visible = false;
    this.muzzleFlash.visible = false;
    this.muzzleLight.intensity = 0;
    this.rig.root.position.copy(this.position);
    this.rig.root.rotation.y = this.yaw;
    this.updatePlayerRig(0.016);
  }

  freeze(): void {
    this.active = false;
    this.speed = 0;
  }

  muzzleWorld(out = new THREE.Vector3()): THREE.Vector3 {
    this.rig.root.updateMatrixWorld(true);
    return this.muzzleFlash.getWorldPosition(out);
  }

  /** Player shot: muzzle flash and tracer only. Hit resolution lives in HunterController. */
  shotVisual(endpoint: THREE.Vector3): void {
    this.flashTimer = 0.09;
    this.tracerTimer = 0.12;
    // Snap the rifle onto the aim axis this frame so the flash and tracer start at the barrel.
    if (this.form === 'player') this.updatePlayerRig(0.016);
    const muzzle = this.muzzleWorld(this._v);
    const pos = this.tracerGeo.getAttribute('position') as THREE.BufferAttribute;
    pos.setXYZ(0, muzzle.x, muzzle.y, muzzle.z);
    pos.setXYZ(1, endpoint.x, endpoint.y, endpoint.z);
    pos.needsUpdate = true;
    this.tracer.visible = true;
    this.muzzleFlash.visible = true;
  }

  stop(): void {
    this.active = false;
    this.root.visible = false;
    this.spot.visible = false;
    this.tracer.visible = false;
    this.muzzleFlash.visible = false;
    this.muzzleLight.intensity = 0;
    this.animator.setPose('stand');
  }

  updateVisualOnly(dt: number, speed = 0): void {
    this.time += dt;
    this.flashTimer -= dt;
    this.tracerTimer -= dt;
    this.muzzleFlash.visible = this.flashTimer > 0;
    this.muzzleLight.intensity = this.flashTimer > 0 ? 55 : 0;
    this.tracer.visible = this.tracerTimer > 0;
    this.animator.update(dt, speed, this.time);
    this.rig.root.position.copy(this.position);
    this.rig.root.rotation.y = this.yaw;
    if (this.form === 'player') this.updatePlayerRig(dt);
    this.lantern.getWorldPosition(this._v);
    this.spot.position.copy(this._v);
    this.spotTarget.position.set(this.position.x + Math.sin(this.yaw) * 9, 1.1, this.position.z + Math.cos(this.yaw) * 9);
    this.spotTarget.updateMatrixWorld();
    this.spot.intensity = 52 + Math.sin(this.time * 11.3) * 4;
  }

  /**
   * Point the rifle down the aim axis and bend both arms onto it. The gun is mounted on
   * `bodyRoot` so its pitch is exactly the camera pitch, independent of the torso pose.
   */
  private updatePlayerRig(dt: number): void {
    this.aimWeight = damp(this.aimWeight, this.aiming ? 1 : 0, 14, dt);
    this.reloadWeight = damp(this.reloadWeight, this.reloading ? 1 : 0, 10, dt);
    this.gunKick = damp(this.gunKick, 0, 18, dt);
    this.gunRaise = Math.max(0, this.gunRaise - dt);

    const w = this.aimWeight;
    const raise = clamp(this.gunRaise / 0.22, 0, 1);
    // Hip fire keeps the low-ready offset but still tracks the camera pitch, so the rifle
    // tilts up and down with the view; aiming collapses the offset to zero.
    const carryPitch = this.aimPitch + CARRY_PITCH_OFFSET;
    const basePitch = lerp(carryPitch, this.aimPitch, w);
    const pitch = lerp(basePitch, this.aimPitch, raise * 0.85) + this.reloadWeight * 0.3 - this.gunKick * 2.2;
    const yaw = lerp(CARRY_YAW, 0, Math.max(w, raise));
    this.gunPivot.position.set(GUN_REST.x, GUN_REST.y - this.reloadWeight * 0.07, GUN_REST.z - this.gunKick * 0.45);
    this.gunPivot.rotation.set(pitch, yaw, this.reloadWeight * 0.85);

    this.rig.root.updateMatrixWorld(true);

    _grip.set(0, -0.07, -0.03).applyMatrix4(this.gunPivot.matrix);
    _fore.set(0, -0.03, 0.2).applyMatrix4(this.gunPivot.matrix);
    this.solveArm(this.rig.joints.shoulderR, this.rig.joints.elbowR, _grip, _poleR);
    this.solveArm(this.rig.joints.shoulderL, this.rig.joints.elbowL, _fore, _poleL);
  }

  /** Two-bone IK in the body root's space, with a pole that keeps the elbow out of the torso. */
  private solveArm(shoulder: THREE.Bone, elbow: THREE.Bone, target: THREE.Vector3, poleDir: THREE.Vector3): void {
    const chest = this.rig.joints.chest;
    const bodyRoot = this.rig.bodyRoot;

    shoulder.getWorldPosition(_sPos);
    bodyRoot.worldToLocal(_sPos);

    _d.copy(target).sub(_sPos);
    let len = _d.length();
    if (len < 1e-4) return;
    len = clamp(len, 0.06, ARM_UPPER + ARM_LOWER - 0.004);
    _d.normalize();

    const cosA = clamp((ARM_UPPER * ARM_UPPER + len * len - ARM_LOWER * ARM_LOWER) / (2 * ARM_UPPER * len), -1, 1);
    const a = Math.acos(cosA);

    _pole.copy(poleDir).addScaledVector(_d, -poleDir.dot(_d));
    if (_pole.lengthSq() < 1e-6) _pole.set(0, -1, 0);
    _pole.normalize();

    _upper.copy(_d).multiplyScalar(Math.cos(a)).addScaledVector(_pole, Math.sin(a));
    _elbow.copy(_sPos).addScaledVector(_upper, ARM_UPPER);
    _lower.copy(target).sub(_elbow).normalize();

    bodyRoot.getWorldQuaternion(_qBody);
    chest.getWorldQuaternion(_qChestWorld);
    _qChest.copy(_qBody).invert().multiply(_qChestWorld);
    _qInv.copy(_qChest).invert();

    _upper.applyQuaternion(_qInv);
    _lower.applyQuaternion(_qInv);

    _qShoulder.setFromUnitVectors(DOWN, _upper);
    shoulder.quaternion.copy(_qShoulder);

    _qInv.copy(_qShoulder).invert();
    _lower.applyQuaternion(_qInv);
    elbow.quaternion.setFromUnitVectors(DOWN, _lower);
  }

  update(dt: number, playerPos: THREE.Vector3, playerSpeed: number, character: Character, paint: PaintSystem): void {
    if (!this.active) return;
    this.time += dt;
    this.grace -= dt;
    this.shotCooldown -= dt;
    this.flashTimer -= dt;
    this.tracerTimer -= dt;
    this.muzzleFlash.visible = this.flashTimer > 0;
    this.muzzleLight.intensity = this.flashTimer > 0 ? 55 : 0;
    this.tracer.visible = this.tracerTimer > 0;
    this.aimTimer = Math.max(0, this.aimTimer);

    this.forward.set(Math.sin(this.yaw), 0, Math.cos(this.yaw));
    this.eye.copy(this.position).add(this._v.set(0, 1.7, 0)).addScaledVector(this.forward, 0.12);
    this.toPlayer.copy(playerPos).sub(this.position);
    this.toPlayer.y = 0;
    this.distanceToPlayer = this.toPlayer.length();
    const dirToPlayer = this.toPlayer.clone().normalize();
    const dot = this.forward.dot(dirToPlayer);
    const inFov = dot > 0.6;
    const los = !this.query.blocked(this.eye, this._v2.set(playerPos.x, playerPos.y + 1.0, playerPos.z), 0.15);
    this.visibleNow = inFov && los && this.grace <= 0 && this.distanceToPlayer < 16;

    if (this.visibleNow) {
      this.camoTimer -= dt;
      if (this.camoTimer <= 0) {
        this.camoTimer = 0.16;
        const result = this.camo.evaluate(character, paint, this.eye, this.query);
        this.lastCamo = result.score;
        const distFactor = clamp(1 - this.distanceToPlayer / 18, 0.12, 1);
        const moveFactor = 1 + playerSpeed * 0.5;
        const proximity = 1 + clamp(1 - this.distanceToPlayer / 8, 0, 0.55);
        const shape = (1 - result.poseFactor) * 0.2;
        const moveNoise = playerSpeed > 0.45 ? 0.06 * moveFactor * distFactor : 0;
        const pose = character.getPose();
        const presenceScale = pose === 'stand' || pose === 'aim' ? 0.85 : pose === 'crouch' || pose === 'sit' ? 0.5 : 0.2;
        const presence = clamp(1 - this.distanceToPlayer / 4.6, 0, 1) * presenceScale;
        const exposure = clamp((1 - result.score) * distFactor * moveFactor * proximity + shape + moveNoise + presence, 0, 1);
        this.lastExposure = exposure;
        if (exposure > 0.015) {
          this.lastKnown.copy(playerPos);
          this.lastSeen = this.time;
        }
      }
      this.suspicion += this.lastExposure * dt * 1.55;
    } else {
      this.lastExposure = 0;
      this.suspicion -= dt * 0.2;
    }

    // hearing
    if (this.grace <= 0 && playerSpeed > 0.8 && this.distanceToPlayer < 9.5) {
      this.suspicion += dt * 0.055 * (1 - this.distanceToPlayer / 9.5);
      this.lastKnown.copy(playerPos);
      this.lastSeen = Math.max(this.lastSeen, this.time - 1.0);
    }
    this.suspicion = clamp(this.suspicion, 0, 1);

    if (this.suspicion > 0.48 && this.lastAlertState !== true) {
      this.lastAlertState = true;
      this.onAlert?.();
    } else if (this.suspicion < 0.3) {
      this.lastAlertState = false;
    }

    // state machine
    if (this.state !== 'aim') {
      if (this.suspicion > 0.72 && this.time - this.lastSeen < 3.5) {
        this.state = 'chase';
      } else if (this.suspicion > 0.28 && this.state === 'patrol') {
        this.state = 'investigate';
        this.setPath(this.lastKnown.x, this.lastKnown.z);
      } else if (this.state === 'chase' && (this.suspicion < 0.34 || this.time - this.lastSeen > 5)) {
        this.state = 'investigate';
        this.setPath(this.lastKnown.x, this.lastKnown.z);
      } else if (this.state === 'investigate' && this.suspicion < 0.1 && this.waitTimer <= 0 && this.pathIndex >= this.path.length) {
        this.state = 'return';
      }
    }

    let moveSpeed = 0;
    if (this.state === 'patrol') {
      moveSpeed = this.updatePatrol(dt);
    } else if (this.state === 'investigate') {
      moveSpeed = this.updateInvestigate(dt);
    } else if (this.state === 'chase') {
      moveSpeed = this.updateChase(dt, playerPos);
    } else if (this.state === 'aim') {
      this.updateAim(dt, playerPos, los);
    } else if (this.state === 'return') {
      moveSpeed = this.updateReturn(dt);
    }

    if (this.state !== 'aim') {
      this.animator.setPose('stand');
    }
    this.speed = damp(this.speed, moveSpeed, 8, dt);
    this.animator.update(dt, this.speed, this.time);

    this.rig.root.position.copy(this.position);
    this.rig.root.rotation.y = this.yaw;

    // footsteps
    if (this.speed > 0.1) {
      this.stepAccum += this.speed * dt;
      if (this.stepAccum > 0.82) {
        this.stepAccum = 0;
        this.onFootstep?.(this.distanceToPlayer);
      }
    }

    // lantern light
    this.lantern.getWorldPosition(this._v);
    this.spot.position.copy(this._v);
    this.spotTarget.position.set(
      this.position.x + Math.sin(this.yaw) * 9,
      1.1,
      this.position.z + Math.cos(this.yaw) * 9,
    );
    this.spotTarget.updateMatrixWorld();
    this.spot.intensity = 52 + Math.sin(this.time * 11.3) * 4 + Math.sin(this.time * 6.1) * 3;

    this.danger = clamp(this.suspicion * 0.8 + (this.visibleNow ? clamp(1 - this.distanceToPlayer / 14, 0, 1) * 0.35 : 0), 0, 1);
  }

  private lastAlertState = false;

  private updatePatrol(dt: number): number {
    if (this.waitTimer > 0) {
      this.waitTimer -= dt;
      this.yaw = this.scanBase + Math.sin(this.time * 1.5) * 0.65;
      return 0;
    }
    if (this.pathIndex >= this.path.length) {
      if (this.waypoints.length === 0) return 0;
      const wp = this.waypoints[this.waypointIndex % this.waypoints.length];
      this.waypointIndex++;
      this.setPath(wp.x, wp.z);
      if (this.path.length === 0) {
        this.waitTimer = 0.6;
        this.scanBase = this.yaw;
        return 0;
      }
    }
    const arrived = this.followPath(dt, 2.15);
    if (arrived) {
      this.waitTimer = 1.35;
      this.scanBase = this.yaw;
    }
    return this.speed;
  }

  private updateInvestigate(dt: number): number {
    if (this.waitTimer > 0) {
      this.waitTimer -= dt;
      this.yaw = this.scanBase + Math.sin(this.time * 1.9) * 0.9;
      return 0;
    }
    if (this.pathIndex >= this.path.length) {
      this.waitTimer = 2.2;
      this.scanBase = this.yaw;
      return 0;
    }
    const arrived = this.followPath(dt, 2.3);
    if (arrived) {
      this.waitTimer = 2.2;
      this.scanBase = this.yaw;
    }
    return this.speed;
  }

  private updateChase(dt: number, playerPos: THREE.Vector3): number {
    this.repathTimer -= dt;
    if (this.repathTimer <= 0) {
      this.repathTimer = 0.45;
      this.setPath(playerPos.x, playerPos.z);
    }
    if (this.visibleNow && this.distanceToPlayer < 10.5 && this.shotCooldown <= 0) {
      this.state = 'aim';
      this.aimTimer = 0;
      this.animator.setPose('aim');
      this.yaw = Math.atan2(this.toPlayer.x, this.toPlayer.z);
      return 0;
    }
    const arrived = this.followPath(dt, 2.85);
    if (arrived) return 0;
    return this.speed;
  }

  private updateAim(dt: number, playerPos: THREE.Vector3, los: boolean): void {
    this.animator.setPose('aim');
    this.speed = 0;
    this.toPlayer.copy(playerPos).sub(this.position);
    this.toPlayer.y = 0;
    this.yaw = dampAngle(this.yaw, Math.atan2(this.toPlayer.x, this.toPlayer.z), 14, dt);
    if (!los || this.distanceToPlayer > 13) {
      this.state = 'chase';
      this.aimTimer = 0;
      return;
    }
    this.aimTimer += dt;
    if (this.aimTimer > 0.82) {
      this.fire(playerPos);
    }
  }

  private updateReturn(dt: number): number {
    if (this.pathIndex >= this.path.length) {
      if (this.waypoints.length === 0) return 0;
      let best = 0;
      let bestD = Infinity;
      for (let i = 0; i < this.waypoints.length; i++) {
        const d = this.waypoints[i].distanceToSquared(this.position);
        if (d < bestD) {
          bestD = d;
          best = i;
        }
      }
      this.waypointIndex = best;
      this.state = 'patrol';
      this.waitTimer = 0.3;
      return 0;
    }
    const arrived = this.followPath(dt, 2.1);
    if (arrived) {
      this.state = 'patrol';
      this.waitTimer = 0.4;
    }
    return this.speed;
  }

  private fire(playerPos: THREE.Vector3): void {
    this.aimTimer = 0;
    this.shotCooldown = 1.35;
    this.flashTimer = 0.09;
    this.tracerTimer = 0.12;
    const los = !this.query.blocked(this.eye, this._v2.set(playerPos.x, playerPos.y + 1.0, playerPos.z), 0.15);
    const hit = los && this.distanceToPlayer < 13.5;
    const muzzle = new THREE.Vector3();
    this.muzzleFlash.getWorldPosition(muzzle);
    const target = new THREE.Vector3(playerPos.x, playerPos.y + 1.0, playerPos.z);
    if (!hit) {
      this._target.set(
        this.position.x + Math.sin(this.yaw) * 12,
        1.1,
        this.position.z + Math.cos(this.yaw) * 12,
      );
      target.copy(this._target);
    }
    const pos = this.tracerGeo.getAttribute('position') as THREE.BufferAttribute;
    pos.setXYZ(0, muzzle.x, muzzle.y, muzzle.z);
    pos.setXYZ(1, target.x, target.y, target.z);
    pos.needsUpdate = true;
    this.onShot?.(muzzle.clone(), target.clone(), hit);
    if (hit) {
      this.onCaught?.();
      this.state = 'chase';
      this.suspicion = 1;
    } else {
      this.state = 'chase';
    }
  }

  private followPath(dt: number, speed: number): boolean {
    if (this.pathIndex >= this.path.length) return true;
    const target = this.path[this.pathIndex];
    this._v.set(target.x - this.position.x, 0, target.z - this.position.z);
    const dist = this._v.length();
    if (dist < 0.28) {
      this.pathIndex++;
      if (this.pathIndex >= this.path.length) return true;
      return false;
    }
    this._v.divideScalar(dist);
    this.yaw = dampAngle(this.yaw, Math.atan2(this._v.x, this._v.z), 10, dt);
    const moved = moveCapsule(this.position.x, this.position.z, this._v.x * speed * dt, this._v.z * speed * dt, 0, 0.3, 1.62, this.colliders);
    this.position.x = moved.x;
    this.position.z = moved.z;
    this.speed = speed;
    if (moved.hitX || moved.hitZ) {
      this.pathIndex = Math.min(this.path.length, this.pathIndex + 1);
      this.repathTimer = 0;
    }
    return false;
  }

  private setPath(x: number, z: number): void {
    this.path = this.nav.findPath(this.position.x, this.position.z, x, z);
    this.pathIndex = 0;
  }
}
