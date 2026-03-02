import { ChangeDetectionStrategy, Component, computed, inject, input, output } from '@angular/core';
import { Icon, IconCode } from 'app/components/icon/icon';
import { ElementIdService } from 'app/services/element-id-service';

export type ButtonColor =
  | 'Default'
  | 'Neutral'
  | 'Primary'
  | 'Secondary'
  | 'Accent'
  | 'Info'
  | 'Success'
  | 'Warning'
  | 'Error'
  | 'Ghost'
  | 'Link';

export type ButtonSize = 'ExtraSmall' | 'Small' | 'Medium' | 'Large' | 'ExtraLarge';

export type ButtonShape = 'Square' | 'Circle' | 'Wide' | 'Block';

@Component({
  selector: 'app-button',
  imports: [Icon],
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: {
    '[class]': 'hostClasses()',
  },
  template: `
    <button
      class="btn flex items-center justify-center gap-2 transition-all duration-300 ease-in-out"
      [class]="buttonClasses()"
      [attr.id]="buttonId()"
      [type]="type()"
      [attr.form]="form()"
      [disabled]="disabled()"
      [attr.title]="title()">
      @if (icon()) {
        <app-icon [iconCode]="icon()!" />
      }
      @if (text()) {
        {{ text() }}
      }
      @if (loading()) {
        <span class="loading loading-spinner opacity-50" [class]="loadingClasses()"></span>
      }
    </button>
  `,
})
export class Button {
  private readonly elementIdService = inject(ElementIdService);

  color = input<ButtonColor>('Primary');
  classes = input<string>('');
  fab = input(false);
  icon = input<IconCode>();
  size = input<ButtonSize>('Medium');
  shape = input<ButtonShape | null>(null);
  text = input<string>('');
  title = input<string>();
  type = input<'submit' | 'reset' | 'button'>('button');
  form = input<string>();
  id = input<string>();
  disabled = input(false);
  loading = input(false);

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
    let classes = new Set<string>(this.classes().split(' '));

    if (this.fab()) {
      classes = new Set([...classes, ...'btn-lg shadow-lg rounded-full'.split(' ')]);
    }

    switch (this.color()) {
      case 'Default':
        break;
      case 'Neutral':
        classes.add('btn-neutral');
        break;
      case 'Primary':
        classes.add('btn-primary');
        break;
      case 'Secondary':
        classes.add('btn-secondary');
        break;
      case 'Accent':
        classes.add('btn-accent');
        break;
      case 'Info':
        classes.add('btn-info');
        break;
      case 'Success':
        classes.add('btn-success');
        break;
      case 'Warning':
        classes.add('btn-warning');
        break;
      case 'Error':
        classes.add('btn-error');
        break;
      case 'Ghost':
        classes.add('btn-ghost');
        break;
      case 'Link':
        classes.add('btn-link');
        break;
    }

    switch (this.size()) {
      case 'ExtraSmall':
        classes.add('btn-xs');
        break;
      case 'Small':
        classes.add('btn-sm');
        break;
      case 'Medium':
        classes.add('btn-md');
        break;
      case 'Large':
        classes.add('btn-lg');
        break;
      case 'ExtraLarge':
        classes.add('btn-xl');
        break;
    }

    switch (this.shape()) {
      case 'Square':
        classes.add('btn-square');
        break;
      case 'Circle':
        classes.add('btn-circle');
        break;
      case 'Wide':
        classes.add('btn-wide');
        break;
      case 'Block':
        classes.add('btn-block');
        break;
    }

    return Array.from(classes).join(' ');
  });

  loadingClasses = computed(() => {
    const buttonClasses = this.buttonClasses().split(' ');

    if (buttonClasses.includes('btn-xs')) {
      return 'loading-xs';
    }
    if (buttonClasses.includes('btn-sm')) {
      return 'loading-sm';
    }
    if (buttonClasses.includes('btn-lg')) {
      return 'loading-lg';
    }
    if (buttonClasses.includes('btn-xl')) {
      return 'loading-xl';
    }

    return 'loading-md';
  });

  buttonId = computed(() => {
    const id = this.id() ?? this.elementIdService.generateId();
    this.generatedButtonId.emit(id);
    return id;
  });
}
