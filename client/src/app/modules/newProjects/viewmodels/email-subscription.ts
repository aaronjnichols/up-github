export type ScheduleConfig = {
  type: 'daily' | 'weekly' | 'monthly';
  daysOfWeek?: number[];
  dayOfMonth?: number;
  hour: number;
  minute: number;
};

export type EmailSubscriptionViewModel = {
  id: number;
  moduleCode: string;
  subject: string;
  filterConfig?: unknown;
  filterConfigJson?: string;
  subscriberDisplayName: string;
  isActive: boolean;
  rollingWindowDays: number;
  timeZoneId: string;
  schedule: ScheduleConfig;
  lastExecutionUtc?: number;
  nextExecutionUtc?: number;
  lastErrorMessage?: string;
  consecutiveFailures: number;
  createdUtc: number;
  modifiedUtc: number;
};

export type CreateEmailSubscriptionRequest = {
  subject: string;
  filterConfig: unknown;
  schedule: ScheduleConfig;
  timeZoneId: string;
  rollingWindowDays: number;
};

export type UpdateEmailSubscriptionRequest = {
  subject: string;
  filterConfig: unknown;
  schedule: ScheduleConfig;
  timeZoneId: string;
  rollingWindowDays: number;
  isActive: boolean;
};
