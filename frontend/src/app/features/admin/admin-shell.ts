import {
  ChangeDetectionStrategy,
  Component,
  ViewEncapsulation,
  computed,
  effect,
  inject,
  signal,
} from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { NavigationEnd, Router, RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { TranslocoPipe, TranslocoService } from '@jsverse/transloco';
import { filter, map, startWith } from 'rxjs';
import { StorefrontSeo } from '../../core/storefront-seo';
import { homePath } from '../../core/catalog-query';
import { AdminApi } from './admin-api';
import { AdminLanguage } from './admin-language';
import { adminSections } from './admin-sections';

@Component({
  imports: [RouterLink, RouterLinkActive, RouterOutlet, TranslocoPipe],
  templateUrl: './admin-shell.html',
  styleUrl: './admin.scss',
  encapsulation: ViewEncapsulation.None,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AdminShell {
  protected readonly language = inject(AdminLanguage);
  protected readonly homePath = homePath;
  protected readonly sections = adminSections;
  protected readonly pending = signal(false);
  protected readonly failed = signal(false);
  private readonly api = inject(AdminApi);
  private readonly router = inject(Router);
  protected readonly skipHref = computed(
    () =>
      (this.router.lastSuccessfulNavigation()?.finalUrl?.toString().split('#')[0] ?? '/admin') +
      '#main',
  );
  protected readonly identity = this.api.identity;

  private readonly heading = toSignal(
    this.router.events.pipe(
      filter((event) => event instanceof NavigationEnd),
      startWith(null),
      map(
        () =>
          this.router.routerState.snapshot.root.firstChild?.firstChild?.firstChild?.data[
            'heading'
          ] ?? 'panel',
      ),
    ),
    { requireSync: true },
  );

  constructor() {
    const seo = inject(StorefrontSeo);
    const translations = inject(TranslocoService);
    const dictionary = toSignal(translations.events$);
    effect(() => {
      dictionary();
      const language = this.language.active();
      const panel = translations.translate('admin.panel', {}, language);
      const page = translations.translate('admin.' + this.heading(), {}, language);
      seo.update(language, page + ' | Best Secret', panel, undefined, false);
    });
  }

  protected async signOut() {
    if (this.pending()) return;
    this.pending.set(true);
    this.failed.set(false);
    try {
      await this.router.navigate(['/admin/login'], { replaceUrl: true, info: 'admin-sign-out' });
    } catch {
      this.failed.set(true);
    } finally {
      this.pending.set(false);
    }
  }
}
