import { ColorWheel } from './ColorWheel';
import type { PaintSystem } from '../player/PaintSystem';
import type { PoseName } from '../player/Character';
import { formatTime, clamp } from '../core/utils';
import { GRAPHICS_PRESETS, type GraphicsSettings, type ShadowLevel } from '../core/Renderer';

export type PlayerRole = 'hider' | 'hunter';

export interface UIHandlers {
  onPlay: () => void;
  onRole: (role: PlayerRole) => void;
  onResume: () => void;
  onRestart: () => void;
  onQuit: () => void;
  onRetry: () => void;
  onMenu: () => void;
  onQuality: (q: 'low' | 'balanced' | 'medium' | 'high') => void;
  onGraphics: (g: GraphicsSettings) => void;
  onVolume: (v: number) => void;
  onSensitivity: (v: number) => void;
  onInvert: (v: boolean) => void;
  onPaintDone: () => void;
  onPaintReset: () => void;
  onPose: (pose: PoseName) => void;
  onEyedropper: (on: boolean) => void;
}

interface UISettings extends GraphicsSettings {
  volume: number;
  sensitivity: number;
  invert: boolean;
}

export interface ResultData {
  won: boolean;
  grade: string;
  title: string;
  sub: string;
  kicker: string;
  time: string;
  blend: string;
  poses: string;
  closeCalls: string;
  quote: string;
  statLabels?: [string, string, string, string];
  gradeLabel?: string;
  retryLabel?: string;
}

const PALETTE = [
  '#C8B89A', '#EFE9DC', '#1C3A2A', '#2A4260',
  '#4A2226', '#3A2417', '#C9A24A', '#1A1A1C',
  '#D8CBB3', '#8C1F2A', '#2F7A4A', '#2F5FA8',
  '#E3C06A', '#7A5A3A', '#B9B3A4', '#E8DCC0',
  '#7CC24A', '#FFB7D0', '#8C8F88', '#2F8F9A',
];

const TIPS = [
  'Tip: sample the lit side and the shadow side of a surface, then paint a gradient between them.',
  'Tip: a perfect colour still fails if your silhouette says “person”. Curl up or lie flat.',
  'Tip: the eyedropper samples the real rendered light. Sample the surface in shadow, not just the surface.',
  'Tip: paint stops matching when you move into a different pool of light.',
  'Tip: the seeker’s lantern is the only light he carries. Listen before you look.',
];

function formatBrush(v: number): string {
  const cm = v / 10;
  return `${Number.isInteger(cm) ? cm.toFixed(0) : cm.toFixed(1)} cm`;
}

const POSE_LABELS: Record<PoseName, string> = {
  stand: 'Stand',
  crouch: 'Crouch',
  curl: 'Curl',
  lie: 'Lie flat',
  sit: 'Sit',
  aim: 'Aim',
};

export class UI {
  readonly handlers: UIHandlers;
  paint: PaintSystem | null = null;
  private wheel: ColorWheel;
  private role: PlayerRole = 'hider';
  private currentPose: PoseName = 'stand';
  private poseOpen = false;
  private poseIndex = 0;
  private poseMove = 0;
  private swatchEls: HTMLButtonElement[] = [];
  private recent: string[] = [];
  private bannerTimer = 0;
  private toastTimer = 0;
  private tipTimer = 0;
  private tipIndex = 0;
  private tool: 'brush' | 'eyedropper' = 'brush';
  private tips: string[] = TIPS;
  private lastAmmo = -1;
  private lastReloading = false;
  private lastRemaining = -1;
  private hitTimer = 0;
  private settings: UISettings = {
    quality: 'balanced',
    ...GRAPHICS_PRESETS.balanced,
    geometry: 'low',
    volume: 80,
    sensitivity: 100,
    invert: false,
  };

