import { NavigationRouteViewModel } from 'app/services/current-user/viewmodels/navigation-route-viewmodel';

export type RoleViewModel = {
  id: number;
  name: string;
  navigationRoutes: NavigationRouteViewModel[];
};

export type RoleSubmission = {
  name: string;
  navigationRouteIds: number[];
};
