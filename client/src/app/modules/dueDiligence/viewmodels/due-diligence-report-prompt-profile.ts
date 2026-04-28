export type DueDiligencePromptViewModel = {
  id: number | null;
  promptProfileId: number;
  promptProfileCode: string;
  promptType: string;
  prompt: string;
  createdUtc: number | null;
  createdBy: string | null;
  modifiedUtc: number | null;
  modifiedBy: string | null;
};

export type DueDiligencePromptCreateRequest = {
  promptType: string;
  prompt: string;
};

export type DueDiligenceReportPromptProfileSummaryViewModel = {
  id: number;
  code: string;
  name: string;
  description: string;
  isActive: boolean;
  hasRequiredPrompts: boolean;
};

export type DueDiligenceReportPromptProfileViewModel =
  DueDiligenceReportPromptProfileSummaryViewModel & {
    createdUtc: number;
    createdBy: string;
    modifiedUtc: number;
    modifiedBy: string;
    prompts: DueDiligencePromptViewModel[];
  };

export type DueDiligenceReportPromptProfileSubmission = {
  code: string;
  name: string;
  description: string;
  isActive: boolean;
};
