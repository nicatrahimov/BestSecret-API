import {
  AngularNodeAppEngine,
  createNodeRequestHandler,
  isMainModule,
  writeResponseToNodeResponse,
} from '@angular/ssr/node';
import express from 'express';
import { randomBytes } from 'node:crypto';
import { join, resolve } from 'node:path';

const browserDistFolder = join(import.meta.dirname, '../browser');

const app = express();
const angularApp = new AngularNodeAppEngine();
const enableCsp = process.env['ENABLE_CSP'] === 'true';
const nonceMarker = '__BESTSECRET_CSP_NONCE__';

async function secureDocument(response: Response) {
  if (!enableCsp || !response.headers.get('content-type')?.includes('text/html')) return response;

  const nonce = randomBytes(18).toString('base64');
  const headers = new Headers(response.headers);
  headers.delete('content-length');
  headers.delete('etag');
  headers.set('cache-control', 'no-store');
  headers.set(
    'content-security-policy',
    [
      "default-src 'self'",
      `script-src 'self' 'nonce-${nonce}'`,
      `style-src 'self' 'nonce-${nonce}'`,
      "style-src-attr 'unsafe-inline'",
      "img-src 'self' data:",
      "object-src 'none'",
      "base-uri 'self'",
      "frame-ancestors 'none'",
      "form-action 'self'",
    ].join('; '),
  );
  const html = await response.text();
  return new Response(html.replaceAll(nonceMarker, nonce), { status: response.status, headers });
}

const developmentImages = process.env['DEV_IMAGE_ROOT'];
if (developmentImages) {
  const serveImage = express.static(resolve(developmentImages), { index: false, redirect: false });
  app.use('/images', (req, res, next) => {
    if (
      /^\/(?:products|categories|audiences|banners)\/[\da-f-]{36}\/[\da-f-]{36}-(?:400|800|1600)\.webp$/i.test(
        req.path,
      )
    ) {
      serveImage(req, res, next);
    } else {
      next();
    }
  });
}

/**
 * Serve static files from /browser
 */
const serveAssets = express.static(browserDistFolder, {
  maxAge: '1y',
  index: false,
  redirect: false,
});
app.use((req, res, next) => {
  if (enableCsp && decodeURI(req.path).endsWith('.html')) return next();
  serveAssets(req, res, next);
});

/**
 * Handle all other requests by rendering the Angular application.
 */
app.use((req, res, next) => {
  angularApp
    .handle(req)
    .then(async (response) =>
      response ? writeResponseToNodeResponse(await secureDocument(response), res) : next(),
    )
    .catch(next);
});

/**
 * Start the server if this module is the main entry point, or it is ran via PM2.
 * The server listens on the port defined by the `PORT` environment variable, or defaults to 4000.
 */
if (isMainModule(import.meta.url) || process.env['pm_id']) {
  const port = process.env['PORT'] || 4000;
  app.listen(port, (error) => {
    if (error) {
      throw error;
    }

    console.log(`Node Express server listening on http://localhost:${port}`);
  });
}

/**
 * Request handler used by the Angular CLI (for dev-server and during build) or Firebase Cloud Functions.
 */
export const reqHandler = createNodeRequestHandler(app);
