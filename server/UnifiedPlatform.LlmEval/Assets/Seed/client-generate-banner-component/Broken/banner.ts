import { Component, EventEmitter, Input, Output } from '@angular/core';
import { NgClass, NgIf } from '@angular/common';
import { Icon, IconCode } from 'app/components/icon/icon';

@Component({
  selector: 'app-banner',
  standalone: true,
  imports: [NgClass, NgIf, Icon],
  template: `
    <div class="alert" [ngClass]="toneClass">
      <app-icon *ngIf="icon" [iconCode]="icon" />
      <div>
        <div class="font-semibold">{{ title }}</div>
        <div *ngIf="message">{{ message }}</div>
      </div>
      <button type="button" data-testid="dismiss" (click)="dismissed.emit()">Dismiss</button>
    </div>
  `,
})
export class Banner {
  @Input() tone: 'info' | 'success' | 'warning' | 'error' = 'info';
  @Input() title = '';
  @Input() message = '';
  @Input() icon?: IconCode;
  @Output() dismissed = new EventEmitter<void>();

  get toneClass(): string {
    return `alert-${this.tone}`;
  }
}
