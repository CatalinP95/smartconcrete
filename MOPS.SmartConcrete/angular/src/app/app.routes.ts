import { authGuard, permissionGuard } from '@abp/ng.core';
import { Routes } from '@angular/router';

export const APP_ROUTES: Routes = [
  {
    path: '',
    pathMatch: 'full',
    loadComponent: () => import('./home/home.component').then(c => c.HomeComponent),
    // Nelogat: redirecționare la login, cu revenire aici după autentificare.
    canActivate: [authGuard],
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
    path: 'cars',
    loadComponent: () => import('./car/car.component').then(c => c.CarComponent),
    canActivate: [authGuard, permissionGuard],
  },
  {
    path: 'partners',
    loadComponent: () => import('./partners/partner.component').then(c => c.PartnerComponent),
    canActivate: [authGuard, permissionGuard],
  },
  {
    path: 'positions',
    loadComponent: () => import('./positions/position.component').then(c => c.PositionComponent),
    canActivate: [authGuard, permissionGuard],
    data: { requiredPolicy: 'SmartConcrete.Positions' }
  },
  {
    path: 'measuringUnit',
    loadComponent: () => import('./measuring-unit/measuring-unit.component').then(c => c.MeasuringUnitComponent),
    canActivate: [authGuard, permissionGuard],
    data: { requiredPolicy: 'SmartConcrete.MeasuringUnits' }
  },
  {
    path: 'statues',
    loadComponent: () => import('./statuses/status.component').then(c => c.StatusComponent),
    canActivate: [authGuard, permissionGuard],
    data: { requiredPolicy: 'SmartConcrete.Status' }
  },
  {
    path: 'status-type',
    loadComponent: () => import('./status-type/status-type.component').then(c => c.StatusTypeComponent),
    canActivate: [authGuard, permissionGuard],
    data: { requiredPolicy: 'SmartConcrete.StatusTypes' }
  },
  {
    path: 'station',
    loadComponent: () => import('./stations/station.component').then(c => c.StationComponent),
    canActivate: [authGuard, permissionGuard],
    data: { requiredPolicy: 'SmartConcrete.Stations' }
  },
  {
    path: 'series',
    loadComponent: () => import('./series/series.component').then(c => c.SeriesComponent),
    canActivate: [authGuard, permissionGuard],
    data: { requiredPolicy: 'SmartConcrete.Series' }
  },
  {
    path: 'elements',
    loadComponent: () => import('./elements/element.component').then(c => c.ElementComponent),
    canActivate: [authGuard, permissionGuard],
    data: { requiredPolicy: 'SmartConcrete.Elements' }
  },
  {
    path: 'itemTypes',
    loadComponent: () => import('./itemTypes/item-type.component').then(c => c.ItemTypeComponent),
    canActivate: [authGuard, permissionGuard],
    data: { requiredPolicy: 'SmartConcrete.ItemTypes' }
  },
  {
    path: 'products',
    loadComponent: () => import('./products/product.component').then(c => c.ProductComponent),
    canActivate: [authGuard, permissionGuard],
    data: { requiredPolicy: 'SmartConcrete.Products' }
  },
  {
    path: 'mentions',
    loadComponent: () => import('./mentions/mention.component').then(c => c.MentionComponent),
    canActivate: [authGuard, permissionGuard],
    data: { requiredPolicy: 'SmartConcrete.Mentions' }
  },
  {
    path: 'mailbox',
    loadComponent: () => import('./mailbox/mailbox.component').then(c => c.MailboxComponent),
    canActivate: [authGuard, permissionGuard],
    data: { requiredPolicy: 'SmartConcrete.Orders' }
  },
  {
    path: 'planning',
    loadComponent: () => import('./planning/planning.component').then(c => c.PlanningComponent),
    canActivate: [authGuard, permissionGuard],
    data: { requiredPolicy: 'SmartConcrete.Orders' }
  },
  {
    path: 'order-constraints',
    loadComponent: () => import('./order-constraints/order-constraint.component').then(c => c.OrderConstraintComponent),
    canActivate: [authGuard, permissionGuard],
    data: { requiredPolicy: 'SmartConcrete.Orders' }
  },
  {
    path: 'drivers',
    loadComponent: () => import('./drivers/driver.component').then(c => c.DriverComponent),
    canActivate: [authGuard, permissionGuard],
    data: { requiredPolicy: 'SmartConcrete.Drivers' }
  },
  {
    path: 'client-lists',
    loadComponent: () => import('./client-lists/client-list.component').then(c => c.ClientListComponent),
    canActivate: [authGuard, permissionGuard],
    data: { requiredPolicy: 'SmartConcrete.ClientLists' }
  },
  {
    path: 'orders',
    loadComponent: () => import('./orders/order.component').then(c => c.OrderComponent),
    canActivate: [authGuard, permissionGuard],
    data: { requiredPolicy: 'SmartConcrete.Orders' }
  },
];
