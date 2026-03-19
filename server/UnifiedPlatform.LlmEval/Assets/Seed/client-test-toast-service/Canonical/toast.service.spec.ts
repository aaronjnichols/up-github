import { provideZonelessChangeDetection } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { ToastService } from './toast.service';

describe('ToastService', () => {
  let service: ToastService;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideZonelessChangeDetection()],
    });

    service = TestBed.inject(ToastService);
  });

  afterEach(() => {
    vi.restoreAllMocks();
  });

  it('should create', () => {
    expect(service).toBeTruthy();
  });

  it('should return the toast id when adding a success toast', () => {
    vi.spyOn(crypto, 'randomUUID').mockReturnValue('toast-success-1');

    const id = service.success('Saved', 'Project saved');
    const [toast] = service.toasts();

    expect(id).toBe('toast-success-1');
    expect(toast.id).toBe('toast-success-1');
    expect(toast.type).toBe('success');
    expect(toast.title).toBe('Saved');
    expect(toast.message).toBe('Project saved');
  });

  it('should dismiss a specific toast by id', () => {
    vi.spyOn(crypto, 'randomUUID')
      .mockReturnValueOnce('toast-1')
      .mockReturnValueOnce('toast-2');

    service.success('One');
    service.error('Two');

    service.dismiss('toast-1');

    expect(service.toasts().map((toast) => toast.id)).toEqual(['toast-2']);
  });

  it('should dismiss all toasts', () => {
    vi.spyOn(crypto, 'randomUUID')
      .mockReturnValueOnce('toast-1')
      .mockReturnValueOnce('toast-2');

    service.success('One');
    service.warning('Two');

    service.dismissAll();

    expect(service.toasts()).toEqual([]);
  });

  it('should use default duration of 4000ms', () => {
    vi.spyOn(crypto, 'randomUUID').mockReturnValue('toast-default-duration');

    service.info('Heads up');

    expect(service.toasts()[0].duration).toBe(4000);
  });
});
