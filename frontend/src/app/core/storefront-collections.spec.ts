import { describe, expect, it } from 'vitest';
import { Category, findCollection, localizedPath } from './storefront-api';

const child: Category = {
  id: 'child',
  slugAz: 'uz',
  slugEn: 'face',
  nameAz: 'Üz',
  nameEn: 'Face',
  imageKey: null,
  productCount: 2,
  children: [],
};
const parent: Category = {
  id: 'parent',
  slugAz: 'makiyaj',
  slugEn: 'makeup',
  nameAz: 'Makiyaj',
  nameEn: 'Makeup',
  imageKey: null,
  productCount: 3,
  children: [child],
};

describe('localized collection routes', () => {
  it('retains the same child category in both languages', () => {
    expect(findCollection({ kind: 'category', slug: 'uz' }, [parent], null)).toEqual({
      status: 'ready',
      collection: { kind: 'category', item: child, parent },
    });
    expect(localizedPath('category', child, 'en')).toBe('/en/category/face');
  });

  it('distinguishes unavailable data from missing collections', () => {
    expect(findCollection({ kind: 'category', slug: 'gone' }, [parent], null)).toEqual({
      status: 'missing',
    });
    expect(findCollection({ kind: 'category', slug: 'gone' }, null, null)).toEqual({
      status: 'unavailable',
    });
  });
});
