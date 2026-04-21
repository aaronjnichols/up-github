import { UserInfo } from 'app/models/user';

export type CustomFieldType = 'Boolean' | 'Text' | 'Number' | 'Dropdown' | 'Date' | 'Employee';

export type CustomFieldDefinition = {
  id: number;
  projectId: number | null;
  label: string;
  description?: string;
  fieldType: CustomFieldType;
  isRequired: boolean;
  displayOrder: number;
  options: CustomFieldOption[];
  createdUtc: number;
  createdBy: string;
};

export type CustomFieldOption = {
  id: number;
  customFieldDefinitionId: number;
  value: string;
  displayOrder: number;
};

export type TaskCustomFieldValue = {
  id?: number;
  customFieldDefinitionId: number;
  textValue?: string;
  numberValue?: number;
  dateValue?: string;
  booleanValue?: boolean;
  employeeValue?: UserInfo;
  optionId?: number;
  optionValue?: string;
};

export type CreateCustomFieldRequest = {
  projectId: number | null;
  label: string;
  description?: string;
  fieldType: CustomFieldType;
  isRequired: boolean;
  displayOrder: number;
  options: string[];
};

export type UpdateCustomFieldRequest = {
  label: string;
  description?: string;
  isRequired: boolean;
  displayOrder: number;
};
