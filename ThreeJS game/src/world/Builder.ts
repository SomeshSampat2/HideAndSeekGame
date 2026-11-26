import * as THREE from 'three';
import { RoundedBoxGeometry } from 'three/examples/jsm/geometries/RoundedBoxGeometry.js';
import { mergeGeometries } from 'three/examples/jsm/utils/BufferGeometryUtils.js';
import { acceleratedRaycast, computeBoundsTree } from 'three-mesh-bvh';


export interface Collider {
  minX: number;
  maxX: number;
  minY: number;
  maxY: number;
  minZ: number;
  maxZ: number;
  tag?: string;
}

export interface MergeResult {
  meshes: THREE.Mesh[];
  triangles: number;
}

type Opts = {
  dynamic?: boolean;
  castShadow?: boolean;
  receiveShadow?: boolean;
  uvScale?: number;
  noUV?: boolean;
};

const _pos = new THREE.Vector3();
const _nor = new THREE.Vector3();
const _nm = new THREE.Matrix3();

export class Builder {
  readonly staticRoot = new THREE.Group();
  readonly dynamicRoot = new THREE.Group();
  readonly colliders: Collider[] = [];
  readonly materials: unknown;

  constructor(materials: unknown) {
    this.materials = materials;
    this.staticRoot.name = 'static';
    this.dynamicRoot.name = 'dynamic';
  }

  private finish<T extends THREE.Mesh>(mesh: T, opts: Opts): T {
    mesh.castShadow = opts.castShadow ?? true;
    mesh.receiveShadow = opts.receiveShadow ?? true;
    if (opts.uvScale && !opts.noUV) mesh.userData.uvScale = opts.uvScale;
    (opts.dynamic ? this.dynamicRoot : this.staticRoot).add(mesh);
    return mesh;
  }

  box(
    w: number,
    h: number,
    d: number,
    mat: THREE.Material,
    x: number,
    y: number,
    z: number,
    ry = 0,
    opts: Opts = {},
  ): THREE.Mesh {
    const geo = new THREE.BoxGeometry(w, h, d);
    const mesh = new THREE.Mesh(geo, mat);
    mesh.position.set(x, y, z);
    mesh.rotation.y = ry;
    return this.finish(mesh, { uvScale: 2, ...opts });
  }

  roundedBox(
    w: number,
    h: number,
    d: number,
    r: number,
    mat: THREE.Material,
    x: number,
    y: number,
    z: number,
    ry = 0,
    opts: Opts = {},
  ): THREE.Mesh {
    const geo = new RoundedBoxGeometry(w, h, d, 3, Math.min(r, Math.min(w, h, d) / 2.1));
    const mesh = new THREE.Mesh(geo, mat);
    mesh.position.set(x, y, z);
    mesh.rotation.y = ry;
    return this.finish(mesh, { uvScale: 1.2, ...opts });
  }

  cylinder(
    rt: number,
    rb: number,
    h: number,
    mat: THREE.Material,
    x: number,
    y: number,
    z: number,
    ry = 0,
    opts: Opts = {},
    seg = 20,
  ): THREE.Mesh {
    const geo = new THREE.CylinderGeometry(rt, rb, h, seg);
    const mesh = new THREE.Mesh(geo, mat);
    mesh.position.set(x, y, z);
    mesh.rotation.y = ry;
    if (opts.uvScale) scaleUV(geo, opts.uvScale);
    return this.finish(mesh, { noUV: true, ...opts });
  }

  sphere(r: number, mat: THREE.Material, x: number, y: number, z: number, opts: Opts = {}, seg = 24): THREE.Mesh {
    const geo = new THREE.SphereGeometry(r, seg, Math.max(8, seg / 2));
    const mesh = new THREE.Mesh(geo, mat);
    mesh.position.set(x, y, z);
    if (opts.uvScale) scaleUV(geo, opts.uvScale);
    return this.finish(mesh, { noUV: true, ...opts });
  }

  plane(
    w: number,
    h: number,
    mat: THREE.Material,
    x: number,
    y: number,
    z: number,
    rx = 0,
    ry = 0,
    rz = 0,
    opts: Opts = {},
  ): THREE.Mesh {
    const geo = new THREE.PlaneGeometry(w, h, 1, 1);
    const mesh = new THREE.Mesh(geo, mat);
    mesh.position.set(x, y, z);
    mesh.rotation.set(rx, ry, rz);
    return this.finish(mesh, { uvScale: 2, ...opts });
  }

  lathe(points: THREE.Vector2[], mat: THREE.Material, x: number, y: number, z: number, opts: Opts = {}, seg = 24): THREE.Mesh {
    const geo = new THREE.LatheGeometry(points, seg);
    const mesh = new THREE.Mesh(geo, mat);
    mesh.position.set(x, y, z);
    return this.finish(mesh, { noUV: true, ...opts });
  }

  shape(shape: THREE.Shape, depth: number, mat: THREE.Material, x: number, y: number, z: number, ry = 0, opts: Opts = {}): THREE.Mesh {
    const geo = new THREE.ExtrudeGeometry(shape, { depth, bevelEnabled: true, bevelSize: 0.01, bevelThickness: 0.01, bevelSegments: 2, curveSegments: 16 });
    const mesh = new THREE.Mesh(geo, mat);
    mesh.position.set(x, y, z);
    mesh.rotation.y = ry;
    return this.finish(mesh, { noUV: true, ...opts });
  }