  private $ = <T extends HTMLElement>(id: string): T => document.getElementById(id) as T;
  private loading = this.$('loading');
  private menu = this.$('menu');
  private hud = this.$('hud');
  private paintUi = this.$('paint-ui');
  private poseWheel = this.$('pose-wheel');
  private pause = this.$('pause');
  private results = this.$('results');
  private settingsModal = this.$('settings-modal');
  private toastEl = this.$('toast');
  private banner = this.$('banner');
  private seekNote = this.$('seek-note');
  private dangerVignette = this.$('vignette-danger');
  private flashEl = this.$('white-flash');
  private fadeEl = this.$('black-fade');
  private timerEl = this.$('timer');
  private timerFill = this.$('timer-fill');
  private phaseLabel = this.$('phase-label');
  private roomName = this.$('room-name');
  private objective = this.$('objective');
  private poseName = this.$('pose-name');
  private blendValue = this.$('blend-value');
  private blendArc = this.$('blend-arc') as unknown as SVGCircleElement;
  private detection = this.$('detection');
  private detFill = this.$('det-fill');
  private remaining = this.$('remaining');
  private hint = this.$('hint');
  private crosshair = this.$('crosshair');
  private hitMarkerEl = this.$('hit-marker');
  private ammoBlock = this.$('ammo-block');
  private ammoCount = this.$('ammo-count');
  private ammoLabel = this.$('ammo-label');
  private noiseFill = this.$('noise-fill');
  private remainingLabel = this.$('remaining-label');
  private seekNoteLabel = this.$('seek-note-label');
  private roleButtons = Array.from(document.querySelectorAll<HTMLButtonElement>('.role-card'));
  private menuControlsHider = this.$('menu-controls-hider');
  private menuControlsHunter = this.$('menu-controls-hunter');
  private howHider = this.$('how-hider');
  private howHunter = this.$('how-hunter');
  private paintPhase = this.$('paint-phase');
  private paintTimer = this.$('paint-timer');
  private hexValue = this.$('hex-value');
  private hexChip = this.$('hex-chip');
  private valuePreview = this.$('value-preview');
  private valueSlider = this.$('value-slider') as HTMLInputElement;
  private swatches = this.$('swatches');
  private roughSlider = this.$('rough-slider') as HTMLInputElement;
  private metalSlider = this.$('metal-slider') as HTMLInputElement;
  private brushSlider = this.$('brush-slider') as HTMLInputElement;
  private opacitySlider = this.$('opacity-slider') as HTMLInputElement;
  private roughVal = this.$('rough-val');
  private metalVal = this.$('metal-val');
  private brushVal = this.$('brush-val');
  private opacityVal = this.$('opacity-val');
  private toolBrush = this.$('tool-brush');
  private toolEyedropper = this.$('tool-eyedropper');
  private paintTip = this.$('paint-tip');
  private paintBlend = this.$('paint-blend');
  private poseHint = document.querySelector('.pose-hint') as HTMLElement;
  private poseItems = Array.from(document.querySelectorAll<HTMLButtonElement>('.pose-item'));
  private brushPresets = Array.from(document.querySelectorAll<HTMLButtonElement>('.brush-presets button'));

  constructor(handlers: UIHandlers) {
    this.handlers = handlers;
    this.wheel = new ColorWheel(this.$('color-wheel') as HTMLCanvasElement, (hex) => {
      this.paint?.setColor(hex);
      this.syncColorLabels(hex);
      this.markSwatch(hex);
    });
    this.bind();
    this.renderSwatches();
    this.wheel.setColor('#C8B89A');
    this.syncColorLabels('#C8B89A');
    this.setSettings(this.settings);
    this.loading.classList.add('visible');
    this.startTips();
  }

