import { Routes } from '@angular/router';
import { NotificationsAdmin } from './views/admin';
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
];
