import { clamp } from './utils';

type Mood = 'menu' | 'prep' | 'hunt' | 'none';

const midi = (n: number) => 440 * Math.pow(2, (n - 69) / 12);

export class AudioEngine {
  private ctx: AudioContext | null = null;
  private master!: GainNode;
  private musicBus!: GainNode;
  private sfxBus!: GainNode;
  private ambienceBus!: GainNode;
  private reverb!: ConvolverNode;
  private reverbSend!: GainNode;
  private musicGain!: GainNode;
  private droneGain!: GainNode;
  private brushGain: GainNode | null = null;
  private brushSource: AudioBufferSourceNode | null = null;
  private noiseBuffer!: AudioBuffer;
  private mood: Mood = 'none';
  private step = 0;
  private nextNote = 0;
  private nextHeartbeat = 0;
  private danger = 0;
  private volume = 0.8;
  private ducked = false;
  private started = false;
  private outdoor = false;
  private windGain: GainNode | null = null;
  private roomGain: GainNode | null = null;
  private birdNext = 0;

  get ready(): boolean {
    return this.started;
  }

  async start(): Promise<void> {
    if (this.started) {
      await this.ctx?.resume();
      return;
    }
    const Ctx = window.AudioContext || (window as unknown as { webkitAudioContext: typeof AudioContext }).webkitAudioContext;
    const ctx = new Ctx();
    this.ctx = ctx;
    await ctx.resume();

    this.master = ctx.createGain();
    this.master.gain.value = this.volume;
    const comp = ctx.createDynamicsCompressor();
    comp.threshold.value = -16;
    comp.knee.value = 18;
    comp.ratio.value = 3.5;
    comp.attack.value = 0.004;
    comp.release.value = 0.25;
    this.master.connect(comp);
    comp.connect(ctx.destination);

    this.musicBus = ctx.createGain();
    this.musicBus.gain.value = 0.9;
    this.musicBus.connect(this.master);

    this.sfxBus = ctx.createGain();
    this.sfxBus.gain.value = 1.0;
    this.sfxBus.connect(this.master);

    this.ambienceBus = ctx.createGain();
    this.ambienceBus.gain.value = 0.55;
    this.ambienceBus.connect(this.master);

    this.musicGain = ctx.createGain();
    this.musicGain.gain.value = 0.75;
    this.musicGain.connect(this.musicBus);

    this.reverb = ctx.createConvolver();
    this.reverb.buffer = this.makeImpulse(2.8, 2.4);
    this.reverbSend = ctx.createGain();
    this.reverbSend.gain.value = 0.35;
    this.reverbSend.connect(this.reverb);
    this.reverb.connect(this.musicBus);
    this.reverb.connect(this.sfxBus);

    this.noiseBuffer = this.makeNoise(2.5);

    // room tone
    const noise = ctx.createBufferSource();
    noise.buffer = this.noiseBuffer;
    noise.loop = true;
    const lp = ctx.createBiquadFilter();
    lp.type = 'lowpass';
    lp.frequency.value = 260;
    lp.Q.value = 0.6;
    const nGain = ctx.createGain();
    nGain.gain.value = 0.055;
    noise.connect(lp).connect(nGain).connect(this.ambienceBus);
    noise.start();
    this.roomGain = nGain;

    // outdoor wind bed, faded in by setOutdoor
    const wind = ctx.createBufferSource();
    wind.buffer = this.noiseBuffer;
    wind.loop = true;
    const wf = ctx.createBiquadFilter();
    wf.type = 'bandpass';
    wf.frequency.value = 420;
    wf.Q.value = 0.45;
    const wg = ctx.createGain();
    wg.gain.value = 0;
    wind.connect(wf).connect(wg).connect(this.ambienceBus);
    wind.start();
    this.windGain = wg;

    const drone = ctx.createOscillator();
    drone.type = 'sine';
    drone.frequency.value = 43;
    const dGain = ctx.createGain();
    dGain.gain.value = 0.018;
    drone.connect(dGain).connect(this.ambienceBus);
    drone.start();

    // hunt sub drone
    this.droneGain = ctx.createGain();
    this.droneGain.gain.value = 0;
    const drone2 = ctx.createOscillator();
    drone2.type = 'sawtooth';
    drone2.frequency.value = 41;
    const drone3 = ctx.createOscillator();
    drone3.type = 'sawtooth';
    drone3.frequency.value = 41.6;
    const dlp = ctx.createBiquadFilter();
    dlp.type = 'lowpass';
    dlp.frequency.value = 140;
    dlp.Q.value = 4;
    const lfo = ctx.createOscillator();
    lfo.frequency.value = 0.07;
    const lfoGain = ctx.createGain();
    lfoGain.gain.value = 45;
    lfo.connect(lfoGain).connect(dlp.frequency);
    lfo.start();
    drone2.connect(dlp);
    drone3.connect(dlp);
    dlp.connect(this.droneGain).connect(this.ambienceBus);
    drone2.start();
    drone3.start();

    this.started = true;
    this.mood = 'menu';
    this.nextNote = ctx.currentTime + 0.2;
    this.applyOutdoor();
  }

