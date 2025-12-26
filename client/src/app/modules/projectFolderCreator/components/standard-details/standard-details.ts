import { HttpErrorResponse } from '@angular/common/http';
import {
  ChangeDetectionStrategy,
  Component,
  computed,
  inject,
  input,
  model,
  output,
  signal,
} from '@angular/core';
import { Button } from 'app/components/button/button';
import { Modal } from 'app/components/modal/modal';
import { TreeComponent, TreeNode } from 'app/components/tree/tree';
import { CreateStandardFormComponent } from 'app/modules/projectFolderCreator/components/create-standard-form/create-standard-form';
import { DropZoneComponent } from 'app/modules/projectFolderCreator/components/drop-zone/drop-zone';
import { FileService } from 'app/modules/projectFolderCreator/services/file.service';
import { FolderService } from 'app/modules/projectFolderCreator/services/folder.service';
import { ServerService } from 'app/modules/projectFolderCreator/services/server.service';
import { StandardService } from 'app/modules/projectFolderCreator/services/standard.service';
import { FolderHierarchyNode } from 'app/modules/projectFolderCreator/types/folder-hierarchy';
import { CreateFileRequest } from 'app/modules/projectFolderCreator/viewmodels/file.view-model';
import { CreateFolderRequest } from 'app/modules/projectFolderCreator/viewmodels/folder.view-model';
import { ServerViewModel } from 'app/modules/projectFolderCreator/viewmodels/server.view-model';
import { StandardDetailViewModel } from 'app/modules/projectFolderCreator/viewmodels/standard.view-model';
import { forkJoin, Observable, of } from 'rxjs';
import { catchError, switchMap } from 'rxjs/operators';

