import { NgTemplateOutlet } from '@angular/common';
import {
  ChangeDetectionStrategy,
  Component,
  TemplateRef,
  computed,
  contentChild,
  effect,
  input,
  model,
  output,
  signal,
} from '@angular/core';
import { Modal, ModalHeight, ModalWidth } from 'app/components/modal/modal';
import { TaskDetailSplitPane } from '../task-detail-split-pane/task-detail-split-pane';

const DESKTOP_BREAKPOINT = 1280;
const DESKTOP_MIN_EDITOR_WIDTH = 860;

type TaskEditorLayout = 'desktop' | 'mobile';
type TaskEditorTemplateContext = {
  $implicit: TaskEditorLayout;
};

@Component({
  selector: 'app-task-editor-shell',
  imports: [Modal, NgTemplateOutlet, TaskDetailSplitPane],
  template: `
    <app-task-detail-split-pane
      [showDetail]="showDesktopEditor()"
      [minDetailWidth]="desktopMinWidth()"
      [minMainWidth]="desktopMinMainWidth()">
      <div splitPaneMain class="relative h-full min-w-0 overflow-hidden bg-base-200/50">
        <ng-content select="[taskEditorMain]" />
      </div>

      @if (showDesktopEditor() && editorTemplate()) {
        <aside splitPaneDetail class="h-full">
          <ng-container
            [ngTemplateOutlet]="editorTemplate()"
            [ngTemplateOutletContext]="desktopContext" />
        </aside>
      }
    </app-task-detail-split-pane>

    @if (showMobileEditor()) {
      <app-modal
        [(visible)]="visible"
        [title]="mobileTitle()"
        [height]="mobileHeight()"
        [width]="mobileWidth()"
        [overflowVisible]="mobileOverflowVisible()">
        @if (editorTemplate()) {
          <ng-container
            [ngTemplateOutlet]="editorTemplate()"
            [ngTemplateOutletContext]="mobileContext" />
        }
      </app-modal>
    }
  `,
  host: {
    '(window:resize)': 'onWindowResize()',
    class: 'block h-full min-h-0 min-w-0 flex-1 overflow-hidden',
  },
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class TaskEditorShell {
  readonly desktopMinWidth = input(DESKTOP_MIN_EDITOR_WIDTH);
  readonly desktopMinMainWidth = input(350);
  readonly visible = model(false);
  readonly mobileTitle = input('');
  readonly mobileHeight = input<ModalHeight>('Auto');
  readonly mobileWidth = input<ModalWidth>('Auto');
  readonly mobileOverflowVisible = input(false);

  readonly closed = output<void>();

  protected readonly isDesktopViewport = signal(this.getIsDesktopViewport());
  protected readonly editorTemplate =
    contentChild<TemplateRef<TaskEditorTemplateContext>>('taskEditor');
  protected readonly showDesktopEditor = computed(() => this.visible() && this.isDesktopViewport());
  protected readonly showMobileEditor = computed(() => this.visible() && !this.isDesktopViewport());
  protected readonly desktopContext: TaskEditorTemplateContext = { $implicit: 'desktop' };
  protected readonly mobileContext: TaskEditorTemplateContext = { $implicit: 'mobile' };
  private wasVisible: boolean | null = null;

  constructor() {
    effect(() => {
      const isVisible = this.visible();
      if (this.wasVisible === null) {
        this.wasVisible = isVisible;
        return;
      }
      if (isVisible === this.wasVisible) {
        return;
      }
      if (!isVisible) {
        this.closed.emit();
      }
      this.wasVisible = isVisible;
    });
  }

  protected onWindowResize() {
    this.isDesktopViewport.set(this.getIsDesktopViewport());
  }

  private getIsDesktopViewport() {
    return typeof window !== 'undefined' && window.innerWidth >= DESKTOP_BREAKPOINT;
  }
}