  private bind(): void {
    this.$('btn-play').addEventListener('click', () => this.handlers.onPlay());
    for (const button of this.roleButtons) {
      button.addEventListener('click', () => {
        const role = button.dataset.role as PlayerRole;
        this.setRole(role);
        this.handlers.onRole(role);
      });
    }
    this.$('btn-how').addEventListener('click', () => this.openPanel('how-panel'));
    this.$('btn-settings').addEventListener('click', () => this.openPanel('settings-panel'));
    for (const el of Array.from(document.querySelectorAll<HTMLElement>('[data-close]'))) {
      el.addEventListener('click', () => {
        const id = el.dataset.close!;
        document.getElementById(id)?.classList.remove('open');
      });
    }

    this.$('btn-resume').addEventListener('click', () => this.handlers.onResume());
    this.$('btn-restart').addEventListener('click', () => this.handlers.onRestart());
    this.$('btn-quit').addEventListener('click', () => this.handlers.onQuit());
    this.$('btn-pause-settings').addEventListener('click', () => this.showSettingsModal());
    this.$('btn-settings-close').addEventListener('click', () => this.hideSettingsModal());

    this.$('btn-retry').addEventListener('click', () => this.handlers.onRetry());
    this.$('btn-menu').addEventListener('click', () => this.handlers.onMenu());

    this.$('btn-paint-done').addEventListener('click', () => this.handlers.onPaintDone());
    this.$('btn-reset-paint').addEventListener('click', () => {
      this.paint?.reset();
      this.handlers.onPaintReset();
      this.toast('Body stripped back to white');
    });
    this.$('btn-eyedropper').addEventListener('click', () => this.setTool('eyedropper'));
    this.toolBrush.addEventListener('click', () => this.setTool('brush'));
    this.toolEyedropper.addEventListener('click', () => this.setTool('eyedropper'));

    this.valueSlider.addEventListener('input', () => {
      this.wheel.setValue(Number(this.valueSlider.value) / 100);
    });
    this.roughSlider.addEventListener('input', () => {
      const v = Number(this.roughSlider.value);
      this.roughVal.textContent = `${v}%`;
      this.paint?.setRoughness(v / 100);
    });
    this.metalSlider.addEventListener('input', () => {
      const v = Number(this.metalSlider.value);
      this.metalVal.textContent = `${v}%`;
      this.paint?.setMetalness(v / 100);
    });
    this.brushSlider.addEventListener('input', () => {
      this.applyBrush(Number(this.brushSlider.value));
    });
    for (const preset of this.brushPresets) {
      preset.addEventListener('click', () => {
        this.applyBrush(Number(preset.dataset.size));
      });
    }
    this.opacitySlider.addEventListener('input', () => {
      const v = Number(this.opacitySlider.value);
      this.opacityVal.textContent = `${v}%`;
      this.paint?.setOpacity(v / 100);
    });

    const quality = this.$('set-quality') as HTMLSelectElement;
    const quality2 = this.$('set-quality-2') as HTMLSelectElement;
    const volume = this.$('set-volume') as HTMLInputElement;
    const volume2 = this.$('set-volume-2') as HTMLInputElement;
    const sens = this.$('set-sens') as HTMLInputElement;
    const sens2 = this.$('set-sens-2') as HTMLInputElement;
    const invert = this.$('set-invert') as HTMLInputElement;
    const invert2 = this.$('set-invert-2') as HTMLInputElement;
    const shadows = this.$('set-shadows') as HTMLSelectElement;
    const shadows2 = this.$('set-shadows-2') as HTMLSelectElement;
    const geometry = this.$('set-geometry') as HTMLSelectElement;
    const geometry2 = this.$('set-geometry-2') as HTMLSelectElement;
    const scale = this.$('set-scale') as HTMLInputElement;
    const scale2 = this.$('set-scale-2') as HTMLInputElement;
    const ssao = this.$('set-ssao') as HTMLInputElement;
    const ssao2 = this.$('set-ssao-2') as HTMLInputElement;
    const bloom = this.$('set-bloom') as HTMLInputElement;
    const bloom2 = this.$('set-bloom-2') as HTMLInputElement;
    const smaa = this.$('set-smaa') as HTMLInputElement;
    const smaa2 = this.$('set-smaa-2') as HTMLInputElement;
    const grain = this.$('set-grain') as HTMLInputElement;
    const grain2 = this.$('set-grain-2') as HTMLInputElement;
    const atmos = this.$('set-atmos') as HTMLInputElement;
    const atmos2 = this.$('set-atmos-2') as HTMLInputElement;

    const applyQuality = (q: string) => {
      if (q === 'custom') {
        this.settings.quality = 'custom';
        this.syncGraphics();
        this.pushGraphics();
        return;
      }
      const qq = q as 'low' | 'balanced' | 'medium' | 'high';
      this.settings = { ...this.settings, quality: qq, ...GRAPHICS_PRESETS[qq] };
      this.syncGraphics();
      this.handlers.onQuality(qq);
    };
    quality.addEventListener('change', () => applyQuality(quality.value));
    quality2.addEventListener('change', () => applyQuality(quality2.value));

    const applyCustom = (patch: Partial<GraphicsSettings>) => {
      this.settings = { ...this.settings, ...patch, quality: 'custom' };
      this.syncGraphics();
      this.pushGraphics();
    };
    shadows.addEventListener('change', () => applyCustom({ shadows: shadows.value as ShadowLevel }));
    shadows2.addEventListener('change', () => applyCustom({ shadows: shadows2.value as ShadowLevel }));
    geometry.addEventListener('change', () => applyCustom({ geometry: geometry.value as 'low' | 'high' }));
    geometry2.addEventListener('change', () => applyCustom({ geometry: geometry2.value as 'low' | 'high' }));
    scale.addEventListener('input', () => applyCustom({ renderScale: Number(scale.value) / 100 }));
    scale2.addEventListener('input', () => applyCustom({ renderScale: Number(scale2.value) / 100 }));
    ssao.addEventListener('change', () => applyCustom({ ssao: ssao.checked }));
    ssao2.addEventListener('change', () => applyCustom({ ssao: ssao2.checked }));
    bloom.addEventListener('change', () => applyCustom({ bloom: bloom.checked }));
    bloom2.addEventListener('change', () => applyCustom({ bloom: bloom2.checked }));
    smaa.addEventListener('change', () => applyCustom({ antialias: smaa.checked }));
    smaa2.addEventListener('change', () => applyCustom({ antialias: smaa2.checked }));
    grain.addEventListener('change', () => applyCustom({ grain: grain.checked }));
    grain2.addEventListener('change', () => applyCustom({ grain: grain2.checked }));
    atmos.addEventListener('change', () => applyCustom({ atmosphere: atmos.checked }));
    atmos2.addEventListener('change', () => applyCustom({ atmosphere: atmos2.checked }));

    const applyVolume = (v: number) => {
      this.settings.volume = v;
      volume.value = String(v);
      volume2.value = String(v);
      this.handlers.onVolume(v / 100);
    };
    volume.addEventListener('input', () => applyVolume(Number(volume.value)));
    volume2.addEventListener('input', () => applyVolume(Number(volume2.value)));

    const applySens = (v: number) => {
      this.settings.sensitivity = v;
      sens.value = String(v);
      sens2.value = String(v);
      this.handlers.onSensitivity(v / 100);
    };
    sens.addEventListener('input', () => applySens(Number(sens.value)));
    sens2.addEventListener('input', () => applySens(Number(sens2.value)));

    const applyInvert = (v: boolean) => {
      this.settings.invert = v;
      invert.checked = v;
      invert2.checked = v;
      this.handlers.onInvert(v);
    };
    invert.addEventListener('change', () => applyInvert(invert.checked));
    invert2.addEventListener('change', () => applyInvert(invert2.checked));

    for (const item of this.poseItems) {
      item.addEventListener('click', () => {
        const pose = item.dataset.pose as PoseName;
        this.selectPose(pose);
        this.closePoseWheel(true);
      });
    }

    window.addEventListener('mousemove', (e) => {
      if (!this.poseOpen) return;
      this.poseMove += e.movementX;
      if (Math.abs(this.poseMove) > 38) {
        const dir = Math.sign(this.poseMove);
        this.poseMove = 0;
        this.poseIndex = (this.poseIndex + dir + this.poseItems.length) % this.poseItems.length;
        this.highlightPose();
      }
    });
  }

