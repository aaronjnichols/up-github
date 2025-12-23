export type NavigationRouteManagementViewModel = {
  id: number;
  name: string;
  description: string;
  routeCode: string;
  iconCode: string;
  externalURI: string;
  securityGroups: string;
  openInNewTab: boolean;
  isEnabled: boolean;
  isBeta: boolean;
};

export type NavigationRouteSubmission = {
  name: string;
  description: string;
  routeCode: string;
  iconCode: string;
  externalURI: string;
  securityGroups: string;
  openInNewTab: boolean;
  isEnabled: boolean;
  isBeta: boolean;
};