  setOutdoor(on: boolean): void {
    this.outdoor = on;
    if (!this.ctx) return;
    this.applyOutdoor();
    this.birdNext = this.ctx.currentTime + 2.2;
  }

  private applyOutdoor(): void {
    if (!this.ctx) return;
    const now = this.ctx.currentTime;
    const on = this.outdoor;
    this.windGain?.gain.setTargetAtTime(on ? 0.055 : 0, now, 1.6);
    this.roomGain?.gain.setTargetAtTime(on ? 0.012 : 0.055, now, 1.6);
    this.reverbSend.gain.setTargetAtTime(on ? 0.12 : 0.35, now, 1.2);
  }

  setVolume(v: number): void {
    this.volume = clamp(v, 0, 1);
    if (this.master) this.master.gain.value = this.volume;
  }

  setMood(mood: Mood): void {
    if (!this.ctx) {
      this.mood = mood;
      return;
    }
    const ctx = this.ctx;
    this.mood = mood;
    const now = ctx.currentTime;
    if (mood === 'hunt') {
      this.musicGain.gain.cancelScheduledValues(now);
      this.musicGain.gain.setTargetAtTime(0.0, now, 0.9);
      this.droneGain.gain.setTargetAtTime(0.055, now, 1.4);
      this.step = 0;
    } else if (mood === 'prep' || mood === 'menu') {
      this.droneGain.gain.setTargetAtTime(0.0, now, 0.8);
      this.musicGain.gain.setTargetAtTime(0.75, now, 1.2);
      this.nextNote = now + 0.1;
      this.step = 0;
    } else {
      this.musicGain.gain.setTargetAtTime(0.0, now, 0.4);
      this.droneGain.gain.setTargetAtTime(0.0, now, 0.6);
    }
  }

  setDuck(duck: boolean): void {
    if (!this.ctx) return;
    this.ducked = duck;
    const target = this.mood === 'hunt' ? 0 : duck ? 0.36 : 0.75;
    this.musicGain.gain.setTargetAtTime(target, this.ctx.currentTime, 0.25);
  }

  setDanger(d: number): void {
    this.danger = clamp(d, 0, 1);
  }

  update(_dt: number): void {
    if (!this.ctx || !this.started) return;
    const ctx = this.ctx;
    const now = ctx.currentTime;
    if (this.mood === 'prep' || this.mood === 'menu') {
      const beat = this.mood === 'menu' ? 0.9 : 0.76;
      while (this.nextNote < now + 0.3) {
        this.scheduleWaltz(this.nextNote, this.step, beat);
        this.step++;
        this.nextNote += beat;
      }
    }
    if (this.danger > 0.08 && now > this.nextHeartbeat) {
      this.playHeartbeat(this.danger);
      this.nextHeartbeat = now + (1.15 - this.danger * 0.72);
    }
    if (this.danger <= 0.08) this.nextHeartbeat = Math.max(this.nextHeartbeat, now + 0.4);
    if (this.outdoor && now > this.birdNext) {
      this.bird(now);
      this.birdNext = now + 3.5 + Math.random() * 7.5;
    }
  }

