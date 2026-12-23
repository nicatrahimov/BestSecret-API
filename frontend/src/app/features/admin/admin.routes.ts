import { inject } from '@angular/core';
import { CanActivateFn, CanDeactivateFn, Router, Routes } from '@angular/router';
import { catchError, map, of } from 'rxjs';
import { AdminApi } from './admin-api';
import { AdminLanguage } from './admin-language';
import { AdminShell } from './admin-shell';
import { AdminLogin } from './admin-login';
import { AdminDashboard } from './admin-dashboard';
import { AdminProducts } from './admin-products';

const requireAdmin: CanActivateFn = (_, state) => {
  const router = inject(Router);
  const login = (unavailable = false) =>
    router.createUrlTree(['/admin/login'], {
      queryParams: { returnUrl: state.url, ...(unavailable && { unavailable: '1' }) },
    });
  return inject(AdminApi)
    .checkSession()
    .pipe(
      map((identity) => (identity ? true : login())),
      catchError(() => of(login(true))),
    );
};

const signOutIfRequested: CanActivateFn = () => {
  const router = inject(Router);
  if (router.currentNavigation()?.extras.info !== 'admin-sign-out') return true;
  return inject(AdminApi)
    .logout()
    .pipe(map(() => true));
};

const keepDraft: CanDeactivateFn<{ canLeave(): boolean }> = (page) => page.canLeave();

export const adminRoutes: Routes = [
  {
    path: '',
    component: AdminShell,
    resolve: { language: () => inject(AdminLanguage).restore() },
    children: [
      { path: '', pathMatch: 'full', redirectTo: 'dashboard' },
      {
        path: 'login',
        component: AdminLogin,
        canActivate: [signOutIfRequested],
        data: { heading: 'login' },
      },
      {
        path: 'dashboard',
        component: AdminDashboard,
        canActivate: [requireAdmin],
        data: { heading: 'dashboard' },
      },
      {
        path: 'products',
        component: AdminProducts,
        canActivate: [requireAdmin],
        data: { heading: 'products' },
      },
      {
        path: 'products/:id',
        canActivate: [requireAdmin],
        loadComponent: () => import('./product-editor/product-editor').then((m) => m.ProductEditor),
        canDeactivate: [keepDraft],
        data: { heading: 'editor.title' },
      },
      {
        path: 'categories',
        canActivate: [requireAdmin],
        canDeactivate: [keepDraft],
        loadComponent: () => import('./management/admin-categories').then((m) => m.AdminCategories),
        data: { heading: 'management.categories' },
      },
      {
        path: 'audiences',
        canActivate: [requireAdmin],
        canDeactivate: [keepDraft],
        loadComponent: () => import('./management/admin-audiences').then((m) => m.AdminAudiences),
        data: { heading: 'management.audiences' },
      },
      {
        path: 'banners',
        canActivate: [requireAdmin],
        canDeactivate: [keepDraft],
        loadComponent: () => import('./management/admin-banners').then((m) => m.AdminBanners),
        data: { heading: 'management.banners' },
      },
      {
        path: 'settings',
        canActivate: [requireAdmin],
        canDeactivate: [keepDraft],
        loadComponent: () => import('./management/admin-settings').then((m) => m.AdminSettings),
        data: { heading: 'management.settings' },
      },
      {
        path: 'users',
        canActivate: [requireAdmin],
        canDeactivate: [keepDraft],
        loadComponent: () => import('./management/admin-users').then((m) => m.AdminUsers),
        data: { heading: 'management.users' },
      },
      { path: '**', redirectTo: 'dashboard' },
    ],
  },
];
