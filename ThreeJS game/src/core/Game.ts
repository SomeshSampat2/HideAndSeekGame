import * as THREE from 'three';
import { RoomEnvironment } from 'three/examples/jsm/environments/RoomEnvironment.js';
import { Renderer, GRAPHICS_PRESETS, type Quality, type GraphicsSettings } from './Renderer';
import { Input } from './Input';
import { AudioEngine } from './Audio';
import { Assets } from './Assets';
import { createMaterials, type Materials } from '../world/Materials';
import { Mansion } from '../world/Mansion';
import { Character, type PoseName } from '../player/Character';
import { PlayerController } from '../player/PlayerController';
import { Seeker } from '../ai/Seeker';
import { Camouflage } from '../ai/Camouflage';
import { Hider } from '../ai/Hider';
import { HunterController, type HunterShot } from '../player/HunterController';
import { PaintDrips } from '../player/PaintDrips';
import { UI, type UIHandlers, type PlayerRole } from '../ui/UI';
import { clamp, formatTime } from './utils';

type GameState = 'boot' | 'menu' | 'prep' | 'hunt' | 'paused' | 'caught' | 'results';

interface Settings extends GraphicsSettings {
  volume: number;
  sensitivity: number;
  invert: boolean;
}

interface Stats {
  poses: Set<PoseName>;
  bestBlend: number;
  closeCalls: number;
  huntSurvived: number;
}

const PREP_TIME = 90;
const HUNT_TIME = 120;
const HUNTER_PREP_TIME = 20;
const HUNTER_HUNT_TIME = 150;
const HIDER_COUNT = 3;
const nextFrame = () => new Promise<void>((r) => requestAnimationFrame(() => r()));
const delay = (ms: number) => new Promise<void>((r) => setTimeout(r, ms));

export class Game {
  private canvas: HTMLCanvasElement;
  private scene = new THREE.Scene();
  private camera: THREE.PerspectiveCamera;
  private renderer: Renderer;
  private input: Input;
  private audio = new AudioEngine();
  private assets = new Assets();
  private materials!: Materials;
  private mansion!: Mansion;
  private character!: Character;
  private player!: PlayerController;
  private seeker!: Seeker;
  private hunter!: HunterController;
  private hiders: Hider[] = [];
  private impacts!: PaintDrips;
  private camo = new Camouflage();
  private ui: UI;

  private role: PlayerRole = 'hider';
  private hunterSpawn = new THREE.Vector3(0, 0, 4.6);
  private hunterShots = 0;
  private hunterHits = 0;
  private hunterFound = 0;
  private hunterVictoryTimer = 0;
  private boltAt = 0;
  private state: GameState = 'boot';
  private prevState: 'prep' | 'hunt' = 'prep';
  private phase: 'prep' | 'hunt' = 'prep';
  private phaseTime = PREP_TIME;
  private phaseTotal = PREP_TIME;
  private elapsed = 0;
  private lastTime = 0;
  private menuAngle = 0.55;
  private resultAngle = 0;
  private resultLight!: THREE.PointLight;
  private transitioning = false;
  private starting = false;
  private poseHeld = false;
  private pauseAt = 0;
  private caughtTimer = 0;
  private seekNoteTimer = 0;
  private blendTimer = 0;
  private roomTimer = 0;
  private hintPainted = false;
  private wasClose = false;
  private stats: Stats = { poses: new Set(['stand']), bestBlend: 0, closeCalls: 0, huntSurvived: 0 };
  private settings: Settings = { quality: 'balanced', ...GRAPHICS_PRESETS.balanced, geometry: 'low', volume: 80, sensitivity: 100, invert: false };
  private _v1 = new THREE.Vector3();
  private _v2 = new THREE.Vector3();
  private _v3 = new THREE.Vector3();
  private photo: { pos: THREE.Vector3; target: THREE.Vector3; fov: number } | null = null;
  private fps = 0;
  private fpsFrames = 0;
  private fpsTime = 0;

  constructor(canvas: HTMLCanvasElement) {
    this.canvas = canvas;
    this.camera = new THREE.PerspectiveCamera(60, window.innerWidth / window.innerHeight, 0.08, 90);
    this.camera.position.set(2, 1.7, 0);
    this.renderer = new Renderer(canvas);
    this.input = new Input(canvas);
    this.audio.setVolume(0.8);

    const handlers: UIHandlers = {
      onPlay: () => this.onPlay(),
      onRole: (role) => this.setRole(role),
      onResume: () => this.resume(),
      onRestart: () => this.onRestart(),
      onQuit: () => this.toMenu(),
      onRetry: () => this.onRetry(),
      onMenu: () => this.toMenu(),
      onQuality: (q) => this.onQuality(q),
      onGraphics: (g) => this.onGraphics(g),
      onVolume: (v) => this.onVolume(v),
      onSensitivity: (v) => this.onSensitivity(v),
      onInvert: (v) => this.onInvert(v),
      onPaintDone: () => this.exitPaint(),
      onPaintReset: () => this.audio.uiClick(),
      onPose: (p) => this.onPose(p),
      onEyedropper: (on) => {
        if (this.player) this.player.eyedropper = on;
      },
    };
    this.ui = new UI(handlers);
    this.loadSettings();
    this.loadRole();
  }

