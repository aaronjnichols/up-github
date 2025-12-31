import { ChangeDetectionStrategy, Component, signal } from '@angular/core';
import { ICellRendererAngularComp } from 'ag-grid-angular';
import { ICellRendererParams } from 'ag-grid-enterprise';
import { Button, ButtonColor } from 'app/components/button/button';

export type ButtonCellRendererParams<T> = ICellRendererParams & {
  text: string;
  classes?: string;
  color: ButtonColor;
  onClick?: (data: T) => void;
};

@Component({
  imports: [Button],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<app-button
    [text]="buttonText()"
    [classes]="classes()"
    [color]="buttonColor()"
    (click)="onButtonClick()"></app-button>`,
})
export class ButtonCellRenderer<T> implements ICellRendererAngularComp {
  protected readonly buttonText = signal('');
  protected readonly buttonColor = signal<ButtonColor>('Default');
  protected readonly classes = signal('');
  private onClickCallback: ((data: T) => void) | undefined;
  private data: T | null = null;

  onButtonClick(): void {
    if (this.onClickCallback) {
      this.onClickCallback(this.data!);
    }
  }

  agInit(params: ButtonCellRendererParams<T>): void {
    this.buttonText.set(params?.text ?? '');
    this.buttonColor.set(params?.color ?? 'Default');
    this.classes.set(params?.classes ?? '');
    this.onClickCallback = params?.onClick;
    this.data = params.data ?? null;
  }

  refresh(): boolean {
    return false;
  }
}
