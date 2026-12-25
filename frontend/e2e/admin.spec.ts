import { randomUUID } from 'node:crypto';
import { resolve } from 'node:path';
import { expect, test } from '@playwright/test';

test('an admin can publish a bilingual product with a photo visible to shoppers', async ({
  page,
  browser,
  baseURL,
}) => {
  const username = process.env.E2E_ADMIN_USERNAME;
  const password = process.env.E2E_ADMIN_PASSWORD;
  if (!username || !password) {
    throw new Error(
      'Set E2E_ADMIN_USERNAME and E2E_ADMIN_PASSWORD for the disposable Compose stack.',
    );
  }

  await page.goto('/admin/products/new');
  await page.getByLabel('İstifadəçi adı', { exact: true }).fill(username);
  await page.getByLabel('Şifrə', { exact: true }).fill(password);
  await page.getByRole('button', { name: 'Daxil ol', exact: true }).click();
  await expect(page).toHaveURL(/\/admin\/products\/new$/);
  await expect(page.getByRole('heading', { name: 'Məhsul əlavə et' })).toBeVisible();

  const suffix = randomUUID().slice(0, 8);
  const az = { name: `Ətir sınağı ${suffix}`, description: 'Azərbaycan dilində ətir təsviri.' };
  const en = { name: `Perfume test ${suffix}`, description: 'Perfume description in English.' };
  await page.getByLabel('Brend', { exact: true }).fill('Best Secret');
  await page.getByLabel('Ad (AZ)', { exact: true }).fill(az.name);
  await page.getByLabel('Ad (EN)', { exact: true }).fill(en.name);
  await page.getByLabel('Təsvir (AZ)', { exact: true }).fill(az.description);
  await page.getByLabel('Təsvir (EN)', { exact: true }).fill(en.description);
  await page.getByRole('checkbox', { name: 'Ətirlər', exact: true }).check();
  await page.getByRole('checkbox', { name: 'Kişilər', exact: true }).check();
  await page.getByRole('checkbox', { name: 'Aktiv', exact: true }).check();
  const variant = page.getByRole('group', { name: 'Variant 1', exact: true });
  await variant.getByLabel('Həcm', { exact: true }).fill('50 ml');
  await variant.getByLabel('Qiymət (AZN)', { exact: true }).fill('25.50');
  await variant.getByRole('checkbox', { name: 'Stokda var' }).check();

  const [created] = await Promise.all([
    page.waitForResponse(
      (response) =>
        new URL(response.url()).pathname === '/api/v1/admin/products' &&
        response.request().method() === 'POST',
    ),
    page.getByRole('button', { name: 'Məhsulu saxla' }).click(),
  ]);
  expect(created.status()).toBe(201);
  const { id } = await created.json();
  const productApi = `/api/v1/admin/products/${id}`;

  await expect(page).toHaveURL(`${baseURL}/admin/products/${id}#product-images`);
  await page
    .locator('input[type="file"]')
    .setInputFiles(resolve('public/images/poc-fragrance.webp'));
  const [upload] = await Promise.all([
    page.waitForResponse(
      (response) =>
        new URL(response.url()).pathname === `${productApi}/images` &&
        response.request().method() === 'POST',
    ),
    page.getByRole('button', { name: '1 şəkil yüklə', exact: true }).click(),
  ]);
  expect(upload.status()).toBe(200);
  const [{ fileKey }] = await upload.json();
  expect(fileKey).toBeTruthy();
  await expect(page.getByText('Şəkillər yükləndi.', { exact: true })).toBeVisible();

  const shop = await browser.newPage({ baseURL, ignoreHTTPSErrors: true });
  try {
    for (const { locale, catalog, detail, name, description } of [
      { locale: 'az', catalog: '/mehsullar', detail: '/mehsul/', ...az },
      { locale: 'en', catalog: '/en/products', detail: '/en/product/', ...en },
    ]) {
      await shop.goto(`${catalog}?q=${suffix}`);
      const card = shop.locator('.product-card .product-link').filter({ hasText: name });
      await expect(card).toBeVisible();
      const path = await card.getAttribute('href');
      expect(path).toMatch(new RegExp(`^${detail}`));
      const response = await shop.request.get(path!);
      expect(response.status()).toBe(200);
      expect(await response.text()).toContain(name);

      await card.click();
      await expect(shop.locator('html')).toHaveAttribute('lang', locale);
      await expect(shop.getByRole('heading', { level: 1, name })).toBeVisible();
      await expect(shop.getByText(description, { exact: true })).toBeVisible();
      const photo = shop.locator(`main img[src*="${fileKey}"]`).first();
      await expect(photo).toBeVisible();
      await expect
        .poll(() => photo.evaluate((image: HTMLImageElement) => image.naturalWidth))
        .toBeGreaterThan(0);

      const shareImageUrl = `${baseURL}/images/${fileKey}-800.webp`;
      await expect(shop.locator('head meta[property="og:image"]')).toHaveAttribute(
        'content',
        shareImageUrl,
      );
      const shareImage = await shop.request.get(shareImageUrl);
      expect(shareImage.status()).toBe(200);
      expect(shareImage.headers()['content-type']).toMatch(/^image\/webp\b/);
      expect(shareImage.headers()['cache-control']).toContain('immutable');
    }
  } finally {
    await shop.close();
  }
});