  private openPanel(id: string): void {
    document.getElementById('how-panel')?.classList.remove('open');
    document.getElementById('settings-panel')?.classList.remove('open');
    document.getElementById(id)?.classList.add('open');
  }

  private startTips(): void {
    this.tipTimer = window.setInterval(() => {
      this.tipIndex = (this.tipIndex + 1) % this.tips.length;
      const el = document.getElementById('load-tip');
      if (el) el.textContent = this.tips[this.tipIndex];
    }, 4200);
  }

  setLoading(progress: number, label?: string): void {
    const pct = clamp(Math.round(progress * 100), 0, 100);
    const fill = document.getElementById('load-fill');
    const p = document.getElementById('load-pct');
    const l = document.getElementById('load-label');
    if (fill) fill.style.width = `${pct}%`;
    if (p) p.textContent = `${pct}%`;
    if (label && l) l.textContent = label;
  }

  hideLoading(): void {
    this.loading.classList.remove('visible');
    window.clearInterval(this.tipTimer);
    window.setTimeout(() => {
      this.loading.style.display = 'none';
    }, 500);
  }

  showMenu(): void {
    this.hideAll();
    this.menu.classList.add('visible');
    document.getElementById('how-panel')?.classList.remove('open');
    document.getElementById('settings-panel')?.classList.remove('open');
  }

