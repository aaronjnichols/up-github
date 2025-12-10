import {
  ChangeDetectionStrategy,
  Component,
  computed,
  input,
  model,
  output,
  signal,
} from '@angular/core';
import { Button } from 'app/components/button/button';
import { Modal } from 'app/components/modal/modal';
import { TreeNode } from 'app/components/tree/tree';
import { OrgCodeTreeComponent } from 'app/modules/newProjects/components/org-code-tree';
import { FlattenedOrgCode } from 'app/modules/newProjects/viewmodels/org-code-flattened';
import { OrgCodeNode } from 'app/modules/newProjects/viewmodels/org-code-node';

@Component({
  selector: 'app-org-code-filter',
  imports: [OrgCodeTreeComponent, Modal, Button],
  template: `
    <app-modal
      [(visible)]="visible"
      [height]="'Medium'"
      [width]="'Medium'"
      title="Select Profit Center"
    >
      @if (visible()) {
        <app-org-code-tree
          [orgCodes]="orgCodeHierarchy()"
          [selectedOrgCodeIds]="selectedOrgCodeIds()"
          (selectedOrgCodes)="onOrgCodesSelected($event)"
        ></app-org-code-tree>
        <ng-template #footer>
          <div class="flex justify-between">
            <button (click)="clear()" class="btn btn-ghost" type="button">Clear</button>

            <div class="flex gap-x-2">
              <button (click)="visible.set(false)" class="btn btn-secondary" type="button">
                Close
              </button>
              <app-button
                type="button"
                text="Save"
                color="Primary"
                [disabled]="!filterUpdated()"
                (click)="save()"
              />
            </div>
          </div>
        </ng-template>
      }
    </app-modal>
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class OrgCodeFilter {
  readonly visible = model.required<boolean>();
  readonly orgCodeHierarchy = input.required<OrgCodeNode[]>();
  readonly selectedOrgCodes = input<FlattenedOrgCode[]>([]);

  readonly cleared = output<void>();
  readonly closed = output<void>();
  readonly saved = output<string[]>();

  protected filterUpdated = signal(false);
  protected selectedOrgCodeIds = computed(() => {
    return this.selectedOrgCodes().map((x) => x.fullCode);
  });
  private currentSelectedOrgCodes: string[] = [];

  protected onOrgCodesSelected(orgCodes: TreeNode<FlattenedOrgCode>[]) {
    this.filterUpdated.set(true);
    this.currentSelectedOrgCodes = orgCodes.map((x) => x.id);
  }

  protected clear() {
    this.cleared.emit();
  }

  protected save() {
    this.saved.emit(this.currentSelectedOrgCodes);
  }
}
