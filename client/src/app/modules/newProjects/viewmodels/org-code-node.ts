import { FlattenedOrgCode } from 'app/modules/newProjects/viewmodels/org-code-flattened';

export type OrgCodeNode = {
  orgCode: FlattenedOrgCode;
  children: OrgCodeNode[];
};

export type OrgCodeCheckboxNode = {
  orgCode: FlattenedOrgCode;
  parent: OrgCodeCheckboxNode | null;
  children: OrgCodeCheckboxNode[];
  checked: boolean;
  indeterminate: boolean;
};
