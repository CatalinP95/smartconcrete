import { authGuard, permissionGuard } from '@abp/ng.core';
import { Routes } from '@angular/router';

export const APP_ROUTES: Routes = [
  {
    path: '',
    pathMatch: 'full',
    loadComponent: () => import('./home/home.component').then(c => c.HomeComponent),
  },
  {
    path: 'account',
    loadChildren: () => import('@abp/ng.account').then(c => c.createRoutes()),
  },
  {
    path: 'identity',
    loadChildren: () => import('@abp/ng.identity').then(c => c.createRoutes()),
  },
  {
    path: 'tenant-management',
    loadChildren: () => import('@abp/ng.tenant-management').then(c => c.createRoutes()),
  },
  {
    path: 'setting-management',
    loadChildren: () => import('@abp/ng.setting-management').then(c => c.createRoutes()),
  },
  {
    path: 'station',
    loadComponent: () => import('./stations/station.component').then(c => c.StationComponent),
    canActivate: [authGuard, permissionGuard],
    data: { requiredPolicy: 'SmartConcrete.Stations' }
  },
  {
    path: 'products',
    loadComponent: () => import('./products/product.component').then(c => c.ProductComponent),
    canActivate: [authGuard, permissionGuard],
    data: { requiredPolicy: 'SmartConcrete.Products' }
  },
  {
    path: 'elements',
    loadComponent: () => import('./elements/element.component').then(c => c.ElementComponent),
    canActivate: [authGuard, permissionGuard],
    data: { requiredPolicy: 'SmartConcrete.Elements' }
  },
  {
    path: 'client-lists',
    loadComponent: () => import('./client-lists/client-list.component').then(c => c.ClientListComponent),
    canActivate: [authGuard, permissionGuard],
    data: { requiredPolicy: 'SmartConcrete.ClientLists' }
  },
  {
    path: 'cars',
    loadComponent: () => import('./car/car.component').then(c => c.CarComponent),
    canActivate: [authGuard, permissionGuard],
  },
  {
    path: 'drivers',
    loadComponent: () => import('./drivers/driver.component').then(c => c.DriverComponent),
    canActivate: [authGuard, permissionGuard],
    data: { requiredPolicy: 'SmartConcrete.Drivers' }
  },
];
