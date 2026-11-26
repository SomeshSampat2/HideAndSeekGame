import * as THREE from 'three';

const MAX = 72;
const GRAVITY = -4.6;

/** Small wet droplets that fall off the brush while painting. One instanced draw call. */
export class PaintDrips {
  readonly mesh: THREE.InstancedMesh;

  private px = new Float32Array(MAX);
  private py = new Float32Array(MAX);
  private pz = new Float32Array(MAX);
  private vx = new Float32Array(MAX);
  private vy = new Float32Array(MAX);
  private vz = new Float32Array(MAX);
  private life = new Float32Array(MAX);
  private span = new Float32Array(MAX);
  private size = new Float32Array(MAX);
  private next = 0;
  private active = 0;

  private _m = new THREE.Matrix4();
  private _q = new THREE.Quaternion();
  private _p = new THREE.Vector3();
  private _s = new THREE.Vector3();

  constructor() {
    const geo = new THREE.SphereGeometry(1, 6, 4);
    const mat = new THREE.MeshStandardMaterial({ roughness: 0.2, metalness: 0, envMapIntensity: 0.9 });
    mat.name = 'paint drip';
    this.mesh = new THREE.InstancedMesh(geo, mat, MAX);
    this.mesh.instanceMatrix.setUsage(THREE.DynamicDrawUsage);
    this.mesh.frustumCulled = false;
    this.mesh.castShadow = false;
    this.mesh.receiveShadow = false;
    this.mesh.name = 'paint drips';
    this._s.setScalar(0);
    for (let i = 0; i < MAX; i++) {
      this._p.set(0, -50, 0);
      this._m.compose(this._p, this._q, this._s);
      this.mesh.setMatrixAt(i, this._m);
      this.mesh.setColorAt(i, new THREE.Color(0xffffff));
    }
    this.mesh.instanceMatrix.needsUpdate = true;
  }

  clear(): void {
    for (let i = 0; i < MAX; i++) {
      this.life[i] = 0;
      this.hide(i);
    }
    this.active = 0;
    this.mesh.instanceMatrix.needsUpdate = true;
  }

  spawn(at: THREE.Vector3, normal: THREE.Vector3, color: THREE.Color, amount = 2): void {
    for (let k = 0; k < amount; k++) {
      const i = this.next++ % MAX;
      this.px[i] = at.x + normal.x * 0.02;
      this.py[i] = at.y + normal.y * 0.02;
      this.pz[i] = at.z + normal.z * 0.02;
      this.vx[i] = normal.x * 0.22 + (Math.random() - 0.5) * 0.16;
      this.vy[i] = 0.02 + Math.random() * 0.08;
      this.vz[i] = normal.z * 0.22 + (Math.random() - 0.5) * 0.16;
      this.span[i] = 0.5 + Math.random() * 0.55;
      this.life[i] = this.span[i];
      this.size[i] = 0.006 + Math.random() * 0.009;
      this.mesh.setColorAt(i, color);
    }
    this.mesh.instanceColor!.needsUpdate = true;
    this.active = Math.min(MAX, this.active + amount);
  }

  update(dt: number): void {
    if (this.active === 0) return;
    let alive = 0;
    for (let i = 0; i < MAX; i++) {
      if (this.life[i] <= 0) continue;
      this.life[i] -= dt;
      this.vy[i] += GRAVITY * dt;
      this.px[i] += this.vx[i] * dt;
      this.py[i] += this.vy[i] * dt;
      this.pz[i] += this.vz[i] * dt;
      if (this.life[i] <= 0 || this.py[i] < 0.008) {
        this.life[i] = 0;
        this.hide(i);
        continue;
      }
      alive++;
      const t = this.life[i] / this.span[i];
      this._p.set(this.px[i], this.py[i], this.pz[i]);
      this._s.setScalar(this.size[i] * (0.35 + 0.65 * t));
      this._m.compose(this._p, this._q, this._s);
      this.mesh.setMatrixAt(i, this._m);
    }
    this.active = alive;
    this.mesh.instanceMatrix.needsUpdate = true;
  }

  private hide(i: number): void {
    this._p.set(0, -50, 0);
    this._s.setScalar(0);
    this._m.compose(this._p, this._q, this._s);
    this.mesh.setMatrixAt(i, this._m);
  }
}
