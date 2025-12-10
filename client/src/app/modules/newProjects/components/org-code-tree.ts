import { ChangeDetectionStrategy, Component, input, OnInit, output, signal } from '@angular/core';
import { TreeComponent, TreeNode } from 'app/components/tree/tree';
import { FlattenedOrgCode } from 'app/modules/newProjects/viewmodels/org-code-flattened';
import { OrgCodeCheckboxNode, OrgCodeNode } from 'app/modules/newProjects/viewmodels/org-code-node';

@Component({
  selector: 'app-org-code-tree',
  imports: [TreeComponent],
  template: `<app-tree
    [treeNodes]="treeNodes()"
    [showCheckboxes]="true"
    [selectedTreeNodes]="initiallySelectedTreeNodes()"
    (selectionChange)="onSelectedOrgsChanged($event)"
  />`,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class OrgCodeTreeComponent implements OnInit {
  readonly orgCodes = input.required<OrgCodeNode[]>();
  readonly selectedOrgCodeIds = input<string[]>([]);

  readonly selectedOrgCodes = output<TreeNode<FlattenedOrgCode>[]>();

  protected treeNodes = signal<TreeNode<FlattenedOrgCode>[]>([]);
  protected initiallySelectedTreeNodes = signal<TreeNode<FlattenedOrgCode>[]>([]);
  private emitTimeout?: number;

  ngOnInit(): void {
    const buildTreeNodes = (
      nodes: OrgCodeNode[],
      parent: TreeNode<FlattenedOrgCode> | null,
    ): TreeNode<FlattenedOrgCode>[] => {
      let orgCodeCheckboxNodes: TreeNode<FlattenedOrgCode>[] = [];
      const selectedOrgCodeIds = this.selectedOrgCodeIds();

      orgCodeCheckboxNodes = nodes.map((node) => {
        const flattenedOrgCode: TreeNode<FlattenedOrgCode> = this.convertToTreeNode(
          node,
          selectedOrgCodeIds,
        );

        flattenedOrgCode.parent = parent;
        flattenedOrgCode.children = node.children
          ? buildTreeNodes(node.children, flattenedOrgCode)
          : undefined;

        if (flattenedOrgCode.checked()) {
          this.initiallySelectedTreeNodes.set([
            ...this.initiallySelectedTreeNodes(),
            flattenedOrgCode,
          ]);
        }

        return flattenedOrgCode;
      });

      return orgCodeCheckboxNodes;
    };

    this.treeNodes.set(buildTreeNodes(this.orgCodes(), null));
  }

  private convertToTreeNode(
    node: OrgCodeNode,
    selectedOrgCodeIds: string[],
  ): TreeNode<FlattenedOrgCode> {
    let isIndeterminate = false;
    const isChecked = selectedOrgCodeIds.includes(node.orgCode.fullCode);

    if (!isChecked) {
      isIndeterminate = selectedOrgCodeIds.some((x) => x.startsWith(node.orgCode.fullCode));
    }

    return {
      id: node.orgCode.fullCode,
      data: node.orgCode,
      label: node.orgCode.name,
      parent: null,
      checked: signal(isChecked),
      indeterminate: signal(isIndeterminate),
    };
  }

  onSelectedOrgsChanged(orgCodes: TreeNode<FlattenedOrgCode>[]) {
    if (this.emitTimeout) {
      clearTimeout(this.emitTimeout);
    }

    this.emitTimeout = setTimeout(() => {
      this.selectedOrgCodes.emit(orgCodes);
    }, 500);
  }

  getSelectedTreeNodes(treeNodes: TreeNode<FlattenedOrgCode>[]): TreeNode<FlattenedOrgCode>[] {
    let results: TreeNode<FlattenedOrgCode>[] = [];

    results = [...treeNodes.filter((x) => x.checked())];

    treeNodes.forEach((x) => {
      if (x.children && x.children.length) {
        results.push(...this.getSelectedTreeNodes(x.children));
      }
    });

    return results;
  }

  convertToOrgCodeCheckboxNode(node: TreeNode<FlattenedOrgCode>): OrgCodeCheckboxNode {
    return {
      checked: node.checked(),
      indeterminate: node.indeterminate(),
      orgCode: node.data,
      parent: null,
      children:
        node.children && node.children.length > 0
          ? node.children.map((child) => this.convertToOrgCodeCheckboxNode(child))
          : [],
    };
  }
}
