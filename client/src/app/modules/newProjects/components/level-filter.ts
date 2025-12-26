import { ChangeDetectionStrategy, Component, effect, input, model, output } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Button } from 'app/components/button/button';
import { Checkbox } from 'app/components/checkbox/checkbox';
import { Modal } from 'app/components/modal/modal';
import { OrgLevelCode } from 'app/modules/newProjects/viewmodels/org-code';

@Component({
  selector: 'app-level-filter',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: ` <app-modal [(visible)]="visible" [title]="title()">
    @if (visible()) {
      <ul>
        @for (orgCode of orgCodes(); track orgCode.code) {
          <li>
            <app-checkbox
              [id]="orgCode.code"
              [name]="orgCode.code"
              [label]="orgCode.label"
              [(ngModel)]="checkedStates[orgCode.code]"
              (ngModelChange)="onCheckboxChange(orgCode, $event)"
              class="mb-2" />
          </li>
        }
      </ul>
      <ng-template #footer>
        <div class="flex justify-between">
          <app-button type="button" text="Clear" color="Ghost" (click)="clear()" />
          <div class="flex gap-2">
            <app-button type="button" text="Close" color="Neutral" (click)="closed.emit()" />
            <app-button type="button" text="Save" color="Primary" (click)="save()" />
          </div>
        </div>
      </ng-template>
    }
  </app-modal>`,
  imports: [Checkbox, FormsModule, Modal, Button],
})
export class LevelFilter {
  visible = model.required<boolean>();
  orgCodes = input.required<OrgLevelCode[]>();
  selectedOrgCodes = input<OrgLevelCode[]>([]);
  title = input<string>('');

  readonly cleared = output<void>();
  readonly closed = output<void>();
  readonly saved = output<OrgLevelCode[]>();

  protected checkedStates: Record<string, boolean> = {};
  protected currentlySelectedOrgLevelCodes: OrgLevelCode[] = [];

  private readonly updateCheckboxes = effect(() => {
    this.currentlySelectedOrgLevelCodes = this.selectedOrgCodes().map((x) => ({
      code: x.code,
      label: x.label,
    }));
    this.checkedStates = this.currentlySelectedOrgLevelCodes.reduce(
      (acc, orgLevelCode) => {
        acc[orgLevelCode.code] = true;
        return acc;
      },
      {} as Record<string, boolean>,
    );
  });

  protected onCheckboxChange(orgCode: OrgLevelCode, isChecked: boolean) {
    if (isChecked) {
      this.currentlySelectedOrgLevelCodes.push({ code: orgCode.code, label: orgCode.label });
    } else {
      this.currentlySelectedOrgLevelCodes = this.currentlySelectedOrgLevelCodes.filter(
        (code) => code.code !== orgCode.code,
      );
    }
  }

  protected clear() {
    this.currentlySelectedOrgLevelCodes = [];
    this.checkedStates = {};
    this.cleared.emit();
  }

  protected save() {
    this.saved.emit(this.currentlySelectedOrgLevelCodes);
  }
}
