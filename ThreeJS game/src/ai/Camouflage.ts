import * as THREE from 'three';
import type { Character } from '../player/Character';
import type { PaintSystem } from '../player/PaintSystem';
import type { WorldQuery } from '../core/Collision';

export interface CamoResult {
  match: number;
  score: number;
  visible: number;
  coverage: number;
  poseFactor: number;
}

const POSE_FACTOR: Record<string, number> = {
  stand: 0.8,
  crouch: 0.9,
  curl: 0.97,
  lie: 0.97,
  sit: 0.9,
  aim: 0.8,
};

const _dir = new THREE.Vector3();
const _bg = new THREE.Vector3();
const _labA: [number, number, number] = [0, 0, 0];
const _labB: [number, number, number] = [0, 0, 0];

function toLab(c: THREE.Color): [number, number, number] {
  const s = c.clone().convertLinearToSRGB();
  let r = s.r;
  let g = s.g;
  let b = s.b;
  r = r > 0.04045 ? Math.pow((r + 0.055) / 1.055, 2.4) : r / 12.92;
  g = g > 0.04045 ? Math.pow((g + 0.055) / 1.055, 2.4) : g / 12.92;
  b = b > 0.04045 ? Math.pow((b + 0.055) / 1.055, 2.4) : b / 12.92;
  let x = (r * 0.4124 + g * 0.3576 + b * 0.1805) / 0.95047;
  let y = (r * 0.2126 + g * 0.7152 + b * 0.0722);
  let z = (r * 0.0193 + g * 0.1192 + b * 0.9505) / 1.08883;
  const f = (t: number) => (t > 0.008856 ? Math.cbrt(t) : 7.787 * t + 16 / 116);
  x = f(x);
  y = f(y);
  z = f(z);
  return [116 * y - 16, 500 * (x - y), 200 * (y - z)];
}

export class Camouflage {
  private charRay = new THREE.Raycaster();
  private tmpColor = new THREE.Color();
  private eye = new THREE.Vector3();

  evaluate(character: Character, paint: PaintSystem, eye: THREE.Vector3, query: WorldQuery): CamoResult {
    this.eye.copy(eye);
    const meshes = character.getMeshes();
    const pose = character.getPose();
    const poseFactor = POSE_FACTOR[pose] ?? 0.85;

    const points = character.getSamplePoints();

    let sum = 0;
    let count = 0;
    for (const point of points) {
      _dir.copy(point).sub(this.eye);
      const dist = _dir.length();
      if (dist < 0.2) continue;
      _dir.divideScalar(dist);

      // occluded by level geometry?
      const staticHit = query.firstHit(this.eye, _dir, dist - 0.12);
      if (staticHit) continue;

      this.charRay.set(this.eye, _dir);
      this.charRay.near = 0.02;
      this.charRay.far = dist + 0.4;
      const hits = this.charRay.intersectObjects(meshes, false);
      if (!hits.length) continue;
      const hit = hits[0];
      if (!hit.uv) continue;

      // background surface behind the character
      _bg.copy(hit.point).addScaledVector(_dir, 0.03);
      const bgHit = query.firstHit(_bg, _dir, 18);
      let bgColor: THREE.Color;
      if (bgHit) {
        const mat = bgHit.object instanceof THREE.Mesh ? (bgHit.object.material as THREE.Material) : null;
        bgColor = (mat?.userData?.baseColor as THREE.Color) ?? this.tmpColor.setRGB(0.06, 0.06, 0.06);
      } else {
        bgColor = this.tmpColor.setRGB(0.04, 0.04, 0.04);
      }

      const paintColor = paint.sampleColor(hit.uv);
      const a = toLab(paintColor);
      _labA[0] = a[0];
      _labA[1] = a[1];
      _labA[2] = a[2];
      const b = toLab(bgColor);
      _labB[0] = b[0];
      _labB[1] = b[1];
      _labB[2] = b[2];
      const dE = Math.hypot(_labA[0] - _labB[0], _labA[1] - _labB[1], _labA[2] - _labB[2]);
      const match = 1 - Math.min(1, dE / 62);
      sum += match;
      count++;
    }

    const visible = count;
    const coverage = Math.min(1, visible / Math.max(1, points.length));
    if (visible < 2) {
      return { match: 1, score: 1, visible, coverage, poseFactor };
    }
    const match = sum / visible;
    return { match, score: match * poseFactor, visible, coverage, poseFactor };
  }
}