  private bird(time: number): void {
    if (!this.ctx) return;
    const ctx = this.ctx;
    const pan = ctx.createStereoPanner();
    pan.pan.value = Math.random() * 1.4 - 0.7;
    const out = ctx.createGain();
    out.gain.value = 0.02;
    pan.connect(out).connect(this.sfxBus);
    const notes = 2 + Math.floor(Math.random() * 3);
    const base = 2100 + Math.random() * 1200;
    for (let i = 0; i < notes; i++) {
      const t = time + i * (0.09 + Math.random() * 0.05);
      const o = ctx.createOscillator();
      o.type = 'sine';
      o.frequency.setValueAtTime(base * (0.9 + Math.random() * 0.35), t);
      o.frequency.exponentialRampToValueAtTime(base * (1.2 + Math.random() * 0.5), t + 0.045);
      o.frequency.exponentialRampToValueAtTime(base * (0.85 + Math.random() * 0.3), t + 0.09);
      const g = ctx.createGain();
      g.gain.setValueAtTime(0, t);
      g.gain.linearRampToValueAtTime(0.55, t + 0.008);
      g.gain.exponentialRampToValueAtTime(0.0001, t + 0.1);
      o.connect(g).connect(pan);
      o.start(t);
      o.stop(t + 0.12);
    }
  }

  private scheduleWaltz(time: number, step: number, beat: number): void {
    const chords = [
      [45, 57, 60, 64],
      [50, 57, 62, 65],
      [52, 56, 59, 62],
      [45, 57, 60, 64],
      [41, 53, 57, 60],
      [48, 55, 60, 64],
      [52, 56, 59, 62],
      [45, 57, 60, 64],
    ];
    const bar = Math.floor(step / 3) % chords.length;
    const b = step % 3;
    const chord = chords[bar];
    if (b === 0) {
      this.piano(time, midi(chord[0] - 12), 0.16, 2.4);
      this.piano(time, midi(chord[0]), 0.06, 1.8);
    } else {
      const n = chord[1 + ((b - 1) % (chord.length - 1))];
      this.piano(time, midi(n), 0.055, 1.4);
    }
    // sparse melody
    const melody = [76, 72, 74, 69, 72, 71, 76, 74, 72, 69, 67, 71];
    if (step % 2 === 0 && (step * 7) % 5 !== 0) {
      this.piano(time + beat * 0.5, midi(melody[(step / 2) % melody.length]), 0.04, 2.2);
    }
  }

  private piano(time: number, freq: number, vel: number, dur: number): void {
    if (!this.ctx) return;
    const ctx = this.ctx;
    const out = ctx.createGain();
    out.gain.setValueAtTime(0, time);
    out.gain.linearRampToValueAtTime(vel, time + 0.006);
    out.gain.exponentialRampToValueAtTime(0.0001, time + dur);
    const filter = ctx.createBiquadFilter();
    filter.type = 'lowpass';
    filter.frequency.setValueAtTime(4200, time);
    filter.frequency.exponentialRampToValueAtTime(900, time + dur);
    filter.Q.value = 0.4;
    const specs: [OscillatorType, number, number][] = [
      ['sine', 1, 1.0],
      ['sine', 2.001, 0.32],
      ['triangle', 3.004, 0.12],
      ['sine', 4.01, 0.05],
    ];
    for (const [type, mult, gain] of specs) {
      const o = ctx.createOscillator();
      o.type = type;
      o.frequency.value = freq * mult;
      const g = ctx.createGain();
      g.gain.value = gain;
      o.connect(g).connect(filter);
      o.start(time);
      o.stop(time + dur + 0.05);
    }
    filter.connect(out);
    out.connect(this.musicGain);
    const send = ctx.createGain();
    send.gain.value = 0.55;
    out.connect(send).connect(this.reverbSend);
  }