  async init(): Promise<void> {
    this.ui.setLoading(0.02, 'Reading the room');
    await nextFrame();

    this.assets.setMaxAnisotropy(this.renderer.renderer.capabilities.getMaxAnisotropy());
    await this.assets.load((l, t) => this.ui.setLoading(0.02 + (l / t) * 0.55, 'Reading the room'));
    this.ui.setLoading(0.6, 'Mixing the wallpaper');
    await nextFrame();

    this.materials = createMaterials(this.assets.textures);
    await nextFrame();

    this.ui.setLoading(0.68, 'Building the mansion');
    await nextFrame();
    this.mansion = new Mansion(this.materials, this.scene, this.settings.geometry);
    this.mansion.build();
    await nextFrame();

    this.ui.setLoading(0.84, 'Waking the Curator');
    await nextFrame();
    this.character = new Character();
    this.scene.add(this.character.rig.root);
    this.character.rig.root.position.copy(this.mansion.playerSpawn);
    this.character.rig.root.rotation.y = 0;
    this.player = new PlayerController(
      this.camera,
      this.character,
      this.input,
      this.mansion.query,
      this.mansion.colliders,
      this.canvas,
    );
    this.player.addRingTo(this.scene);
    this.player.addPaintFxTo(this.scene);
    this.seeker = new Seeker(this.scene, this.mansion.nav, this.mansion.colliders, this.mansion.query, this.mansion.waypoints);
    this.hunter = new HunterController(this.camera, this.seeker, this.input, this.mansion.query, this.mansion.colliders);
    this.ui.setLoading(0.9, 'Hiding three people');
    await nextFrame();
    this.hiders = Array.from(
      { length: HIDER_COUNT },
      (_, i) => new Hider(this.scene, this.mansion.nav, this.mansion.colliders, this.mansion.query, i),
    );
    this.impacts = new PaintDrips();
    this.scene.add(this.impacts.mesh);
    this.resultLight = new THREE.PointLight(0xffd9a0, 0, 7, 2);
    this.scene.add(this.resultLight);
    this.ui.setPaint(this.character.paint);

    this.setupEnvironment();
    this.renderer.init(this.scene, this.camera);
    this.applyGraphics();
    this.setupCallbacks();

    this.ui.setLoading(0.94, 'Setting the table');
    await nextFrame();
    this.ui.setLoading(1, 'Ready');
    await delay(320);
    this.ui.hideLoading();
    this.resetToMenu();
    this.state = 'menu';
    this.ui.showMenu();
    this.audio.setMood('menu');
    this.startLoop();
    this.setupDebug();
    (window as unknown as Record<string, unknown>).__gameReady = true;
  }

  private setupEnvironment(): void {
    const pmrem = new THREE.PMREMGenerator(this.renderer.renderer);
    const env = new RoomEnvironment();
    const rt = pmrem.fromScene(env, 0.04);
    this.scene.environment = rt.texture;
    this.scene.environmentIntensity = 0.12;
    pmrem.dispose();
  }

  private setupCallbacks(): void {
    this.input.onKey((e, down) => this.onKey(e, down));
    this.input.onClick((button) => {
      if (button !== 0) return;
      if (
        (this.state === 'prep' || this.state === 'hunt') &&
        !this.player.paintMode &&
        !this.input.pointerLocked &&
        !this.ui.getPoseWheelOpen()
      ) {
        this.input.requestPointerLock();
      }
    });
    this.input.onPointerLock((locked) => {
      this.ui.setCrosshair(locked && (this.state === 'prep' || this.state === 'hunt') && !this.player.paintMode);
      if (!locked && (this.state === 'prep' || this.state === 'hunt') && !this.player.paintMode) this.pause();
    });

    this.player.onFootstep = (surface) => this.audio.playerFootstep(surface);
    this.player.onEyedropper = () => this.sampleEyedropper();
    this.player.onSample = () => this.sampleEyedropper();
    this.player.onStrokeStart = () => this.audio.paintSlap();
    this.player.onDrip = () => this.audio.paintDrip();

    this.seeker.onFootstep = (distance) => this.seekerFootstep(distance);
    this.seeker.onAlert = () => {
      this.audio.detection();
      this.ui.toast('He heard something.', 1.8);
    };
    this.seeker.onShot = () => {
      this.audio.shot();
      this.player.addShake(0.1);
    };
    this.seeker.onCaught = () => this.onCaught();

    this.hunter.onFootstep = (surface) => this.audio.playerFootstep(surface);
    this.hunter.onShot = (shot) => this.onHunterShot(shot);
    this.hunter.onReload = () => this.audio.reload();
    this.hunter.onReloaded = () => this.audio.reloadDone();
    this.hunter.onEmpty = () => this.audio.emptyClick();

    for (const hider of this.hiders) {
      hider.onBreath = (at, volume) => this.hiderBreath(at, volume);
      hider.onFootstep = (at, volume) => this.hiderFootstep(at, volume);
      hider.onBolt = () => this.onHiderBolt();
    }

    window.addEventListener('resize', () => {
      this.camera.aspect = window.innerWidth / window.innerHeight;
      this.camera.updateProjectionMatrix();
      this.renderer.resize();
    });
  }

  /* ------------------------------------------------------------------ */
  /* Input                                                               */
  /* ------------------------------------------------------------------ */

  private onKey(e: KeyboardEvent, down: boolean): void {
    if (down && this.player.paintMode && (e.code === 'BracketLeft' || e.code === 'BracketRight')) {
      this.ui.nudgeBrush(e.code === 'BracketLeft' ? -1 : 1);
      return;
    }
    if (e.repeat) return;

    if (this.role === 'hunter') {
      if (!down) return;
      if (e.code === 'KeyR') {
        if (this.state === 'prep' || this.state === 'hunt') this.hunter.reload();
        return;
      }
      if (e.code === 'Escape') {
        if (this.state === 'paused') {
          if (performance.now() - this.pauseAt > 320) this.resume();
        } else if (this.state === 'prep' || this.state === 'hunt') {
          this.pause();
        }
      }
      return;
    }

    if (!down) {
      if (e.code === 'KeyR' && this.poseHeld) {
        this.poseHeld = false;
        this.ui.closePoseWheel();
      }
      return;
    }

    if (e.code === 'KeyF') {
      this.togglePaint();
      return;
    }
    if (e.code === 'KeyR') {
      if ((this.state === 'prep' || this.state === 'hunt') && !this.player.paintMode) {
        this.poseHeld = true;
        this.ui.openPoseWheel(this.character.getPose());
      }
      return;
    }
    if (e.code === 'KeyE' && this.player.paintMode) {
      this.ui.setTool('eyedropper');
      return;
    }
    if (e.code === 'KeyB' && this.player.paintMode) {
      this.ui.setTool('brush');
      return;
    }
    if (e.code === 'ControlLeft' || e.code === 'ControlRight') {
      this.toggleCrouch();
      return;
    }
    if (e.code === 'Escape') {
      if (this.player.paintMode) {
        this.exitPaint();
        return;
      }
      if (this.state === 'paused') {
        if (performance.now() - this.pauseAt > 320) this.resume();
        return;
      }
      if (this.state === 'prep' || this.state === 'hunt') this.pause();
    }
  }

  private toggleCrouch(): void {
    if (this.player.paintMode || this.ui.getPoseWheelOpen()) return;
    if (this.state !== 'prep' && this.state !== 'hunt') return;
    const cur = this.character.getPose();
    const target: PoseName = cur === 'crouch' ? 'stand' : 'crouch';
    if (this.player.setPose(target)) {
      this.ui.setPose(target);
      this.stats.poses.add(target);
      this.audio.uiClick();
    } else {
      this.ui.toast('Not enough room to stand.', 1.8);
    }
  }

