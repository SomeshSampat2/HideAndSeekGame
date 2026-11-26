import * as THREE from 'three';
import type { TextureLibrary } from '../core/Assets';
import {
  createBrushedMetalNormal,
  createCheckerMarble,
  createDamaskTextures,
  createMarbleInlay,
  createPortrait,
  createRug,
  createWeaveNormal,
} from './Textures';

export interface Materials {
  woodDark: THREE.MeshStandardMaterial;
  woodPanel: THREE.MeshStandardMaterial;
  woodWalnut: THREE.MeshStandardMaterial;
  woodOak: THREE.MeshStandardMaterial;
  woodFloor: THREE.MeshStandardMaterial;
  woodBlack: THREE.MeshPhysicalMaterial;
  brass: THREE.MeshStandardMaterial;
  gold: THREE.MeshStandardMaterial;
  iron: THREE.MeshStandardMaterial;
  silver: THREE.MeshStandardMaterial;
  marbleCream: THREE.MeshStandardMaterial;
  marbleDark: THREE.MeshStandardMaterial;
  marbleChecker: THREE.MeshStandardMaterial;
  marbleInlay: THREE.MeshStandardMaterial;
  wallpaperGreen: THREE.MeshStandardMaterial;
  wallpaperBlue: THREE.MeshStandardMaterial;
  wallpaperRed: THREE.MeshStandardMaterial;
  plasterCream: THREE.MeshStandardMaterial;
  plasterWarm: THREE.MeshStandardMaterial;
  ceilingCream: THREE.MeshStandardMaterial;
  velvetRed: THREE.MeshPhysicalMaterial;
  velvetGreen: THREE.MeshPhysicalMaterial;
  velvetBlue: THREE.MeshPhysicalMaterial;
  velvetCream: THREE.MeshPhysicalMaterial;
  leatherBrown: THREE.MeshStandardMaterial;
  leatherGreen: THREE.MeshStandardMaterial;
  rugRed: THREE.MeshStandardMaterial;
  rugGreen: THREE.MeshStandardMaterial;
  rugBlue: THREE.MeshStandardMaterial;
  ceramicWhite: THREE.MeshPhysicalMaterial;
  ceramicBlue: THREE.MeshPhysicalMaterial;
  glass: THREE.MeshPhysicalMaterial;
  mirror: THREE.MeshStandardMaterial;
  paper: THREE.MeshStandardMaterial;
  whiteStatue: THREE.MeshPhysicalMaterial;
  blackFabric: THREE.MeshStandardMaterial;
  flame: THREE.MeshBasicMaterial;
  candle: THREE.MeshStandardMaterial;
  ember: THREE.MeshBasicMaterial;
  books: THREE.MeshStandardMaterial[];
  paintings: THREE.MeshStandardMaterial[];
  balloons: THREE.MeshPhysicalMaterial[];
  bunting: THREE.MeshStandardMaterial[];
  curtainReds: THREE.MeshPhysicalMaterial[];
  all: THREE.Material[];
}

function color(hex: number): THREE.Color {
  return new THREE.Color(hex);
}

function tag<T extends THREE.Material>(mat: T, name: string, baseColor: THREE.Color, extra: Record<string, unknown> = {}): T {
  mat.name = name;
  mat.userData.baseColor = baseColor;
  mat.userData.matName = name;
  Object.assign(mat.userData, extra);
  return mat;
}

function tex(lib: TextureLibrary, set: string, map: 'diff' | 'nor' | 'rough'): THREE.Texture | undefined {
  return lib[set]?.[map];
}

function std(opts: THREE.MeshStandardMaterialParameters, env = 0.75): THREE.MeshStandardMaterial {
  const m = new THREE.MeshStandardMaterial({ envMapIntensity: env, ...opts });
  return m;
}

function phys(opts: THREE.MeshPhysicalMaterialParameters, env = 0.8): THREE.MeshPhysicalMaterial {
  return new THREE.MeshPhysicalMaterial({ envMapIntensity: env, ...opts });
}

