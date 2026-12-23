import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { AdminApi } from './admin-api';

describe('Admin API', () => {
  let api: AdminApi;
  let http: HttpTestingController;
  const identity = { id: 'admin-id', username: 'admin' };

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])],
    });
    api = TestBed.inject(AdminApi);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('uses the cookie session check to establish identity and clears identity after logout', () => {
    api.login('admin', 'sample-password').subscribe();
    const login = http.expectOne({ method: 'POST', url: '/api/v1/admin/auth/login' });
    expect(login.request.body).toEqual({ username: 'admin', password: 'sample-password' });
    expect(login.request.transferCache).toBe(false);
    login.flush(identity);
    expect(api.identity()).toBeNull();

    api.checkSession().subscribe();
    http.expectOne('/api/v1/admin/auth/me').flush(identity);
    expect(api.identity()).toEqual(identity);

    api.logout().subscribe();
    http.expectOne({ method: 'POST', url: '/api/v1/admin/auth/logout' }).flush(null);
    expect(api.identity()).toBeNull();
  });

  it('redirects to sign-in on an expired session without treating a service error as logout', () => {
    const router = TestBed.inject(Router);
    const navigate = vi.spyOn(router, 'navigate').mockResolvedValue(true);
    api.checkSession().subscribe();
    http.expectOne('/api/v1/admin/auth/me').flush(identity);

    api.dashboard().subscribe({ error: () => undefined });
    http.expectOne('/api/v1/admin/dashboard').flush(null, {
      status: 503,
      statusText: 'Unavailable',
    });
    expect(api.identity()).toEqual(identity);
    expect(navigate).not.toHaveBeenCalled();

    api.dashboard().subscribe({ error: () => undefined });
    http.expectOne('/api/v1/admin/dashboard').flush(null, {
      status: 401,
      statusText: 'Unauthorized',
    });
    expect(api.identity()).toBeNull();
    expect(navigate).toHaveBeenCalledWith(['/admin/login'], {
      queryParams: { returnUrl: '/', expired: '1' },
      replaceUrl: true,
    });
  });

  it('uses the admin filter names and patches the selected flag alone', () => {
    api
      .products({
        q: 'Dior',
        status: 'needsAttention',
        categoryId: 'category',
        audience: 'men',
        page: 2,
      })
      .subscribe();
    const request = http.expectOne((request) => request.url === '/api/v1/admin/products');
    expect(request.request.params.get('status')).toBe('needsAttention');
    expect(request.request.params.get('audience')).toBe('men');
    expect(request.request.params.get('categoryId')).toBe('category');
    expect(request.request.params.get('q')).toBe('Dior');
    expect(request.request.params.get('page')).toBe('2');
    request.flush({ items: [], totalCount: 0, page: 2, pageSize: 20 });

    api.setProductFlag('product-id', 'isFeatured', false).subscribe();
    const change = http.expectOne({
      method: 'PATCH',
      url: '/api/v1/admin/products/product-id/flags',
    });
    expect(change.request.body).toEqual({ isFeatured: false });
    change.flush(null);
  });

  it('sends the complete sibling order and the single-image multipart field', () => {
    api.reorderCategories('parent', ['second', 'first']).subscribe();
    const reorder = http.expectOne({ method: 'PUT', url: '/api/v1/admin/categories/order' });
    expect(reorder.request.body).toEqual({ parentId: 'parent', orderedIds: ['second', 'first'] });
    reorder.flush(null);

    const file = new File(['contents'], 'banner.webp', { type: 'image/webp' });
    api.setManagedImage('banners', 'banner-id', file).subscribe();
    const upload = http.expectOne({ method: 'POST', url: '/api/v1/admin/banners/banner-id/image' });
    const body = upload.request.body as FormData;
    expect(body.getAll('file')).toEqual([file]);
    expect(body.has('files')).toBe(false);
    expect(upload.request.headers.has('Content-Type')).toBe(false);
    upload.flush({ imageKey: 'banners/banner-id/image-id' });
  });

  it('uses distinct requests for the current password change and an admin reset', () => {
    api.changeOwnPassword('current-password', 'new-password').subscribe();
    const own = http.expectOne({ method: 'PUT', url: '/api/v1/admin/auth/password' });
    expect(own.request.body).toEqual({
      currentPassword: 'current-password',
      newPassword: 'new-password',
    });
    own.flush(null);

    api.setUserPassword('other-admin', 'reset-password').subscribe();
    const reset = http.expectOne({
      method: 'PUT',
      url: '/api/v1/admin/users/other-admin/password',
    });
    expect(reset.request.body).toEqual({ password: 'reset-password' });
    reset.flush(null);
  });
});
