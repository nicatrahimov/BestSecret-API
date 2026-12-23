import { DOCUMENT, Injectable, inject, signal } from '@angular/core';
import { TranslocoService } from '@jsverse/transloco';
import { Language } from '../../core/catalog-query';
import { AdminNamedItem } from './admin-api';

const storageKey = 'bestsecret.admin.language';

@Injectable({ providedIn: 'root' })
export class AdminLanguage {
  private readonly document = inject(DOCUMENT);
  private readonly translations = inject(TranslocoService);
  private readonly selected = signal<Language>('az');
  readonly active = this.selected.asReadonly();

  restore() {
    let language: Language = this.selected();
    try {
      const saved = this.document.defaultView?.localStorage.getItem(storageKey);
      if (saved === 'az' || saved === 'en') language = saved;
    } catch {
      // The in-memory choice still works when storage is unavailable.
    }
    this.selected.set(language);
    this.translations.setActiveLang(language);
    return this.translations.load(language);
  }

  select(language: Language) {
    this.selected.set(language);
    this.translations.setActiveLang(language);
    try {
      this.document.defaultView?.localStorage.setItem(storageKey, language);
    } catch {
      // The current page still uses the chosen language.
    }
  }

  name(item: AdminNamedItem) {
    return this.active() === 'en' ? item.nameEn || item.nameAz : item.nameAz || item.nameEn;
  }
}
