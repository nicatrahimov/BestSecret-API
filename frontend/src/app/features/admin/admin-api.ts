import { HttpClient, HttpErrorResponse } from '@angular/common/http';
import { Injectable, inject, signal } from '@angular/core';
import { Router } from '@angular/router';
import { Observable, catchError, of, tap, throwError } from 'rxjs';
import {
  AdminBanner,
  AdminStoreSettings,
  AdminUser,
  AudienceDraft,
  BannerDraft,
  CategoryDraft,
  ManagedImageKind,
  StoreSettingsDraft,
} from './management-models';

const adminRoot = '/api/v1/admin';
const browserOnly = { transferCache: false } as const;

export interface AdminIdentity {
  id: string;
  username: string;
}

export interface AdminNamedItem {
  id: string;
  nameAz: string;
  nameEn: string;
}

export interface AdminDashboardData {
  products: number;
  activeProducts: number;
  discountedProducts: number;
  featuredProducts: number;
  outOfStockProducts: number;
  categories: number;
  productsPerCategory: (AdminNamedItem & { productCount: number })[];
}

export interface AdminCategory extends AdminNamedItem, CategoryDraft {
  children: AdminCategory[];
  imageKey: string | null;
}

export interface AdminAudience extends AdminNamedItem, AudienceDraft {
  code: string;
  imageKey: string | null;
}

export const productStatuses = ['all', 'active', 'inactive', 'needsAttention'] as const;
export type ProductStatus = (typeof productStatuses)[number];
export const productFlags = ['isActive', 'isFeatured', 'isBestSeller', 'isNew'] as const;
export type ProductFlag = (typeof productFlags)[number];

export interface AdminProductRow extends AdminNamedItem, Record<ProductFlag, boolean> {
  brand: string;
  imageKey: string | null;
  variantCount: number;
  price: number;
  salePrice: number | null;
  inStock: boolean;
  needsAttention: boolean;
}

interface AdminProductPage {
  items: AdminProductRow[];
  page: number;
  pageSize: number;
  totalCount: number;
}

export interface AdminProductFilters {
  q: string;
  status: ProductStatus;
  categoryId: string;
  audience: string;
  page: number;
}

export interface AdminVariantInput {
  id: string | null;
  volume: string | null;
  colorAz: string | null;
  colorEn: string | null;
  colorCode: string | null;
  colorHex: string | null;
  price: number;
  salePrice: number | null;
  inStock: boolean;
  isDefault: boolean;
}

export interface AdminProductInput extends Record<ProductFlag, boolean> {
  brand: string;
  nameAz: string;
  nameEn: string;
  slugAz: string | null;
  slugEn: string | null;
  descriptionAz: string | null;
  descriptionEn: string | null;
  sortOrder: number;
  externalRef: string | null;
  categoryIds: string[];
  audienceIds: string[];
  variants: AdminVariantInput[];
}

export interface AdminProductImage {
  id: string;
  fileKey: string;
  altAz: string | null;
  altEn: string | null;
}

export type AdminImageOrder = Pick<AdminProductImage, 'id' | 'altAz' | 'altEn'>;

export interface AdminProductDetails extends AdminProductInput {
  id: string;
  images: AdminProductImage[];
}

@Injectable({ providedIn: 'root' })
export class AdminApi {
  private readonly http = inject(HttpClient);
  private readonly router = inject(Router);
  private readonly session = signal<AdminIdentity | null>(null);
  readonly identity = this.session.asReadonly();

  login(username: string, password: string) {
    return this.http.post<AdminIdentity>(
      adminRoot + '/auth/login',
      { username, password },
      browserOnly,
    );
  }

  checkSession() {
    return this.http.get<AdminIdentity>(adminRoot + '/auth/me', browserOnly).pipe(
      catchError((error: HttpErrorResponse) => {
        this.session.set(null);
        return error.status === 401 ? of(null) : throwError(() => error);
      }),
      tap((identity) => this.session.set(identity)),
    );
  }

  logout() {
    return this.http.post<void>(adminRoot + '/auth/logout', {}, browserOnly).pipe(
      catchError((error: HttpErrorResponse) =>
        error.status === 401 ? of(undefined) : throwError(() => error),
      ),
      tap(() => this.session.set(null)),
    );
  }

  dashboard() {
    return this.get<AdminDashboardData>('/dashboard');
  }

  categories() {
    return this.get<AdminCategory[]>('/categories');
  }

  audiences() {
    return this.get<AdminAudience[]>('/audiences');
  }

  saveCategory(id: string | null, category: CategoryDraft): Observable<void | { id: string }> {
    return id
      ? this.authorized(this.http.put<void>(`${adminRoot}/categories/${id}`, category, browserOnly))
      : this.authorized(
          this.http.post<{ id: string }>(
            adminRoot + '/categories',
            {
              parentId: category.parentId,
              nameAz: category.nameAz,
              nameEn: category.nameEn,
              isActive: category.isActive,
            },
            browserOnly,
          ),
        );
  }

