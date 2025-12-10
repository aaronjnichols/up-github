import { HttpErrorResponse } from '@angular/common/http';
import {
  ChangeDetectionStrategy,
  Component,
  computed,
  effect,
  inject,
  input,
  model,
  output,
  signal,
} from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Button } from 'app/components/button/button';
import { TreeNode } from 'app/components/tree/tree';
import { DropZoneComponent } from 'app/modules/projectFolderCreator/components/drop-zone/drop-zone';
import { FileService } from 'app/modules/projectFolderCreator/services/file.service';
import { FolderService } from 'app/modules/projectFolderCreator/services/folder.service';
import { StandardService } from 'app/modules/projectFolderCreator/services/standard.service';
import { FolderHierarchyNode } from 'app/modules/projectFolderCreator/types/folder-hierarchy';
import { CreateFileRequest } from 'app/modules/projectFolderCreator/viewmodels/file.view-model';
import { CreateFolderRequest } from 'app/modules/projectFolderCreator/viewmodels/folder.view-model';
import { CreateStandardRequest } from 'app/modules/projectFolderCreator/viewmodels/standard.view-model';

@Component({
  selector: 'app-create-standard-form',
  imports: [ReactiveFormsModule, Button, DropZoneComponent],
  template: `
    <form [formGroup]="form" (ngSubmit)="onSubmit()">
      <div class="flex flex-col space-y-4">
        <div>
          <label class="label" for="standard-name">
            <span class="font-semibold">Standard Name</span>
          </label>
          <input
            type="text"
            id="standard-name"
            formControlName="name"
            class="input w-full"
            placeholder="Enter standard name"
            [class.input-error]="form.controls.name.invalid && form.controls.name.touched"
          />
          @if (form.controls.name.invalid && form.controls.name.touched) {
            <div class="label">
              <span class="text-error">Standard name is required</span>
            </div>
          }
        </div>

        @if (!editMode()) {
          <div>
            <div class="label">
              <span class="font-semibold">Folder Hierarchy</span>
              <span>(Drag & drop root folder)</span>
            </div>
            <app-drop-zone
              [folderCount]="folderCount()"
              [fileCount]="fileCount()"
              (hierarchyChange)="onHierarchyChange($event)"
              (countsChange)="onCountsChange($event)"
              (errorMessage)="errorMessageValue.set($event)"
            />
          </div>
        }
      </div>

      <div class="divider my-6"></div>

      <div class="flex gap-3 justify-end">
        <app-button text="Cancel" color="Neutral" (click)="cancelled.emit()" />
        <app-button
          [text]="editMode() ? 'Save Changes' : 'Create Standard'"
          color="Primary"
          type="submit"
          [disabled]="form.invalid || isSubmitting()"
          [loading]="isSubmitting()"
        />
      </div>

      @if (errorMessageValue()) {
        <div class="alert alert-error mt-4 flex justify-between">
          <span>{{ errorMessageValue() }}</span>
          <app-button
            icon="close"
            text=""
            classes="btn-ghost btn-sm btn-circle"
            color="Default"
            (click)="errorMessageValue.set(null)"
          />
        </div>
      }

      @if (uploadProgress()) {
        <div class="mt-4">
          <div class="flex justify-between text-sm mb-2">
            <span>Creating folder structure...</span>
            <span>{{ uploadProgress() }}</span>
          </div>
          <progress
            class="progress progress-primary w-full"
            [value]="uploadProgressValue()"
            max="100"
          ></progress>
        </div>
      }
    </form>
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class CreateStandardFormComponent {
  private readonly fb = inject(FormBuilder);
  private readonly fileService = inject(FileService);
  private readonly folderService = inject(FolderService);
  private readonly standardService = inject(StandardService);

  /** Whether the form is in edit mode. */
  readonly editMode = input<boolean>(false);
  /** ID of the standard being edited. */
  readonly standardId = input<number | null>(null);
  /** Initial name for the form. */
  readonly initialName = input<string>('');
  /** Error message model. */
  readonly errorMessage = model<string | null>(null);

  /** Emitted on successful create or update. */
  readonly success = output<void>();
  /** Emitted when user cancels the form. */
  readonly cancelled = output<void>();

  protected readonly form = this.fb.group({
    name: ['', [Validators.required]],
  });
  protected readonly isSubmitting = signal(false);
  protected readonly errorMessageValue = signal<string | null>(null);
  protected readonly folderHierarchy = signal<FolderHierarchyNode | null>(null);
  protected readonly folderCount = signal(0);
  protected readonly fileCount = signal(0);
  protected readonly uploadProgress = signal<string | null>(null);
  protected readonly uploadProgressValue = signal(0);

  constructor() {
    effect(() => {
      const name = this.initialName();
      if (name) {
        this.form.patchValue({ name });
      }
    });
  }

  protected readonly previewTreeNodes = computed<TreeNode<{ name: string; isFile: boolean }>[]>(
    () => {
      const hierarchy = this.folderHierarchy();
      if (!hierarchy) return [];

      return this.convertChildrenToTreeNodes(hierarchy.children);
    },
  );

  protected onHierarchyChange(h: FolderHierarchyNode | null): void {
    this.folderHierarchy.set(h);
  }

  protected onCountsChange(c: { folders: number; files: number }): void {
    this.folderCount.set(c.folders);
    this.fileCount.set(c.files);
  }

  protected async onSubmit(): Promise<void> {
    if (this.form.invalid) return;

    this.isSubmitting.set(true);
    this.errorMessage.set(null);
    this.errorMessageValue.set(null);
    this.form.disable();

    const name = this.form.getRawValue().name!;

    if (this.editMode()) {
      this.handleUpdate(name);
    } else {
      this.handleCreate(name);
    }
  }

  private handleUpdate(name: string): void {
    if (!this.standardId()) {
      this.errorMessageValue.set('Standard ID is required for update');
      this.isSubmitting.set(false);
      this.form.enable();
      return;
    }

    this.standardService.update(this.standardId()!, { name }).subscribe({
      next: () => {
        this.isSubmitting.set(false);
        this.success.emit();
      },
      error: (e: unknown) => {
        this.isSubmitting.set(false);
        this.form.enable();
        let errorMsg = 'Failed to update standard';
        if (e instanceof HttpErrorResponse) {
          errorMsg = e.error || errorMsg;
        }
        this.errorMessage.set(errorMsg);
        this.errorMessageValue.set(errorMsg);
      },
    });
  }

  private handleCreate(name: string): void {
    const hierarchy = this.folderHierarchy();

    const createStandardRequest: CreateStandardRequest = {
      name,
    };

    this.standardService.create(createStandardRequest).subscribe({
      next: async (standard) => {
        if (hierarchy) {
          try {
            await this.createFolderHierarchy(standard.id, hierarchy, null);
            this.uploadProgress.set('Complete!');
            setTimeout(() => {
              this.isSubmitting.set(false);
              this.success.emit();
            }, 500);
          } catch (error) {
            this.isSubmitting.set(false);
            this.form.enable();
            const errorMsg = 'Standard created but failed to create folder structure';
            this.errorMessage.set(errorMsg);
            this.errorMessageValue.set(errorMsg);
            console.error(error);
          }
        } else {
          this.isSubmitting.set(false);
          this.success.emit();
        }
      },
      error: (e: unknown) => {
        this.isSubmitting.set(false);
        this.form.enable();
        let errorMsg = 'Failed to create standard';
        if (e instanceof HttpErrorResponse) {
          errorMsg = e.error || errorMsg;
        }
        this.errorMessage.set(errorMsg);
        this.errorMessageValue.set(errorMsg);
      },
    });
  }

  reset(): void {
    this.form.reset();
    this.errorMessage.set(null);
    this.errorMessageValue.set(null);
    this.folderHierarchy.set(null);
    this.folderCount.set(0);
    this.fileCount.set(0);
    this.uploadProgress.set(null);
    this.uploadProgressValue.set(0);
  }

  private async createFolderHierarchy(
    standardId: number,
    node: FolderHierarchyNode,
    parentFolderId: number | null,
  ): Promise<void> {
    const totalItems = this.countTotalItems(node);
    let processedItems = 0;

    const process = async (n: FolderHierarchyNode, parentId: number | null): Promise<void> => {
      if (n === node) {
        for (const child of n.children) {
          await process(child, parentId);
        }
        return;
      }

      if (n.isFile) {
        const createFileRequest: CreateFileRequest = {
          name: n.name,
          standardId: standardId,
          folderId: parentId!,
          fileData: n.fileData!,
        };

        await new Promise<void>((resolve, reject) => {
          this.fileService.create(createFileRequest).subscribe({
            next: () => {
              processedItems++;
              this.updateProgress(processedItems, totalItems);
              resolve();
            },
            error: (error) => reject(error),
          });
        });
      } else {
        const createFolderRequest: CreateFolderRequest = {
          standardId: standardId,
          parentFolderId: parentId,
          name: n.name,
        };

        const folder = await new Promise<{ id: number }>((resolve, reject) => {
          this.folderService.create(createFolderRequest).subscribe({
            next: (folder) => {
              processedItems++;
              this.updateProgress(processedItems, totalItems);
              resolve(folder);
            },
            error: (error) => reject(error),
          });
        });

        for (const child of n.children) {
          await process(child, folder.id);
        }
      }
    };

    await process(node, parentFolderId);
  }

  private updateProgress(current: number, total: number): void {
    const percentage = Math.round((current / total) * 100);
    this.uploadProgressValue.set(percentage);
    this.uploadProgress.set(`${current} / ${total} items`);
  }

  private countTotalItems(node: FolderHierarchyNode): number {
    let count = 0;
    for (const child of node.children) {
      if (child.isFile) {
        count++;
      } else {
        count++;
        count += this.countTotalItems(child);
      }
    }
    return count;
  }

  private convertChildrenToTreeNodes(
    children: FolderHierarchyNode[],
    parent: TreeNode<{ name: string; isFile: boolean }> | null = null,
  ): TreeNode<{ name: string; isFile: boolean }>[] {
    const result: TreeNode<{ name: string; isFile: boolean }>[] = [];
    for (const child of children) {
      result.push(...this.convertHierarchyToTreeNodes(child, parent));
    }
    return result;
  }

  private convertHierarchyToTreeNodes(
    node: FolderHierarchyNode,
    parent: TreeNode<{ name: string; isFile: boolean }> | null = null,
  ): TreeNode<{ name: string; isFile: boolean }>[] {
    const treeNode: TreeNode<{ name: string; isFile: boolean }> = {
      id: node.relativePath,
      data: { name: node.name, isFile: node.isFile },
      label: node.isFile ? `📄 ${node.name}` : `📁 ${node.name}`,
      parent: parent,
      children: [],
      checked: signal(false),
      indeterminate: signal(false),
    };

    if (node.children.length > 0) {
      for (const child of node.children) {
        const childNodes = this.convertHierarchyToTreeNodes(child, treeNode);
        treeNode.children!.push(...childNodes);
      }
    }

    return [treeNode];
  }
}
