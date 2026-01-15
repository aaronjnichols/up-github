export interface DueDiligenceServiceOptionViewModel {
  id: number;
  serviceId: number;
  code: string;
  name: string;
  defaultValue: string;
  isActive: boolean;
  createdUtc: number;
  createdBy: string;
  modifiedUtc: number;
  modifiedBy: string;
}

export interface DueDiligenceServiceViewModel {
  id: number;
  code: string;
  name: string;
  description: string;
  isActive: boolean;
  createdUtc: number;
  createdBy: string;
  modifiedUtc: number;
  modifiedBy: string;
  options: DueDiligenceServiceOptionViewModel[];
}

export interface DueDiligenceServiceSubmission {
  code: string;
  name: string;
  description: string;
  isActive: boolean;
}