  private onPose(pose: PoseName): void {
    if (this.state !== 'prep' && this.state !== 'hunt') return;
    if (this.player.setPose(pose)) {
      this.ui.setPose(pose);
      this.stats.poses.add(pose);
      this.audio.uiClick();
    } else {
      this.ui.toast('Not enough room to stand.', 1.8);
    }
  }

  private loadRole(): void {
    try {
      const raw = localStorage.getItem('chroma-hide-role');
      if (raw === 'hider' || raw === 'hunter') this.role = raw;
    } catch {
      /* storage unavailable */
    }
    this.ui.setRole(this.role);
  }

  private saveRole(): void {
    try {
      localStorage.setItem('chroma-hide-role', this.role);
    } catch {
      /* storage unavailable */
    }
  }

  private setRole(role: PlayerRole): void {
    this.role = role;
    this.ui.setRole(role);
    this.saveRole();
    if (this.state === 'menu' || this.state === 'boot') {
      this.character.rig.root.visible = role === 'hider';
      if (role === 'hider') this.seeker.stop();
    }
  }

  /* ------------------------------------------------------------------ */
  /* Flow                                                                */
  /* ------------------------------------------------------------------ */

  private async onPlay(): Promise<void> {
    if (this.state !== 'menu' && this.state !== 'results') return;
    if (this.transitioning || this.starting) return;
    this.input.requestPointerLock();
    await this.audio.start();
    this.audio.setMood('prep');
    this.startRound();
  }

  private startRound(): void {
    if (this.state !== 'menu' && this.state !== 'results' && this.state !== 'paused') return;
    if (this.transitioning || this.starting) return;
    this.starting = true;
    this.transitioning = true;
    this.state = 'boot';
    this.ui.hidePause();
    this.ui.hideResults();
    this.ui.hideSettingsModal();
    this.ui.hidePaint();
    this.ui.setFade(true);

    window.setTimeout(() => {
      const hunter = this.role === 'hunter';
      const prepTime = hunter ? HUNTER_PREP_TIME : PREP_TIME;
      this.resetRound();
      this.state = 'prep';
      this.phase = 'prep';
      this.phaseTime = prepTime;
      this.phaseTotal = prepTime;
      this.hintPainted = false;
      this.ui.showHud();
      this.ui.setPhase('prep');
      this.ui.setTimer(prepTime, prepTime);
      this.ui.setPaintPhase(hunter ? 'THE HOUSE IS CLOSING' : 'PREPARATION');
      this.ui.setBlend(null);
      this.ui.setDetection(0);
      this.ui.setRemaining(hunter ? HIDER_COUNT : 1, 'HIDERS REMAIN');
      this.ui.setAmmo(this.hunter.ammo, false);
      this.ui.setNoise(0);
      this.ui.setAim(false);
      this.ui.setRoom(this.roomLabel());
      this.ui.setPose('stand');
      this.ui.setFade(false);
      this.ui.showBanner(
        hunter ? 'THE HOUSE IS CLOSING' : 'THE PREPARATION',
        hunter ? 'Three hiders. One rifle.' : 'Find your place in the house.',
        3.2,
      );
      this.ui.setCrosshair(this.input.pointerLocked);
      this.audio.setMood('prep');
      this.audio.setDuck(false);
      this.audio.setDanger(0);
      this.starting = false;
      this.transitioning = false;
    }, 430);
  }

  private resetRound(): void {
    const hunter = this.role === 'hunter';
    const spawn = this.mansion.playerSpawn;
    this.player.clearPaintFx();
    this.player.setPaintFxVisible(!hunter);
    this.player.setRingVisible(false);
    this.player.exitPaintMode();
    this.character.paint.reset();
    this.character.setPose('stand');
    this.character.rig.root.visible = !hunter;
    this.character.rig.root.position.copy(spawn);
    this.character.rig.root.rotation.y = Math.PI;
    this.player.teleport(spawn.x, spawn.z);
    this.player.yaw = 0;
    this.player.pitch = 0.18;
    this.player.cameraDistance = 2.8;
    this.player.eyedropper = false;
    this.player.resetCamera();
    this.seeker.stop();
    this.seeker.position.copy(this.mansion.seekerSpawn);
    this.mansion.resetBarrier();
    this.stats = { poses: new Set(['stand']), bestBlend: 0, closeCalls: 0, huntSurvived: 0 };
    this.wasClose = false;
    this.blendTimer = 0;
    this.roomTimer = 0;
    this.seekNoteTimer = 0;
    this.caughtTimer = 0;
    this.poseHeld = false;
    this.resultLight.intensity = 0;
    this.hunterVictoryTimer = 0;
    this.hunterShots = 0;
    this.hunterHits = 0;
    this.hunterFound = 0;
    this.impacts.clear();
    this.ui.closePoseWheel(false);
    this.ui.setPaint(this.character.paint);
    this.ui.setPose('stand');
    this.ui.setBlend(null);
    this.ui.setDetection(0);
    this.ui.setSeekNote(false);

    if (hunter) {
      this.hunter.spawn(this.hunterSpawn, 0);
      for (const hider of this.hiders) hider.reset(hider.index);
      this.ui.setAmmo(this.hunter.maxAmmo, false);
      this.ui.setNoise(0);
    } else {
      for (const hider of this.hiders) hider.resetForMenu();
    }
  }

  private startHunt(): void {
    if (this.phase !== 'prep' || this.state === 'results') return;
    if (this.player.paintMode) this.exitPaint();
    this.mansion.removeBarrier();
    this.phase = 'hunt';
    this.state = 'hunt';
    this.seekNoteTimer = 6;
    this.audio.setMood('hunt');
    this.audio.setDuck(false);
    this.audio.setDanger(0);
    this.audio.brush(false);

    if (this.role === 'hunter') {
      this.phaseTime = HUNTER_HUNT_TIME;
      this.phaseTotal = HUNTER_HUNT_TIME;
      this.hunter.canFire = true;
      for (const hider of this.hiders) hider.beginHunt();
      this.ui.setPhase('hunt');
      this.ui.setTimer(HUNTER_HUNT_TIME, HUNTER_HUNT_TIME);
      this.ui.setPaintPhase('THE HUNT');
      this.ui.setSeekNote(true);
      this.ui.showBanner('THE HUNT BEGINS', 'Find them.', 3);
      this.ui.setHint('Listen for breathing · Watch for shapes that do not belong');
      return;
    }

    this.seeker.start(this.mansion.seekerSpawn, Math.PI);
    this.phaseTime = HUNT_TIME;
    this.phaseTotal = HUNT_TIME;
    this.ui.setPhase('hunt');
    this.ui.setTimer(HUNT_TIME, HUNT_TIME);
    this.ui.setPaintPhase('THE HUNT');
    this.ui.setSeekNote(true);
    this.ui.showBanner('THE HUNT BEGINS', 'Hide.', 3);
    this.ui.setHint('Stay still. Break his line of sight.');
  }