  setRole(role: PlayerRole): void {
    this.role = role;
    const hunter = role === 'hunter';
    document.body.classList.toggle('role-hunter', hunter);
    for (const button of this.roleButtons) button.classList.toggle('active', button.dataset.role === role);
    this.$('menu-sub').textContent = hunter
      ? 'Three hiders are already inside. Find them before the clock runs out.'
      : 'Paint yourself into the room. Outlast the Curator.';
    this.$('btn-play-label').textContent = hunter ? 'Become the Hunter' : 'Enter the Mansion';
    this.$('btn-play-sub').textContent = hunter ? 'Three hiders · one rifle' : 'Single-player demo';
    this.$('menu-prep').textContent = hunter ? '20s' : '90s';
    this.$('menu-hunt').textContent = hunter ? '150s' : '120s';
    this.$('menu-quarry-k').textContent = hunter ? 'HIDERS' : 'SEEKER';
    this.$('menu-quarry-v').textContent = hunter ? '3' : '1';
    this.$('how-title').textContent = hunter ? 'Become the hunter.' : 'Become the scenery.';
    this.howHider.hidden = hunter;
    this.howHunter.hidden = !hunter;
    this.$('how-note').textContent = hunter
      ? 'Find all three hiders before 150 seconds run out. One hit ends a hider. Misses cost time and ammunition.'
      : 'Survive 120 seconds after the hunt begins. If he fires and you are still in his sights, the round is over.';
    this.menuControlsHider.hidden = hunter;
    this.menuControlsHunter.hidden = !hunter;
    this.$('pause-note').textContent = hunter
      ? 'Tip: the hiders breathe. Stand still and listen before you step into the next room.'
      : "Tip: the Curator's lantern is the only light he carries. Listen for it before you see it.";
    this.crosshair.classList.toggle('hunter', hunter);
    this.setAim(false);
  }

  setAim(on: boolean): void {
    this.crosshair.classList.toggle('aim', on);
  }

  showHud(): void {
    this.menu.classList.remove('visible');
    this.results.classList.remove('visible');
    this.pause.classList.remove('visible');
    this.paintUi.classList.remove('visible');
    this.hud.classList.add('visible');
  }

  hideHud(): void {
    this.hud.classList.remove('visible');
  }

  showPaint(): void {
    this.hud.classList.remove('visible');
    this.paintUi.classList.add('visible');
    this.setTool('brush');
  }

  hidePaint(): void {
    this.paintUi.classList.remove('visible');
    this.hud.classList.add('visible');
  }

  showPause(): void {
    this.pause.classList.add('visible');
  }

  hidePause(): void {
    this.pause.classList.remove('visible');
  }

  showResults(data: ResultData): void {
    this.hideAll();
    this.results.classList.add('visible');
    this.$('result-kicker').textContent = data.kicker;
    this.$('result-title').textContent = data.title;
    this.$('result-sub').textContent = data.sub;
    this.$('grade').textContent = data.grade;
    this.$('stat-time').textContent = data.time;
    this.$('stat-blend').textContent = data.blend;
    this.$('stat-poses').textContent = data.poses;
    this.$('stat-close').textContent = data.closeCalls;
    const labels = data.statLabels ?? ['Time survived', 'Best blend', 'Poses used', 'Close calls'];
    this.$('stat-time-label').textContent = labels[0];
    this.$('stat-blend-label').textContent = labels[1];
    this.$('stat-poses-label').textContent = labels[2];
    this.$('stat-close-label').textContent = labels[3];
    this.$('grade-label').textContent = data.gradeLabel ?? 'CAMOUFLAGE RATING';
    this.$('btn-retry-label').textContent = data.retryLabel ?? 'Hide again';
    this.$('result-quote').textContent = data.quote;
    const grade = this.$('grade');
    grade.style.color = data.won ? '#e3c06a' : '#b34a3e';
  }

  hideResults(): void {
    this.results.classList.remove('visible');
  }

  showSettingsModal(): void {
    this.settingsModal.classList.add('visible');
  }

  hideSettingsModal(): void {
    this.settingsModal.classList.remove('visible');
  }

  private hideAll(): void {
    this.menu.classList.remove('visible');
    this.hud.classList.remove('visible');
    this.paintUi.classList.remove('visible');
    this.pause.classList.remove('visible');
    this.results.classList.remove('visible');
    this.settingsModal.classList.remove('visible');
    this.poseWheel.classList.remove('visible');
  }

