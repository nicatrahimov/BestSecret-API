import { HTTP_TRANSFER_CACHE_ORIGIN_MAP } from '@angular/common/http';
import {
  ApplicationConfig,
  inject,
  mergeApplicationConfig,
  REQUEST,
  TransferState,
} from '@angular/core';
import { provideServerRendering, withRoutes } from '@angular/ssr';
import { appConfig } from './app.config';
import { serverRoutes } from './app.routes.server';
import { API_ORIGIN } from './core/storefront-api';
import { SITE_ORIGIN, SITE_ORIGIN_STATE } from './core/storefront-seo';

const apiOrigin = new URL(process.env['API_INTERNAL_URL'] ?? 'http://localhost:5080').origin;
const siteOrigin = new URL(process.env['SITE_URL'] ?? 'https://bestsecret.az').origin;

const serverConfig: ApplicationConfig = {
  providers: [
    provideServerRendering(withRoutes(serverRoutes)),
    { provide: API_ORIGIN, useValue: apiOrigin },
    {
      provide: SITE_ORIGIN,
      useFactory: () => {
        inject(TransferState).set(SITE_ORIGIN_STATE, siteOrigin);
        return siteOrigin;
      },
    },
    {
      provide: HTTP_TRANSFER_CACHE_ORIGIN_MAP,
      useFactory: () => {
        const request = inject(REQUEST);
        return { [apiOrigin]: request ? new URL(request.url).origin : siteOrigin };
      },
    },
  ],
};

export const config = mergeApplicationConfig(appConfig, serverConfig);
