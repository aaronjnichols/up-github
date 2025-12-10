import { ChangeDetectionStrategy, Component, input, OnInit, output, signal } from '@angular/core';
import { Button, ButtonColor } from 'app/components/button/button';
import { IconCode } from 'app/components/icon/icon';

@Component({
  selector: 'app-clipboard-button',
  imports: [Button],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <app-button
      (click)="copyToClipboard()"
      [classes]="classes()"
      [color]="color()"
      [disabled]="copying()"
      [icon]="icon()"
      [text]="text()"
      [title]="title()"
      [type]="type()"
      class="block"
    />
  `,
})
export class ClipboardButton implements OnInit {
  // eslint-disable-next-line @angular-eslint/no-input-rename
  initialClasses = input<string>('', { alias: 'classes' });
  // eslint-disable-next-line @angular-eslint/no-input-rename
  initialColor = input<ButtonColor>('Default', { alias: 'color' });
  // eslint-disable-next-line @angular-eslint/no-input-rename
  initialText = input.required<string>({ alias: 'text' });
  textToCopy = input.required<string>();
  type = input<'submit' | 'reset' | 'button'>('button');
  title = input<string>('Copy to Clipboard');
  icon = input<IconCode>('content_copy');

  copied = output<string>();

  classes = signal<string>('');
  color = signal<ButtonColor>('Default');
  copying = signal<boolean>(false);
  text = signal<string>('');

  ngOnInit(): void {
    this.classes.set(this.initialClasses());
    this.color.set(this.initialColor());
    this.text.set(this.initialText());
  }

  async copyToClipboard() {
    this.copying.set(true);

    try {
      await navigator.clipboard.writeText(this.textToCopy());
      this.color.set('Success');
      this.text.set('Copied!');
      this.copied.emit(this.textToCopy());
      this.addCopiedButtonStyles();

      setTimeout(() => {
        this.removeCopiedButtonStyles();
        this.color.set(this.initialColor());
        this.text.set(this.initialText());
        this.copying.set(false);
      }, 3000);
    } catch {
      this.color.set('Error');
      this.text.set('Failed');

      setTimeout(() => {
        this.color.set(this.initialColor());
        this.text.set(this.initialText());
        this.copying.set(false);
      }, 3000);
    }
  }

  addCopiedButtonStyles() {
    const currentClasses = new Set(this.classes().split(' ').filter(Boolean));
    currentClasses.add('btn-soft');
    this.classes.set(Array.from(currentClasses).join(' '));
  }

  removeCopiedButtonStyles() {
    const currentClasses = new Set(this.classes().split(' ').filter(Boolean));
    currentClasses.delete('btn-soft');
    this.classes.set(Array.from(currentClasses).join(' '));
  }
}
