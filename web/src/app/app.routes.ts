import { Routes } from '@angular/router';

export const routes: Routes = [
  {
    path: '',
    title: 'Mealify | Healthy & Delicious Food',
    loadComponent: () => import('./pages/home.page').then((m) => m.HomePage),
  },
  { path: '**', redirectTo: '' },
];
