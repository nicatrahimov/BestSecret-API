import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { Params, RouterLink } from '@angular/router';
import { TranslocoPipe } from '@jsverse/transloco';
import { catalogPath, homePath, Language, otherLanguage } from '../../../core/catalog-query';
import { localizedName, localizedPath, StoreDetails } from '../../../core/storefront-api';
import { footerContact } from './footer-contact';

@Component({
  selector: 'app-store-footer',
  imports: [RouterLink, TranslocoPipe],
  templateUrl: './store-footer.html',
  styleUrl: './store-footer.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class StoreFooter {
  readonly language = input.required<Language>();
  readonly content = input.required<StoreDetails>();
  readonly alternatePath = input.required<string>();
  readonly alternateParams = input<Params>({});
  protected readonly homePath = homePath;
  protected readonly catalogPath = catalogPath;
  protected readonly localizedName = localizedName;
  protected readonly localizedPath = localizedPath;
  protected readonly year = new Date().getFullYear();
  protected readonly alternateLanguage = computed(() => otherLanguage(this.language()));
  protected readonly categories = computed(() => this.content().categories?.slice(0, 6) ?? []);
  protected readonly contact = computed(() => {
    const settings = this.content().settings;
    return settings ? footerContact(settings, this.language()) : null;
  });
}
