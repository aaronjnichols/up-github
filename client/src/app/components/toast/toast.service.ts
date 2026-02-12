import { Injectable, signal } from '@angular/core';
import { Toast, ToastOptions, ToastType } from './toast.types';

const DEFAULT_DURATION = 4000;

@Injectable({
  providedIn: 'root',
})
export class ToastService {
  readonly toasts = signal<Toast[]>([]);

  success(title: string, message?: string, options?: ToastOptions): string {
    return this.addToast('success', title, message, options);
  }

  error(title: string, message?: string, options?: ToastOptions): string {
    return this.addToast('error', title, message, options);
  }

  warning(title: string, message?: string, options?: ToastOptions): string {
    return this.addToast('warning', title, message, options);
  }

  info(title: string, message?: string, options?: ToastOptions): string {
    return this.addToast('info', title, message, options);
  }

  dismiss(id: string): void {
    this.toasts.update((toasts) => toasts.filter((t) => t.id !== id));
  }

  dismissAll(): void {
    this.toasts.set([]);
  }

  private addToast(
    type: ToastType,
    title: string,
    message?: string,
    options?: ToastOptions,
  ): string {
    const id = crypto.randomUUID();
    const toast: Toast = {
      id,
      type,
      title,
      message,
      duration: options?.duration ?? DEFAULT_DURATION,
      createdAt: Date.now(),
      action: options?.action,
    };
    this.toasts.update((toasts) => [...toasts, toast]);
    return id;
  }
}
