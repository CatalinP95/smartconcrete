import { enableProdMode, LOCALE_ID } from '@angular/core';
import { bootstrapApplication } from '@angular/platform-browser';

import { AppComponent } from './app/app.component';
import { appConfig } from './app/app.config';
import { environment } from './environments/environment';


import localeRo from '@angular/common/locales/ro';
import { registerLocaleData } from '@angular/common';

// ✅ Înregistrează datele pentru limba română
registerLocaleData(localeRo);

if (environment.production) {
  enableProdMode();
}

bootstrapApplication(AppComponent, {
  ...appConfig,
  providers: [
    ...(appConfig.providers || []),
    { provide: LOCALE_ID, useValue: 'ro' },
  ],
}).catch(err => console.error(err));