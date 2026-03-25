export type DueDiligenceChatTurn = {
  role: string;
  message: string;
};

export type DueDiligenceChatRequest = {
  latestUserMessage: string;
  recentConversation: DueDiligenceChatTurn[];
};

export type DueDiligenceChatResponse = {
  latestUserMessage: string;
  recentConversation: DueDiligenceChatTurn[];
  answer: string;
  usedSections: string[];
};
