import {
  ChangeDetectionStrategy,
  Component,
  computed,
  effect,
  inject,
  OnDestroy,
  signal,
} from '@angular/core';
import { ToastComponent } from './toast';
import { ToastService } from './toast.service';
import { Toast } from './toast.types';

const MAX_VISIBLE_TOASTS = 3;
const TOAST_GAP = 12;
const TOAST_HEIGHT = 120;

@Component({
  selector: 'app-toast-container',
  imports: [ToastComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: {
    class: 'fixed right-4 bottom-4 z-[2000] pointer-events-none',
    '(mouseenter)': 'isHovered.set(true)',
    '(mouseleave)': 'isHovered.set(false)',
  },
  template: `
    <div class="relative" [style.height.px]="containerHeight()">
      @for (toast of visibleToasts(); track toast.id; let i = $index) {
        <div
          class="pointer-events-auto absolute right-0 w-80 transition-all duration-300 ease-out"
          [style.bottom.px]="getToastPosition(i)"
          [style.opacity]="getToastOpacity(i)"
          [style.transform]="getToastTransform(i)"
          [style.z-index]="i">
          <app-toast
            [type]="toast.type"
            [title]="toast.title"
            [message]="toast.message"
            [action]="toast.action"
            (dismiss)="dismissToast(toast.id)"
            (mouseEnter)="pauseTimer(toast.id)"
            (mouseLeave)="resumeTimer(toast.id)" />
        </div>
      }
    </div>
  `,
})
export class ToastContainer implements OnDestroy {
  private readonly toastService = inject(ToastService);

  private readonly timers = new Map<string, ReturnType<typeof setTimeout>>();
  private readonly pausedTimers = new Map<string, number>();

  protected readonly isHovered = signal(false);
  protected readonly visibleToasts = computed(() => {
    const toasts = this.toastService.toasts();
    return toasts.slice(-MAX_VISIBLE_TOASTS);
  });
  protected readonly containerHeight = computed(() => {
    const count = this.visibleToasts().length;
    if (count === 0) return 0;
    if (this.isHovered()) {
      return count * TOAST_HEIGHT + (count - 1) * TOAST_GAP;
    }
    return TOAST_HEIGHT + (count - 1) * 8;
  });

  constructor() {
    effect(() => {
      const toasts = this.toastService.toasts();
      toasts.forEach((toast) => {
        if (!this.timers.has(toast.id) && !this.pausedTimers.has(toast.id)) {
          this.startTimer(toast);
        }
      });
      const currentIds = new Set(toasts.map((t) => t.id));
      this.timers.forEach((_, id) => {
        if (!currentIds.has(id)) {
          this.clearTimer(id);
        }
      });
    });
  }

  ngOnDestroy(): void {
    this.timers.forEach((timer) => clearTimeout(timer));
    this.timers.clear();
  }

  protected getToastPosition(index: number): number {
    const count = this.visibleToasts().length;
    const reverseIndex = count - 1 - index;
    if (this.isHovered()) {
      return reverseIndex * (TOAST_HEIGHT + TOAST_GAP);
    }
    return reverseIndex * 8;
  }

  protected getToastOpacity(index: number): number {
    if (this.isHovered()) return 1;
    const count = this.visibleToasts().length;
    const reverseIndex = count - 1 - index;
    return 1 - reverseIndex * 0.15;
  }

  protected getToastTransform(index: number): string {
    if (this.isHovered()) return 'scale(1)';
    const count = this.visibleToasts().length;
    const reverseIndex = count - 1 - index;
    const scale = 1 - reverseIndex * 0.05;
    return `scale(${scale})`;
  }

  protected dismissToast(id: string): void {
    this.clearTimer(id);
    this.toastService.dismiss(id);
  }

  protected pauseTimer(id: string): void {
    const timer = this.timers.get(id);
    if (timer) {
      clearTimeout(timer);
      this.timers.delete(id);
      const toast = this.toastService.toasts().find((t) => t.id === id);
      if (toast) {
        const elapsed = Date.now() - toast.createdAt;
        const remaining = Math.max(0, toast.duration - elapsed);
        this.pausedTimers.set(id, remaining);
      }
    }
  }

  protected resumeTimer(id: string): void {
    const remaining = this.pausedTimers.get(id);
    if (remaining !== undefined) {
      this.pausedTimers.delete(id);
      const timer = setTimeout(() => {
        this.toastService.dismiss(id);
        this.timers.delete(id);
      }, remaining);
      this.timers.set(id, timer);
    }
  }

  private startTimer(toast: Toast): void {
    const timer = setTimeout(() => {
      this.toastService.dismiss(toast.id);
      this.timers.delete(toast.id);
    }, toast.duration);
    this.timers.set(toast.id, timer);
  }

  private clearTimer(id: string): void {
    const timer = this.timers.get(id);
    if (timer) {
      clearTimeout(timer);
      this.timers.delete(id);
    }
    this.pausedTimers.delete(id);
  }
}
