import { Category, imagePath } from '../../../core/storefront-api';

const ARTWORK = [
  'perfumes',
  'makeup',
  'skincare',
  'hair-care',
  'gift-sets',
  'cosmetics',
  'body-care',
  'accessories',
];

export const categoryArt = (slug: string) =>
  '/atelier/' + (ARTWORK.includes(slug) ? slug : 'light') + '.webp';

export const categoryThumbnail = (category: Category) =>
  category.imageKey ? imagePath(category.imageKey, 400) : categoryArt(category.slugEn);
