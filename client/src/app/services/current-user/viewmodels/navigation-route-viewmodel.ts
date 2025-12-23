import { IconCode } from 'app/components/icon/icon';

export type NavigationRouteViewModel = {
  id: number;
  name: string;
  description: string;
  routeCode: string;
  iconCode: IconCode;
  externalURI: string;
  securityGroups: string;
  openInNewTab: boolean;
  isEnabled: boolean;
  isBeta: boolean;
};