  private pause(): void {
    if (this.state !== 'prep' && this.state !== 'hunt') return;
    this.prevState = this.state;
    this.state = 'paused';
    this.pauseAt = performance.now();
    this.ui.closePoseWheel(false);
    this.poseHeld = false;
    this.player.velocity.set(0, 0, 0);
    this.player.eyedropper = false;
    this.hunter.velocity.set(0, 0, 0);
    this.hunter.aiming = false;
    this.seeker.setAim(false, 0);
    this.ui.setAim(false);
    this.input.exitPointerLock();
    this.ui.setCrosshair(false);
    this.ui.showPause();
    this.audio.brush(false);
    this.audio.setDanger(0);
  }

  private resume(): void {
    if (this.state !== 'paused') return;
    this.state = this.prevState;
    this.ui.hidePause();
    this.ui.hideSettingsModal();
    this.input.requestPointerLock();
    this.ui.setCrosshair(this.input.pointerLocked);
    this.audio.setDuck(false);
  }

  private onRestart(): void {
    this.input.requestPointerLock();
    this.startRound();
  }

  private onRetry(): void {
    this.input.requestPointerLock();
    this.startRound();
  }

  private toMenu(): void {
    if (this.transitioning) return;
    this.transitioning = true;
    this.state = 'boot';
    this.ui.setFade(true);
    window.setTimeout(() => {
      this.state = 'menu';
      this.phase = 'prep';
      this.phaseTime = this.role === 'hunter' ? HUNTER_PREP_TIME : PREP_TIME;
      this.phaseTotal = this.phaseTime;
      this.input.exitPointerLock();
      this.ui.hidePause();
      this.ui.hideResults();
      this.ui.hideSettingsModal();
      this.ui.hidePaint();
      this.seeker.stop();
      this.mansion.resetBarrier();
      this.character.paint.reset();
      this.character.setPose('stand');
      this.character.rig.root.visible = this.role === 'hider';
      const spawn = this.mansion.playerSpawn;
      this.player.teleport(spawn.x, spawn.z);
      this.player.yaw = 0;
      this.player.pitch = 0.18;
      this.player.resetCamera();
      this.player.clearPaintFx();
      this.player.setPaintFxVisible(false);
      this.character.rig.root.position.copy(spawn);
      this.character.rig.root.rotation.y = 0;
      for (const hider of this.hiders) hider.resetForMenu();
      this.impacts.clear();
      this.hunter.canFire = false;
      this.hunter.velocity.set(0, 0, 0);
      this.resultLight.intensity = 0;
      this.ui.showMenu();
      this.ui.setBlend(null);
      this.ui.setDetection(0);
      this.ui.setSeekNote(false);
      this.ui.setCrosshair(false);
      this.ui.setAim(false);
      this.ui.setAmmo(this.hunter.maxAmmo, false);
      this.ui.setNoise(0);
      this.ui.setFade(false);
      this.audio.setMood('menu');
      this.audio.setDuck(false);
      this.audio.setDanger(0);
      this.audio.brush(false);
      this.transitioning = false;
    }, 430);
  }

  private onCaught(): void {
    if (this.state !== 'hunt') return;
    this.state = 'caught';
    this.caughtTimer = 1.25;
    this.player.velocity.set(0, 0, 0);
    this.ui.flash();
    this.ui.setDetection(1);
    this.ui.showBanner('CAUGHT', 'He saw you.', 1.5);
    this.ui.setCrosshair(false);
    this.audio.setMood('none');
    this.audio.setDanger(1);
  }

  private endRound(won: boolean): void {
    if (this.state === 'results') return;
    this.state = 'results';
    this.ui.setCrosshair(false);
    this.ui.setDetection(won ? 0 : 1);
    this.audio.setDanger(0);
    this.audio.brush(false);
    this.audio.setMood('none');
    this.input.exitPointerLock();
    this.seeker.stop();
    if (won) this.audio.win();
    else this.audio.lose();

    const blend = this.stats.bestBlend;
    const grade = won ? (blend >= 0.78 ? 'S' : blend >= 0.6 ? 'A' : 'B') : blend >= 0.65 ? 'C' : 'D';
    const survived = won ? HUNT_TIME : Math.max(0, HUNT_TIME - Math.max(0, this.phaseTime));
    this.stats.huntSurvived = survived;
    const data = won
      ? {
          won: true,
          grade,
          kicker: 'THE HUNT IS OVER',
          title: 'You disappeared.',
          sub: 'The Curator walked past you twice. He never saw a thing.',
          time: formatTime(survived),
          blend: `${Math.round(blend * 100)}%`,
          poses: String(Math.max(1, this.stats.poses.size)),
          closeCalls: String(this.stats.closeCalls),
          quote: '“A wall does not flinch.” — The Curator',
        }
      : {
          won: false,
          grade,
          kicker: 'CAUGHT',
          title: 'He saw you.',
          sub: 'The paint was close. The silhouette was not.',
          time: formatTime(survived),
          blend: `${Math.round(blend * 100)}%`,
          poses: String(Math.max(1, this.stats.poses.size)),
          closeCalls: String(this.stats.closeCalls),
          quote: '“Colour is easy. Shape is the truth.” — The Curator',
        };
    this.ui.showResults(data);
    this.resultAngle = Math.atan2(this.camera.position.x - this.player.position.x, this.camera.position.z - this.player.position.z);
    this.resultLight.intensity = 26;
    this.resultLight.position.set(
      this.player.position.x + Math.sin(this.resultAngle) * 1.4,
      2.3,
      this.player.position.z + Math.cos(this.resultAngle) * 1.4,
    );
  }

  /* ------------------------------------------------------------------ */
  /* Hunter                                                              */
  /* ------------------------------------------------------------------ */

