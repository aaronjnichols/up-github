export type ClientLog = {
  level: 'error' | 'warn' | 'info' | 'debug';
  message: string;
  data?: unknown;
};
