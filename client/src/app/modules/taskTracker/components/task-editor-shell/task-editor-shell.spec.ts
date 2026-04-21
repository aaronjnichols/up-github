import { Component, provideZonelessChangeDetection, signal } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { By } from '@angular/platform-browser';
import { Modal } from 'app/components/modal/modal';

import { TaskDetailSplitPane } from '../task-detail-split-pane/task-detail-split-pane';
import { TaskEditorShell } from './task-editor-shell';

@Component({
  imports: [TaskEditorShell],
  template: `
    <app-task-editor-shell
      [(visible)]="visible"
      mobileTitle="Task Details"
      mobileWidth="Large"
      (closed)="onClosed()">
      <div taskEditorMain class="main-content">Main Content</div>
      <ng-template #taskEditor let-layout>
        <div class="editor-content">{{ layout }}</div>
      </ng-template>
    </app-task-editor-shell>
  `,
})
class TestHostComponent {
  readonly visible = signal(false);
  readonly closedCount = signal(0);

  onClosed() {
    this.closedCount.update((count) => count + 1);
  }
}

describe('TaskEditorShell', () => {
  let fixture: ComponentFixture<TestHostComponent>;
  let component: TestHostComponent;

  const setViewportWidth = (width: number) => {
    Object.defineProperty(window, 'innerWidth', {
      configurable: true,
      writable: true,
      value: width,
    });
  };

  beforeEach(async () => {
    setViewportWidth(1280);

    await TestBed.configureTestingModule({
      imports: [TestHostComponent],
      providers: [provideZonelessChangeDetection()],
    }).compileComponents();

    fixture = TestBed.createComponent(TestHostComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should render projected main content', () => {
    const mainContent = fixture.nativeElement.querySelector('.main-content') as HTMLDivElement;

    expect(mainContent.textContent?.trim()).toBe('Main Content');
  });

  it('should size the shell host to fill split pane layouts', () => {
    const host = fixture.nativeElement.querySelector('app-task-editor-shell') as HTMLElement;

    expect(host.className).toContain('flex-1');
    expect(host.className).toContain('h-full');
    expect(host.className).toContain('min-w-0');
    expect(host.className).toContain('overflow-hidden');
  });

  it('should render only the desktop editor template on desktop viewports', () => {
    component.visible.set(true);
    fixture.detectChanges();

    const editorContent = fixture.nativeElement.querySelectorAll('.editor-content');

    expect(Array.from(editorContent, (element: Element) => element.textContent?.trim())).toEqual([
      'desktop',
    ]);
  });

  it('should enforce the desktop minimum editor width on the split pane', () => {
    component.visible.set(true);
    fixture.detectChanges();

    const splitPane = fixture.debugElement.query(By.directive(TaskDetailSplitPane))
      .componentInstance as TaskDetailSplitPane;

    expect(splitPane.minDetailWidth()).toBe(860);
    expect(splitPane.minMainWidth()).toBe(350);
  });

  it('should render only the mobile editor template on mobile viewports', () => {
    setViewportWidth(768);
    window.dispatchEvent(new Event('resize'));
    fixture.detectChanges();

    component.visible.set(true);
    fixture.detectChanges();

    const editorContent = fixture.nativeElement.querySelectorAll('.editor-content');

    expect(Array.from(editorContent, (element: Element) => element.textContent?.trim())).toEqual([
      'mobile',
    ]);
  });

  it('should switch to the mobile editor before narrow desktop widths become cramped', () => {
    setViewportWidth(1180);
    window.dispatchEvent(new Event('resize'));
    fixture.detectChanges();

    component.visible.set(true);
    fixture.detectChanges();

    const editorContent = fixture.nativeElement.querySelectorAll('.editor-content');

    expect(Array.from(editorContent, (element: Element) => element.textContent?.trim())).toEqual([
      'mobile',
    ]);
  });

  it('should emit closed when the mobile modal closes', () => {
    setViewportWidth(768);
    window.dispatchEvent(new Event('resize'));
    fixture.detectChanges();

    component.visible.set(true);
    fixture.detectChanges();

    const modal = fixture.debugElement.query(By.directive(Modal)).componentInstance as Modal;
    modal.visible.set(false);
    fixture.detectChanges();

    expect(component.visible()).toBe(false);
    expect(component.closedCount()).toBe(1);
  });
});
