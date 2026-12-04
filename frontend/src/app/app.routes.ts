import { Routes } from '@angular/router';

export const routes: Routes = [
  {
    path: '',
    title: '驗屋案件 | InspectPlan',
    loadComponent: () => import('./projects/projects-page').then((m) => m.ProjectsPage),
  },
  {
    path: 'projects/:id',
    title: '圖面工作台 | InspectPlan',
    loadComponent: () => import('./workbench/workbench-page').then((m) => m.WorkbenchPage),
  },
  { path: '**', redirectTo: '' },
];
