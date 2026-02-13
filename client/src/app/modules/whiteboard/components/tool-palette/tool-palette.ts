import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { Icon, IconCode } from 'app/components/icon/icon';
import { WhiteboardStateService } from '../../services/whiteboard-state.service';
import { ToolType } from '../../viewmodels/tool-types';

@Component({
  selector: 'app-tool-palette',
  imports: [Icon],
  host: {
    class: 'z-20 flex flex-none items-start',
  },
  template: `
    <div class="rounded-2xl border border-base-300/70 bg-base-100/90 p-2 shadow-xl backdrop-blur">
      <div class="flex flex-col gap-1.5" role="toolbar" aria-label="Drawing tools">
        @for (tool of tools; track tool.id) {
          <button
            class="btn flex btn-square items-center justify-center rounded-xl p-0 transition-all btn-sm"
            [class.btn-primary]="currentTool() === tool.id"
            [class.btn-ghost]="currentTool() !== tool.id"
            [class.shadow-sm]="currentTool() === tool.id"
            [class.border]="currentTool() === tool.id"
            [class.border-primary]="currentTool() === tool.id"
            [class.border-opacity-40]="currentTool() === tool.id"
            (click)="setTool(tool.id)"
            [title]="tool.label"
            [attr.aria-label]="tool.label"
            [attr.aria-pressed]="currentTool() === tool.id">
            <app-icon
              [iconCode]="tool.icon"
              [class]="
                currentTool() === tool.id ? 'text-white' : 'text-base-content/75'
              "></app-icon>
          </button>
        }
      </div>
    </div>
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ToolPalette {
  private readonly stateService = inject(WhiteboardStateService);

  protected readonly currentTool = this.stateService.currentTool;

  protected readonly tools: readonly { id: ToolType; label: string; icon: IconCode }[] = [
    { id: 'select', label: 'Select (V)', icon: 'near_me' },
    { id: 'hand', label: 'Pan (H)', icon: 'pan_tool' },
    { id: 'pen', label: 'Pen (P)', icon: 'edit' },
    { id: 'rectangle', label: 'Rectangle (R)', icon: 'rectangle' },
    { id: 'ellipse', label: 'Ellipse (E)', icon: 'circle' },
    { id: 'line', label: 'Line (L)', icon: 'horizontal_rule' },
    { id: 'arrow', label: 'Arrow (A)', icon: 'arrow_right_alt' },
    { id: 'text', label: 'Text (T)', icon: 'text_fields' },
    { id: 'sticky', label: 'Sticky Note (S)', icon: 'sticky_note_2' },
    { id: 'eraser', label: 'Eraser (Del)', icon: 'delete' },
  ];

  protected setTool(tool: ToolType): void {
    this.stateService.currentTool.set(tool);
  }
}
