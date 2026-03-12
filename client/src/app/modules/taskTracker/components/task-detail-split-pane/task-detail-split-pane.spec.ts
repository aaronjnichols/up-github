import { provideZonelessChangeDetection } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { vi } from 'vitest';
import { TaskDetailSplitPane } from './task-detail-split-pane';

describe('TaskDetailSplitPane', () => {
  let component: TaskDetailSplitPane;
  let fixture: ComponentFixture<TaskDetailSplitPane>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [TaskDetailSplitPane],
      providers: [provideZonelessChangeDetection()],
    }).compileComponents();

    fixture = TestBed.createComponent(TaskDetailSplitPane);
    component = fixture.componentInstance;
    fixture.componentRef.setInput('showDetail', true);
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  it('should clamp resized width to preserve the main pane width', () => {
    const nativeElement = (
      component as unknown as { container: () => { nativeElement: HTMLElement } }
    ).container().nativeElement;

    vi.spyOn(nativeElement, 'getBoundingClientRect').mockReturnValue({
      bottom: 800,
      height: 800,
      left: 0,
      right: 1200,
      toJSON: () => ({}),
      top: 0,
      width: 1200,
      x: 0,
      y: 0,
    });

    (
      component as unknown as {
        onResizeStart: (event: Pick<PointerEvent, 'clientX' | 'preventDefault'>) => void;
      }
    ).onResizeStart({ clientX: 700, preventDefault: vi.fn() });

    (
      component as unknown as {
        onDocumentPointerMove: (event: Pick<PointerEvent, 'clientX'>) => void;
      }
    ).onDocumentPointerMove({ clientX: 40 });

    expect((component as unknown as { detailPaneWidth: () => number }).detailPaneWidth()).toBe(680);

    (
      component as unknown as {
        onResizeEnd: () => void;
      }
    ).onResizeEnd();
  });

  it('should resize from the keyboard in fixed steps', () => {
    const nativeElement = (
      component as unknown as { container: () => { nativeElement: HTMLElement } }
    ).container().nativeElement;

    vi.spyOn(nativeElement, 'getBoundingClientRect').mockReturnValue({
      bottom: 800,
      height: 800,
      left: 0,
      right: 1400,
      toJSON: () => ({}),
      top: 0,
      width: 1400,
      x: 0,
      y: 0,
    });

    (
      component as unknown as {
        onSeparatorKeyDown: (event: Pick<KeyboardEvent, 'key' | 'preventDefault'>) => void;
      }
    ).onSeparatorKeyDown({ key: 'ArrowLeft', preventDefault: vi.fn() });

    expect((component as unknown as { detailPaneWidth: () => number }).detailPaneWidth()).toBe(704);
  });

  it('should shrink below the default minimum detail width to preserve the main pane', () => {
    const nativeElement = (
      component as unknown as { container: () => { nativeElement: HTMLElement } }
    ).container().nativeElement;

    vi.spyOn(nativeElement, 'getBoundingClientRect').mockReturnValue({
      bottom: 800,
      height: 800,
      left: 0,
      right: 800,
      toJSON: () => ({}),
      top: 0,
      width: 800,
      x: 0,
      y: 0,
    });

    (
      component as unknown as {
        onWindowResize: () => void;
      }
    ).onWindowResize();

    expect(
      (component as unknown as { allowedMaxDetailWidth: () => number }).allowedMaxDetailWidth(),
    ).toBe(280);
    expect((component as unknown as { detailPaneWidth: () => number }).detailPaneWidth()).toBe(280);
  });
});