  private onHunterShot(shot: HunterShot): void {
    this.audio.shot();
    this.hunterShots++;
    this.ui.setAmmo(this.hunter.ammo, this.hunter.reloading);

    if (shot.hit) {
      const hider = shot.hit;
      this.hunterHits++;
      this.hunterFound++;
      const color = hider.getPaintColor();
      this.impacts.spawn(shot.point, shot.dir.clone().negate(), color, 24);
      hider.hit();
      this.ui.hitMarker();
      this.audio.hiderFound();
      const alive = this.hiders.filter((h) => h.alive).length;
      this.ui.setRemaining(alive, 'HIDERS REMAIN');
      this.ui.toast(alive > 0 ? `FOUND · ${alive} STILL HIDDEN` : 'THE LAST ONE', 2.2);
      this.audio.setDanger(1);
      if (alive === 0) this.beginHunterVictory();
      return;
    }

    for (const hider of this.hiders) {
      if (!hider.alive) continue;
      const nearShot = Math.hypot(hider.position.x - shot.point.x, hider.position.z - shot.point.z) < 1.8;
      const nearHunter = Math.hypot(hider.position.x - this.hunter.position.x, hider.position.z - this.hunter.position.z) < 2.8;
      if (nearShot || nearHunter) hider.startle();
    }
  }

  private beginHunterVictory(): void {
    if (this.hunterVictoryTimer > 0) return;
    this.hunterVictoryTimer = 1.15;
    this.hunter.canFire = false;
    this.ui.showBanner('THE HOUSE IS CLEAR', 'All three found.', 1.2);
  }

  private endHunterRound(won: boolean): void {
    if (this.state === 'results') return;
    this.state = 'results';
    this.ui.setCrosshair(false);
    this.ui.setAim(false);
    this.ui.setDetection(won ? 0 : 1);
    this.audio.setDanger(0);
    this.audio.setMood('none');
    this.input.exitPointerLock();
    this.hunter.canFire = false;
    this.hunter.aiming = false;
    this.seeker.freeze();
    this.seeker.setAim(false, 0);
    this.seeker.setReloading(false);
    this.seeker.animator.setPose('stand');
    this.character.rig.root.visible = false;
    if (won) this.audio.win();
    else this.audio.lose();

    const timeTaken = won ? Math.max(0, HUNTER_HUNT_TIME - Math.max(0, this.phaseTime)) : HUNTER_HUNT_TIME;
    const accuracy = this.hunterShots > 0 ? this.hunterHits / this.hunterShots : 0;
    const grade = won
      ? timeTaken <= 60 && accuracy >= 0.75
        ? 'S'
        : timeTaken <= 105 && accuracy >= 0.5
          ? 'A'
          : 'B'
      : this.hunterFound >= 2
        ? 'C'
        : 'D';
    const data = won
      ? {
          won: true,
          grade,
          kicker: 'THE HOUSE IS CLEAR',
          title: 'You found them all.',
          sub:
            accuracy >= 0.75
              ? 'Three painted shapes. Three clean shots. The house has no secrets left.'
              : 'Three shapes found. The walls gave them up, one shot at a time.',
          time: formatTime(timeTaken),
          blend: String(this.hunterShots),
          poses: `${Math.round(accuracy * 100)}%`,
          closeCalls: `${this.hunterFound}/${HIDER_COUNT}`,
          statLabels: ['Time taken', 'Shots fired', 'Accuracy', 'Hiders found'] as [string, string, string, string],
          gradeLabel: 'HUNT RATING',
          retryLabel: 'Hunt again',
          quote: '“Everything hides. Nothing disappears.” — The Curator',
        }
      : {
          won: false,
          grade,
          kicker: 'THE HUNT IS OVER',
          title: 'They outlasted you.',
          sub: `${this.hunterFound} of ${HIDER_COUNT} found. The rest are still in the walls.`,
          time: formatTime(timeTaken),
          blend: String(this.hunterShots),
          poses: `${Math.round(accuracy * 100)}%`,
          closeCalls: `${this.hunterFound}/${HIDER_COUNT}`,
          statLabels: ['Time', 'Shots fired', 'Accuracy', 'Hiders found'] as [string, string, string, string],
          gradeLabel: 'HUNT RATING',
          retryLabel: 'Hunt again',
          quote: '“You looked. You did not see.” — The Curator',
        };
    this.ui.showResults(data);
    this.resultAngle = Math.atan2(this.camera.position.x - this.hunter.position.x, this.camera.position.z - this.hunter.position.z);
    this.resultLight.intensity = 26;
    this.resultLight.position.set(
      this.hunter.position.x + Math.sin(this.resultAngle) * 1.4,
      2.3,
      this.hunter.position.z + Math.cos(this.resultAngle) * 1.4,
    );
  }

  private updateHiders(dt: number, huntActive: boolean): void {
    for (const hider of this.hiders) {
      hider.update(dt, this.hunter.position, this.hunter.eye, this.hunter.forward, huntActive);
    }
  }

  private updateHunterHud(dt: number): void {
    this.ui.setTimer(Math.max(0, this.phaseTime), this.phaseTotal);

    this.roomTimer -= dt;
    if (this.roomTimer <= 0) {
      this.roomTimer = 0.4;
      this.ui.setRoom(this.roomLabel());
    }

    const alive = this.hiders.filter((h) => h.alive).length;
    this.ui.setRemaining(alive, 'HIDERS REMAIN');
    this.ui.setAmmo(this.hunter.ammo, this.hunter.reloading);
    this.ui.setNoise(this.hunter.noise);
    this.ui.setAim(this.hunter.aiming);
    this.ui.setDetection(0);

    let nearest = 99;
    for (const hider of this.hiders) {
      if (!hider.alive) continue;
      const d = Math.hypot(hider.position.x - this.hunter.position.x, hider.position.z - this.hunter.position.z);
      if (d < nearest) nearest = d;
    }
    const danger = nearest < 8 ? clamp(1 - nearest / 8, 0, 1) * 0.72 : 0;
    this.audio.setDanger(danger);

    if (this.seekNoteTimer > 0) {
      this.seekNoteTimer -= dt;
      if (this.seekNoteTimer <= 0) this.ui.setSeekNote(false);
    }
  }

  private panOf(at: THREE.Vector3): number {
    const to = this._v1.copy(at).sub(this.hunter.position);
    const dist = Math.max(0.2, to.length());
    const forward = this.camera.getWorldDirection(this._v2);
    forward.y = 0;
    if (forward.lengthSq() < 1e-6) return 0;
    forward.normalize();
    const right = this._v3.set(-forward.z, 0, forward.x);
    return clamp(to.dot(right) / dist, -1, 1);
  }

  private hiderBreath(at: THREE.Vector3, volume: number): void {
    this.audio.hiderBreath(this.panOf(at), volume * 0.9);
  }

