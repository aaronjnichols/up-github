import { Routes } from '@angular/router';

export const rolesRoutes: Routes = [
    {
        path: '',
        loadComponent: () => import('./views/index').then((m) => m.RolesIndex),
    }
]