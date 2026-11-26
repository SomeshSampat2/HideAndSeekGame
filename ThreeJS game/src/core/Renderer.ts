import * as THREE from 'three';
import {
  EffectComposer,
  RenderPass,
  EffectPass,
  NormalPass,
  SSAOEffect,
  BloomEffect,
  ToneMappingEffect,
  ToneMappingMode,
  VignetteEffect,
  NoiseEffect,
  SMAAEffect,
  SMAAPreset,
  EdgeDetectionMode,
  BlendFunction,
} from 'postprocessing';
import { clamp } from './utils';

export type Quality = 'low' | 'balanced' | 'medium' | 'high' | 'custom';
export type GeometryDetail = 'low' | 'high';
export type ShadowLevel = 'off' | 'low' | 'high';

export interface GraphicsSettings {
  quality: Quality;
  shadows: ShadowLevel;
  ssao: boolean;
  bloom: boolean;
  antialias: boolean;
  grain: boolean;
  atmosphere: boolean;
  renderScale: number;
  geometry: GeometryDetail;
}

export const GRAPHICS_PRESETS: Record<'low' | 'balanced' | 'medium' | 'high', Omit<GraphicsSettings, 'quality' | 'geometry'>> = {
  low: {
    shadows: 'off',
    ssao: false,
    bloom: false,
    antialias: false,
    grain: false,
    atmosphere: false,
    renderScale: 0.65,
  },
  balanced: {
    shadows: 'low',
    ssao: false,
    bloom: true,
    antialias: true,
    grain: false,
    atmosphere: true,
    renderScale: 0.8,
  },
  medium: {
    shadows: 'low',
    ssao: false,
    bloom: true,
    antialias: true,
    grain: true,
    atmosphere: true,
    renderScale: 0.85,
  },
  high: {
    shadows: 'high',
    ssao: true,
    bloom: true,
    antialias: true,
    grain: true,
    atmosphere: true,
    renderScale: 1.0,
  },
};

export class Renderer {
  readonly renderer: THREE.WebGLRenderer;
  readonly canvas: HTMLCanvasElement;
  quality: Quality = 'balanced';
  graphics: GraphicsSettings = { quality: 'balanced', ...GRAPHICS_PRESETS.balanced, geometry: 'low' };

  private composer!: EffectComposer;
  private scene!: THREE.Scene;
  private camera!: THREE.PerspectiveCamera;
  private pixelScale = 1;

  constructor(canvas: HTMLCanvasElement) {
    this.canvas = canvas;
    this.renderer = new THREE.WebGLRenderer({
      canvas,
      antialias: false,
      powerPreference: 'high-performance',
      stencil: false,
      alpha: false,
      preserveDrawingBuffer: false,
    });
    this.renderer.setPixelRatio(Math.min(window.devicePixelRatio || 1, 2));
    this.renderer.outputColorSpace = THREE.SRGBColorSpace;
    this.renderer.toneMapping = THREE.NoToneMapping;
    this.renderer.shadowMap.enabled = true;
    this.renderer.shadowMap.type = THREE.PCFSoftShadowMap;
    this.renderer.setClearColor(0x050505, 1);
    this.renderer.info.autoReset = true;
    this.resize();
  }

  init(scene: THREE.Scene, camera: THREE.PerspectiveCamera): void {
    this.scene = scene;
    this.camera = camera;
    this.buildComposer();
  }

