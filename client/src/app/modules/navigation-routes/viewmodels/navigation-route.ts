export type NavigationRouteManagementViewModel = {
  id: number;
  name: string;
  description: string;
  routeCode: string;
  iconCode: string;
  externalURI: string;
  securityGroups: string;
  entraGroupIds: string | null;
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
  entraGroupIds: string | null;
  moduleCode: string | null;
  openInNewTab: boolean;
  isEnabled: boolean;
  isBeta: boolean;
};
