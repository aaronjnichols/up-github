import { IconCode } from '../../../components/icon/icon';

export type NavigationRouteViewModel = {
  id: number;
  name: string;
  routeCode: string;
  iconCode: IconCode;
  externalURI: string;
  securityGroup: string;
  openInNewTab: boolean;
  isEnabled: boolean;
};
