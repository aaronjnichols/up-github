export type TitleResearchPromptViewModel = {
  id: number | null;
  promptType: string;
  prompt: string;
  createdUtc: number | null;
  createdBy: string | null;
  modifiedUtc: number | null;
  modifiedBy: string | null;
};

export type TitleResearchPromptCreateRequest = {
  promptType: string;
  prompt: string;
};