let _neutralVelvet: THREE.Texture | undefined;
function neutralVelvet(lib: TextureLibrary): THREE.Texture | undefined {
  if (_neutralVelvet) return _neutralVelvet;
  const src = tex(lib, 'velour_velvet', 'diff');
  if (!src || !src.image) return src;
  const img = src.image as HTMLImageElement;
  if (!img.width) return src;
  const c = document.createElement('canvas');
  c.width = img.width;
  c.height = img.height;
  const ctx = c.getContext('2d')!;
  ctx.drawImage(img, 0, 0);
  const data = ctx.getImageData(0, 0, c.width, c.height);
  const d = data.data;
  for (let i = 0; i < d.length; i += 4) {
    const lum = (d[i] * 0.299 + d[i + 1] * 0.587 + d[i + 2] * 0.114) / 255;
    const v = Math.round(Math.min(1, 0.72 + lum * 0.3) * 255);
    d[i] = v;
    d[i + 1] = v;
    d[i + 2] = v;
  }
  ctx.putImageData(data, 0, 0);
  const t = new THREE.CanvasTexture(c);
  t.wrapS = THREE.RepeatWrapping;
  t.wrapT = THREE.RepeatWrapping;
  t.colorSpace = THREE.SRGBColorSpace;
  t.anisotropy = 8;
  t.needsUpdate = true;
  _neutralVelvet = t;
  return t;
}

