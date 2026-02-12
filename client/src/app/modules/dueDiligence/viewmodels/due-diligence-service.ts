export type DueDiligenceServiceOutputViewModel = {
  id: number;
  serviceId: number;
  code: string;
  name: string;
  isActive: boolean;
  createdUtc: number;
  createdBy: string;
  modifiedUtc: number;
  modifiedBy: string;
  options: DueDiligenceServiceOutputOptionViewModel[];
};

export type DueDiligenceServiceOutputOptionViewModel = {
  id: number;
  serviceOutputId: number;
  typeCode: string;
  code: string;
  name: string;
  defaultValue: string;
  metadata?: string;
  isActive: boolean;
  createdUtc: number;
  createdBy: string;
  modifiedUtc: number;
  modifiedBy: string;
};

export type DueDiligenceServiceViewModel = {
  id: number;
  code: string;
  name: string;
  description: string;
  baseUrl: string;
  isActive: boolean;
  createdUtc: number;
  createdBy: string;
  modifiedUtc: number;
  modifiedBy: string;
  outputs: DueDiligenceServiceOutputViewModel[];
  options: DueDiligenceServiceOptionViewModel[];
};

export type DueDiligenceServiceOptionViewModel = {
  id: number;
  serviceId: number;
  typeCode: string;
  code: string;
  name: string;
  defaultValue: string;
  metadata?: string;
  isActive: boolean;
  createdUtc: number;
  createdBy: string;
  modifiedUtc: number;
  modifiedBy: string;
};

export type DueDiligenceServiceOutputSubmission = {
  code: string;
  name: string;
  isActive: boolean;
  options: DueDiligenceServiceOutputOptionSubmission[];
};

export type DueDiligenceServiceOutputOptionSubmission = {
  typeCode: string;
  code: string;
  name: string;
  defaultValue: string;
  metadata?: string;
  isActive: boolean;
};

export type DueDiligenceServiceOptionSubmission = {
  typeCode: string;
  code: string;
  name: string;
  defaultValue: string;
  metadata?: string;
};

export type DueDiligenceServiceSubmission = {
  code: string;
  name: string;
  description: string;
  baseUrl: string;
  isActive: boolean;
  outputs: DueDiligenceServiceOutputSubmission[];
  options: DueDiligenceServiceOptionSubmission[];
};
