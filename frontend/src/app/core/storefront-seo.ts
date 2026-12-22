import {
  DOCUMENT,
  Injectable,
  InjectionToken,
  TransferState,
  inject,
  makeStateKey,
} from '@angular/core';
import { Meta, Title } from '@angular/platform-browser';
import { Language, homePath } from './catalog-query';

export const SITE_ORIGIN_STATE = makeStateKey<string>('public-site-origin');
export const SITE_ORIGIN = new InjectionToken<string>('Public site origin', {
  factory: () => inject(TransferState).get(SITE_ORIGIN_STATE, 'https://bestsecret.az'),
});

@Injectable({ providedIn: 'root' })
export class StorefrontSeo {
  private readonly document = inject(DOCUMENT);
  private readonly title = inject(Title);
  private readonly meta = inject(Meta);
  private readonly origin = inject(SITE_ORIGIN);

  update(
    language: Language,
    title: string,
    description: string,
    paths?: Record<Language, string>,
    index = true,
    details?: { image?: string; product?: Record<string, unknown> },
  ) {
    this.document.documentElement.lang = language;
    this.title.setTitle(title);
    this.meta.updateTag({ name: 'description', content: description });
    this.meta.updateTag({ property: 'og:title', content: title });
    this.meta.updateTag({ property: 'og:description', content: description });
    const type = details?.product ? 'product' : 'website';
    this.meta.updateTag({ property: 'og:type', content: type });
    this.meta.updateTag({ property: 'og:locale', content: language === 'en' ? 'en_US' : 'az_AZ' });

    for (const link of this.document.head.querySelectorAll('[data-storefront-seo]')) {
      this.document.head.removeChild(link);
    }
    if (index) this.meta.removeTag('name="robots"');
    else this.meta.updateTag({ name: 'robots', content: 'noindex, follow' });

    if (paths) {
      const canonical = this.origin + paths[language];
      this.meta.updateTag({ property: 'og:url', content: canonical });
      const image = details?.image ?? (details?.product ? undefined : '/images/poc-fragrance.webp');
      if (image) this.meta.updateTag({ property: 'og:image', content: this.origin + image });
      else this.meta.removeTag('property="og:image"');
      this.link('canonical', canonical);
      this.link('alternate', this.origin + paths.az, 'az');
      this.link('alternate', this.origin + paths.en, 'en');
      this.link('alternate', this.origin + paths.az, 'x-default');
      if (details?.product) {
        const data = this.document.createElement('script');
        data.type = 'application/ld+json';
        data.setAttribute('data-storefront-seo', '');
        data.textContent = JSON.stringify({ ...details.product, url: canonical }).replace(
          /</g,
          '\\u003c',
        );
        this.document.head.appendChild(data);
      }
    } else {
      this.meta.removeTag('property="og:url"');
      this.meta.removeTag('property="og:image"');
    }
  }

  absolutePath(path: string) {
    return this.origin + path;
  }

  private link(rel: string, href: string, hreflang?: string) {
    const link = this.document.createElement('link');
    link.rel = rel;
    link.href = href;
    link.setAttribute('data-storefront-seo', '');
    if (hreflang) link.hreflang = hreflang;
    this.document.head.appendChild(link);
  }
}

export const homeAlternates = { az: homePath('az'), en: homePath('en') };
