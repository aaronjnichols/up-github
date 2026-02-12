export type NotificationViewModel = {
  id: number;
  type: string;
  subject?: string;
  body: string;
  isHtml: boolean;
  metadata?: string;
  priority: number;
  createdUtc: number;
  createdBy: string;
  scheduledSendTimeUtc: number;
  sentTimeUtc?: number;
  readTimeUtc?: number;
  status: string;
};

export type NotificationFullViewModel = NotificationViewModel & {
  senderIdentifier: string;
  recipient: string;
  retryCount: number;
  nextRetryTimeUtc?: number;
  lockedUntilUtc?: number;
  lockedBy?: string;
  errorMessage?: string;
  modifiedUtc: number;
  modifiedBy: string;
};

export type CreateNotificationRequest = {
  title: string;
  body: string;
  recipient: string;
  channel: string;
  type: number;
  priority: number;
  scheduledTimeUtc?: number;
};
