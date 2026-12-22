import { ChangeDetectionStrategy, Component, effect, inject, input } from '@angular/core';
import { RouterLink } from '@angular/router';
import { TranslocoPipe, TranslocoService } from '@jsverse/transloco';
import { homePath, Language } from '../../../core/catalog-query';
import { StorefrontSeo } from '../../../core/storefront-seo';

@Component({
  selector: 'app-not-found',
  imports: [RouterLink, TranslocoPipe],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <main id="main" class="container missing-page" tabindex="-1">
      <p>{{ unavailable() ? '503' : '404' }}</p>
      <h1>{{ (unavailable() ? 'missing.unavailable' : 'missing.title') | transloco }}</h1>
      <a class="button button--light" [routerLink]="homePath(language())">{{
        'nav.home' | transloco
      }}</a>
    </main>
  `,
})
export class NotFound {
  readonly language = input.required<Language>();
  readonly unavailable = input(false);
  protected readonly homePath = homePath;
  private readonly seo = inject(StorefrontSeo);
  private readonly transloco = inject(TranslocoService);

  constructor() {
    effect(() => {
      const title = this.transloco.translate(
        this.unavailable() ? 'missing.unavailable' : 'missing.title',
        {},
        this.language(),
      );
      this.seo.update(this.language(), title + ' | Best Secret', title, undefined, false);
    });
  }
}