  private hiderFootstep(at: THREE.Vector3, volume: number): void {
    const d = at.distanceTo(this.hunter.position);
    this.audio.hiderStep(this.panOf(at), clamp(1 - d / 14, 0, 1) * volume);
  }

  private onHiderBolt(): void {
    const now = performance.now();
    if (now - this.boltAt < 4500) return;
    this.boltAt = now;
    this.ui.toast('One of them is running.', 2);
    this.audio.detection();
  }

  /* ------------------------------------------------------------------ */
  /* Paint mode                                                          */
  /* ------------------------------------------------------------------ */

  private togglePaint(): void {
    if (this.role === 'hunter') return;
    if (this.player.paintMode) {
      this.exitPaint();
      return;
    }
    if (this.state !== 'prep') {
      if (this.state === 'hunt') this.ui.toast('The paint has dried.', 2);
      return;
    }
    this.enterPaint();
  }

  private enterPaint(): void {
    if (this.state !== 'prep' || this.player.paintMode) return;
    this.ui.closePoseWheel(false);
    this.poseHeld = false;
    this.player.enterPaintMode();
    this.ui.showPaint();
    this.ui.setPaintPhase('PREPARATION');
    this.input.exitPointerLock();
    this.audio.setDuck(true);
    this.audio.brush(false);
    this.ui.setCrosshair(false);
  }

  private exitPaint(): void {
    if (!this.player.paintMode) return;
    this.player.exitPaintMode();
    this.ui.hidePaint();
    this.ui.showHud();
    this.audio.setDuck(false);
    this.audio.brush(false);
    this.input.requestPointerLock();
    this.ui.setCrosshair(this.input.pointerLocked);
  }

  private sampleEyedropper(): void {
    if (!this.player.paintMode) return;
    const wasVisible = this.character.rig.root.visible;
    this.character.rig.root.visible = false;
    this.player.setRingVisible(false);
    this.player.setPaintFxVisible(false);
    this.renderer.render(0);
    const sample = this.renderer.samplePixel(this.input.mouseX, this.input.mouseY, 5);
    this.character.rig.root.visible = wasVisible;
    this.player.setPaintFxVisible(true);
    this.renderer.render(0);
    if (!sample) {
      this.ui.toast('Could not sample that surface.', 1.8);
      return;
    }
    const to = (v: number) => Math.round(clamp(v, 0, 1) * 255).toString(16).padStart(2, '0');
    const hex = `#${to(sample.r)}${to(sample.g)}${to(sample.b)}`.toUpperCase();
    this.ui.pickColor(hex);
    this.audio.eyedropper();
  }

  /* ------------------------------------------------------------------ */
  /* Settings                                                            */
  /* ------------------------------------------------------------------ */

  private loadSettings(): void {
    try {
      const raw = localStorage.getItem('chroma-hide-settings-v2');
      if (raw) {
        const parsed = JSON.parse(raw) as Partial<Settings> & { quality?: string };
        this.settings = { ...this.settings, ...parsed } as Settings;
        if (!parsed.shadows) {
          const q = parsed.quality;
          const preset =
            q === 'low' || q === 'balanced' || q === 'medium' || q === 'high' ? GRAPHICS_PRESETS[q] : GRAPHICS_PRESETS.balanced;
          this.settings = { ...this.settings, ...preset };
        }
        if (!['low', 'balanced', 'medium', 'high', 'custom'].includes(this.settings.quality)) {
          this.settings.quality = 'high';
        }
      }
    } catch {
      /* defaults */
    }
    this.ui.setSettings(this.settings);
    this.input.sensitivity = this.settings.sensitivity / 100;
    this.input.invertY = this.settings.invert;
    this.audio.setVolume(this.settings.volume / 100);
  }

  private saveSettings(): void {
    try {
      localStorage.setItem('chroma-hide-settings-v2', JSON.stringify(this.settings));
    } catch {
      /* storage unavailable */
    }
  }

  private applyGraphics(): void {
    this.renderer.applyGraphics(this.settings);
    this.mansion.setShadowQuality(this.settings.shadows);
    this.mansion.setAtmosphere(this.settings.atmosphere);
  }

  private onQuality(q: 'low' | 'balanced' | 'medium' | 'high'): void {
    this.settings = { ...this.settings, quality: q, ...GRAPHICS_PRESETS[q] };
    this.applyGraphics();
    this.ui.setSettings(this.settings);
    this.saveSettings();
  }

  private onGraphics(g: GraphicsSettings): void {
    const geometryChanged = g.geometry !== this.settings.geometry;
    this.settings = { ...this.settings, ...g };
    this.applyGraphics();
    this.ui.setSettings(this.settings);
    this.saveSettings();
    if (geometryChanged) {
      this.ui.toast('Rebuilding the mansion at the new geometry detail…', 2.2);
      window.setTimeout(() => window.location.reload(), 700);
    }
  }

  private onVolume(v: number): void {
    this.settings.volume = Math.round(v * 100);
    this.audio.setVolume(v);
    this.saveSettings();
  }

  private onSensitivity(v: number): void {
    this.settings.sensitivity = Math.round(v * 100);
    this.input.sensitivity = v;
    this.saveSettings();
  }

  private onInvert(v: boolean): void {
    this.settings.invert = v;
    this.input.invertY = v;
    this.saveSettings();
  }

  /* ------------------------------------------------------------------ */
  /* Frame loop                                                          */
  /* ------------------------------------------------------------------ */

  private startLoop(): void {
    this.lastTime = performance.now();
    const loop = (now: number) => {
      requestAnimationFrame(loop);
      const raw = Math.min((now - this.lastTime) / 1000, 0.05);
      this.lastTime = now;
      this.elapsed += raw;
      this.tick(raw);
    };
    requestAnimationFrame(loop);
  }

  private tick(dt: number): void {
    if (this.state === 'menu' || this.state === 'boot') this.updateMenu(dt);
    else if (this.state === 'prep' || this.state === 'hunt') this.updateRound(dt);
    else if (this.state === 'caught') this.updateCaught(dt);
    else if (this.state === 'results') this.updateResults(dt);

    if (this.photo) {
      this.camera.position.copy(this.photo.pos);
      this.camera.lookAt(this.photo.target);
      if (Math.abs(this.camera.fov - this.photo.fov) > 0.01) {
        this.camera.fov = this.photo.fov;
        this.camera.updateProjectionMatrix();
      }
    }

    this.fpsFrames++;
    this.fpsTime += dt;
    if (this.fpsTime >= 1) {
      this.fps = this.fpsFrames / this.fpsTime;
      this.fpsFrames = 0;
      this.fpsTime = 0;
    }

    this.audio.update(dt);
    this.renderer.render(dt);
    this.input.endFrame();
  }

