import {
  ChangeDetectionStrategy,
  Component,
  computed,
  inject,
  input,
  output,
  signal,
  viewChildren,
} from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Icon } from 'app/components/icon/icon';
import { TreeNode } from 'app/components/tree/tree';
import { ElementIdService } from 'app/services/element-id-service';

@Component({
  selector: 'app-tree-node',
  imports: [Icon, FormsModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<div class="flex flex-col">
    <div class="flex items-center">
      @if (children().length > 0) {
        <button (click)="toggleIsExpanded()" type="button">
          <app-icon [iconCode]="iconCode()" />
        </button>
      }
      <div [class.ml-6]="!children().length" class="flex items-center">
        @if (showCheckboxes()) {
          <input
            [id]="elementId()"
            [(ngModel)]="treeNode().checked"
            [indeterminate]="treeNode().indeterminate()"
            (ngModelChange)="toggleChecked()"
            type="checkbox"
            class="checkbox checkbox-sm mr-2"
          />
        }
        <label [for]="elementId()" [class.cursor-pointer]="showCheckboxes()">
          {{ treeNode().label }}
        </label>
      </div>
    </div>
    @if (isExpanded()) {
      @for (child of children(); track child.id) {
        <app-tree-node
          [treeNode]="child"
          [showCheckboxes]="showCheckboxes()"
          (selected)="childSelected($event)"
          (deselected)="childDeselected($event)"
          class="ml-6"
        ></app-tree-node>
      }
    }
  </div> `,
})
export class TreeNodeComponent<T> {
  private readonly elementIdService = inject(ElementIdService);

  readonly treeNode = input.required<TreeNode<T>>();
  readonly showCheckboxes = input(false);
  readonly id = input<string>();

  readonly generatedNodeId = output<string>();
  readonly selected = output<TreeNode<T>>();
  readonly deselected = output<TreeNode<T>>();

  elementId = computed(() => {
    if (this.id() != null) {
      return this.id();
    }

    const id = this.elementIdService.generateId();
    this.generatedNodeId.emit(id);

    return id;
  });
  protected isExpanded = signal(false);
  protected children = computed(() => {
    return this.treeNode().children || [];
  });
  protected allChildrenChecked = computed(() => {
    return this.children().every((child) => child.checked());
  });
  protected allChildrenUnchecked = computed(() => {
    return this.children().every((child) => !child.checked());
  });
  protected anyChildrenIndeterminate = computed(() => {
    return this.children().some((child) => child.indeterminate());
  });
  protected iconCode = computed(() => {
    return this.isExpanded() ? 'keyboard_arrow_down' : 'keyboard_arrow_right';
  });
  protected childTreeNodes = viewChildren<TreeNodeComponent<T>>(TreeNodeComponent);

  childSelected(child: TreeNode<T>) {
    if (this.allChildrenChecked()) {
      this.treeNode().checked.set(true);
      this.treeNode().indeterminate.set(false);
      this.selected.emit(this.treeNode());
    } else {
      this.treeNode().indeterminate.set(true);
    }
    this.selected.emit(child);
  }

  childDeselected(child: TreeNode<T>) {
    this.treeNode().checked.set(false);

    const allChildrenUnchecked = this.allChildrenUnchecked();

    if (allChildrenUnchecked && !this.anyChildrenIndeterminate()) {
      this.treeNode().indeterminate.set(false);
    }

    if (!allChildrenUnchecked) {
      this.treeNode().indeterminate.set(true);
    }

    this.deselected.emit(this.treeNode());
    this.deselected.emit(child);
  }

  toggleIsExpanded() {
    this.isExpanded.update((x) => !x);
  }

  toggleChecked() {
    const isChecked = this.treeNode().checked();
    this.treeNode().indeterminate.set(false);

    if (isChecked) {
      this.selected.emit(this.treeNode());
    } else {
      this.deselected.emit(this.treeNode());
    }

    this.toggleChildren(this.children(), isChecked);
  }

  toggleChildren(children: TreeNode<T>[], isChecked: boolean) {
    children.forEach((x) => {
      x.checked.set(isChecked);
      x.indeterminate.set(false);

      if (isChecked) {
        this.selected.emit(x);
      } else {
        this.deselected.emit(x);
      }

      if (x.children && x.children.length) {
        this.toggleChildren(x.children, isChecked);
      }
    });
  }
}
