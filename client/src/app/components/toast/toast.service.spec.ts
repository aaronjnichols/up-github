import { TestBed } from '@angular/core/testing';
import { ToastService } from './toast.service';

describe('ToastService', () => {
  let service: ToastService;

  beforeEach(() => {
    TestBed.configureTestingModule({});
    service = TestBed.inject(ToastService);
  });

  it('should be created', () => {
    expect(service).toBeTruthy();
  });

  it('should add a success toast', () => {
    service.success('Title', 'Message');
    expect(service.toasts().length).toBe(1);
    expect(service.toasts()[0].type).toBe('success');
    expect(service.toasts()[0].title).toBe('Title');
    expect(service.toasts()[0].message).toBe('Message');
  });

  it('should add an error toast', () => {
    service.error('Error Title');
    expect(service.toasts().length).toBe(1);
    expect(service.toasts()[0].type).toBe('error');
  });

  it('should add a warning toast', () => {
    service.warning('Warning Title');
    expect(service.toasts().length).toBe(1);
    expect(service.toasts()[0].type).toBe('warning');
  });

  it('should add an info toast', () => {
    service.info('Info Title');
    expect(service.toasts().length).toBe(1);
    expect(service.toasts()[0].type).toBe('info');
  });

  it('should return toast id when adding', () => {
    const id = service.success('Title');
    expect(id).toBeTruthy();
    expect(service.toasts()[0].id).toBe(id);
  });

  it('should dismiss a specific toast', () => {
    const id1 = service.success('Toast 1');
    const id2 = service.success('Toast 2');
    service.dismiss(id1);
    expect(service.toasts().length).toBe(1);
    expect(service.toasts()[0].id).toBe(id2);
  });

  it('should dismiss all toasts', () => {
    service.success('Toast 1');
    service.success('Toast 2');
    service.dismissAll();
    expect(service.toasts().length).toBe(0);
  });

  it('should use default duration of 4000ms', () => {
    service.success('Title');
    expect(service.toasts()[0].duration).toBe(4000);
  });

  it('should allow custom duration', () => {
    service.success('Title', 'Message', { duration: 10000 });
    expect(service.toasts()[0].duration).toBe(10000);
  });

  it('should add message as optional', () => {
    service.success('Title Only');
    expect(service.toasts()[0].message).toBeUndefined();
  });
});