  private makeNoise(seconds: number): AudioBuffer {
    const ctx = this.ctx!;
    const len = Math.floor(ctx.sampleRate * seconds);
    const buf = ctx.createBuffer(2, len, ctx.sampleRate);
    for (let ch = 0; ch < 2; ch++) {
      const d = buf.getChannelData(ch);
      let last = 0;
      for (let i = 0; i < len; i++) {
        const white = Math.random() * 2 - 1;
        last = (last + 0.02 * white) / 1.02;
        d[i] = last * 3.4;
      }
    }
    return buf;
  }

  private makeImpulse(seconds: number, decay: number): AudioBuffer {
    const ctx = this.ctx!;
    const len = Math.floor(ctx.sampleRate * seconds);
    const buf = ctx.createBuffer(2, len, ctx.sampleRate);
    for (let ch = 0; ch < 2; ch++) {
      const d = buf.getChannelData(ch);
      for (let i = 0; i < len; i++) {
        d[i] = (Math.random() * 2 - 1) * Math.pow(1 - i / len, decay);
      }
    }
    return buf;
  }

  private burst(time: number, freq: number, q: number, vol: number, dur: number, pan = 0): void {
    if (!this.ctx) return;
    const ctx = this.ctx;
    const src = ctx.createBufferSource();
    src.buffer = this.noiseBuffer;
    const bp = ctx.createBiquadFilter();
    bp.type = 'bandpass';
    bp.frequency.value = freq;
    bp.Q.value = q;
    const g = ctx.createGain();
    g.gain.setValueAtTime(0, time);
    g.gain.linearRampToValueAtTime(vol, time + 0.004);
    g.gain.exponentialRampToValueAtTime(0.0001, time + dur);
    const p = ctx.createStereoPanner();
    p.pan.value = clamp(pan, -1, 1);
    src.connect(bp).connect(g).connect(p).connect(this.sfxBus);
    src.start(time);
    src.stop(time + dur + 0.02);
  }

  private thump(time: number, freq: number, vol: number, dur: number, pan = 0): void {
    if (!this.ctx) return;
    const ctx = this.ctx;
    const o = ctx.createOscillator();
    o.type = 'sine';
    o.frequency.setValueAtTime(freq, time);
    o.frequency.exponentialRampToValueAtTime(freq * 0.55, time + dur);
    const g = ctx.createGain();
    g.gain.setValueAtTime(0, time);
    g.gain.linearRampToValueAtTime(vol, time + 0.008);
    g.gain.exponentialRampToValueAtTime(0.0001, time + dur);
    const p = ctx.createStereoPanner();
    p.pan.value = clamp(pan, -1, 1);
    o.connect(g).connect(p).connect(this.sfxBus);
    o.start(time);
    o.stop(time + dur + 0.02);
  }

  playerFootstep(surface: string): void {
    if (!this.ctx) return;
    const now = this.ctx.currentTime;
    if (surface === 'grass') {
      this.burst(now, 3200, 0.55, 0.038, 0.16);
      this.burst(now + 0.012, 1100, 0.8, 0.022, 0.11);
      return;
    }
    if (surface === 'stone') {
      this.burst(now, 1300, 1.2, 0.05, 0.1);
      this.thump(now, 96, 0.028, 0.11);
      return;
    }
    if (surface === 'water') {
      this.burst(now, 1900, 0.5, 0.085, 0.22);
      this.thump(now, 70, 0.04, 0.16);
      return;
    }
    const freq = surface === 'marble' ? 1500 : surface === 'wood' ? 750 : 420;
    this.burst(now, freq, 1.4, 0.055, 0.1);
    this.thump(now, surface === 'marble' ? 110 : 85, 0.03, 0.12);
  }

  seekerFootstep(pan: number, volume: number): void {
    if (!this.ctx || volume < 0.01) return;
    const now = this.ctx.currentTime;
    this.burst(now, 900, 1.2, 0.1 * volume, 0.16, pan);
    this.thump(now, 72, 0.12 * volume, 0.2, pan);
  }

