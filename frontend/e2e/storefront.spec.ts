import { expect, test } from '@playwright/test';

test.describe('homepage images and social previews', () => {
  test.use({ javaScriptEnabled: false });

  for (const [locale, path] of [
    ['az', '/'],
    ['en', '/en'],
  ] as const) {
    test(`${locale} homepage serves brand and storefront images and its Open Graph image`, async ({
      page,
      baseURL,
    }) => {
      await page.goto(path);
      await expect(page.locator('html')).toHaveAttribute('lang', locale);

      const shareImageUrl = `${baseURL}/atelier/amber.webp`;
      await expect(page.locator('head meta[property="og:image"]')).toHaveAttribute(
        'content',
        shareImageUrl,
      );
      const shareImage = await page.request.get(shareImageUrl);
      expect(shareImage.status()).toBe(200);
      expect(shareImage.headers()['content-type']).toMatch(/^image\/webp\b/);

      const logo = await page.request.get('/atelier/best-secret.jpeg');
      expect(logo.headers()['content-type']).toMatch(/^image\/jpeg/);
      for (const image of [
        '/atelier/amber.webp',
        '/images/poc-men.webp',
        '/images/poc-women.webp',
        '/images/poc-kids.webp',
      ]) {
        const photo = page.locator(`main img[src="${image}"]`);
        await expect(photo).toBeVisible();
        await expect
          .poll(() => photo.evaluate((element: HTMLImageElement) => element.naturalWidth))
          .toBeGreaterThan(0);
      }

      expect((await page.request.get('/images/poc-missing.webp')).status()).toBe(404);
    });
  }
});

test('the AZ and EN catalogs find a foundation by shade and keep the product on language switch', async ({
  page,
}) => {
  await page.goto('/mehsullar');
  await expect(page.locator('html')).toHaveAttribute('lang', 'az');
  await page.getByRole('searchbox', { name: 'Məhsul axtar' }).fill('03');
  await expect(page).toHaveURL(/\?q=03$/);
  const cards = page.locator('a.product-card');
  const azFoundation = cards.filter({ hasText: 'Maye tonal krem' });
  await expect(azFoundation).toBeVisible();
  await expect(cards.filter({ hasText: 'Sidr ətri' })).toHaveCount(0);
  await azFoundation.click();
  await expect(page).toHaveURL(/\/mehsul\/maye-tonal-krem$/);
  await expect(page.getByRole('heading', { level: 1 })).toHaveText('Maye tonal krem');

  await page.getByRole('link', { name: 'English', exact: true }).click();
  await expect(page).toHaveURL(/\/en\/product\/liquid-foundation$/);
  await expect(page.locator('html')).toHaveAttribute('lang', 'en');
  await expect(page.getByRole('heading', { level: 1 })).toHaveText('Liquid Foundation');

  await page.goto('/en/products');
  await page.getByRole('searchbox', { name: 'Search products' }).fill('03');
  await expect(page).toHaveURL(/\?q=03$/);
  await expect(cards.filter({ hasText: 'Liquid Foundation' })).toBeVisible();
  await expect(cards.filter({ hasText: 'Cedar Perfume' })).toHaveCount(0);
});

test('checkout revalidates both variants and opens WhatsApp with the AZ order', async ({
  page,
  context,
  baseURL,
}) => {
  // Capture the popup navigation before it reaches WhatsApp.
  await context.route('https://wa.me/**', (route) => route.fulfill({ body: 'WhatsApp handoff' }));
  await page.goto('/mehsul/sidr-etri');
  const cart = page.getByRole('dialog', { name: 'Səbət' });
  const add = page.getByRole('button', { name: 'Səbətə əlavə et' });
  await page.getByRole('button', { name: 'Sayı artır' }).click();
  await add.click();
  await expect(cart.getByText('160 AZN', { exact: true }).first()).toBeVisible();
  await page.keyboard.press('Escape');
  await expect(cart).toBeHidden();

  await page.getByRole('radio', { name: '60 ml' }).check();
  await add.click();
  await expect(cart.getByText('220 AZN', { exact: true })).toBeVisible();

  const [quoteResponse, popup] = await Promise.all([
    page.waitForResponse(
      (response) =>
        new URL(response.url()).pathname === '/api/v1/cart/validate' &&
        response.request().method() === 'POST',
    ),
    page.waitForEvent('popup'),
    cart.getByRole('button', { name: 'WhatsApp ilə sifariş et', exact: true }).click(),
  ]);
  expect(quoteResponse.status()).toBe(200);
  expect(await quoteResponse.json()).toMatchObject({
    lines: [
      { volume: '100 ml', quantity: 2, price: 100, salePrice: 80, status: 'ok', lineTotal: 160 },
      { volume: '60 ml', quantity: 1, price: 60, status: 'ok', lineTotal: 60 },
    ],
    subtotal: 260,
    savings: 40,
    total: 220,
  });
  await popup.waitForURL('https://wa.me/994703408434?text=*');
  const message = new URL(popup.url()).searchParams.get('text');
  expect(message).toBe(
    [
      'Salam, Best Secret! Aşağıdakı məhsulları sifariş etmək istəyirəm:',
      '',
      '1. Best Secret Sidr ətri',
      '   - Həcm: 100 ml',
      '   - Say: 2',
      '   - Qiymət: 80 AZN (əvvəlki qiymət: 100 AZN, −20%)',
      '   - Ara cəm: 160 AZN',
      `   ${baseURL}/mehsul/sidr-etri`,
      '',
      '2. Best Secret Sidr ətri',
      '   - Həcm: 60 ml',
      '   - Say: 1',
      '   - Qiymət: 60 AZN',
      '   - Ara cəm: 60 AZN',
      `   ${baseURL}/mehsul/sidr-etri`,
      '',
      'Ümumi ara cəm: 260 AZN',
      'Ümumi qənaət: 40 AZN',
      'Cəmi: 220 AZN',
      '',
      'Zəhmət olmasa, məhsulların mövcudluğunu təsdiqləyin.',
    ].join('\n'),
  );
});

