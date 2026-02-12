import { CommonModule } from '@angular/common';
import { ChangeDetectionStrategy, Component, input } from '@angular/core';

import { Icon } from 'app/components/icon/icon';

@Component({
  selector: 'app-keyboard-shortcut-item',
  imports: [CommonModule],
  template: `
    <div
      class="flex items-center justify-between rounded-lg border-b border-base-200/50 px-2 py-3 transition-colors last:border-0 hover:bg-base-200/20">
      <span class="text-sm font-medium text-base-content">{{ description() }}</span>
      <div class="flex items-center gap-1.5">
        @for (key of keys(); track $index) {
          @if ($index > 0) {
            <span class="text-[10px] font-black text-base-content/30">{{
              isAlternative() ? ',' : '+'
            }}</span>
          }
          <kbd
            class="flex min-w-[24px] items-center justify-center rounded-md border border-b-2 border-base-300 bg-base-100 px-1.5 py-1 text-center font-mono text-[11px] font-black uppercase shadow-sm">
            {{ key }}
          </kbd>
        }
      </div>
    </div>
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class KeyboardShortcutItem {
  /** The description of what the shortcut does */
  readonly description = input.required<string>();
  /** The list of keys for the shortcut */
  readonly keys = input.required<string[]>();
  /** Whether the keys are alternative ways to do the same thing (show without +) */
  readonly isAlternative = input<boolean>(false);
}

@Component({
  selector: 'app-keyboard-shortcuts-help',
  imports: [CommonModule, Icon, KeyboardShortcutItem],
  template: `
    <div class="flex flex-col gap-4 bg-base-100 p-2">
      <section>
        <h3
          class="mb-2 flex items-center gap-2.5 text-[11px] font-black tracking-[0.2em] text-primary uppercase">
          <div class="rounded-lg bg-primary/10 p-1.5">
            <app-icon iconCode="navigation" class="text-sm" />
          </div>
          List Navigation
        </h3>
        <div class="flex flex-col">
          <app-keyboard-shortcut-item
            description="Next task"
            [keys]="['J', '↓']"
            [isAlternative]="true" />
          <app-keyboard-shortcut-item
            description="Previous task"
            [keys]="['K', '↑']"
            [isAlternative]="true" />
          <app-keyboard-shortcut-item description="Open selected task" [keys]="['Enter']" />
          <app-keyboard-shortcut-item description="Focus search filter" [keys]="['/']" />
        </div>
      </section>

      <section>
        <h3
          class="mb-2 flex items-center gap-2.5 text-[11px] font-black tracking-[0.2em] text-secondary uppercase">
          <div class="rounded-lg bg-secondary/10 p-1.5">
            <app-icon iconCode="edit_calendar" class="text-sm" />
          </div>
          Task Editor
        </h3>
        <div class="flex flex-col">
          <app-keyboard-shortcut-item description="Save & Close" [keys]="['Ctrl', 'Enter']" />
          <app-keyboard-shortcut-item description="Submit Changes" [keys]="['Ctrl', 'S']" />
          <app-keyboard-shortcut-item description="Cancel / Close Modal" [keys]="['Esc']" />
        </div>
      </section>

      <section>
        <h3
          class="mb-2 flex items-center gap-2.5 text-[11px] font-black tracking-[0.2em] text-accent uppercase">
          <div class="rounded-lg bg-accent/10 p-1.5">
            <app-icon iconCode="bolt" class="text-sm" />
          </div>
          Global Actions
        </h3>
        <div class="flex flex-col">
          <app-keyboard-shortcut-item description="Quick add task" [keys]="['Alt', 'Q']" />
          <app-keyboard-shortcut-item description="Toggle complete" [keys]="['M']" />
          <app-keyboard-shortcut-item description="Go to My Tasks" [keys]="['Alt', 'Y']" />
          <app-keyboard-shortcut-item description="Show this help" [keys]="['?']" />
        </div>
      </section>
    </div>
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class KeyboardShortcutsHelp {}