  hiderStep(pan: number, volume: number): void {
    if (!this.ctx || volume < 0.01) return;
    const now = this.ctx.currentTime;
    this.burst(now, 1500, 1.5, 0.055 * volume, 0.1, pan);
    this.thump(now, 96, 0.04 * volume, 0.1, pan);
  }

  /** A frightened exhale, close enough that direction matters. */
  hiderBreath(pan: number, volume: number): void {
    if (!this.ctx || volume < 0.01) return;
    const now = this.ctx.currentTime;
    this.burst(now, 760, 0.85, 0.045 * volume, 0.46, pan);
    this.burst(now + 0.4, 980, 0.95, 0.028 * volume, 0.34, pan);
  }

  reload(): void {
    if (!this.ctx) return;
    const now = this.ctx.currentTime;
    this.burst(now, 2600, 2.4, 0.055, 0.05);
    this.burst(now + 0.18, 1400, 1.6, 0.035, 0.09);
    this.thump(now + 0.12, 150, 0.025, 0.08);
  }

  reloadDone(): void {
    if (!this.ctx) return;
    const now = this.ctx.currentTime;
    this.burst(now, 3200, 3.2, 0.05, 0.04);
    this.burst(now + 0.07, 1900, 2.1, 0.04, 0.06);
  }

  emptyClick(): void {
    if (!this.ctx) return;
    this.burst(this.ctx.currentTime, 2900, 3.5, 0.045, 0.035);
  }

  hiderFound(): void {
    if (!this.ctx) return;
    const now = this.ctx.currentTime;
    this.burst(now, 2100, 1.4, 0.07, 0.09);
    this.thump(now, 150, 0.12, 0.22);
    this.piano(now + 0.05, midi(84), 0.055, 1.3);
  }

  brush(on: boolean): void {
    if (!this.ctx) return;
    if (on && !this.brushSource) {
      const ctx = this.ctx;
      const src = ctx.createBufferSource();
      src.buffer = this.noiseBuffer;
      src.loop = true;
      const bp = ctx.createBiquadFilter();
      bp.type = 'bandpass';
      bp.frequency.value = 1450;
      bp.Q.value = 1.15;
      const g = ctx.createGain();
      g.gain.value = 0;
      g.gain.setTargetAtTime(0.045, ctx.currentTime, 0.05);
      src.connect(bp).connect(g).connect(this.sfxBus);
      src.start();
      this.brushSource = src;
      this.brushGain = g;
    } else if (!on && this.brushSource) {
      const g = this.brushGain;
      const src = this.brushSource;
      if (g) g.gain.setTargetAtTime(0, this.ctx.currentTime, 0.06);
      setTimeout(() => {
        try {
          src.stop();
        } catch {
          /* already stopped */
        }
      }, 220);
      this.brushSource = null;
      this.brushGain = null;
    }
  }

  /** Wet contact when the brush first touches skin. */
  paintSlap(): void {
    if (!this.ctx) return;
    const ctx = this.ctx;
    const now = ctx.currentTime;
    const src = ctx.createBufferSource();
    src.buffer = this.noiseBuffer;
    const bp = ctx.createBiquadFilter();
    bp.type = 'bandpass';
    bp.frequency.setValueAtTime(1700, now);
    bp.frequency.exponentialRampToValueAtTime(430, now + 0.16);
    bp.Q.value = 1.1;
    const g = ctx.createGain();
    g.gain.setValueAtTime(0.0001, now);
    g.gain.linearRampToValueAtTime(0.13, now + 0.012);
    g.gain.exponentialRampToValueAtTime(0.0001, now + 0.2);
    src.connect(bp).connect(g).connect(this.sfxBus);
    src.start(now);
    src.stop(now + 0.22);
    this.thump(now, 190, 0.05, 0.11);
  }