test.describe('mobile storefront', () => {
  test.use({ viewport: { width: 360, height: 800 }, isMobile: true, hasTouch: true });

  test('the mobile menu, catalog and cart fit and work with touch', async ({ page }) => {
    await page.goto('/en');
    await page.getByRole('button', { name: 'Menu', exact: true }).tap();
    await page
      .getByRole('navigation', { name: 'Menu', exact: true })
      .getByRole('link', { name: 'Catalog', exact: true })
      .tap();
    await expect(page).toHaveURL(/\/en\/products$/);
    await page.locator('a.product-card').filter({ hasText: 'Cedar Perfume' }).tap();
    await page.getByRole('button', { name: 'Add to cart', exact: true }).tap();
    const cart = page.getByRole('dialog', { name: 'Your cart' });
    await expect(
      cart.getByRole('button', { name: 'Order via WhatsApp', exact: true }),
    ).toBeEnabled();
    await expect.poll(() => page.evaluate(() => document.documentElement.scrollWidth)).toBe(360);
  });
});

for (const width of [390, 1366]) {
  test('homepage navigation, search and cart at ' + width + 'px', async ({ page }) => {
    await page.setViewportSize({ width, height: 850 });
    await page.goto('/');
    await expect(page.locator('h1')).toContainText('Sizin ətriniz,');
    await page.getByRole('button', { name: 'Növbəti şəkil' }).click();
    await expect(page.locator('.portrait img')).toHaveAttribute('src', '/atelier/pink.webp');
    await page.locator('.tile').first().click();
    await expect(page).toHaveURL(/kat=/);
    await page.locator('.language-link').click();
    await expect(page).toHaveURL(/en\?cat=/);
    await page.locator('.tile[aria-pressed=true]').click();
    await expect(page).toHaveURL(/\/en$/);
    await page.getByRole('searchbox').fill('Cedar');
    await page.getByRole('searchbox').press('Enter');
    await expect(page.locator('.product-card')).toHaveCount(1);
    await expect(page.locator('.product-card')).toContainText('Cedar Perfume');
    await page.locator('.header-cart').click();
    await expect(page.getByRole('dialog')).toBeVisible();
    await page.keyboard.press('Escape');
    await expect(page.getByRole('dialog')).toBeHidden();
    expect(await page.evaluate(() => document.documentElement.scrollWidth)).toBe(width);
  });
}

for (const width of [360, 1280]) {
  test('collection browsing and bilingual cart at ' + width + 'px', async ({ page }) => {
    await page.setViewportSize({ width, height: 800 });
    async function checkWidth() {
      expect(await page.evaluate(() => document.documentElement.scrollWidth)).toBe(width);
    }
    await page.goto('/kisiler');
    await expect(page.locator('h1')).toHaveText('Kişilər');
    await checkWidth();
    await page.locator('.language-link').click();
    await expect(page.locator('html')).toHaveAttribute('lang', 'en');
    await page.locator('.category-choice').filter({ hasText: 'Perfumes' }).click();
    await expect(page).toHaveURL(/cat=perfumes/);
    await page.locator('a.product-card').filter({ hasText: 'Cedar Perfume' }).click();
    await expect(page.locator('h1')).toHaveText('Cedar Perfume');
    await checkWidth();
    await page.locator('.related-categories a').first().click();
    await expect(page.locator('h1')).toHaveText('Perfumes');
    await page.locator('.language-link').click();
    await expect(page.locator('h1')).toHaveText('Ətirlər');
    await checkWidth();
    await page.getByRole('searchbox').fill('Sidr');
    await page.getByRole('searchbox').press('Enter');
    await page.locator('a.product-card').filter({ hasText: 'Sidr ətri' }).click();
    await page.getByRole('radio', { name: '60 ml' }).check();
    await page.getByRole('button', { name: 'Səbətə əlavə et' }).click();
    const cart = page.getByRole('dialog');
    await expect(cart.locator('.total dd')).toHaveText('60 AZN');
    await cart.getByRole('button', { name: 'Sayı artır' }).click();
    await expect(cart.locator('.total dd')).toHaveText('120 AZN');
    await page.keyboard.press('Escape');
    await page.locator('.language-link').click();
    await expect(page.locator('html')).toHaveAttribute('lang', 'en');
    await page.locator('.header-cart').click();
    await expect(cart.locator('.line-name')).toHaveText('Cedar Perfume');
    await expect(cart.locator('.quantity-control span')).toHaveText('2');
    await checkWidth();
  });
}
