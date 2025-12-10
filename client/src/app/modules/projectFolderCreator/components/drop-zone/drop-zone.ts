import { ChangeDetectionStrategy, Component, computed, input, output, signal } from '@angular/core';
import { Icon } from 'app/components/icon/icon';
import { TreeComponent, TreeNode } from 'app/components/tree/tree';
import { FolderHierarchyNode } from 'app/modules/projectFolderCreator/types/folder-hierarchy';

@Component({
  selector: 'app-drop-zone',
  imports: [Icon, TreeComponent],
  template: `
    <div
      class="border-2 border-dashed rounded-lg p-8 text-center transition-colors"
      [class.border-primary]="isDragging()"
      [class.bg-primary-300]="isDragging()"
      [class.border-base-300]="!isDragging()"
      (drop)="onDrop($event)"
      (dragover)="onDragOver($event)"
      (dragleave)="onDragLeave($event)"
      (dragenter)="onDragEnter($event)"
    >
      @if (folderHierarchy()) {
        <div class="text-left">
          <div class="flex items-center gap-2 mb-2">
            <app-icon [iconCode]="'check_circle'" class="text-success"></app-icon>
            <span class="font-medium">Folder structure loaded:</span>
          </div>
          <div class="bg-base-200 rounded p-3 max-h-96 overflow-auto">
            <app-tree [treeNodes]="previewTreeNodes()" [showCheckboxes]="false" />
          </div>
          <div class="mt-2 text-sm text-base-content/60">
            Total: {{ folderCount() }} folders, {{ fileCount() }} files
          </div>
          <button type="button" class="btn btn-sm btn-neutral mt-3" (click)="clearHierarchy()">
            Clear
          </button>
        </div>
      } @else {
        <div class="flex flex-col items-center gap-3">
          <app-icon [iconCode]="'folder_open'" class="text-4xl text-base-content/40"></app-icon>
          <div>
            <p class="font-medium">Drag and drop a root folder here</p>
            <p class="text-sm text-base-content/60 mt-1">
              The folder structure will be replicated in the standard
            </p>
          </div>
        </div>
      }
    </div>
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class DropZoneComponent {
  /** Number of folders in the hierarchy. */
  readonly folderCount = input<number>(0);
  /** Number of files in the hierarchy. */
  readonly fileCount = input<number>(0);

  /** Emitted when the folder hierarchy changes. */
  readonly hierarchyChange = output<FolderHierarchyNode | null>();
  /** Emitted when folder/file counts change. */
  readonly countsChange = output<{ folders: number; files: number }>();
  /** Emitted when an error occurs. */
  readonly errorMessage = output<string>();

  protected readonly isDragging = signal(false);
  protected readonly folderHierarchy = signal<FolderHierarchyNode | null>(null);
  protected readonly previewTreeNodes = computed(() => {
    const hierarchy = this.folderHierarchy();
    if (!hierarchy) return [] as TreeNode<{ name: string; isFile: boolean }>[];
    return this.convertChildrenToTreeNodes(hierarchy.children);
  });

  onDragEnter(event: DragEvent): void {
    event.preventDefault();
    event.stopPropagation();
    this.isDragging.set(true);
  }

  onDragOver(event: DragEvent): void {
    event.preventDefault();
    event.stopPropagation();
    this.isDragging.set(true);
  }

  onDragLeave(event: DragEvent): void {
    event.preventDefault();
    event.stopPropagation();
    this.isDragging.set(false);
  }

  async onDrop(event: DragEvent): Promise<void> {
    event.preventDefault();
    event.stopPropagation();
    this.isDragging.set(false);

    const items = event.dataTransfer?.items;
    if (!items || items.length === 0) return;

    const item = items[0].webkitGetAsEntry();
    if (!item || !item.isDirectory) {
      this.errorMessage.emit('Please drop a folder, not a file');
      return;
    }

    try {
      const rootHierarchy = await this.readDirectory(item as FileSystemDirectoryEntry, '');
      this.folderHierarchy.set(rootHierarchy);
      const { folders, files } = this.countFoldersAndFiles(rootHierarchy);
      this.countsChange.emit({ folders, files });
      this.hierarchyChange.emit(rootHierarchy);
    } catch (err) {
      this.errorMessage.emit('Failed to read folder structure');
      console.error(err);
    }
  }

  clearHierarchy(): void {
    this.folderHierarchy.set(null);
    this.hierarchyChange.emit(null);
    this.countsChange.emit({ folders: 0, files: 0 });
  }

  private async readDirectory(
    dirEntry: FileSystemDirectoryEntry,
    relativePath: string,
  ): Promise<FolderHierarchyNode> {
    const node: FolderHierarchyNode = {
      name: dirEntry.name,
      isFile: false,
      children: [],
      relativePath: relativePath ? `${relativePath}/${dirEntry.name}` : dirEntry.name,
    };

    const entries = await this.readAllDirectoryEntries(dirEntry);

    for (const entry of entries) {
      if (entry.isDirectory) {
        const childNode = await this.readDirectory(
          entry as FileSystemDirectoryEntry,
          node.relativePath,
        );
        node.children.push(childNode);
      } else {
        const fileData = await this.readFileContents(entry as FileSystemFileEntry);
        node.children.push({
          name: entry.name,
          isFile: true,
          children: [],
          relativePath: `${node.relativePath}/${entry.name}`,
          fileData,
        });
      }
    }

    node.children.sort((a, b) => {
      if (a.isFile === b.isFile) {
        return a.name.localeCompare(b.name, undefined, { numeric: true, sensitivity: 'base' });
      }
      return a.isFile ? 1 : -1;
    });

    return node;
  }

  private readAllDirectoryEntries(dirEntry: FileSystemDirectoryEntry): Promise<FileSystemEntry[]> {
    return new Promise((resolve, reject) => {
      const reader = dirEntry.createReader();
      const entries: FileSystemEntry[] = [];

      const readEntries = () => {
        reader.readEntries(
          (results) => {
            if (results.length === 0) {
              resolve(entries);
            } else {
              entries.push(...results);
              readEntries();
            }
          },
          (error) => reject(error),
        );
      };

      readEntries();
    });
  }

  private readFileContents(fileEntry: FileSystemFileEntry): Promise<ArrayBuffer> {
    return new Promise((resolve, reject) => {
      fileEntry.file(
        (file) => {
          const reader = new FileReader();
          reader.onload = () => resolve(reader.result as ArrayBuffer);
          reader.onerror = () => reject(reader.error);
          reader.readAsArrayBuffer(file);
        },
        (error) => reject(error),
      );
    });
  }

  private countFoldersAndFiles(node: FolderHierarchyNode): { folders: number; files: number } {
    let folders = 0;
    let files = 0;

    const count = (n: FolderHierarchyNode) => {
      if (n.isFile) {
        files++;
      } else {
        folders++;
      }
      n.children.forEach(count);
    };

    node.children.forEach(count);
    return { folders, files };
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