  /** Tiny plip for a droplet leaving the brush. */
  paintDrip(): void {
    if (!this.ctx) return;
    const ctx = this.ctx;
    const now = ctx.currentTime;
    const o = ctx.createOscillator();
    o.type = 'sine';
    const start = 1500 + Math.random() * 550;
    o.frequency.setValueAtTime(start, now);
    o.frequency.exponentialRampToValueAtTime(start * 0.42, now + 0.075);
    const g = ctx.createGain();
    g.gain.setValueAtTime(0.0001, now);
    g.gain.linearRampToValueAtTime(0.02, now + 0.008);
    g.gain.exponentialRampToValueAtTime(0.0001, now + 0.1);
    o.connect(g).connect(this.sfxBus);
    o.start(now);
    o.stop(now + 0.12);
  }

  eyedropper(): void {
    if (!this.ctx) return;
    const ctx = this.ctx;
    const now = ctx.currentTime;
    const o = ctx.createOscillator();
    o.type = 'sine';
    o.frequency.setValueAtTime(900, now);
    o.frequency.exponentialRampToValueAtTime(1500, now + 0.08);
    const g = ctx.createGain();
    g.gain.setValueAtTime(0.0001, now);
    g.gain.linearRampToValueAtTime(0.05, now + 0.01);
    g.gain.exponentialRampToValueAtTime(0.0001, now + 0.12);
    o.connect(g).connect(this.sfxBus);
    o.start(now);
    o.stop(now + 0.14);
  }

  uiClick(): void {
    if (!this.ctx) return;
    const now = this.ctx.currentTime;
    this.burst(now, 2400, 2.2, 0.03, 0.04);
  }

  detection(): void {
    if (!this.ctx) return;
    const ctx = this.ctx;
    const now = ctx.currentTime;
    for (const f of [220, 233, 311]) {
      const o = ctx.createOscillator();
      o.type = 'sawtooth';
      o.frequency.value = f;
      const g = ctx.createGain();
      g.gain.setValueAtTime(0, now);
      g.gain.linearRampToValueAtTime(0.045, now + 0.5);
      g.gain.exponentialRampToValueAtTime(0.0001, now + 2.0);
      const lp = ctx.createBiquadFilter();
      lp.type = 'lowpass';
      lp.frequency.value = 900;
      o.connect(lp).connect(g).connect(this.sfxBus);
      const send = ctx.createGain();
      send.gain.value = 0.4;
      g.connect(send).connect(this.reverbSend);
      o.start(now);
      o.stop(now + 2.1);
    }
  }

  shot(): void {
    if (!this.ctx) return;
    const ctx = this.ctx;
    const now = ctx.currentTime;
    this.burst(now, 1200, 0.7, 0.55, 0.32);
    this.thump(now, 62, 0.5, 0.42);
    const o = ctx.createOscillator();
    o.type = 'square';
    o.frequency.setValueAtTime(180, now);
    o.frequency.exponentialRampToValueAtTime(45, now + 0.18);
    const g = ctx.createGain();
    g.gain.setValueAtTime(0.12, now);
    g.gain.exponentialRampToValueAtTime(0.0001, now + 0.25);
    o.connect(g).connect(this.sfxBus);
    const send = ctx.createGain();
    send.gain.value = 0.9;
    g.connect(send).connect(this.reverbSend);
    o.start(now);
    o.stop(now + 0.3);
  }

  win(): void {
    if (!this.ctx) return;
    const now = this.ctx.currentTime + 0.1;
    const notes = [60, 64, 67, 72, 76];
    notes.forEach((n, i) => this.piano(now + i * 0.13, midi(n), 0.12, 2.6));
    this.piano(now, midi(48), 0.1, 3.2);
  }

  lose(): void {
    if (!this.ctx) return;
    const now = this.ctx.currentTime + 0.1;
    [36, 39, 43, 46].forEach((n, i) => this.piano(now + i * 0.2, midi(n), 0.12, 3.4));
  }

  private playHeartbeat(intensity: number): void {
    if (!this.ctx) return;
    const now = this.ctx.currentTime;
    const v = 0.06 + intensity * 0.16;
    this.thump(now, 58, v, 0.18);
    this.thump(now + 0.16, 48, v * 0.8, 0.2);
  }
}