  private updateMenu(dt: number): void {
    const p = this.mansion.playerSpawn;
    this.mansion.update(dt, this.elapsed);

    if (this.role === 'hunter') {
      this.character.rig.root.visible = false;
      this.seeker.preview(p, 0);
      this.seeker.updateVisualOnly(dt);
    } else {
      this.character.rig.root.visible = true;
      this.character.rig.root.position.copy(p);
      this.character.rig.root.rotation.y = 0;
      this.character.update(dt, 0, this.elapsed);
      this.seeker.stop();
    }

    const a = 0.55 + Math.sin(this.elapsed * 0.07) * 0.3;
    this.camera.position.set(Math.sin(a) * 3.1, 1.76, p.z + Math.cos(a) * 3.1);
    this.camera.lookAt(-Math.cos(a) * 0.62, 1.03, p.z + Math.sin(a) * 0.62);
    if (Math.abs(this.camera.fov - 46) > 0.01) {
      this.camera.fov = 46;
      this.camera.updateProjectionMatrix();
    }
  }

  private updateRound(dt: number): void {
    if (this.role === 'hunter') {
      this.updateHunterRound(dt);
      return;
    }

    this.phaseTime -= dt;
    if (this.phase === 'prep' && this.phaseTime <= 0) {
      this.startHunt();
    } else if (this.phase === 'hunt' && this.phaseTime <= 0) {
      this.endRound(true);
      return;
    }

    this.player.update(dt);
    this.mansion.update(dt, this.elapsed);
    if (this.phase === 'hunt') {
      this.seeker.update(dt, this.player.position, this.player.speed, this.character, this.character.paint);
    }
    this.updateHud(dt);
  }

  private updateHunterRound(dt: number): void {
    if (this.hunterVictoryTimer > 0) {
      this.hunterVictoryTimer -= dt;
      this.hunter.canFire = false;
      this.mansion.update(dt, this.elapsed);
      this.hunter.update(dt, this.hiders);
      this.updateHiders(dt, false);
      this.impacts.update(dt);
      this.updateHunterHud(dt);
      if (this.hunterVictoryTimer <= 0) this.endHunterRound(true);
      return;
    }

    this.phaseTime -= dt;
    if (this.phase === 'prep' && this.phaseTime <= 0) {
      this.startHunt();
    } else if (this.phase === 'hunt' && this.phaseTime <= 0) {
      this.endHunterRound(false);
      return;
    }

    this.mansion.update(dt, this.elapsed);
    this.hunter.update(dt, this.hiders);
    this.updateHiders(dt, this.phase === 'hunt');
    this.impacts.update(dt);
    this.updateHunterHud(dt);
  }

  private updateCaught(dt: number): void {
    this.caughtTimer -= dt;
    this.character.update(dt * 0.4, 0, this.elapsed);
    this.mansion.update(dt * 0.4, this.elapsed);
    this.seeker.updateVisualOnly(dt);
    if (this.caughtTimer <= 0) this.endRound(false);
  }

  private updateResults(dt: number): void {
    this.resultAngle += dt * 0.12;

    if (this.role === 'hunter') {
      const p = this.hunter.position;
      const camX = p.x + Math.sin(this.resultAngle) * 2.9;
      const camZ = p.z + Math.cos(this.resultAngle) * 2.9;
      this.camera.position.set(camX, 1.52, camZ);
      const leftX = -Math.cos(this.resultAngle) * 1.15;
      const leftZ = Math.sin(this.resultAngle) * 1.15;
      this.camera.lookAt(p.x + leftX, 1.02, p.z + leftZ);
      if (Math.abs(this.camera.fov - 44) > 0.01) {
        this.camera.fov = 44;
        this.camera.updateProjectionMatrix();
      }
      this.seeker.updateVisualOnly(dt);
      this.mansion.update(dt, this.elapsed);
      this.impacts.update(dt);
      this.resultLight.position.set(camX * 0.55 + p.x * 0.45, 2.2, camZ * 0.55 + p.z * 0.45);
      return;
    }

    const p = this.player.position;
    const camX = p.x + Math.sin(this.resultAngle) * 2.9;
    const camZ = p.z + Math.cos(this.resultAngle) * 2.9;
    this.camera.position.set(camX, 1.52, camZ);
    const leftX = -Math.cos(this.resultAngle) * 1.15;
    const leftZ = Math.sin(this.resultAngle) * 1.15;
    this.camera.lookAt(p.x + leftX, 0.98, p.z + leftZ);
    if (Math.abs(this.camera.fov - 44) > 0.01) {
      this.camera.fov = 44;
      this.camera.updateProjectionMatrix();
    }
    this.character.rig.root.position.copy(p);
    this.character.update(dt, 0, this.elapsed);
    this.mansion.update(dt, this.elapsed);
    this.resultLight.position.set(camX * 0.55 + p.x * 0.45, 2.2, camZ * 0.55 + p.z * 0.45);
  }

  private updateHud(dt: number): void {
    this.ui.setTimer(Math.max(0, this.phaseTime), this.phaseTotal);

    this.roomTimer -= dt;
    if (this.roomTimer <= 0) {
      this.roomTimer = 0.4;
      this.ui.setRoom(this.roomLabel());
    }

    this.blendTimer -= dt;
    if (this.blendTimer <= 0) {
      this.blendTimer = 0.22;
      const result = this.camo.evaluate(this.character, this.character.paint, this.camera.position, this.mansion.query);
      this.ui.setBlend(result.score);
      if (result.score > this.stats.bestBlend) this.stats.bestBlend = result.score;
    }

    if (this.phase === 'hunt') {
      const sus = this.seeker.suspicion;
      this.ui.setDetection(sus);
      const proximity = clamp(1 - this.seeker.distanceToPlayer / 12, 0, 1);
      this.audio.setDanger(clamp(sus * 0.75 + proximity * 0.45, 0, 1));
      if (sus > 0.55 && !this.wasClose) {
        this.wasClose = true;
        this.stats.closeCalls++;
      }
      if (sus < 0.3) this.wasClose = false;
      if (this.seekNoteTimer > 0) {
        this.seekNoteTimer -= dt;
        if (this.seekNoteTimer <= 0) this.ui.setSeekNote(false);
      }
    } else {
      this.ui.setDetection(0);
      this.audio.setDanger(0);
      if (!this.hintPainted && this.character.paint.strokeCount > 45) {
        this.hintPainted = true;
        this.ui.setHint('Check the <b>BLEND</b> gauge · Hold <kbd>R</kbd> to pose');
      }
    }

    this.audio.brush(this.player.paintMode && this.player.isPainting);
  }