  reorderCategories(parentId: string | null, orderedIds: string[]) {
    return this.authorized(
      this.http.put<void>(adminRoot + '/categories/order', { parentId, orderedIds }, browserOnly),
    );
  }

  saveAudience(id: string, audience: AudienceDraft) {
    return this.authorized(
      this.http.put<void>(`${adminRoot}/audiences/${id}`, audience, browserOnly),
    );
  }

  banners() {
    return this.get<AdminBanner[]>('/banners');
  }

  saveBanner(id: string | null, banner: BannerDraft): Observable<void | { id: string }> {
    return id
      ? this.authorized(this.http.put<void>(`${adminRoot}/banners/${id}`, banner, browserOnly))
      : this.authorized(
          this.http.post<{ id: string }>(adminRoot + '/banners', banner, browserOnly),
        );
  }

  setManagedImage(kind: ManagedImageKind, id: string, file: File) {
    const body = new FormData();
    body.append('file', file);
    return this.authorized(
      this.http.post<{ imageKey: string }>(`${adminRoot}/${kind}/${id}/image`, body, browserOnly),
    );
  }

  deleteCategoryOrBanner(kind: 'categories' | 'banners', id: string) {
    return this.authorized(this.http.delete<void>(`${adminRoot}/${kind}/${id}`, browserOnly));
  }

  settings() {
    return this.get<AdminStoreSettings>('/settings');
  }

  saveSettings(settings: StoreSettingsDraft) {
    return this.authorized(this.http.put<void>(adminRoot + '/settings', settings, browserOnly));
  }

  changeOwnPassword(currentPassword: string, newPassword: string) {
    return this.authorized(
      this.http.put<void>(
        adminRoot + '/auth/password',
        { currentPassword, newPassword },
        browserOnly,
      ),
    );
  }

  users() {
    return this.get<AdminUser[]>('/users');
  }

  createUser(username: string, password: string) {
    return this.authorized(
      this.http.post<{ id: string }>(adminRoot + '/users', { username, password }, browserOnly),
    );
  }

  setUserPassword(id: string, password: string) {
    return this.authorized(
      this.http.put<void>(`${adminRoot}/users/${id}/password`, { password }, browserOnly),
    );
  }

  deleteUser(id: string) {
    return this.authorized(this.http.delete<void>(`${adminRoot}/users/${id}`, browserOnly));
  }

  products(filters: AdminProductFilters) {
    const { q, status, categoryId, audience, page } = filters;
    return this.authorized(
      this.http.get<AdminProductPage>(adminRoot + '/products', {
        ...browserOnly,
        params: {
          page,
          pageSize: 20,
          ...(q && { q }),
          ...(status !== 'all' && { status }),
          ...(categoryId && { categoryId }),
          ...(audience && { audience }),
        },
      }),
    );
  }

  setProductFlag(id: string, flag: ProductFlag, checked: boolean) {
    return this.authorized(
      this.http.patch<void>(`${adminRoot}/products/${id}/flags`, { [flag]: checked }, browserOnly),
    );
  }

  product(id: string) {
    return this.get<AdminProductDetails>(`/products/${id}`);
  }

  createProduct(product: AdminProductInput) {
    return this.authorized(
      this.http.post<{ id: string }>(adminRoot + '/products', product, browserOnly),
    );
  }

  updateProduct(id: string, product: AdminProductInput) {
    return this.authorized(
      this.http.put<void>(`${adminRoot}/products/${id}`, product, browserOnly),
    );
  }

  uploadProductImages(id: string, files: readonly File[]) {
    const data = new FormData();
    for (const file of files) data.append('files', file);
    return this.authorized(
      this.http.post<AdminProductImage[]>(`${adminRoot}/products/${id}/images`, data, browserOnly),
    );
  }

  saveProductImages(id: string, order: readonly AdminImageOrder[]) {
    return this.authorized(
      this.http.put<void>(`${adminRoot}/products/${id}/images/order`, order, browserOnly),
    );
  }

  deleteProductImage(id: string, imageId: string) {
    return this.authorized(
      this.http.delete<void>(`${adminRoot}/products/${id}/images/${imageId}`, browserOnly),
    );
  }

  deleteProduct(id: string) {
    return this.authorized(this.http.delete<void>(`${adminRoot}/products/${id}`, browserOnly));
  }

  private get<T>(path: string) {
    return this.authorized(this.http.get<T>(adminRoot + path, browserOnly));
  }

  private authorized<T>(request: Observable<T>) {
    return request.pipe(
      catchError((error: HttpErrorResponse) => {
        if (error.status === 401 && this.session()) {
          this.session.set(null);
          void this.router.navigate(['/admin/login'], {
            queryParams: { returnUrl: this.router.url, expired: '1' },
            replaceUrl: true,
          });
        }
        return throwError(() => error);
      }),
    );
  }
}
