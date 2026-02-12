export type InAppNotificationViewModel = {
  id: number;
  title: string;
  body: string;
  toastType: 'info' | 'success' | 'warning' | 'error';
  createdUtc: number;
};
