import { Routes } from '@angular/router';
import { NotificationsAdmin } from './views/admin';
import { EntraUsersAdmin } from './views/entra-users-admin';
import { NotificationsIndex } from './views/index';

export const notificationRoutes: Routes = [
  {
    path: '',
    component: NotificationsIndex,
  },
  {
    path: 'admin',
    component: NotificationsAdmin,
  },
  {
    path: 'entra-users',
    component: EntraUsersAdmin,
  },
];
