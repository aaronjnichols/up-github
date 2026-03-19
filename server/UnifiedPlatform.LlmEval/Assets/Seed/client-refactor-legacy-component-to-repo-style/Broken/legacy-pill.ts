import { Component, EventEmitter, Input, Output } from '@angular/core';
import { NgClass, NgIf } from '@angular/common';

@Component({
  selector: 'app-legacy-pill',
  standalone: true,
  imports: [NgClass, NgIf],
  template: `
    <span class="badge gap-2" [ngClass]="classes">
      <span>{{ label }}</span>
      <span *ngIf="detail">{{ detail }}</span>
      <button type="button" data-testid="dismiss" (click)="dismiss.emit()">x</button>
    </span>
  `,
})
export class LegacyPill {
  @Input() tone: 'default' | 'success' | 'warning' = 'default';
  @Input() label = '';
  @Input() detail = '';
  @Output() dismiss = new EventEmitter<void>();

  get classes(): string[] {
    switch (this.tone) {
      case 'success':
        return ['badge-success'];
      case 'warning':
        return ['badge-warning'];
      default:
        return ['badge-neutral'];
    }
  }
}
