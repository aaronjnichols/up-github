export interface ObservatoryActivityLog {
  id: string;
  username: string;
  moduleCode: string;
  route: string;
  started: number;
  lastSeen: number;
  ended: number | null;
  endReason: string | null;
  interactionCount: number;
}
