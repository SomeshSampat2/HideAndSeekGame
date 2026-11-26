import * as THREE from 'three';

export interface PBRSet {
  diff?: THREE.Texture;
  nor?: THREE.Texture;
  rough?: THREE.Texture;
  ao?: THREE.Texture;
}

export type TextureLibrary = Record<string, PBRSet>;

const SETS = [
  'dark_wood',
  'dark_paneled_wood',
  'american_walnut_veneer',
  'oak_wood_planks',
  'herringbone_parquet',
  'marble_01',
  'marble_tiles',
  'velour_velvet',
  'brown_leather',
  'decrepit_wallpaper',
  'dirty_carpet',
  'metal_plate',
] as const;

export class Assets {
  readonly textures: TextureLibrary = {};
  private loader = new THREE.TextureLoader();
  private maxAnisotropy = 8;

  setMaxAnisotropy(v: number): void {
    this.maxAnisotropy = Math.min(v, 8);
  }

  async load(onProgress?: (loaded: number, total: number) => void): Promise<void> {
    const files: { set: string; map: keyof PBRSet; path: string }[] = [];
    for (const set of SETS) {
      for (const map of ['diff', 'nor', 'rough'] as const) {
        files.push({ set, map, path: `/assets/textures/${set}/${map}.jpg` });
      }
    }

    let loaded = 0;
    const total = files.length;
    onProgress?.(0, total);

    await Promise.all(
      files.map(async (f) => {
        try {
          const tex = await this.loader.loadAsync(f.path);
          tex.wrapS = THREE.RepeatWrapping;
          tex.wrapT = THREE.RepeatWrapping;
          tex.colorSpace = f.map === 'diff' ? THREE.SRGBColorSpace : THREE.NoColorSpace;
          tex.anisotropy = this.maxAnisotropy;
          tex.needsUpdate = true;
          if (!this.textures[f.set]) this.textures[f.set] = {};
          this.textures[f.set][f.map] = tex;
        } catch {
          // Missing optional maps are fine; materials fall back to flat values.
        } finally {
          loaded++;
          onProgress?.(loaded, total);
        }
      }),
    );
  }
}
