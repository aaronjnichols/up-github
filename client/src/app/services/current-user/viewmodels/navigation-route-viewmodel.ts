import { IconCode } from 'app/components/icon/icon';
import { BrowserType } from 'app/services/browser-service';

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
  requiredBrowser: BrowserType | null;
};
