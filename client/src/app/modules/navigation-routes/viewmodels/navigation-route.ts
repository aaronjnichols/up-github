export type NavigationRouteManagementViewModel = {
  id: number;
  name: string;
  description: string;
  routeCode: string;
  iconCode: string;
  externalURI: string;
  securityGroups: string;
  moduleCode: string | null;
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
  moduleCode: string | null;
  openInNewTab: boolean;
  isEnabled: boolean;
  isBeta: boolean;
};
