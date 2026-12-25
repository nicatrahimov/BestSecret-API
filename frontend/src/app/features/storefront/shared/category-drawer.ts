import {
  ChangeDetectionStrategy,
  Component,
  computed,
  inject,
  input,
  linkedSignal,
  model,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import {
  IsActiveMatchOptions,
  NavigationSkipped,
  NavigationStart,
  Router,
  RouterLink,
  RouterLinkActive,
} from '@angular/router';
import { TranslocoPipe } from '@jsverse/transloco';
import { filter } from 'rxjs';
import { catalogPath, homePath, Language } from '../../../core/catalog-query';
import { localizedName, localizedPath, StoreDetails } from '../../../core/storefront-api';
import { categoryThumbnail } from './category-art';
import { ModalDrawer } from './modal-drawer';

@Component({
  selector: 'app-category-drawer',
  imports: [RouterLink, RouterLinkActive, TranslocoPipe, ModalDrawer],
  templateUrl: './category-drawer.html',
  styleUrls: ['./drawer.scss', './category-drawer.scss'],
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class CategoryDrawer {
  readonly open = model(false);
  readonly language = input.required<Language>();
  readonly content = input.required<StoreDetails>();
  readonly currentCategory = input<string>();
  protected readonly localizedName = localizedName;
  protected readonly localizedPath = localizedPath;
  protected readonly categoryThumbnail = categoryThumbnail;
  protected readonly exactPage: IsActiveMatchOptions = {
    paths: 'exact',
    queryParams: 'ignored',
    fragment: 'ignored',
    matrixParams: 'ignored',
  };
  protected readonly pages = computed(() => [
    { path: homePath(this.language()), label: 'nav.home' },
    { path: catalogPath(this.language()), label: 'catalog.heading' },
  ]);
  protected readonly expandedGroup = linkedSignal(() => {
    const current = this.currentCategory();
    return this.content().categories?.find((group) =>
      [group, ...group.children].some((item) => item.id === current),
    )?.id;
  });

  constructor() {
    inject(Router)
      .events.pipe(
        // A link to the page already on screen is skipped instead of started.
        filter((event) => event instanceof NavigationStart || event instanceof NavigationSkipped),
        takeUntilDestroyed(),
      )
      .subscribe(() => this.open.set(false));
  }

  protected toggle(group: string) {
    this.expandedGroup.update((expanded) => (expanded === group ? undefined : group));
  }
}