  torus(radius: number, tube: number, mat: THREE.Material, x: number, y: number, z: number, rx = 0, ry = 0, rz = 0, opts: Opts = {}): THREE.Mesh {
    const geo = new THREE.TorusGeometry(radius, tube, 10, 28);
    const mesh = new THREE.Mesh(geo, mat);
    mesh.position.set(x, y, z);
    mesh.rotation.set(rx, ry, rz);
    return this.finish(mesh, { noUV: true, ...opts });
  }

  addCollider(cx: number, cy: number, cz: number, w: number, h: number, d: number, ry = 0, tag?: string): void {
    const c = Math.abs(Math.cos(ry));
    const s = Math.abs(Math.sin(ry));
    const ex = (w / 2) * c + (d / 2) * s;
    const ez = (w / 2) * s + (d / 2) * c;
    this.colliders.push({
      minX: cx - ex,
      maxX: cx + ex,
      minY: cy - h / 2,
      maxY: cy + h / 2,
      minZ: cz - ez,
      maxZ: cz + ez,
      tag,
    });
  }

  addColliderBounds(minX: number, maxX: number, minY: number, maxY: number, minZ: number, maxZ: number, tag?: string): void {
    this.colliders.push({ minX, maxX, minY, maxY, minZ, maxZ, tag });
  }

  mergeStatic(scene: THREE.Scene): MergeResult {
    this.staticRoot.updateMatrixWorld(true);
    const groups = new Map<string, { mat: THREE.Material; geoms: THREE.BufferGeometry[] }>();
    const originals: THREE.BufferGeometry[] = [];

    this.staticRoot.traverse((obj) => {
      if (!(obj instanceof THREE.Mesh)) return;
      if (obj.userData.noMerge) return;
      const mat = obj.material as THREE.Material;
      if (Array.isArray(mat)) return;
      let geo = obj.geometry.clone();
      geo.applyMatrix4(obj.matrixWorld);
      if (geo.index) geo = geo.toNonIndexed();
      if (obj.userData.uvScale) {
        worldUVGeometry(geo, obj.userData.uvScale as number);
      } else if (!geo.getAttribute('uv')) {
        generateUVFromPositions(geo);
      }
      const key = mat.uuid;
      if (!groups.has(key)) groups.set(key, { mat, geoms: [] });
      groups.get(key)!.geoms.push(geo);
      originals.push(obj.geometry);
    });

    const meshes: THREE.Mesh[] = [];
    let triangles = 0;
    for (const { mat, geoms } of groups.values()) {
      const merged = mergeGeometries(geoms, false);
      if (!merged) {
        console.warn('merge failed for', mat.name);
        continue;
      }
      merged.computeBoundingSphere();
      merged.computeBoundingBox();
      const mesh = new THREE.Mesh(merged, mat);
      mesh.castShadow = true;
      mesh.receiveShadow = true;
      mesh.name = `static:${mat.name}`;
      (mesh.geometry as THREE.BufferGeometry & { computeBoundsTree?: () => void }).computeBoundsTree = computeBoundsTree;
      (mesh.geometry as THREE.BufferGeometry & { computeBoundsTree?: () => void }).computeBoundsTree?.();
      mesh.raycast = acceleratedRaycast;
      scene.add(mesh);
      meshes.push(mesh);
      triangles += merged.getAttribute('position').count / 3;
      for (const g of geoms) g.dispose();
    }
    for (const g of originals) g.dispose();
    this.staticRoot.clear();
    return { meshes, triangles };
  }
}

function generateUVFromPositions(geo: THREE.BufferGeometry): void {
  const pos = geo.getAttribute('position');
  const nor = geo.getAttribute('normal');
  const uv = new Float32Array(pos.count * 2);
  for (let i = 0; i < pos.count; i++) {
    const nx = Math.abs(nor ? nor.getX(i) : 0);
    const ny = Math.abs(nor ? nor.getY(i) : 0);
    const nz = Math.abs(nor ? nor.getZ(i) : 0);
    let u = 0;
    let v = 0;
    if (nx >= ny && nx >= nz) {
      u = pos.getZ(i);
      v = pos.getY(i);
    } else if (ny >= nx && ny >= nz) {
      u = pos.getX(i);
      v = pos.getZ(i);
    } else {
      u = pos.getX(i);
      v = pos.getY(i);
    }
    uv[i * 2] = u;
    uv[i * 2 + 1] = v;
  }
  geo.setAttribute('uv', new THREE.BufferAttribute(uv, 2));
}

export function worldUVGeometry(geo: THREE.BufferGeometry, metersPerTile: number): void {
  const pos = geo.getAttribute('position');
  const nor = geo.getAttribute('normal');
  const uv = new Float32Array(pos.count * 2);
  for (let i = 0; i < pos.count; i++) {
    const nx = Math.abs(nor.getX(i));
    const ny = Math.abs(nor.getY(i));
    const nz = Math.abs(nor.getZ(i));
    let u = 0;
    let v = 0;
    if (nx >= ny && nx >= nz) {
      u = pos.getZ(i);
      v = pos.getY(i);
    } else if (ny >= nx && ny >= nz) {
      u = pos.getX(i);
      v = pos.getZ(i);
    } else {
      u = pos.getX(i);
      v = pos.getY(i);
    }
    uv[i * 2] = u / metersPerTile;
    uv[i * 2 + 1] = v / metersPerTile;
  }
  geo.setAttribute('uv', new THREE.BufferAttribute(uv, 2));
}

export function scaleUV(geo: THREE.BufferGeometry, metersPerTile: number): void {
  const uv = geo.getAttribute('uv');
  if (!uv) return;
  for (let i = 0; i < uv.count; i++) {
    uv.setXY(i, uv.getX(i) / metersPerTile, uv.getY(i) / metersPerTile);
  }
  uv.needsUpdate = true;
}