  private seekerFootstep(distance: number): void {
    const to = this._v1.copy(this.seeker.position).sub(this.player.position);
    const dist = Math.max(0.2, distance);
    const fwd = this.camera.getWorldDirection(this._v2);
    fwd.y = 0;
    fwd.normalize();
    const right = this._v3.set(-fwd.z, 0, fwd.x);
    const pan = clamp(to.dot(right) / Math.max(1, dist), -1, 1);
    const vol = Math.pow(clamp(1 - dist / 18, 0, 1), 1.5) * 0.9;
    this.audio.seekerFootstep(pan, vol);
  }

  private roomLabel(): string {
    const pos = this.role === 'hunter' ? this.hunter.position : this.player.position;
    const room = this.mansion.roomAt(pos.x, pos.z);
    return room?.label ?? 'The Grand Mansion';
  }

  private resetToMenu(): void {
    this.character.paint.reset();
    this.character.setPose('stand');
    this.character.rig.root.visible = this.role === 'hider';
    const spawn = this.mansion.playerSpawn;
    this.character.rig.root.position.copy(spawn);
    this.character.rig.root.rotation.y = 0;
    this.player.teleport(spawn.x, spawn.z);
    this.player.yaw = 0;
    this.player.pitch = 0.18;
    this.player.resetCamera();
    this.player.clearPaintFx();
    this.player.setPaintFxVisible(false);
    this.seeker.stop();
    for (const hider of this.hiders) hider.resetForMenu();
    this.impacts.clear();
    this.hunter.canFire = false;
    this.mansion.resetBarrier();
    this.resultLight.intensity = 0;
    this.ui.setPose('stand');
    this.ui.setBlend(null);
    this.ui.setDetection(0);
    this.ui.setAmmo(this.hunter.maxAmmo, false);
    this.ui.setNoise(0);
    this.ui.setAim(false);
  }

  private setupDebug(): void {
    const self = this;
    const api = {
      get state() {
        return self.state;
      },
      get phase() {
        return self.phase;
      },
      get role() {
        return self.role;
      },
      setRole: (role: PlayerRole) => self.setRole(role),
      startRound: () => self.startRound(),
      skipToHunt: () => {
        if (self.state === 'prep') self.startHunt();
        else if (self.state === 'menu' || self.state === 'results') {
          self.startRound();
          window.setTimeout(() => {
            if (self.state === 'prep') self.startHunt();
          }, 1100);
        }
      },
      teleport: (x: number, z: number) => {
        if (self.role === 'hunter') {
          self.hunter.position.set(x, 0, z);
          self.hunter.velocity.set(0, 0, 0);
        } else {
          self.player.teleport(x, z);
        }
      },
      setPose: (p: PoseName) => {
        if (self.role === 'hider') self.onPose(p);
      },
      setPaintMode: (on: boolean) => {
        if (self.role === 'hider') {
          if (on) self.enterPaint();
          else self.exitPaint();
        }
      },
      setPaintColor: (hex: string) => self.character.paint.setColor(hex),
      aimAt: (x: number, y: number, z: number) => self.hunter.aimAt(new THREE.Vector3(x, y, z)),
      fire: () => self.hunter.fireNow(self.hiders),
      get hiders() {
        return self.hiders.map((h) => ({
          index: h.index,
          state: h.state,
          alive: h.alive,
          x: h.position.x,
          z: h.position.z,
          paint: h.paintHex,
        }));
      },
      get hunterStats() {
        return {
          shots: self.hunterShots,
          hits: self.hunterHits,
          found: self.hunterFound,
          ammo: self.hunter.ammo,
          reloading: self.hunter.reloading,
        };
      },
      setQuality: (q: 'low' | 'balanced' | 'medium' | 'high') => self.onQuality(q),
      setGraphics: (g: GraphicsSettings) => self.onGraphics(g),
      get graphics() {
        return {
          quality: self.settings.quality,
          shadows: self.settings.shadows,
          ssao: self.settings.ssao,
          bloom: self.settings.bloom,
          antialias: self.settings.antialias,
          grain: self.settings.grain,
          atmosphere: self.settings.atmosphere,
          renderScale: self.settings.renderScale,
          geometry: self.settings.geometry,
        };
      },
      win: () => (self.role === 'hunter' ? self.endHunterRound(true) : self.endRound(true)),
      lose: () => (self.role === 'hunter' ? self.endHunterRound(false) : self.endRound(false)),
      setTime: (t: number) => {
        self.phaseTime = t;
      },
      setUIVisible: (v: boolean) => {
        const ui = document.getElementById('ui');
        if (ui) ui.style.display = v ? '' : 'none';
      },
      forceAlert: () => self.seeker.forceAlert(self.player.position),
      setSuspicion: (v: number) => {
        self.seeker.suspicion = v;
      },
      paintBody: (hex: string) => self.character.paint.fillBody(hex),
      setPhotoCamera: (px: number, py: number, pz: number, tx: number, ty: number, tz: number, fov = 50) => {
        self.photo = { pos: new THREE.Vector3(px, py, pz), target: new THREE.Vector3(tx, ty, tz), fov };
      },
      clearPhotoCamera: () => {
        self.photo = null;
      },
      get stats() {
        return {
          bestBlend: self.stats.bestBlend,
          poses: self.stats.poses.size,
          closeCalls: self.stats.closeCalls,
          survived: self.stats.huntSurvived,
        };
      },
      get info() {
        return self.renderer.info;
      },
      get fps() {
        return self.fps;
      },
      get sceneStats() {
        let meshes = 0;
        let tris = 0;
        self.scene.traverse((o) => {
          if (o instanceof THREE.Mesh && o.visible) {
            meshes++;
            const g = o.geometry;
            tris += g.index ? g.index.count / 3 : (g.getAttribute('position')?.count ?? 0) / 3;
          }
        });
        return { meshes, triangles: Math.round(tris) };
      },
      debug: {
        renderer: self.renderer,
        scene: self.scene,
        camera: self.camera,
        player: self.player,
        seeker: self.seeker,
        hunter: self.hunter,
        character: self.character,
        hiders: self.hiders,
        mansion: self.mansion,
        audio: self.audio,
      },
    };
    (window as unknown as Record<string, unknown>).__game = api;
  }
}
