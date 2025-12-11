import { provideHttpClient, withInterceptorsFromDi } from '@angular/common/http';
import { APP_ID, enableProdMode, InjectionToken } from '@angular/core';
import { bootstrapApplication } from '@angular/platform-browser';
import { provideAnimationsAsync } from "@angular/platform-browser/animations/async";
import { provideRouter } from '@angular/router';
import { AppComponent } from './app/components/app/app.component';
import { environment } from './environments/environment';
import { appRoutes } from './app/routing/app.routing';
import { HTTP_INTERCEPTORS } from '@angular/common/http';
import { AuthInterceptor } from './app/services/auth.interceptor';



export const BASE_URL = new InjectionToken<string>('BASE_URL');

export function getBaseUrl() {
    return document.getElementsByTagName('base')[0].href;
}

const providers = [
    provideHttpClient(withInterceptorsFromDi()),
    provideRouter(appRoutes),
    provideAnimationsAsync(),
    { provide: APP_ID, useValue: 'prid-2526-a07' },
    { provide: BASE_URL, useFactory: getBaseUrl, deps: [] },

    {
      provide: HTTP_INTERCEPTORS,
      useClass: AuthInterceptor,
      multi: true
    }
];

if (environment.production) {
    enableProdMode();
}

bootstrapApplication(AppComponent, { providers })
    .catch(err => console.error(err));

