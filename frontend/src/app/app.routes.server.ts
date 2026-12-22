import { RenderMode, ServerRoute } from '@angular/ssr';

export const serverRoutes: ServerRoute[] = [
  { path: '', renderMode: RenderMode.Server },
  { path: 'mehsullar', renderMode: RenderMode.Server },
  { path: 'en', renderMode: RenderMode.Server },
  { path: 'en/products', renderMode: RenderMode.Server },
  ...[
    'kisiler',
    'qadinlar',
    'usaqlar',
    'kateqoriya/:slug',
    'mehsul/:slug',
    'en/men',
    'en/women',
    'en/kids',
    'en/category/:slug',
    'en/product/:slug',
  ].map<ServerRoute>((path) => ({ path, renderMode: RenderMode.Server })),
  { path: 'en/**', renderMode: RenderMode.Server, status: 404 },
  { path: '**', renderMode: RenderMode.Server, status: 404 },
];
