export type ToastType = 'success' | 'error' | 'warning' | 'info';
export type ToastAction = {
  label: string;
  onClick: () => void;
};
export type Toast = {
  id: string;
  type: ToastType;
  title: string;
  message?: string;
  duration: number;
  createdAt: number;
  action?: ToastAction;
};
export type ToastOptions = {
  duration?: number;
  action?: ToastAction;
};
