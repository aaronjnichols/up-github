import {
  ChangeDetectionStrategy,
  Component,
  input,
  OnInit,
  output,
  signal,
  WritableSignal,
} from '@angular/core';
import { TreeNodeComponent } from 'app/components/tree/tree-node';

export type TreeNode<T> = {
  id: string;
  data: T;
  children?: TreeNode<T>[];
  parent: TreeNode<T> | null;
  label: string;
  checked: WritableSignal<boolean>;
  indeterminate: WritableSignal<boolean>;
};

@Component({
  selector: 'app-tree',
  template: `@for (treeNode of treeNodes(); track treeNode.id) {
    <app-tree-node
      [treeNode]="treeNode"
      [showCheckboxes]="showCheckboxes()"
      (selected)="addSelectedNodeData($event)"
      (deselected)="removeSelectedNodeData($event)"
    ></app-tree-node>
  }`,
  imports: [TreeNodeComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class TreeComponent<T> implements OnInit {
  readonly treeNodes = input.required<TreeNode<T>[]>();
  readonly initiallySelectedTreeNodes = input<TreeNode<T>[]>([], {
    // eslint-disable-next-line @angular-eslint/no-input-rename
    alias: 'selectedTreeNodes',
  });
  readonly showCheckboxes = input(false);

  readonly selectionChange = output<TreeNode<T>[]>();

  readonly selectedTreeNodes = signal<TreeNode<T>[]>([]);

  ngOnInit(): void {
    this.selectedTreeNodes.set(this.initiallySelectedTreeNodes());
  }

  addSelectedNodeData(treeNode: TreeNode<T>) {
    const selectedTreeNodes = this.selectedTreeNodes();

    if (!selectedTreeNodes.find((x) => x.id === treeNode.id)) {
      const additionalNodes: TreeNode<T>[] = [treeNode];

      if (treeNode.parent && treeNode.parent.children?.every((x) => x.checked())) {
        additionalNodes.push(treeNode.parent);
      }
      this.selectedTreeNodes.set([...selectedTreeNodes, ...additionalNodes]);
      this.selectionChange.emit(this.selectedTreeNodes());
    }
  }

  removeSelectedNodeData(treeNode: TreeNode<T>) {
    this.selectedTreeNodes.set([...this.selectedTreeNodes().filter((x) => x.id !== treeNode.id)]);
    this.selectionChange.emit(this.selectedTreeNodes());
  }
}
