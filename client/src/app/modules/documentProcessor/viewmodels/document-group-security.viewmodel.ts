export type DocumentGroupSecurityGroupResponse = {
  id: number;
  documentGroupId: number;
  securityGroup: string;
  description: string | null;
  groupType: 'AD' | 'EntraDynamic';
  entraGroupId: string | null;
  isEnabled: boolean;
  createdUtc: number;
  createdBy: string;
  modifiedUtc: number;
  modifiedBy: string;
};

export type DocumentGroupSecurityGroupSubmission = {
  securityGroup: string;
  description: string | null;
  groupType: 'AD' | 'EntraDynamic';
  entraGroupId: string | null;
  isEnabled: boolean;
};