  setSettings(s: UISettings): void {
    this.settings = { ...s };
    this.syncGraphics();
    (this.$('set-volume') as HTMLInputElement).value = String(s.volume);
    (this.$('set-volume-2') as HTMLInputElement).value = String(s.volume);
    (this.$('set-sens') as HTMLInputElement).value = String(s.sensitivity);
    (this.$('set-sens-2') as HTMLInputElement).value = String(s.sensitivity);
    (this.$('set-invert') as HTMLInputElement).checked = s.invert;
    (this.$('set-invert-2') as HTMLInputElement).checked = s.invert;
  }

  private syncGraphics(): void {
    const s = this.settings;
    const setSelect = (id: string, value: string) => {
      const el = document.getElementById(id) as HTMLSelectElement | null;
      if (el) el.value = value;
    };
    setSelect('set-quality', s.quality);
    setSelect('set-quality-2', s.quality);
    setSelect('set-shadows', s.shadows);
    setSelect('set-shadows-2', s.shadows);
    setSelect('set-geometry', s.geometry);
    setSelect('set-geometry-2', s.geometry);
    const pct = String(Math.round(s.renderScale * 100));
    for (const id of ['set-scale', 'set-scale-2']) {
      const el = document.getElementById(id) as HTMLInputElement | null;
      if (el) el.value = pct;
    }
    for (const id of ['set-scale-val', 'set-scale-val-2']) {
      const el = document.getElementById(id);
      if (el) el.textContent = `${pct}%`;
    }
    const checks: [string, boolean][] = [
      ['ssao', s.ssao],
      ['bloom', s.bloom],
      ['smaa', s.antialias],
      ['grain', s.grain],
      ['atmos', s.atmosphere],
    ];
    for (const [key, value] of checks) {
      for (const id of [`set-${key}`, `set-${key}-2`]) {
        const el = document.getElementById(id) as HTMLInputElement | null;
        if (el) el.checked = value;
      }
    }
  }

  private pushGraphics(): void {
    this.handlers.onGraphics({
      quality: this.settings.quality,
      shadows: this.settings.shadows,
      ssao: this.settings.ssao,
      bloom: this.settings.bloom,
      antialias: this.settings.antialias,
      grain: this.settings.grain,
      atmosphere: this.settings.atmosphere,
      renderScale: this.settings.renderScale,
      geometry: this.settings.geometry,
    });
  }

  setPhase(phase: 'prep' | 'hunt'): void {
    const hunter = this.role === 'hunter';
    if (phase === 'prep') {
      this.phaseLabel.textContent = hunter ? 'THE HOUSE IS CLOSING' : 'PREPARATION';
      this.phaseLabel.style.color = '#c9a24a';
      this.objective.textContent = hunter
        ? 'Three hiders are choosing their places. Wait behind the rope.'
        : 'Find a place to disappear, then paint yourself into it.';
      this.hint.innerHTML = hunter
        ? 'Listen to the house settle · Step through when the clock runs out'
        : 'Press <kbd>F</kbd> to paint · Hold <kbd>R</kbd> to pose';
      this.seekNote.classList.remove('on');
    } else {
      this.phaseLabel.textContent = 'THE HUNT';
      this.phaseLabel.style.color = '#b34a3e';
      this.objective.textContent = hunter
        ? 'Find all three hiders before the clock runs out.'
        : 'Stay still. Break his line of sight. Survive.';
      this.hint.innerHTML = hunter
        ? 'Listen for breathing · Watch for shapes that do not belong'
        : 'Do not move when the lantern sweeps past';
      this.seekNoteLabel.textContent = hunter ? 'THREE HIDERS ARE HOLDING THEIR BREATH' : 'THE CURATOR IS HUNTING';
      this.seekNote.classList.add('on');
    }
  }

  setTimer(seconds: number, total: number): void {
    this.timerEl.textContent = formatTime(seconds);
    const f = clamp(seconds / total, 0, 1);
    this.timerFill.style.width = `${f * 100}%`;
    const sand = document.getElementById('hourglass-sand');
    if (sand) sand.style.opacity = String(0.08 + f * 0.42);
    this.paintTimer.textContent = formatTime(seconds);
  }

  setPaintPhase(phase: string): void {
    this.paintPhase.textContent = phase;
  }

  setRoom(name: string): void {
    this.roomName.textContent = name;
  }

