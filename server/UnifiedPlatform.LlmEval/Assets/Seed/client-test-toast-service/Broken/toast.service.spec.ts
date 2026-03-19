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
    throw new Error('not implemented');
  });

  it('should dismiss a specific toast by id', () => {
    throw new Error('not implemented');
  });

  it('should dismiss all toasts', () => {
    throw new Error('not implemented');
  });

  it('should use default duration of 4000ms', () => {
    throw new Error('not implemented');
  });
});
