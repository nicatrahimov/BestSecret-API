import { Component } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { provideTransloco } from '@jsverse/transloco';
import { beforeEach, describe, expect, it } from 'vitest';
import { Category, StoreDetails } from '../../../core/storefront-api';
import { TranslationLoader } from '../../../core/translation-loader';
import { CategoryDrawer } from './category-drawer';

@Component({ template: '' })
class EmptyPage {}

const category = (slug: string, children: Category[] = []): Category => ({
  id: slug,
  nameAz: slug + ' az',
  nameEn: slug + ' en',
  slugAz: slug + '-az',
  slugEn: slug,
  imageKey: null,
  productCount: 1,
  children,
});

const store = (categories: Category[] | null): StoreDetails => ({
  settings: null,
  categories,
  audiences: [],
});

const makeup = category('makeup', [category('lips'), category('face')]);

describe('category drawer', () => {
  let fixture: ComponentFixture<CategoryDrawer>;
  const page = () => fixture.nativeElement as HTMLElement;
  const link = (path: string) => page().querySelector<HTMLAnchorElement>(`a[href="${path}"]`);
  const toggle = () => page().querySelector<HTMLButtonElement>('button[aria-expanded]');

  beforeEach(async () => {
    // jsdom has no modal dialogs.
    HTMLDialogElement.prototype.showModal = function () {
      this.open = true;
    };
    HTMLDialogElement.prototype.close = function () {
      this.open = false;
      this.dispatchEvent(new Event('close'));
    };
    TestBed.configureTestingModule({
      providers: [
        provideRouter([{ path: '**', component: EmptyPage }]),
        provideTransloco({
          config: { availableLangs: ['az', 'en'], defaultLang: 'az' },
          loader: TranslationLoader,
        }),
      ],
    });
    fixture = TestBed.createComponent(CategoryDrawer);
    fixture.componentRef.setInput('language', 'az');
    fixture.componentRef.setInput('content', store([category('perfumes'), makeup]));
    fixture.componentRef.setInput('open', true);
    await fixture.whenStable();
  });

  it('links to the home page, the full catalog and every category in the shop language', async () => {
    const paths = () => [...page().querySelectorAll('a')].map((item) => item.getAttribute('href'));
    expect(paths()).toEqual([
      '/',
      '/mehsullar',
      '/kateqoriya/perfumes-az',
      '/kateqoriya/makeup-az',
      '/kateqoriya/lips-az',
      '/kateqoriya/face-az',
    ]);
    fixture.componentRef.setInput('language', 'en');
    await fixture.whenStable();
    expect(paths().slice(0, 3)).toEqual(['/en', '/en/products', '/en/category/perfumes']);
  });

  it('keeps subcategories folded until the buyer opens them', async () => {
    const children = () => link('/kateqoriya/lips-az')!.closest('ul')!;
    expect(children().hidden).toBe(true);
    toggle()!.click();
    await fixture.whenStable();
    expect(children().hidden).toBe(false);
    expect(toggle()!.getAttribute('aria-expanded')).toBe('true');
    toggle()!.click();
    await fixture.whenStable();
    expect(children().hidden).toBe(true);
  });

  it('marks the current subcategory and unfolds its group', async () => {
    fixture.componentRef.setInput('currentCategory', 'lips');
    await fixture.whenStable();
    expect(page().querySelectorAll('[aria-current]')).toHaveLength(1);
    expect(link('/kateqoriya/lips-az')!.getAttribute('aria-current')).toBe('true');
    expect(toggle()!.getAttribute('aria-expanded')).toBe('true');
  });

  it('marks the catalog only while no category is chosen', async () => {
    await TestBed.inject(Router).navigateByUrl('/mehsullar');
    await fixture.whenStable();
    expect(link('/mehsullar')!.getAttribute('aria-current')).toBe('page');
    fixture.componentRef.setInput('currentCategory', 'perfumes');
    await fixture.whenStable();
    expect(link('/mehsullar')!.hasAttribute('aria-current')).toBe(false);
  });

  it('closes when a category is chosen, even the one already on screen', async () => {
    for (let visit = 0; visit < 2; visit++) {
      fixture.componentInstance.open.set(true);
      await fixture.whenStable();
      expect(page().querySelector('dialog')!.open).toBe(true);
      link('/kateqoriya/perfumes-az')!.click();
      await fixture.whenStable();
      expect(TestBed.inject(Router).url).toBe('/kateqoriya/perfumes-az');
      expect(page().querySelector('dialog')!.open).toBe(false);
    }
  });

  it('closes on a backdrop click but not on a click inside', async () => {
    const dialog = page().querySelector('dialog')!;
    page().querySelector<HTMLElement>('h2')!.click();
    await fixture.whenStable();
    expect(dialog.open).toBe(true);
    dialog.click();
    await fixture.whenStable();
    expect(dialog.open).toBe(false);
    expect(fixture.componentInstance.open()).toBe(false);
  });

  it('keeps home and catalog reachable when categories fail to load', async () => {
    fixture.componentRef.setInput('content', store(null));
    await fixture.whenStable();
    expect(link('/mehsullar')).not.toBeNull();
    expect(page().textContent).toContain('Kateqoriyaları yükləmək mümkün olmadı.');
  });
});
