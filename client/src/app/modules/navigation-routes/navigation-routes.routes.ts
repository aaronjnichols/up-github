import { Routes } from '@angular/router';

export const navigationRoutesRoutes: Routes = [
    {
        path: '',
        loadComponent: () => import('./views/index').then((m) => m.NavigationRoutesIndex),
    }
]