@Component({
  selector: 'app-standard-details',
  imports: [Button, CreateStandardFormComponent, DropZoneComponent, Modal, TreeComponent],
  template: `
    <app-modal title="Standard Details" [(visible)]="visible" width="Large" height="Large">
      @if (selectedStandard()) {
        @if (isEditingName()) {
          <app-create-standard-form
            [editMode]="true"
            [standardId]="selectedStandard()!.id"
            [initialName]="selectedStandard()!.name"
            (success)="onEditSuccess()"
            (cancelled)="isEditingName.set(false)"
            class="block py-4" />
        } @else if (isEditingStructure()) {
          <div class="space-y-4 py-4">
            <div class="flex items-center justify-between">
              <h3 class="text-lg font-bold">Replace Folder Structure</h3>
            </div>

            <div class="divider"></div>

            <div>
              <div class="label">
                <span>New Folder Hierarchy</span>
                <span class="text-base-content/60">Drag & drop root folder</span>
              </div>
              <app-drop-zone
                [folderCount]="folderCount()"
                [fileCount]="fileCount()"
                (hierarchyChange)="onHierarchyChange($event)"
                (countsChange)="onCountsChange($event)"
                (errorMessage)="errorMessage.set($event)" />
            </div>

            @if (uploadProgress()) {
              <div>
                <div class="mb-2 flex justify-between text-sm">
                  <span>Creating folder structure...</span>
                  <span>{{ uploadProgress() }}</span>
                </div>
                <progress
                  class="progress w-full progress-primary"
                  [value]="uploadProgressValue().current"
                  [max]="uploadProgressValue().total"></progress>
              </div>
            }

            @if (errorMessage()) {
              <div class="alert flex justify-between alert-error">
                <span>{{ errorMessage() }}</span>
                <app-button
                  icon="close"
                  text=""
                  classes="btn-ghost btn-sm btn-circle"
                  color="Default"
                  (click)="errorMessage.set(null)" />
              </div>
            }

            <ng-template #footer>
              <div class="flex justify-end gap-3">
                <app-button text="Cancel" color="Neutral" (click)="cancelStructureEdit()" />
                <app-button
                  text="Save Structure"
                  color="Primary"
                  [disabled]="!folderHierarchy() || isSubmitting()"
                  [loading]="isSubmitting()"
                  (click)="saveStructure()" />
              </div>
            </ng-template>
          </div>
        } @else {
          <div class="space-y-4 py-4">
            <div class="flex items-center justify-between">
              <h3 class="flex gap-2 text-lg font-bold">
                {{ selectedStandard()!.name }}
                <app-button
                  text=""
                  icon="edit"
                  color="Ghost"
                  size="ExtraSmall"
                  classes="btn-circle"
                  (click)="isEditingName.set(true)" />
              </h3>
            </div>

            <div class="divider"></div>

            <div>
              <div class="mb-2 flex items-center justify-between">
                <h4 class="font-semibold">
                  Structure ({{ selectedStandard()!.folders.length }} folders,
                  {{ selectedStandard()!.files.length }} files)
                </h4>
                <div class="flex gap-2">
                  <app-button
                    text="Export"
                    icon="download"
                    classes="btn-soft"
                    color="Secondary"
                    size="Small"
                    (click)="exportHierarchy()" />
                  <app-button
                    text="Replace Structure"
                    icon="refresh"
                    color="Neutral"
                    size="Small"
                    (click)="isEditingStructure.set(true)" />
                </div>
              </div>
              @if (folderTreeNodes().length > 0) {
                <div class="max-h-96 overflow-auto rounded bg-base-200 p-3">
                  <app-tree [treeNodes]="folderTreeNodes()" [showCheckboxes]="false" />
                </div>
              } @else {
                <p class="text-sm text-base-content/60">No folders or files in this standard</p>
              }
            </div>

            <div class="divider"></div>

            <div>
              <div class="mb-2 flex items-center justify-between">
                <h4 class="font-semibold">
                  Associated Servers ({{ selectedStandard()!.servers.length || 0 }})
                </h4>
                <app-button
                  text="Manage Servers"
                  icon="settings"
                  color="Neutral"
                  size="Small"
                  (click)="manageServers()" />
              </div>
              @if (selectedStandard()!.servers && selectedStandard()!.servers!.length > 0) {
                <div class="overflow-x-auto rounded-lg border border-base-300 bg-base-100">
                  <table class="table table-zebra">
                    <thead class="bg-base-200">
                      <tr>
                        <th>Name</th>
                        <th>Alias</th>
                        <th>Office</th>
                      </tr>
                    </thead>
                    <tbody>
                      @for (server of selectedStandard()!.servers; track server.id) {
                        <tr>
                          <td class="font-semibold">
                            {{ server.name }}
                          </td>
                          <td class="text-base-content/70">{{ server.alias ?? '' }}</td>
                          <td>{{ server.office.name }}</td>
                        </tr>
                      }
                    </tbody>
                  </table>
                </div>
              } @else {
                <p class="text-sm text-base-content/60">No servers using this standard</p>
              }
            </div>
          </div>
          <ng-template #footer>
            <div class="flex justify-between">
              <app-button
                text="Delete"
                icon="delete"
                classes="btn-soft"
                color="Error"
                size="Small"
                (click)="showDeleteConfirm.set(true)" />
            </div>
          </ng-template>
        }
      }

      <app-modal
        title="Delete Standard?"
        [(visible)]="showDeleteConfirm"
        width="Small"
        height="Auto">
        @if (showDeleteConfirm()) {
          <div class="space-y-4">
            <p>
              Are you sure you want to delete
              <span class="font-bold">{{ selectedStandard()!.name }}</span
              >? This action cannot be undone.
            </p>
            <ng-template #footer>
              <div class="flex justify-end gap-2">
                <button
                  type="button"
                  class="btn btn-outline"
                  (click)="showDeleteConfirm.set(false)">
                  Cancel
                </button>
                <button type="button" class="btn btn-error" (click)="onDelete()">Delete</button>
              </div>
            </ng-template>
          </div>
        }
      </app-modal>

      <app-modal
        title="Manage Servers"
        [(visible)]="showServerManagement"
        width="Medium"
        height="Auto">
        @if (showServerManagement()) {
          <div class="space-y-4 py-4">
            @if (servers().length === 0) {
              <p class="text-sm text-base-content/60">No servers available</p>
            } @else {
              <div class="overflow-x-auto rounded-lg border border-base-300 bg-base-100">
                <table class="table table-zebra">
                  <thead class="bg-base-200">
                    <tr>
                      <th>Name</th>
                      <th>Alias</th>
                      <th>Office</th>
                    </tr>
                  </thead>
                  <tbody>
                    @for (server of servers(); track server.id) {
                      <tr>
                        <td class="font-semibold">
                          <button
                            (click)="toggleServerAssociation(server.id)"
                            class="flex items-center gap-2">
                            <input
                              type="checkbox"
                              class="checkbox"
                              [checked]="serverCheckStates()[server.id]"
                              [disabled]="isUpdatingServer()" />
                            {{ server.name }}
                          </button>
                        </td>
                        <td class="text-base-content/70">{{ server.alias ?? '' }}</td>
                        <td>{{ server.office.name }}</td>
                      </tr>
                    }
                  </tbody>
                </table>
              </div>
            }

            @if (serverManagementError()) {
              <div class="alert flex justify-between alert-error">
                <span>{{ serverManagementError() }}</span>
                <app-button
                  icon="close"
                  text=""
                  classes="btn-ghost btn-sm btn-circle"
                  color="Default"
                  (click)="serverManagementError.set(null)" />
              </div>
            }

            <ng-template #footer>
              <div class="flex justify-end gap-2">
                <app-button
                  text="Close"
                  color="Neutral"
                  (click)="showServerManagement.set(false)" />
              </div>
            </ng-template>
          </div>
        }
      </app-modal>
    </app-modal>
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class StandardDetailsComponent {
  private readonly fileService = inject(FileService);
  private readonly folderService = inject(FolderService);
  private readonly serverService = inject(ServerService);
  private readonly standardService = inject(StandardService);

  /** List of all servers. */
  readonly servers = input.required<ServerViewModel[]>();
  /** Selected standard to display details for. */
  readonly selectedStandard = input.required<StandardDetailViewModel | null>();
  /** Controls modal visibility. */
  readonly visible = model.required<boolean>();

  /** Emits when the standard has been deleted. */
  readonly deleted = output<void>();
  /** Emits when the standard has been updated. */
  readonly updated = output<void>();
  /** Emits when only the associated servers list changes. */
  readonly serversUpdated = output<ServerViewModel[]>();
  /** Emits the fully updated standard after editing name. */
  readonly standardUpdated = output<StandardDetailViewModel>();

  protected readonly showDeleteConfirm = signal(false);
  protected readonly isEditingName = signal(false);
  protected readonly isEditingStructure = signal(false);
  protected readonly isSubmitting = signal(false);
  protected readonly uploadProgress = signal<string | null>(null);
  protected readonly errorMessage = signal<string | null>(null);
  protected readonly folderHierarchy = signal<TreeNode<FolderHierarchyNode>[] | null>(null);
  protected readonly folderCount = signal(0);
  protected readonly fileCount = signal(0);
  protected readonly showServerManagement = signal(false);
  protected readonly isUpdatingServer = signal(false);
  protected readonly serverCheckStates = signal<Record<number, boolean>>({});
  protected readonly serverManagementError = signal<string | null>(null);

  protected readonly uploadProgressValue = computed(() => {
    const progress = this.uploadProgress();
    if (!progress) return { current: 0, total: 100 };
    const match = progress.match(/(\d+)\/(\d+)/);
    if (!match) return { current: 0, total: 100 };
    const current = Number(match[1]) || 0;
    const total = Number(match[2]) || 100;
    const percentage = total > 0 ? Math.round((current / total) * 100) : 0;
    return {
      current: isFinite(percentage) ? percentage : 0,
      total: 100,
    };
  });

  protected readonly folderTreeNodes = computed<
    TreeNode<{ type: 'folder' | 'file'; id: number; name: string }>[]
  >(() => {
    const standard = this.selectedStandard();
    if (!standard) return [];
    const folderMap = new Map(
      standard.folders.map((f) => [
        f.id,
        {
          folder: f,
          treeNode: {
            id: `folder-${f.id}`,
            data: { type: 'folder' as const, id: f.id, name: f.name },
            label: `📁 ${f.name}`,
            parent: null as TreeNode<{ type: 'folder' | 'file'; id: number; name: string }> | null,
            children: [] as TreeNode<{ type: 'folder' | 'file'; id: number; name: string }>[],
            checked: signal(false),
            indeterminate: signal(false),
          },
        },
      ]),
    );
    const rootNodes: TreeNode<{ type: 'folder' | 'file'; id: number; name: string }>[] = [];
    standard.folders.forEach((folder) => {
      const entry = folderMap.get(folder.id);
      if (!entry) return;
      if (folder.parentFolderId === null || folder.parentFolderId === undefined) {
        rootNodes.push(entry.treeNode);
      } else {
        const parentEntry = folderMap.get(folder.parentFolderId);
        if (parentEntry) {
          entry.treeNode.parent = parentEntry.treeNode;
          parentEntry.treeNode.children!.push(entry.treeNode);
        } else {
          rootNodes.push(entry.treeNode);
        }
      }
    });
    standard.files.forEach((file) => {
      const fileNode: TreeNode<{ type: 'folder' | 'file'; id: number; name: string }> = {
        id: `file-${file.id}`,
        data: { type: 'file', id: file.id, name: file.name },
        label: `📄 ${file.name}`,
        parent: null,
        children: [],
        checked: signal(false),
        indeterminate: signal(false),
      };
      const parentEntry = folderMap.get(file.folderId);
      if (parentEntry) {
        fileNode.parent = parentEntry.treeNode;
        parentEntry.treeNode.children!.push(fileNode);
      } else {
        rootNodes.push(fileNode);
      }
    });
    return rootNodes;
  });

  protected onEditSuccess(): void {
    this.isEditingName.set(false);
    const id = this.selectedStandard()?.id;
    if (!id) {
      this.updated.emit();
      return;
    }
    this.standardService.getById(id).subscribe({
      next: (std) => {
        this.standardUpdated.emit(std);
      },
      error: () => {
        this.updated.emit();
      },
    });
  }

  protected onHierarchyChange(hierarchy: FolderHierarchyNode | null): void {
    if (!hierarchy) {
      this.folderHierarchy.set(null);
      return;
    }
    const treeNodes = this.convertFolderHierarchyToTreeNodes([hierarchy]);
    this.folderHierarchy.set(treeNodes);
  }

  private convertFolderHierarchyToTreeNodes(
    nodes: FolderHierarchyNode[],
  ): TreeNode<FolderHierarchyNode>[] {
    return nodes.flatMap((node) =>
      node.children.map((child) => this.convertSingleNodeToTreeNode(child)),
    );
  }

  private convertSingleNodeToTreeNode(node: FolderHierarchyNode): TreeNode<FolderHierarchyNode> {
    return {
      id: node.name,
      data: node,
      label: node.isFile ? `📄 ${node.name}` : `📁 ${node.name}`,
      parent: null,
      children: node.children.map((child) => this.convertSingleNodeToTreeNode(child)),
      checked: signal(false),
      indeterminate: signal(false),
    };
  }

  protected onCountsChange(counts: { folders: number; files: number }): void {
    this.folderCount.set(counts.folders);
    this.fileCount.set(counts.files);
  }

  protected saveStructure(): void {
    const hierarchy = this.folderHierarchy();
    if (!hierarchy || !this.selectedStandard()) return;

    this.isSubmitting.set(true);
    this.errorMessage.set(null);
    const standardId = this.selectedStandard()!.id;
    const operation$ = this.isEditingStructure()
      ? this.standardService
          .reset(standardId)
          .pipe(switchMap(() => this.createFolderHierarchy(hierarchy, standardId)))
      : this.createFolderHierarchy(hierarchy, standardId);

    operation$.subscribe({
      next: () => {
        this.standardService.getById(standardId).subscribe({
          next: (std) => {
            this.isSubmitting.set(false);
            this.uploadProgress.set(null);
            this.isEditingStructure.set(false);
            this.folderHierarchy.set(null);
            this.standardUpdated.emit(std);
          },
          error: () => {
            this.isSubmitting.set(false);
            this.uploadProgress.set(null);
            this.isEditingStructure.set(false);
            this.folderHierarchy.set(null);
            this.updated.emit();
          },
        });
      },
      error: (error: HttpErrorResponse) => {
        this.isSubmitting.set(false);
        this.uploadProgress.set(null);
        this.errorMessage.set(
          error.error?.message || 'An error occurred while updating the folder structure',
        );
      },
    });
  }

  protected cancelStructureEdit(): void {
    this.isEditingStructure.set(false);
    this.folderHierarchy.set(null);
    this.errorMessage.set(null);
    this.folderCount.set(0);
    this.fileCount.set(0);
  }

  private createFolderHierarchy(hierarchy: TreeNode<FolderHierarchyNode>[], standardId: number) {
    const folders: CreateFolderRequest[] = [];
    const files: CreateFileRequest[] = [];
    const folderIdMap = new Map<string, number>();
    let totalItems = 0;
    const processedItems = { count: 0 };

    const countItems = (nodes: TreeNode<FolderHierarchyNode>[]) => {
      nodes.forEach((node) => {
        totalItems++;
        if (node.children && node.children.length > 0) {
          countItems(node.children);
        }
      });
    };
    countItems(hierarchy);

    const traverseHierarchy = (
      nodes: TreeNode<FolderHierarchyNode>[],
      parentFolderId: number | null = null,
    ) => {
      nodes.forEach((node) => {
        if (node.data.isFile) {
          files.push({
            name: node.data.name,
            folderId: parentFolderId!,
            standardId,
            fileData: node.data.fileData!,
          });
        } else {
          const folderRequest: CreateFolderRequest = {
            name: node.data.name,
            parentFolderId,
            standardId,
          };
          folders.push(folderRequest);
          if (node.children && node.children.length > 0) {
            traverseHierarchy(node.children, folders.length - 1);
          }
        }
      });
    };
    traverseHierarchy(hierarchy);

    return this.createFoldersSequentially(
      folders,
      folderIdMap,
      standardId,
      processedItems,
      totalItems,
    ).pipe(
      switchMap(() => {
        if (files.length === 0) {
          return of([]);
        }
        const fileRequests = files.map((file) => {
          const actualFolderId = folderIdMap.get(`${file.folderId}`) || file.folderId;
          return this.fileService.create({ ...file, folderId: actualFolderId }).pipe(
            catchError(() => {
              processedItems.count++;
              this.uploadProgress.set(
                `${processedItems.count}/${totalItems} (${Math.round((processedItems.count / totalItems) * 100)}%)`,
              );
              return of(null);
            }),
          );
        });
        return forkJoin(fileRequests).pipe(
          switchMap((results) => {
            processedItems.count += results.filter((r) => r !== null).length;
            this.uploadProgress.set(
              `${processedItems.count}/${totalItems} (${Math.round((processedItems.count / totalItems) * 100)}%)`,
            );
            return of(results);
          }),
        );
      }),
    );
  }

  private createFoldersSequentially(
    folders: CreateFolderRequest[],
    folderIdMap: Map<string, number>,
    standardId: number,
    processedItems: { count: number },
    totalItems: number,
    index = 0,
  ): Observable<null> {
    if (index >= folders.length) {
      return of(null);
    }
    const folder = folders[index];
    const actualParentId =
      folder.parentFolderId !== null ? (folderIdMap.get(`${folder.parentFolderId}`) ?? null) : null;
    return this.folderService.create({ ...folder, parentFolderId: actualParentId }).pipe(
      switchMap((createdFolder): Observable<null> => {
        if (createdFolder?.id) {
          folderIdMap.set(`${index}`, createdFolder.id);
        }
        processedItems.count++;
        this.uploadProgress.set(
          `${processedItems.count}/${totalItems} (${Math.round((processedItems.count / totalItems) * 100)}%)`,
        );
        return this.createFoldersSequentially(
          folders,
          folderIdMap,
          standardId,
          processedItems,
          totalItems,
          index + 1,
        );
      }),
      catchError((): Observable<null> => {
        processedItems.count++;
        this.uploadProgress.set(
          `${processedItems.count}/${totalItems} (${Math.round((processedItems.count / totalItems) * 100)}%)`,
        );
        return this.createFoldersSequentially(
          folders,
          folderIdMap,
          standardId,
          processedItems,
          totalItems,
          index + 1,
        );
      }),
    );
  }

  protected onDelete() {
    if (this.selectedStandard()) {
      this.standardService.delete(this.selectedStandard()!.id).subscribe({
        next: () => {
          this.deleted.emit();
          this.showDeleteConfirm.set(false);
          this.visible.set(false);
        },
      });
    }
  }

  protected manageServers(): void {
    this.showServerManagement.set(true);
    const currentServerIds = new Set(this.selectedStandard()?.servers?.map((s) => s.id) || []);
    const checkStates: Record<number, boolean> = {};
    const servers = this.servers();
    servers.forEach((server) => {
      checkStates[server.id] = currentServerIds.has(server.id);
    });
    this.serverCheckStates.set(checkStates);
  }

  protected onServerCheckChange(serverId: number, isChecked: boolean): void {
    const standardId = this.selectedStandard()?.id;
    if (!standardId || this.isUpdatingServer()) return;

    this.isUpdatingServer.set(true);

    if (isChecked) {
      this.serverService.addStandard(serverId, { standardId }).subscribe({
        next: () => {
          const current = this.selectedStandard();
          if (current) {
            const updatedServers = this.servers()
              .filter((s) => this.serverCheckStates()[s.id])
              .map((s) => s);
            this.serversUpdated.emit(updatedServers);
          }
          this.isUpdatingServer.set(false);
        },
        error: (error: HttpErrorResponse) => {
          this.serverManagementError.set(
            error.error?.message || 'Failed to add server to standard',
          );
          const checkStates = { ...this.serverCheckStates() };
          checkStates[serverId] = false;
          this.serverCheckStates.set(checkStates);
          this.isUpdatingServer.set(false);
        },
      });
    } else {
      this.serverService.removeStandard(serverId, standardId).subscribe({
        next: () => {
          const current = this.selectedStandard();
          if (current) {
            const updatedServers = this.servers()
              .filter((s) => this.serverCheckStates()[s.id])
              .map((s) => s);
            this.serversUpdated.emit(updatedServers);
          }
          this.isUpdatingServer.set(false);
        },
        error: (error: HttpErrorResponse) => {
          this.serverManagementError.set(
            error.error?.message || 'Failed to remove server from standard',
          );
          const checkStates = { ...this.serverCheckStates() };
          checkStates[serverId] = true;
          this.serverCheckStates.set(checkStates);
          this.isUpdatingServer.set(false);
        },
      });
    }
  }

  protected toggleServerAssociation(serverId: number): void {
    const currentState = this.serverCheckStates()[serverId];
    const checkStates = { ...this.serverCheckStates() };
    checkStates[serverId] = !currentState;
    this.serverCheckStates.set(checkStates);
    this.onServerCheckChange(serverId, !currentState);
  }

  protected exportHierarchy(): void {
    const standard = this.selectedStandard();
    if (!standard) return;

    let markdownContent = `# ${standard.name}\n\n`;

    if (
      (!standard.folders || standard.folders.length === 0) &&
      (!standard.files || standard.files.length === 0)
    ) {
      markdownContent += 'No folders or files in this standard.\n';
    } else {
      const folderMap = new Map(
        standard.folders.map((f) => [
          f.id,
          {
            folder: f,
            treeNode: {
              id: `folder-${f.id}`,
              data: { type: 'folder' as const, id: f.id, name: f.name },
              label: `📁 ${f.name}`,
              parent: null as TreeNode<{
                type: 'folder' | 'file';
                id: number;
                name: string;
              }> | null,
              children: [] as TreeNode<{ type: 'folder' | 'file'; id: number; name: string }>[],
              checked: signal(false),
              indeterminate: signal(false),
            },
          },
        ]),
      );

      const rootNodes: TreeNode<{ type: 'folder' | 'file'; id: number; name: string }>[] = [];

      standard.folders.forEach((folder) => {
        const entry = folderMap.get(folder.id);
        if (!entry) return;
        if (folder.parentFolderId === null || folder.parentFolderId === undefined) {
          rootNodes.push(entry.treeNode);
        } else {
          const parentEntry = folderMap.get(folder.parentFolderId);
          if (parentEntry) {
            entry.treeNode.parent = parentEntry.treeNode;
            parentEntry.treeNode.children!.push(entry.treeNode);
          } else {
            rootNodes.push(entry.treeNode);
          }
        }
      });

      standard.files.forEach((file) => {
        const fileNode: TreeNode<{ type: 'folder' | 'file'; id: number; name: string }> = {
          id: `file-${file.id}`,
          data: { type: 'file', id: file.id, name: file.name },
          label: `📄 ${file.name}`,
          parent: null,
          children: [],
          checked: signal(false),
          indeterminate: signal(false),
        };

        const parentEntry = folderMap.get(file.folderId);
        if (parentEntry) {
          fileNode.parent = parentEntry.treeNode;
          parentEntry.treeNode.children!.push(fileNode);
        } else {
          rootNodes.push(fileNode);
        }
      });

      const generateMarkdown = (
        nodes: TreeNode<{ type: 'folder' | 'file'; id: number; name: string }>[],
        depth = 0,
      ): string => {
        let content = '';
        nodes.forEach((node) => {
          const indent = '  '.repeat(depth);
          if (node.data.type === 'folder') {
            content += `${indent}📁 ${node.data.name}\n`;
            if (node.children && node.children.length > 0) {
              content += generateMarkdown(node.children, depth + 1);
            }
          } else {
            content += `${indent}📄 ${node.data.name}\n`;
          }
        });
        return content;
      };

      markdownContent += generateMarkdown(rootNodes);
    }

    const blob = new Blob([markdownContent], { type: 'text/plain' });
    const url = window.URL.createObjectURL(blob);
    const link = document.createElement('a');
    link.href = url;
    link.download = `${standard.name.replace(/\s+/g, '_')}.txt`;
    document.body.appendChild(link);
    link.click();
    document.body.removeChild(link);
    window.URL.revokeObjectURL(url);
  }
}
