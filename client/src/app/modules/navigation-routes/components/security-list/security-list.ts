import { ChangeDetectionStrategy, Component, computed, input, output } from '@angular/core';
import { Card } from 'app/components/card/card';
import { Icon } from 'app/components/icon/icon';
import { ModuleSecurityGroupViewModel } from '../../services/module-security.service';

@Component({
  selector: 'app-module-security-list',
  imports: [Card, Icon],
  template: `
    <section id="security-section">
      <div class="mb-6 flex items-center justify-between">
        <div class="flex items-center gap-2">
          <div class="rounded-lg bg-secondary/10 p-2 text-secondary">
            <app-icon iconCode="security" />
          </div>
          <h2 class="text-xl font-bold">Module Security</h2>
          <span class="badge badge-outline opacity-50">{{ filteredSecurityGroups().length }}</span>
        </div>
      </div>

      <app-card [hoverable]="false" [classes]="'overflow-hidden border-base-300 p-0 shadow-sm'">
        <div class="overflow-x-auto">
          <table class="table w-full">
            <thead class="bg-base-200/50 text-base-content/60">
              <tr>
                <th class="py-4 text-xs font-bold tracking-wider uppercase">Module</th>
                <th class="py-4 text-xs font-bold tracking-wider uppercase">Role Type</th>
                <th class="py-4 text-xs font-bold tracking-wider uppercase">Security Group</th>
                <th class="py-4 text-xs font-bold tracking-wider uppercase">Group Type</th>
                <th class="py-4 text-center text-xs font-bold tracking-wider uppercase">Status</th>
                <th class="py-4"></th>
              </tr>
            </thead>
            <tbody class="divide-y divide-base-200">
              @for (group of filteredSecurityGroups(); track group.id) {
                <tr
                  class="group transition-colors duration-200 hover:bg-base-200/40 hover:shadow-[inset_2px_0_0_0] hover:shadow-primary">
                  <td class="py-4">
                    <div class="flex flex-col">
                      <span class="font-bold text-base-content">{{
                        getModuleName(group.moduleCode)
                      }}</span>
                      <code class="text-[10px] opacity-40">{{ group.moduleCode }}</code>
                    </div>
                  </td>
                  <td class="py-4">
                    <span
                      class="badge gap-1 border-0 badge-sm font-bold"
                      [class.bg-primary]="group.roleType === 'Admin'"
                      [class.text-primary-content]="group.roleType === 'Admin'"
                      [class.bg-secondary]="group.roleType === 'User'"
                      [class.text-secondary-content]="group.roleType === 'User'">
                      {{ group.roleType }}
                    </span>
                  </td>
                  <td class="py-4">
                    <div
                      class="font-mono text-sm font-medium transition-colors group-hover:text-primary">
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
                      [class.text-base-content]="group.groupType === 'AD'"
                      [class.bg-accent]="group.groupType === 'EntraDynamic'"
                      [class.text-accent-content]="group.groupType === 'EntraDynamic'">
                      {{ group.groupType === 'AD' ? 'AD' : 'Entra' }}
                    </span>
                    @if (group.groupType === 'EntraDynamic' && group.entraGroupId) {
                      <div class="mt-1 max-w-xs font-mono text-[10px] opacity-50">
                        {{ group.entraGroupId }}
                      </div>
                    }
                  </td>
                  <td class="py-4 text-center">
                    <div class="flex justify-center">
                      @if (group.isEnabled) {
                        <div
                          class="flex items-center gap-1.5 rounded-full bg-success/10 px-2 py-0.5 text-[10px] font-bold text-success uppercase">
                          <div class="h-1.5 w-1.5 rounded-full bg-success"></div>
                          Active
                        </div>
                      } @else {
                        <div
                          class="flex items-center gap-1.5 rounded-full bg-warning/10 px-2 py-0.5 text-[10px] font-bold text-warning uppercase">
                          <div class="h-1.5 w-1.5 rounded-full bg-warning"></div>
                          Disabled
                        </div>
                      }
                    </div>
                  </td>
                  <td class="py-4 text-right">
                    <div
                      class="flex justify-end gap-1 opacity-0 transition-opacity group-hover:opacity-100">
                      <button
                        class="btn btn-circle btn-ghost btn-xs hover:bg-base-content/10"
                        (click)="edit.emit(group)"
                        title="Edit Policy">
                        <app-icon iconCode="edit" />
                      </button>
                      <button
                        class="btn btn-circle text-error btn-ghost btn-xs hover:bg-error/10"
                        (click)="delete.emit(group)"
                        title="Delete Policy">
                        <app-icon iconCode="delete" />
                      </button>
                    </div>
                  </td>
                </tr>
              } @empty {
                <tr>
                  <td colspan="6" class="py-16 text-center opacity-40">
                    <div class="flex flex-col items-center gap-2">
                      <app-icon iconCode="policy" class="text-4xl" />
                      <p class="font-medium">No security policies found</p>
                      <p class="text-xs">Adjust your search or add a new policy</p>
                    </div>
                  </td>
                </tr>
              }
            </tbody>
          </table>
        </div>
      </app-card>
    </section>
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ModuleSecurityListComponent {
  securityGroups = input.required<ModuleSecurityGroupViewModel[]>();
  filterText = input('');
  moduleNameMap = input.required<Map<string, string>>();

  edit = output<ModuleSecurityGroupViewModel>();
  delete = output<ModuleSecurityGroupViewModel>();

  protected readonly filteredSecurityGroups = computed(() => {
    const filter = this.filterText().toLowerCase().trim();
    if (!filter) return this.securityGroups();
    return this.securityGroups().filter(
      (g) =>
        g.moduleCode.toLowerCase().includes(filter) ||
        g.securityGroup.toLowerCase().includes(filter) ||
        (g.description && g.description.toLowerCase().includes(filter)),
    );
  });

  getModuleName(moduleCode: string): string {
    return this.moduleNameMap().get(moduleCode) ?? moduleCode;
  }
}