export function createMaterials(lib: TextureLibrary): Materials {
  const weave = createWeaveNormal();
  const brushed = createBrushedMetalNormal();
  const checker = createCheckerMarble();
  const inlay = createMarbleInlay();
  const green = createDamaskTextures({ base: '#16301f', ornament: '#3c6647', accent: '#c8b06a', seed: 3 });
  const blue = createDamaskTextures({ base: '#152a42', ornament: '#35587c', accent: '#b9a468', seed: 5 });
  const red = createDamaskTextures({ base: '#301315', ornament: '#5a2628', accent: '#b08a4a', seed: 9 });
  const rugRed = createRug({ field: '#5e1c22', border: '#17233b', accent: '#c5a45a', light: '#e0cfa8' }, 4);
  const rugGreen = createRug({ field: '#1c3a2c', border: '#121c17', accent: '#b9974c', light: '#d9c69a' }, 6);
  const rugBlue = createRug({ field: '#1b2d4a', border: '#121a28', accent: '#b9974c', light: '#d6c8a8' }, 8);

  const woodDark = tag(
    std({
      map: tex(lib, 'dark_wood', 'diff'),
      normalMap: tex(lib, 'dark_wood', 'nor'),
      roughnessMap: tex(lib, 'dark_wood', 'rough'),
      color: 0x9a7257,
      roughness: 0.62,
      metalness: 0,
    }),
    'dark wood',
    color(0x4a2d1d),
  );

  const woodPanel = tag(
    std({
      map: tex(lib, 'dark_paneled_wood', 'diff'),
      normalMap: tex(lib, 'dark_paneled_wood', 'nor'),
      roughnessMap: tex(lib, 'dark_paneled_wood', 'rough'),
      color: 0x8a6045,
      roughness: 0.55,
    }),
    'paneled wood',
    color(0x3e2417),
  );

  const woodWalnut = tag(
    std({
      map: tex(lib, 'american_walnut_veneer', 'diff'),
      normalMap: tex(lib, 'american_walnut_veneer', 'nor'),
      roughnessMap: tex(lib, 'american_walnut_veneer', 'rough'),
      color: 0xa9764f,
      roughness: 0.5,
    }),
    'walnut',
    color(0x5a3420),
  );

  const woodOak = tag(
    std({
      map: tex(lib, 'oak_wood_planks', 'diff'),
      normalMap: tex(lib, 'oak_wood_planks', 'nor'),
      roughnessMap: tex(lib, 'oak_wood_planks', 'rough'),
      color: 0xb08a60,
      roughness: 0.58,
    }),
    'oak floor',
    color(0x7a5636),
  );

  const woodFloor = tag(
    std({
      map: tex(lib, 'herringbone_parquet', 'diff'),
      normalMap: tex(lib, 'herringbone_parquet', 'nor'),
      roughnessMap: tex(lib, 'herringbone_parquet', 'rough'),
      color: 0x9a6e48,
      roughness: 0.44,
    }),
    'parquet',
    color(0x654226),
  );

  const woodBlack = tag(
    phys({
      color: 0x0c0b0a,
      roughness: 0.2,
      metalness: 0.15,
      clearcoat: 0.9,
      clearcoatRoughness: 0.18,
      normalMap: brushed,
      normalScale: new THREE.Vector2(0.15, 0.15),
    }),
    'black lacquer',
    color(0x0c0b0a),
  );

  const brass = tag(
    std({
      color: 0xb08a3e,
      metalness: 1,
      roughness: 0.32,
      normalMap: brushed,
      normalScale: new THREE.Vector2(0.35, 0.35),
    }, 1.25),
    'brass',
    color(0xb08a3e),
  );

  const gold = tag(
    std({ color: 0xd1ab4e, metalness: 1, roughness: 0.24, normalMap: brushed, normalScale: new THREE.Vector2(0.18, 0.18) }, 1.3),
    'gold',
    color(0xd1ab4e),
  );

  const iron = tag(std({ color: 0x1a1a1c, metalness: 0.85, roughness: 0.48 }, 0.9), 'iron', color(0x1a1a1c));
  const silver = tag(std({ color: 0xc3c7cb, metalness: 1, roughness: 0.22 }, 1.3), 'silver', color(0xc3c7cb));

  const marbleCream = tag(
    std({
      map: tex(lib, 'marble_01', 'diff'),
      normalMap: tex(lib, 'marble_01', 'nor'),
      roughnessMap: tex(lib, 'marble_01', 'rough'),
      color: 0xd6cbb6,
      roughness: 0.3,
      metalness: 0,
    }, 0.6),
    'cream marble',
    color(0xcabfa8),
  );

  const marbleDark = tag(
    std({
      map: tex(lib, 'marble_01', 'diff'),
      normalMap: tex(lib, 'marble_01', 'nor'),
      roughnessMap: tex(lib, 'marble_01', 'rough'),
      color: 0x2a2b30,
      roughness: 0.24,
      metalness: 0.05,
    }, 0.85),
    'dark marble',
    color(0x24252a),
  );

  const marbleChecker = tag(
    std({
      map: checker.map,
      roughnessMap: checker.rough,
      color: 0xffffff,
      roughness: 0.34,
      metalness: 0,
    }, 0.55),
    'checker marble',
    color(0xb0aa9c),
  );

  const marbleInlay = tag(
    std({
      map: inlay,
      transparent: true,
      alphaTest: 0.08,
      roughness: 0.28,
      metalness: 0.05,
      depthWrite: false,
      polygonOffset: true,
      polygonOffsetFactor: -1,
    }, 0.7),
    'marble inlay',
    color(0xcabfa8),
  );

  const wallpaperGreen = tag(
    std({ map: green.map, normalMap: green.normal, normalScale: new THREE.Vector2(0.45, 0.45), color: 0xffffff, roughness: 0.92 }, 0.3),
    'green damask',
    color(0x2a4a35),
  );
  const wallpaperBlue = tag(
    std({ map: blue.map, normalMap: blue.normal, normalScale: new THREE.Vector2(0.45, 0.45), color: 0xffffff, roughness: 0.92 }, 0.3),
    'blue damask',
    color(0x2a4260),
  );
  const wallpaperRed = tag(
    std({ map: red.map, normalMap: red.normal, normalScale: new THREE.Vector2(0.45, 0.45), color: 0xffffff, roughness: 0.92 }, 0.3),
    'red damask',
    color(0x4a2226),
  );

  const plasterCream = tag(
    std({ color: 0xd3c5ac, roughness: 0.9, normalMap: weave, normalScale: new THREE.Vector2(0.12, 0.12) }, 0.35),
    'plaster',
    color(0xc9bca3),
  );
  const plasterWarm = tag(
    std({ color: 0xc4ae8c, roughness: 0.88, normalMap: weave, normalScale: new THREE.Vector2(0.1, 0.1) }, 0.35),
    'warm plaster',
    color(0xb9a17e),
  );
  const ceilingCream = tag(std({ color: 0xded2bc, roughness: 0.95 }, 0.25), 'ceiling', color(0xd4c8b1));

  const velvetRed = tag(
    phys({
      map: neutralVelvet(lib),
      normalMap: tex(lib, 'velour_velvet', 'nor'),
      color: 0xa82834,
      roughness: 0.82,
      sheen: 0.85,
      sheenRoughness: 0.55,
      sheenColor: new THREE.Color(0xff7a72),
      side: THREE.DoubleSide,
    }, 0.45),
    'red velvet',
    color(0x7a1a24),
  );
  const velvetGreen = tag(
    phys({
      map: neutralVelvet(lib),
      normalMap: tex(lib, 'velour_velvet', 'nor'),
      color: 0x265238,
      roughness: 0.82,
      sheen: 0.8,
      sheenRoughness: 0.55,
      sheenColor: new THREE.Color(0x7fd6a4),
      side: THREE.DoubleSide,
    }, 0.45),
    'green velvet',
    color(0x1b3f2d),
  );
  const velvetBlue = tag(
    phys({
      map: neutralVelvet(lib),
      normalMap: tex(lib, 'velour_velvet', 'nor'),
      color: 0x27446e,
      roughness: 0.82,
      sheen: 0.8,
      sheenRoughness: 0.55,
      sheenColor: new THREE.Color(0x7fa6e0),
      side: THREE.DoubleSide,
    }, 0.45),
    'blue velvet',
    color(0x1a2f52),
  );
  const velvetCream = tag(
    phys({
      map: neutralVelvet(lib),
      normalMap: tex(lib, 'velour_velvet', 'nor'),
      color: 0xd8c8a8,
      roughness: 0.85,
      sheen: 0.55,
      sheenRoughness: 0.6,
      sheenColor: new THREE.Color(0xfff0d0),
      side: THREE.DoubleSide,
    }, 0.45),
    'cream velvet',
    color(0xc2b090),
  );

  const leatherBrown = tag(
    std({
      map: tex(lib, 'brown_leather', 'diff'),
      normalMap: tex(lib, 'brown_leather', 'nor'),
      roughnessMap: tex(lib, 'brown_leather', 'rough'),
      color: 0x7a4c30,
      roughness: 0.55,
    }, 0.6),
    'brown leather',
    color(0x5e3822),
  );
  const leatherGreen = tag(
    std({
      map: tex(lib, 'brown_leather', 'diff'),
      normalMap: tex(lib, 'brown_leather', 'nor'),
      roughnessMap: tex(lib, 'brown_leather', 'rough'),
      color: 0x35503c,
      roughness: 0.55,
    }, 0.6),
    'green leather',
    color(0x2c4534),
  );

  const rugRedMat = tag(
    std({ map: rugRed.map, normalMap: rugRed.normal, normalScale: new THREE.Vector2(0.35, 0.35), roughness: 0.95 }, 0.25),
    'crimson rug',
    color(0x5a1f25),
  );
  const rugGreenMat = tag(
    std({ map: rugGreen.map, normalMap: rugGreen.normal, normalScale: new THREE.Vector2(0.35, 0.35), roughness: 0.95 }, 0.25),
    'emerald rug',
    color(0x1f3a2c),
  );
  const rugBlueMat = tag(
    std({ map: rugBlue.map, normalMap: rugBlue.normal, normalScale: new THREE.Vector2(0.35, 0.35), roughness: 0.95 }, 0.25),
    'sapphire rug',
    color(0x1e304c),
  );

  const ceramicWhite = tag(
    phys({ color: 0xe6ded0, roughness: 0.18, clearcoat: 0.6, clearcoatRoughness: 0.1, envMapIntensity: 1.0 }),
    'porcelain',
    color(0xe0d8c8),
  );
  const ceramicBlue = tag(
    phys({ color: 0x274a6a, roughness: 0.2, clearcoat: 0.5, clearcoatRoughness: 0.12, envMapIntensity: 1.0 }),
    'blue porcelain',
    color(0x274a6a),
  );

  const glass = tag(
    phys({
      color: 0xaec8d8,
      transparent: true,
      opacity: 0.16,
      roughness: 0.05,
      metalness: 0,
      clearcoat: 1,
      clearcoatRoughness: 0.04,
      depthWrite: false,
      side: THREE.DoubleSide,
    }, 1.4),
    'glass',
    color(0xaec8d8),
  );

  const mirror = tag(
    std({ color: 0xd7dde0, metalness: 1, roughness: 0.03, envMapIntensity: 1.6 }),
    'mirror',
    color(0xd7dde0),
  );

  const paper = tag(std({ color: 0xe3d9c2, roughness: 0.9 }, 0.25), 'paper', color(0xdbd0b8));

  const whiteStatue = tag(
    phys({ color: 0xd8d2c4, roughness: 0.52, clearcoat: 0.15, clearcoatRoughness: 0.5, normalMap: weave, normalScale: new THREE.Vector2(0.12, 0.12) }, 0.5),
    'statue marble',
    color(0xd2ccbd),
  );

  const blackFabric = tag(std({ color: 0x121212, roughness: 0.95 }, 0.2), 'black fabric', color(0x121212));

  const flame = new THREE.MeshBasicMaterial({ color: new THREE.Color(0xffb45c).multiplyScalar(4), toneMapped: false });
  flame.name = 'flame';
  const candle = tag(std({ color: 0xefe4cc, roughness: 0.65 }, 0.3), 'candle', color(0xefe4cc));
  const ember = new THREE.MeshBasicMaterial({ color: new THREE.Color(0xff5a18).multiplyScalar(2.2), toneMapped: false });
  ember.name = 'ember';

  const bookPalette = [
    0x4a1c1c, 0x1d3a2c, 0x1c2c4a, 0x5a4420, 0x2a1a12, 0x6b2e2a, 0x243b34, 0x3a2a4a, 0x7a5a2a, 0x1a1a1a,
  ];
  const books = bookPalette.map((c, i) =>
    tag(std({ color: c, roughness: 0.82 }, 0.3), `book ${i}`, color(c)),
  );

  const paintings = [0, 1, 2, 3, 4, 5].map((i) => {
    const clothes = ['#24352c', '#4a1f22', '#1d2c44', '#3a2a1c', '#2c1d35', '#3a3a2a'][i];
    return tag(
      std({ map: createPortrait(100 + i * 17, clothes), roughness: 0.68 }, 0.35),
      `painting ${i}`,
      color(0x6a5138),
    );
  });

  const balloonColors = [0xd8343a, 0x2e6bd8, 0x2f9a4a, 0xe8c33a, 0x8a3fb0, 0x2fb6b0, 0xe07a2a, 0xe05a8a];
  const balloons = balloonColors.map((c, i) =>
    tag(
      phys({ color: c, roughness: 0.12, clearcoat: 1, clearcoatRoughness: 0.06, metalness: 0.05, envMapIntensity: 1.4 }),
      `balloon ${i}`,
      color(c),
    ),
  );

  const buntingColors = [0xc23a3a, 0xd9c04a, 0x2f7a4a, 0x2f5fa8, 0x8a4aa8, 0xe08a3a];
  const bunting = buntingColors.map((c, i) =>
    tag(std({ color: c, roughness: 0.9, side: THREE.DoubleSide }, 0.3), `bunting ${i}`, color(c)),
  );

  const curtainReds = [velvetRed, velvetGreen, velvetBlue, velvetCream];

  const all: THREE.Material[] = [
    woodDark,
    woodPanel,
    woodWalnut,
    woodOak,
    woodFloor,
    woodBlack,
    brass,
    gold,
    iron,
    silver,
    marbleCream,
    marbleDark,
    marbleChecker,
    marbleInlay,
    wallpaperGreen,
    wallpaperBlue,
    wallpaperRed,
    plasterCream,
    plasterWarm,
    ceilingCream,
    velvetRed,
    velvetGreen,
    velvetBlue,
    velvetCream,
    leatherBrown,
    leatherGreen,
    rugRedMat,
    rugGreenMat,
    rugBlueMat,
    ceramicWhite,
    ceramicBlue,
    glass,
    mirror,
    paper,
    whiteStatue,
    blackFabric,
    flame,
    candle,
    ember,
    ...books,
    ...paintings,
    ...balloons,
    ...bunting,
  ];

  return {
    woodDark,
    woodPanel,
    woodWalnut,
    woodOak,
    woodFloor,
    woodBlack,
    brass,
    gold,
    iron,
    silver,
    marbleCream,
    marbleDark,
    marbleChecker,
    marbleInlay,
    wallpaperGreen,
    wallpaperBlue,
    wallpaperRed,
    plasterCream,
    plasterWarm,
    ceilingCream,
    velvetRed,
    velvetGreen,
    velvetBlue,
    velvetCream,
    leatherBrown,
    leatherGreen,
    rugRed: rugRedMat,
    rugGreen: rugGreenMat,
    rugBlue: rugBlueMat,
    ceramicWhite,
    ceramicBlue,
    glass,
    mirror,
    paper,
    whiteStatue,
    blackFabric,
    flame,
    candle,
    ember,
    books,
    paintings,
    balloons,
    bunting,
    curtainReds,
    all,
  };
}
