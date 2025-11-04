import { Component, computed, inject, input, output } from '@angular/core';
import { ElementIdService } from '../../services/element-id-service';
import { Icon, IconCode } from '../icon/icon';

@Component({
  selector: 'app-button',
  imports: [Icon],
  host: {
    '[class]': 'hostClasses()',
  },
  template: `
    <button
      class="btn flex items-center justify-center gap-2"
      [class]="buttonClasses()"
      [attr.id]="buttonId()"
      [type]="type()"
      [disabled]="disabled()"
      [attr.title]="title()"
    >
      @if (icon()) {
        <app-icon [iconCode]="icon()!" />
      }
      {{ text() }}
    </button>
  `,
})
export class Button {
  private readonly elementIdService = inject(ElementIdService);

  color = input<
    | 'Default'
    | 'Neutral'
    | 'Primary'
    | 'Secondary'
    | 'Accent'
    | 'Info'
    | 'Success'
    | 'Warning'
    | 'Error'
  >('Primary');
  classes = input<string>('');
  fab = input(false);
  icon = input<IconCode>();
  text = input.required<string>();
  title = input<string>();
  type = input<'submit' | 'reset' | 'button'>('button');
  id = input<string>();
  disabled = input(false);

  generatedButtonId = output<string>();

  hostClasses = computed(() => {
    const classes = [];

    if (this.fab()) {
      classes.push('fixed bottom-6 right-6 z-10');
    }

    if (this.disabled()) {
      classes.push('cursor-not-allowed');
    }

    return classes.join(' ');
  });

  buttonClasses = computed(() => {
    let classes: string[] = this.classes().split(' ');

    if (this.fab()) {
      classes = classes.concat('btn-lg shadow-lg rounded-full'.split(' '));
    }

    switch (this.color()) {
      case 'Default':
        break;
      case 'Neutral':
        classes.push('btn-neutral');
        break;
      case 'Primary':
        classes.push('btn-primary');
        break;
      case 'Secondary':
        classes.push('btn-secondary');
        break;
      case 'Accent':
        classes.push('btn-accent');
        break;
      case 'Info':
        classes.push('btn-info');
        break;
      case 'Success':
        classes.push('btn-success');
        break;
      case 'Warning':
        classes.push('btn-warning');
        break;
      case 'Error':
        classes.push('btn-error');
        break;
    }

    return classes.join(' ');
  });

  buttonId = computed(() => {
    const id = this.id() ?? this.elementIdService.generateId();
    this.generatedButtonId.emit(id);
    return id;
  });
}