  private buildComposer(): void {
    if (this.composer) this.composer.dispose();
    const g = this.graphics;
    const composer = new EffectComposer(this.renderer, {
      frameBufferType: THREE.HalfFloatType,
      stencilBuffer: false,
      depthBuffer: true,
    });
    composer.setSize(window.innerWidth, window.innerHeight);

    const renderPass = new RenderPass(this.scene, this.camera);
    composer.addPass(renderPass);

    const effects: import('postprocessing').Effect[] = [];

    if (g.ssao) {
      const high = g.quality === 'high';
      const normalPass = new NormalPass(this.scene, this.camera, {
        resolutionScale: high ? 1.0 : 0.5,
      });
      composer.addPass(normalPass);
      const ssao = new SSAOEffect(this.camera, normalPass.texture, {
        samples: high ? 16 : 9,
        rings: high ? 7 : 5,
        radius: 0.11,
        intensity: 1.25,
        bias: 0.025,
        fade: 0.012,
        luminanceInfluence: 0.62,
        color: new THREE.Color(0x070604),
        worldDistanceThreshold: 20,
        worldDistanceFalloff: 2,
        worldProximityThreshold: 0.15,
        worldProximityFalloff: 0.15,
        resolutionScale: high ? 1.0 : 0.5,
      });
      effects.push(ssao);
    }

    if (g.bloom) {
      const bloom = new BloomEffect({
        luminanceThreshold: 1.1,
        luminanceSmoothing: 0.32,
        intensity: 0.16,
        mipmapBlur: true,
        radius: 0.62,
        levels: 7,
      });
      effects.push(bloom);
    }

    const tone = new ToneMappingEffect({ mode: ToneMappingMode.ACES_FILMIC });
    effects.push(tone);

    const vignette = new VignetteEffect({ offset: 0.32, darkness: 0.58 });
    effects.push(vignette);

    if (g.grain) {
      const noise = new NoiseEffect({ blendFunction: BlendFunction.SCREEN, premultiply: true });
      noise.blendMode.opacity.value = 0.035;
      effects.push(noise);
    }

    if (g.antialias) {
      const smaa = new SMAAEffect({
        preset: g.quality === 'high' ? SMAAPreset.HIGH : SMAAPreset.MEDIUM,
        edgeDetectionMode: EdgeDetectionMode.COLOR,
      });
      effects.push(smaa);
    }

    const effectPass = new EffectPass(this.camera, ...effects);
    composer.addPass(effectPass);
    this.composer = composer;
  }

  applyGraphics(g: GraphicsSettings): void {
    this.graphics = {
      quality: g.quality,
      shadows: g.shadows,
      ssao: g.ssao,
      bloom: g.bloom,
      antialias: g.antialias,
      grain: g.grain,
      atmosphere: g.atmosphere,
      renderScale: clamp(g.renderScale, 0.5, 1),
      geometry: g.geometry,
    };
    this.quality = g.quality;
    this.pixelScale = this.graphics.renderScale;
    this.renderer.shadowMap.enabled = this.graphics.shadows !== 'off';
    this.resize();
    this.buildComposer();
  }

  setQuality(q: 'low' | 'balanced' | 'medium' | 'high'): void {
    this.applyGraphics({ quality: q, ...GRAPHICS_PRESETS[q], geometry: this.graphics.geometry });
  }

  setPixelScale(scale: number): void {
    this.graphics.renderScale = clamp(scale, 0.5, 1);
    this.pixelScale = this.graphics.renderScale;
    this.resize();
  }

  resize(): void {
    const w = window.innerWidth;
    const h = window.innerHeight;
    this.renderer.setPixelRatio(Math.min(window.devicePixelRatio || 1, 2) * this.pixelScale);
    this.renderer.setSize(w, h, false);
    if (this.composer) {
      this.composer.setSize(w, h);
    }
  }

  render(dt: number): void {
    this.composer.render(dt);
  }

  samplePixel(cssX: number, cssY: number, block = 5): { r: number; g: number; b: number } | null {
    const gl = this.renderer.getContext();
    const rect = this.canvas.getBoundingClientRect();
    const scaleX = this.canvas.width / rect.width;
    const scaleY = this.canvas.height / rect.height;
    const px = Math.floor((cssX - rect.left) * scaleX);
    const py = Math.floor(this.canvas.height - (cssY - rect.top) * scaleY);
    const size = block;
    const x0 = clamp(px - Math.floor(size / 2), 0, this.canvas.width - size);
    const y0 = clamp(py - Math.floor(size / 2), 0, this.canvas.height - size);
    const buf = new Uint8Array(size * size * 4);
    this.renderer.setRenderTarget(null);
    gl.readPixels(x0, y0, size, size, gl.RGBA, gl.UNSIGNED_BYTE, buf);
    let r = 0;
    let g = 0;
    let b = 0;
    let n = 0;
    for (let i = 0; i < buf.length; i += 4) {
      r += buf[i];
      g += buf[i + 1];
      b += buf[i + 2];
      n++;
    }
    if (n === 0) return null;
    return { r: r / n / 255, g: g / n / 255, b: b / n / 255 };
  }

  get info(): { calls: number; triangles: number } {
    const r = this.renderer.info.render;
    return { calls: r.calls, triangles: r.triangles };
  }
}
