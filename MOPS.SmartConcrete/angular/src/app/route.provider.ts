import { RoutesService, eLayoutType } from '@abp/ng.core';
import { inject, provideAppInitializer } from '@angular/core';

export const APP_ROUTE_PROVIDER = [
  provideAppInitializer(() => {
    configureRoutes();
  }),
];

function configureRoutes() {
  const routes = inject(RoutesService);
  routes.add([
    {
      path: '/',
      name: 'Predictii',
      iconClass: 'fas fa-home',
      order: 1,
      layout: eLayoutType.application,
    },
    {
      path: '/orders',
      name: 'Orders',
      iconClass: 'fas fa-truck',
      layout: eLayoutType.application,
      order: 2,
      requiredPolicy: 'SmartConcrete.Orders',
    },
    {
      path: '/mailbox',
      name: 'Centru de coordonare',
      iconClass: 'fas fa-robot',
      layout: eLayoutType.application,
      order: 2,
      requiredPolicy: 'SmartConcrete.Orders',
    },
    {
      path: '/order-constraints',
      name: 'Mesaje clienți',
      iconClass: 'fas fa-envelope-open-text',
      layout: eLayoutType.application,
      order: 3,
      requiredPolicy: 'SmartConcrete.Orders',
    },
    {
      path: '/client-lists',
      name: 'Client',
      iconClass: 'fas fa-user',
      layout: eLayoutType.application,
      order: 3,
      requiredPolicy: 'SmartConcrete.ClientLists',
    },
    {
      path: '/cars',
      name: 'Cars',
      iconClass: 'fas fa-car',
      layout: eLayoutType.application,
      requiredPolicy: 'SmartConcrete.Cars',
      parentName: 'Assets & Products',
    },
    {
      path: '/partners',
      name: 'Partners',
      iconClass: 'fas fa-handshake',
      layout: eLayoutType.application,
      requiredPolicy: 'SmartConcrete.Partners',
      parentName: 'Configuration',
    },
    {
      path: '/positions',
      name: 'Positions',
      iconClass: 'fas fa-briefcase',
      layout: eLayoutType.application,
      requiredPolicy: 'SmartConcrete.Positions',
      parentName: 'Configuration',
    },
    {
      path: '/measuringUnit',
      name: 'MeasuringUnits',
      iconClass: 'fas fa-ruler',
      layout: eLayoutType.application,
      requiredPolicy: 'SmartConcrete.MeasuringUnits',
      parentName: 'Configuration',
    },
    {
      path: '/statues',
      name: '::Status',
      iconClass: 'fas fa-flag',
      layout: eLayoutType.application,
      requiredPolicy: 'SmartConcrete.Status',
      parentName: 'Configuration',
    },
    {
      path: '/status-type',
      name: 'StatusType',
      iconClass: 'fas fa-tags',
      layout: eLayoutType.application,
      requiredPolicy: 'SmartConcrete.StatusTypes',
      parentName: 'Configuration',
    },
    {
      path: '/station',
      name: 'Stations',
      iconClass: 'fas fa-warehouse',
      layout: eLayoutType.application,
      requiredPolicy: 'SmartConcrete.Stations',
      parentName: 'Configuration',
    },
    {
      path: '/series',
      name: 'Series',
      iconClass: 'fas fa-layer-group',
      layout: eLayoutType.application,
      requiredPolicy: 'SmartConcrete.Series',
      parentName: 'Configuration',
    },
    {
      path: '/elements',
      name: 'Elements',
      iconClass: 'fas fa-cubes',
      layout: eLayoutType.application,
      requiredPolicy: 'SmartConcrete.Elements',
      parentName: 'Assets & Products',
    },
    {
      path: '/products',
      name: 'Products',
      iconClass: 'fas fa-box-open',
      layout: eLayoutType.application,
      requiredPolicy: 'SmartConcrete.Products',
      parentName: 'Assets & Products',
    },
    {
      path: '/itemTypes',
      name: 'ItemTypes',
      iconClass: 'fas fa-th-list',
      layout: eLayoutType.application,
      requiredPolicy: 'SmartConcrete.ItemTypes',
      parentName: 'Configuration',
    },
    {
      path: '/mentions',
      name: 'Mentions',
      iconClass: 'fas fa-th-list',
      layout: eLayoutType.application,
      requiredPolicy: 'SmartConcrete.Mentions',
      parentName: 'Assets & Products',
    },
    {
      path: '/drivers',
      name: 'Drivers',
      iconClass: 'fas fa-th-list',
      layout: eLayoutType.application,
      requiredPolicy: 'SmartConcrete.Drivers',
      parentName: 'Assets & Products',
    },
    {
      name: 'Configuration',
      iconClass: 'fas fa-cogs',
      order: 3,
    },
    {
      name: 'Assets & Products',
      iconClass: 'fas fa-boxes',
      order: 4,
    },
  ]);
}
