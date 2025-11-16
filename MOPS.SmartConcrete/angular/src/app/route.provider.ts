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
      name: '::Menu:Home',
      iconClass: 'fas fa-home',
      order: 1,
      layout: eLayoutType.application,
    },
    {
      name: 'Assets & Products',
      iconClass: 'fas fa-boxes',
      order: 4,
    },
    {
      name: 'Configuration',
      iconClass: 'fas fa-cogs',
      order: 3,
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
      path: '/station',
      name: 'Stations',
      iconClass: 'fas fa-warehouse',
      layout: eLayoutType.application,
      requiredPolicy: 'SmartConcrete.Stations',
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
      path: '/drivers',
      name: 'Drivers',
      iconClass: 'fas fa-th-list',
      layout: eLayoutType.application,
      requiredPolicy: 'SmartConcrete.Drivers',
      parentName: 'Assets & Products',
    },
    {
      path: '/cars',
      name: 'Cars',
      iconClass: 'fas fa-car',
      layout: eLayoutType.application,
      requiredPolicy: 'SmartConcrete.Cars',
      parentName: 'Assets & Products',
    },

  ]);
}