  setPose(pose: PoseName, label?: string): void {
    this.currentPose = pose;
    this.poseName.textContent = label ?? POSE_LABELS[pose] ?? pose;
    for (const item of this.poseItems) {
      item.classList.toggle('current', item.dataset.pose === pose);
    }
  }

  setBlend(score: number | null): void {
    if (score === null) {
      this.blendValue.textContent = '—';
      this.paintBlend.textContent = '—';
      this.blendArc.style.strokeDashoffset = '245';
      return;
    }
    const s = clamp(score, 0, 1);
    this.blendValue.textContent = `${Math.round(s * 100)}%`;
    this.paintBlend.textContent = `${Math.round(s * 100)}%`;
    this.paintBlend.style.color = s < 0.35 ? '#b34a3e' : s < 0.62 ? '#c9a24a' : '#7fc08a';
    this.blendArc.style.strokeDashoffset = String(245 * (1 - s));
    this.blendArc.style.stroke = s < 0.35 ? '#b34a3e' : s < 0.62 ? '#c9a24a' : '#7fc08a';
  }

  setDetection(level: number): void {
    const l = clamp(level, 0, 1);
    this.detection.classList.toggle('on', l > 0.02);
    this.detFill.style.width = `${l * 100}%`;
    this.dangerVignette.style.opacity = String(l * 0.72);
  }

  setRemaining(n: number, label?: string): void {
    if (n !== this.lastRemaining) {
      this.lastRemaining = n;
      this.remaining.textContent = String(n);
    }
    if (label) this.remainingLabel.textContent = label;
  }

  setAmmo(ammo: number, reloading: boolean): void {
    if (ammo !== this.lastAmmo) {
      this.lastAmmo = ammo;
      this.ammoCount.textContent = String(ammo);
    }
    if (reloading !== this.lastReloading) {
      this.lastReloading = reloading;
      this.ammoBlock.classList.toggle('reloading', reloading);
      this.ammoLabel.textContent = reloading ? 'RELOADING' : 'ROUNDS';
    }
  }

  setNoise(level: number): void {
    this.noiseFill.style.width = `${clamp(level, 0, 1) * 100}%`;
  }

  hitMarker(): void {
    this.hitMarkerEl.classList.add('on');
    window.clearTimeout(this.hitTimer);
    this.hitTimer = window.setTimeout(() => this.hitMarkerEl.classList.remove('on'), 150);
  }

  setHint(text: string): void {
    this.hint.innerHTML = text;
  }

  setCrosshair(on: boolean): void {
    this.crosshair.classList.toggle('on', on);
  }

  setSeekNote(on: boolean): void {
    this.seekNote.classList.toggle('on', on);
  }

  showBanner(kicker: string, text: string, duration = 2.6): void {
    this.$('banner-kicker').textContent = kicker;
    this.$('banner-text').textContent = text;
    this.banner.classList.add('on');
    window.clearTimeout(this.bannerTimer);
    this.bannerTimer = window.setTimeout(() => this.banner.classList.remove('on'), duration * 1000);
  }

  toast(text: string, duration = 2.4): void {
    this.toastEl.textContent = text;
    this.toastEl.classList.add('on');
    window.clearTimeout(this.toastTimer);
    this.toastTimer = window.setTimeout(() => this.toastEl.classList.remove('on'), duration * 1000);
  }

  flash(): void {
    this.flashEl.style.opacity = '0.9';
    window.setTimeout(() => {
      this.flashEl.style.opacity = '0';
    }, 70);
  }

  setFade(on: boolean): void {
    this.fadeEl.style.opacity = on ? '1' : '0';
  }

  setPaint(paint: PaintSystem): void {
    this.paint = paint;
    this.wheel.setColor(paint.getColorHex());
    this.valueSlider.value = String(Math.round(this.wheel.val * 100));
    this.syncColorLabels(paint.getColorHex());
    this.roughSlider.value = String(Math.round(paint.roughness * 100));
    this.metalSlider.value = String(Math.round(paint.metalness * 100));
    const brush = Math.round(paint.brushSize * 1000);
    this.brushSlider.value = String(brush);
    this.opacitySlider.value = String(Math.round(paint.brushOpacity * 100));
    this.roughVal.textContent = `${Math.round(paint.roughness * 100)}%`;
    this.metalVal.textContent = `${Math.round(paint.metalness * 100)}%`;
    this.brushVal.textContent = formatBrush(brush);
    this.highlightBrushPreset(brush);
    this.opacityVal.textContent = `${Math.round(paint.brushOpacity * 100)}%`;
  }

