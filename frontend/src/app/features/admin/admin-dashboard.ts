import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { TranslocoPipe } from '@jsverse/transloco';
import { AdminApi } from './admin-api';
import { AdminLanguage } from './admin-language';

@Component({
  imports: [TranslocoPipe],
  template: `
    <h1>{{ 'admin.dashboard' | transloco }}</h1>
    @if (dashboard.isLoading()) {
      <p role="status">{{ 'admin.loading' | transloco }}</p>
    } @else if (dashboard.error()) {
      <p class="admin-alert" role="alert">{{ 'admin.requestFailed' | transloco }}</p>
      <button class="admin-button" type="button" (click)="dashboard.reload()">
        {{ 'admin.retry' | transloco }}
      </button>
    } @else if (dashboard.value(); as data) {
      <dl class="admin-stats">
        @for (metric of metrics; track metric) {
          <div class="admin-card">
            <dt>{{ 'admin.metrics.' + metric | transloco }}</dt>
            <dd>{{ data[metric] }}</dd>
          </div>
        }
      </dl>
      <section class="admin-card" aria-labelledby="category-breakdown">
        <h2 id="category-breakdown">{{ 'admin.byCategory' | transloco }}</h2>
        <dl class="admin-breakdown">
          @for (category of data.productsPerCategory; track category.id) {
            <div>
              <dt>{{ language.name(category) }}</dt>
              <dd>{{ category.productCount }}</dd>
            </div>
          } @empty {
            <div>{{ 'admin.noCategories' | transloco }}</div>
          }
        </dl>
      </section>
    }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AdminDashboard {
  private readonly api = inject(AdminApi);
  protected readonly language = inject(AdminLanguage);
  protected readonly dashboard = rxResource({ stream: () => this.api.dashboard() });
  protected readonly metrics = [
    'products',
    'activeProducts',
    'discountedProducts',
    'featuredProducts',
    'outOfStockProducts',
    'categories',
  ] as const;
}
