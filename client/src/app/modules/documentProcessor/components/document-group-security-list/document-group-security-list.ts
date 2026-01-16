import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';
import { Card } from 'app/components/card/card';
import { Icon } from 'app/components/icon/icon';
import { DocumentGroupSecurityGroupResponse } from '../../viewmodels/document-group-security.viewmodel';

@Component({
  selector: 'app-document-group-security-list',
  imports: [Card, Icon],
  template: `
    <app-card [hoverable]="false" [classes]="'overflow-hidden border-base-300 p-0 shadow-sm'">
      <div class="overflow-x-auto">
        <table class="table w-full">
          <thead class="bg-base-200/50 text-base-content/60">
            <tr>
              <th class="py-4 text-xs font-bold tracking-wider uppercase">Security Group</th>
              <th class="py-4 text-xs font-bold tracking-wider uppercase">Group Type</th>
              <th class="py-4 text-center text-xs font-bold tracking-wider uppercase">Status</th>
              <th class="py-4"></th>
            </tr>
          </thead>
          <tbody class="divide-y divide-base-200">
            @for (group of securityGroups(); track group.id) {
              <tr class="group transition-colors duration-200 hover:bg-base-200/40">
                <td class="py-4">
                  <div class="font-mono text-sm font-medium">
                    {{ group.securityGroup }}
                  </div>
                  @if (group.description) {
                    <div class="line-clamp-1 max-w-xs text-xs opacity-50">
                      {{ group.description }}
                    </div>
                  }
                </td>
                <td class="py-4">
                  <span
                    class="badge gap-1 border-0 badge-sm font-bold"
                    [class.bg-base-300]="group.groupType === 'AD'"
                    [class.bg-accent]="group.groupType === 'EntraDynamic'">
                    {{ group.groupType === 'AD' ? 'AD' : 'Entra' }}
                  </span>
                  @if (group.groupType === 'EntraDynamic' && group.entraGroupId) {
                    <div class="mt-1 max-w-xs font-mono text-[10px] opacity-50">
                      {{ group.entraGroupId }}
                    </div>
                  }
                </td>
                <td class="py-4 text-center">
                  @if (group.isEnabled) {
                    <div class="badge badge-sm badge-success">Active</div>
                  } @else {
                    <div class="badge badge-sm badge-warning">Disabled</div>
                  }
                </td>
                <td class="py-4 text-right">
                  <div
                    class="flex justify-end gap-1 opacity-0 transition-opacity group-hover:opacity-100">
                    <button
                      class="btn btn-circle btn-ghost btn-xs"
                      (click)="edit.emit(group)"
                      title="Edit">
                      <app-icon iconCode="edit" />
                    </button>
                    <button
                      class="btn btn-circle text-error btn-ghost btn-xs"
                      (click)="delete.emit(group)"
                      title="Delete">
                      <app-icon iconCode="delete" />
                    </button>
                  </div>
                </td>
              </tr>
            } @empty {
              <tr>
                <td colspan="4" class="py-8 text-center opacity-40">
                  <div class="flex flex-col items-center gap-2">
                    <app-icon iconCode="lock_open" class="text-3xl" />
                    <p class="font-medium">No security configured</p>
                    <p class="text-xs">This group is accessible to all Document Processor users</p>
                  </div>
                </td>
              </tr>
            }
          </tbody>
        </table>
      </div>
    </app-card>
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class DocumentGroupSecurityListComponent {
  securityGroups = input.required<DocumentGroupSecurityGroupResponse[]>();

  edit = output<DocumentGroupSecurityGroupResponse>();
  delete = output<DocumentGroupSecurityGroupResponse>();
}
