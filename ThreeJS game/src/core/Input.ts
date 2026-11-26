import { clamp } from './utils';

type KeyHandler = (e: KeyboardEvent, down: boolean) => void;

export class Input {
  readonly keys = new Set<string>();
  readonly justPressed = new Set<string>();
  mouseX = 0;
  mouseY = 0;
  ndcX = 0;
  ndcY = 0;
  mouseDX = 0;
  mouseDY = 0;
  wheel = 0;
  leftDown = false;
  rightDown = false;
  leftPressed = false;
  rightPressed = false;
  pointerLocked = false;
  sensitivity = 1;
  invertY = false;

  private canvas: HTMLCanvasElement;
  private keyHandlers: KeyHandler[] = [];
  private clickHandlers: ((button: number) => void)[] = [];
  private pointerLockHandlers: ((locked: boolean) => void)[] = [];
  private enabled = true;

  constructor(canvas: HTMLCanvasElement) {
    this.canvas = canvas;
    window.addEventListener('keydown', this.onKeyDown);
    window.addEventListener('keyup', this.onKeyUp);
    window.addEventListener('mousemove', this.onMouseMove);
    window.addEventListener('mousedown', this.onMouseDown);
    window.addEventListener('mouseup', this.onMouseUp);
    window.addEventListener('wheel', this.onWheel, { passive: false });
    window.addEventListener('blur', this.onBlur);
    document.addEventListener('pointerlockchange', this.onPointerLockChange);
    canvas.addEventListener('contextmenu', (e) => e.preventDefault());
  }

  onKey(handler: KeyHandler): void {
    this.keyHandlers.push(handler);
  }

  onClick(handler: (button: number) => void): void {
    this.clickHandlers.push(handler);
  }

  onPointerLock(handler: (locked: boolean) => void): void {
    this.pointerLockHandlers.push(handler);
  }

  setEnabled(v: boolean): void {
    this.enabled = v;
    if (!v) {
      this.keys.clear();
      this.leftDown = false;
      this.rightDown = false;
    }
  }

  requestPointerLock(): void {
    if (document.pointerLockElement !== this.canvas) {
      this.canvas.requestPointerLock?.();
    }
  }

  exitPointerLock(): void {
    if (document.pointerLockElement === this.canvas) document.exitPointerLock();
  }

  isDown(code: string): boolean {
    return this.keys.has(code);
  }

  wasPressed(code: string): boolean {
    return this.justPressed.has(code);
  }

  endFrame(): void {
    this.justPressed.clear();
    this.mouseDX = 0;
    this.mouseDY = 0;
    this.wheel = 0;
    this.leftPressed = false;
    this.rightPressed = false;
  }

  private onKeyDown = (e: KeyboardEvent) => {
    if (!this.enabled) return;
    if (!this.keys.has(e.code)) this.justPressed.add(e.code);
    this.keys.add(e.code);
    for (const h of this.keyHandlers) h(e, true);
    if (['Space', 'Tab', 'KeyF', 'KeyR'].includes(e.code)) e.preventDefault();
  };

  private onKeyUp = (e: KeyboardEvent) => {
    this.keys.delete(e.code);
    for (const h of this.keyHandlers) h(e, false);
  };

  private onMouseMove = (e: MouseEvent) => {
    if (!this.enabled) return;
    const rect = this.canvas.getBoundingClientRect();
    this.mouseX = e.clientX;
    this.mouseY = e.clientY;
    this.ndcX = ((e.clientX - rect.left) / rect.width) * 2 - 1;
    this.ndcY = -((e.clientY - rect.top) / rect.height) * 2 + 1;
    this.mouseDX += e.movementX;
    this.mouseDY += e.movementY;
  };

  private onMouseDown = (e: MouseEvent) => {
    if (!this.enabled) return;
    if (e.button === 0) {
      this.leftDown = true;
      this.leftPressed = true;
    }
    if (e.button === 2) {
      this.rightDown = true;
      this.rightPressed = true;
    }
    for (const h of this.clickHandlers) h(e.button);
  };

  private onMouseUp = (e: MouseEvent) => {
    if (e.button === 0) this.leftDown = false;
    if (e.button === 2) this.rightDown = false;
  };

  private onWheel = (e: WheelEvent) => {
    if (!this.enabled) return;
    this.wheel += clamp(e.deltaY, -120, 120);
  };

  private onBlur = () => {
    this.keys.clear();
    this.leftDown = false;
    this.rightDown = false;
  };

  private onPointerLockChange = () => {
    this.pointerLocked = document.pointerLockElement === this.canvas;
    for (const h of this.pointerLockHandlers) h(this.pointerLocked);
  };
}
