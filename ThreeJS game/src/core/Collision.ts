import * as THREE from 'three';
import type { Collider } from '../world/Builder';

export interface MoveResult {
  x: number;
  z: number;
  hitX: boolean;
  hitZ: boolean;
}

export function overlapsXZ(px: number, pz: number, radius: number, c: Collider): boolean {
  return px + radius > c.minX && px - radius < c.maxX && pz + radius > c.minZ && pz - radius < c.maxZ;
}

export function overlapsCapsule(px: number, py: number, pz: number, radius: number, height: number, c: Collider): boolean {
  return overlapsXZ(px, pz, radius, c) && py < c.maxY - 0.001 && py + height > c.minY + 0.001;
}

export function canStand(px: number, py: number, pz: number, radius: number, height: number, colliders: Collider[]): boolean {
  for (const c of colliders) {
    if (overlapsCapsule(px, py, pz, radius, height, c)) return false;
  }
  return true;
}

export function moveCapsule(
  x: number,
  z: number,
  dx: number,
  dz: number,
  py: number,
  radius: number,
  height: number,
  colliders: Collider[],
): MoveResult {
  let nx = x;
  let nz = z;
  let hitX = false;
  let hitZ = false;

  if (dx !== 0) {
    nx += dx;
    for (const c of colliders) {
      if (!overlapsCapsule(nx, py, nz, radius, height, c)) continue;
      nx = dx > 0 ? c.minX - radius - 0.001 : c.maxX + radius + 0.001;
      hitX = true;
    }
  }

  if (dz !== 0) {
    nz += dz;
    for (const c of colliders) {
      if (!overlapsCapsule(nx, py, nz, radius, height, c)) continue;
      nz = dz > 0 ? c.minZ - radius - 0.001 : c.maxZ + radius + 0.001;
      hitZ = true;
    }
  }

  return { x: nx, z: nz, hitX, hitZ };
}

export class WorldQuery {
  readonly raycaster = new THREE.Raycaster();
  meshes: THREE.Mesh[] = [];
  private _dir = new THREE.Vector3();
  private _origin = new THREE.Vector3();

  setMeshes(meshes: THREE.Mesh[]): void {
    this.meshes = meshes;
    this.raycaster.firstHitOnly = true;
  }

  firstHit(origin: THREE.Vector3, dir: THREE.Vector3, maxDist = 100): THREE.Intersection | null {
    this._origin.copy(origin);
    this._dir.copy(dir).normalize();
    this.raycaster.set(this._origin, this._dir);
    this.raycaster.near = 0.01;
    this.raycaster.far = maxDist;
    const hits = this.raycaster.intersectObjects(this.meshes, false);
    return hits.length ? hits[0] : null;
  }

  blocked(origin: THREE.Vector3, target: THREE.Vector3, margin = 0.08): boolean {
    this._dir.copy(target).sub(origin);
    const dist = this._dir.length();
    if (dist < 0.001) return false;
    this._dir.divideScalar(dist);
    const hit = this.firstHit(origin, this._dir, dist - margin);
    return hit !== null;
  }
}

export function pointInAnyRect(x: number, z: number, rects: { x1: number; x2: number; z1: number; z2: number }[]): boolean {
  for (const r of rects) {
    if (x >= r.x1 && x <= r.x2 && z >= r.z1 && z <= r.z2) return true;
  }
  return false;
}
