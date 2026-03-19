export interface NotificationViewModel {
  id: number;
  type: 'Info' | 'Warning' | 'Error';
  subject: string;
  createdUtc: number;
  readTimeUtc: number | null;
}