  setTool(tool: 'brush' | 'eyedropper'): void {
    this.tool = tool;
    this.toolBrush.classList.toggle('active', tool === 'brush');
    this.toolEyedropper.classList.toggle('active', tool === 'eyedropper');
    this.paintTip.textContent =
      tool === 'eyedropper'
        ? 'Click a lit surface in the room to lift its colour.'
        : 'Click the room to lift its colour — then check the BLEND gauge.';
    this.handlers.onEyedropper(tool === 'eyedropper');
  }

  getTool(): 'brush' | 'eyedropper' {
    return this.tool;
  }

  private applyBrush(value: number): void {
    const v = Math.max(5, Math.min(300, Math.round(value)));
    this.brushSlider.value = String(v);
    this.brushVal.textContent = formatBrush(v);
    this.highlightBrushPreset(v);
    this.paint?.setBrushSize(v / 1000);
  }

  private highlightBrushPreset(value: number): void {
    for (const preset of this.brushPresets) {
      preset.classList.toggle('active', Number(preset.dataset.size) === value);
    }
  }

  nudgeBrush(deltaCm: number): void {
    const current = Number(this.brushSlider.value) || 50;
    this.applyBrush(current + deltaCm * 10);
    this.toast(`Brush ${formatBrush(Number(this.brushSlider.value))}`, 1.0);
  }

  pickColor(hex: string): void {
    this.wheel.setColor(hex);
    this.valueSlider.value = String(Math.round(this.wheel.val * 100));
    this.paint?.setColor(hex);
    this.syncColorLabels(hex);
    this.addRecent(hex);
    this.setTool('brush');
    this.toast(`Picked ${hex.toUpperCase()}`);
  }

  private syncColorLabels(hex: string): void {
    const h = hex.toUpperCase();
    this.hexValue.textContent = h;
    this.hexChip.style.background = h;
    this.valuePreview.style.background = h;
  }

  private addRecent(hex: string): void {
    const h = hex.toUpperCase();
    this.recent = [h, ...this.recent.filter((c) => c !== h)].slice(0, 4);
    this.renderSwatches();
  }

  private renderSwatches(): void {
    const list = [...this.recent, ...PALETTE.filter((c) => !this.recent.includes(c))];
    this.swatches.innerHTML = '';
    this.swatchEls = [];
    for (const color of list) {
      const b = document.createElement('button');
      b.className = 'swatch';
      b.style.background = color;
      b.title = color;
      b.addEventListener('click', () => {
        this.wheel.setColor(color);
        this.valueSlider.value = String(Math.round(this.wheel.val * 100));
        this.paint?.setColor(color);
        this.syncColorLabels(color);
        this.markSwatch(color);
      });
      this.swatches.appendChild(b);
      this.swatchEls.push(b);
    }
  }

  private markSwatch(hex: string): void {
    const h = hex.toUpperCase();
    for (const el of this.swatchEls) {
      el.classList.toggle('active', el.title.toUpperCase() === h);
    }
  }

  openPoseWheel(current: PoseName): void {
    this.poseOpen = true;
    this.poseMove = 0;
    this.poseWheel.classList.add('visible');
    const idx = this.poseItems.findIndex((el) => el.dataset.pose === current);
    this.poseIndex = idx >= 0 ? idx : 0;
    this.highlightPose();
    if (this.poseHint) this.poseHint.textContent = 'Move mouse to choose · release to lock';
  }

  closePoseWheel(apply = true): void {
    if (!this.poseOpen) return;
    this.poseOpen = false;
    this.poseWheel.classList.remove('visible');
    if (apply) {
      const item = this.poseItems[this.poseIndex];
      if (item) this.handlers.onPose(item.dataset.pose as PoseName);
    }
  }

  getPoseWheelOpen(): boolean {
    return this.poseOpen;
  }

  private highlightPose(): void {
    this.poseItems.forEach((el, i) => el.classList.toggle('active', i === this.poseIndex));
  }

  private selectPose(pose: PoseName): void {
    const idx = this.poseItems.findIndex((el) => el.dataset.pose === pose);
    if (idx >= 0) {
      this.poseIndex = idx;
      this.highlightPose();
    }
  }
}
