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
  const azSearch = page.getByRole('combobox', { name: 'Məhsul axtar' });
  await azSearch.fill('03');
  await expect(page.getByRole('option', { name: 'Maye tonal krem' })).toBeVisible();
  await expect(page.locator('.suggestion')).toHaveCount(1);
  await expect(page).toHaveURL(/\/mehsullar$/);
  await azSearch.press('Enter');
  await expect(page).toHaveURL(/\?q=03$/);
  const cards = page.locator('.product-card .product-link');
  const azFoundation = cards.filter({ hasText: 'Maye tonal krem' });
  await expect(azFoundation).toBeVisible();
  await expect(cards.filter({ hasText: 'Sidr ətri' })).toHaveCount(0);
  await azFoundation.click();
  await expect(page).toHaveURL(/\/mehsul\/maye-tonal-krem$/);
  await expect(page.getByRole('heading', { level: 1 })).toHaveText('Maye tonal krem');

  await page.getByRole('banner').getByRole('link', { name: 'English', exact: true }).click();
  await expect(page).toHaveURL(/\/en\/product\/liquid-foundation$/);
  await expect(page.locator('html')).toHaveAttribute('lang', 'en');
  await expect(page.getByRole('heading', { level: 1 })).toHaveText('Liquid Foundation');

  await page.goto('/en/products');
  const enSearch = page.getByRole('combobox', { name: 'Search products' });
  await enSearch.fill('03');
  await enSearch.press('Enter');
  await expect(page).toHaveURL(/\?q=03$/);
  await expect(cards.filter({ hasText: 'Liquid Foundation' })).toBeVisible();
  await expect(cards.filter({ hasText: 'Cedar Perfume' })).toHaveCount(0);
});

test('search suggestions close with Escape and open a product from the keyboard', async ({
  page,
}) => {
  await page.goto('/en/products');
  const search = page.getByRole('combobox', { name: 'Search products' });
  const suggestion = page.getByRole('option', { name: 'Cedar Perfume' });
  await search.fill('Cedar');
  await expect(suggestion).toBeVisible();
  await search.press('Escape');
  await expect(suggestion).toBeHidden();
  await expect(search).toHaveValue('Cedar');

  await search.press('ArrowDown');
  await expect(suggestion).toBeVisible();
  await search.press('ArrowDown');
  await expect(suggestion).toHaveAttribute('aria-selected', 'true');
  await search.press('Enter');
  await expect(page).toHaveURL(/\/en\/product\/cedar-perfume$/);
});

test('product cards add to the cart or ask for a shade', async ({ page }) => {
  await page.goto('/mehsullar');
  const perfume = page.locator('.product-card').filter({ hasText: 'Sidr ətri' });
  await expect(perfume.locator('.discount')).toHaveText('−20%');
  await expect(perfume.locator('.options')).toHaveText('100 ml · 2 həcm');
  await expect(perfume.locator('.price strong')).toHaveText('80 AZN');
  await expect(perfume.locator('.price del')).toHaveText('100 AZN');
  await perfume.hover();
  await perfume.getByRole('button', { name: 'Səbətə əlavə et: Sidr ətri' }).click();
  await expect(page.getByRole('dialog', { name: 'Səbət' }).locator('.total dd')).toHaveText(
    '80 AZN',
  );
  await page.keyboard.press('Escape');

  const foundation = page.locator('.product-card').filter({ hasText: 'Maye tonal krem' });
  await expect(foundation.locator('.options')).toHaveText('2 rəng çaları');
  await foundation.hover();
  await foundation.getByRole('link', { name: 'Rəng seç: Maye tonal krem' }).click();
  await expect(page).toHaveURL(/\/mehsul\/maye-tonal-krem$/);
});

test('a product card explains when the cart is full', async ({ page }) => {
  await page.addInitScript(() => {
    const lines = Array.from({ length: 100 }, (_, index) => ({
      variantId: '00000000-0000-4000-8000-' + String(index).padStart(12, '0'),
      quantity: 1,
    }));
    localStorage.setItem('bestsecret.cart.v1', JSON.stringify(lines));
  });
  await page.goto('/en/products');
  const card = page.locator('.product-card').filter({ hasText: 'Cedar Perfume' });
  await card.hover();
  await card.getByRole('button', { name: 'Add to cart: Cedar Perfume' }).click();
  await expect(card.getByRole('alert')).toHaveText(
    'Your cart can hold up to 100 different variants.',
  );
});

test('a product page shows trust lines and opens a related product at the top', async ({
  page,
}) => {
  await page.setViewportSize({ width: 1280, height: 600 });
  await page.goto('/mehsul/sidr-etri');
  await expect(page.locator('.trust strong')).toHaveText([
    'WhatsApp ilə sifariş',
    'Əvvəlcə təsdiq',
    'Fərdi məsləhət',
  ]);
  const related = page.getByRole('region', { name: 'Oxşar məhsullar' });
  // Other tests may add perfumes, so check the known products only.
  const relatedLink = (name: string) => related.locator('.product-link').filter({ hasText: name });
  await expect(relatedLink('Qızılgül ətri')).toBeVisible();
  await expect(relatedLink('Sidr ətri')).toHaveCount(0);
  await expect(relatedLink('Yasəmən ətri')).toHaveCount(0);
  await expect(related.getByRole('link', { name: 'Hamısına bax: Ətirlər' })).toHaveAttribute(
    'href',
    /^\/kateqoriya\/.+/,
  );
  await relatedLink('Qızılgül ətri').click();
  await expect(page).toHaveURL(/\/mehsul\/qizilgul-etri$/);
  await expect(page.locator('h1')).toHaveText('Qızılgül ətri');
  await expect(relatedLink('Sidr ətri')).toBeVisible();
  await expect(relatedLink('Qızılgül ətri')).toHaveCount(0);
  await expect.poll(() => page.evaluate(() => window.scrollY)).toBe(0);
});

test('going back returns to the same place in a filtered catalog', async ({ page }) => {
  await page.setViewportSize({ width: 1280, height: 500 });
  const scrollY = () => page.evaluate(() => Math.round(window.scrollY));
  await page.goto('/mehsullar');
  await page.getByLabel('Sıralama').selectOption({ label: 'Ada görə' });
  await expect(page).toHaveURL(/sirala=name/);
  const card = page.locator('.product-link').filter({ hasText: 'Sidr ətri' });
  // Centred, so that the click does not scroll the page any further.
  await card.evaluate((link) => link.scrollIntoView({ block: 'center', behavior: 'instant' }));
  const position = await scrollY();
  expect(position).toBeGreaterThan(100);

  await card.click();
  await expect(page.locator('h1')).toHaveText('Sidr ətri');
  await expect.poll(scrollY).toBe(0);
  await page.evaluate(() => window.scrollTo({ top: 200, behavior: 'instant' }));
  await page.goBack();
  await expect(page.locator('h1')).toHaveText('Bütün məhsullar');
  await expect.poll(scrollY).toBe(position);
  await page.goForward();
  await expect(page.locator('h1')).toHaveText('Sidr ətri');
  await expect.poll(scrollY).toBe(200);
});

test('a product still opens when related products and store details fail', async ({ page }) => {
  await page.goto('/en/products');
  await page.route(/\/api\/v1\/(products\?|settings|categories|audiences)/, (route) =>
    route.abort(),
  );
  await page.locator('.product-link').filter({ hasText: 'Cedar Perfume' }).click();
  await expect(page.locator('h1')).toHaveText('Cedar Perfume');
  await expect(page.locator('.related')).toHaveCount(0);
  const footer = page.getByRole('contentinfo');
  await expect(footer.getByRole('link', { name: 'All products' })).toBeVisible();
  await expect(footer.getByRole('heading')).toHaveText(['Shop']);
});

test('the footer shows only the contact details the shop has entered', async ({ page }) => {
  const footer = page.getByRole('contentinfo');
  await page.goto('/mehsullar');
  await expect(footer.getByRole('link', { name: 'WhatsApp-da yazın' })).toHaveAttribute(
    'href',
    'https://wa.me/994703408434',
  );
  await expect(footer.getByRole('link', { name: 'Ətirlər' })).toHaveAttribute(
    'href',
    /^\/kateqoriya\/.+/,
  );
  await expect(footer.getByRole('link', { name: 'Instagram' })).toHaveCount(0);

  await page.route('**/api/v1/settings', (route) =>
    route.fulfill({
      json: {
        whatsappNumber: '994703408434',
        phoneDisplay: null,
        email: 'shop@example.com',
        addressAz: 'Bakı, Nizami küçəsi 1',
        addressEn: null,
        instagramUrl: 'https://instagram.com/shop',
        facebookUrl: null,
        tiktokUrl: null,
        currencyCode: 'AZN',
      },
    }),
  );
  await page.locator('.product-link').filter({ hasText: 'Sidr ətri' }).click();
  await expect(footer.locator('.contact li')).toHaveText([
    'WhatsApp-da yazın',
    'shop@example.com',
    'Bakı, Nizami küçəsi 1',
  ]);
  await expect(footer.getByRole('link', { name: 'Instagram' })).toBeVisible();
  await expect(footer.getByRole('link', { name: 'Facebook' })).toHaveCount(0);
  await footer.getByRole('link', { name: 'English' }).click();
  await expect(page).toHaveURL(/\/en\/product\/cedar-perfume$/);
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
  const add = page.getByRole('button', { name: 'Səbətə əlavə et', exact: true });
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

test('the category drawer opens from the left and follows the current category', async ({
  page,
}) => {
  await page.goto('/mehsullar');
  const menu = page.getByRole('banner').getByRole('button', { name: 'Kateqoriyalar' });
  const drawer = page.getByRole('dialog', { name: 'Kateqoriyalar' });
  await menu.click();
  await expect(drawer.getByRole('button', { name: 'Bağla' })).toBeFocused();
  await expect(drawer.getByRole('link', { name: 'Bütün məhsullar' })).toHaveAttribute(
    'aria-current',
    'page',
  );
  await expect.poll(async () => (await drawer.boundingBox())?.x).toBe(0);

  await drawer.getByRole('button', { name: 'Alt kateqoriyalar: Makiyaj' }).click();
  await drawer.getByRole('link', { name: /^Üz/ }).click();
  await expect(page).toHaveURL(/\/kateqoriya\/.+/);
  await expect(page.locator('h1')).toHaveText('Üz');
  await expect(drawer).toBeHidden();

  await menu.click();
  await expect(drawer.getByRole('link', { name: /^Üz/ })).toHaveAttribute('aria-current', 'true');
  await drawer.getByRole('link', { name: 'Kişilər' }).click();
  await expect(page.locator('h1')).toHaveText('Kişilər');
  await menu.click();
  await drawer.getByRole('link', { name: 'Ana səhifə' }).click();
  await expect(page.locator('h1')).toContainText('Sizin ətriniz,');
  await expect(drawer).toBeHidden();
});

test('both drawers close the same way, return focus and never overlap', async ({ page }) => {
  await page.goto('/en/product/cedar-perfume');
  const header = page.getByRole('banner');
  // The backdrop click lands on the button that opens the other drawer.
  for (const [button, name, other] of [
    [header.getByRole('button', { name: 'Categories' }), 'Categories', '.header-cart'],
    [header.locator('.header-cart'), 'Your cart', '.header-menu'],
  ] as const) {
    const drawer = page.getByRole('dialog', { name });
    const close = drawer.getByRole('button', { name: 'Close' });

    await button.click();
    await expect(close).toBeFocused();
    await page.keyboard.press('Shift+Tab');
    await expect(drawer.locator(':focus')).toHaveCount(1);
    await page.keyboard.press('Tab');
    await expect(close).toBeFocused();
    await page.keyboard.press('Escape');
    await expect(drawer).toBeHidden();
    await expect(button).toBeFocused();

    await button.click();
    await close.click();
    await expect(drawer).toBeHidden();
    await expect(button).toBeFocused();

    await button.click();
    await expect(drawer).toBeVisible();
    const target = (await page.locator(other).boundingBox())!;
    await page.mouse.click(target.x + target.width / 2, target.y + target.height / 2);
    await expect(page.getByRole('dialog')).toHaveCount(0);
    await expect(button).toBeFocused();
  }
});

test('the category drawer appears without sliding when reduced motion is requested', async ({
  page,
}) => {
  await page.emulateMedia({ reducedMotion: 'reduce' });
  await page.goto('/en');
  await page.getByRole('banner').getByRole('button', { name: 'Categories' }).click();
  const drawer = page.getByRole('dialog', { name: 'Categories' });
  await expect(drawer).toBeVisible();
  expect(
    await drawer.evaluate((panel) => parseFloat(getComputedStyle(panel).animationDuration)),
  ).toBeLessThan(0.001);
});

test.describe('mobile storefront', () => {
  test.use({ viewport: { width: 360, height: 800 }, isMobile: true, hasTouch: true });

  test('the category drawer, catalog and cart fit and work with touch', async ({ page }) => {
    await page.goto('/en');
    await page.getByRole('banner').getByRole('button', { name: 'Categories' }).tap();
    await page
      .getByRole('dialog', { name: 'Categories' })
      .getByRole('link', { name: 'All products', exact: true })
      .tap();
    await expect(page).toHaveURL(/\/en\/products$/);
    await page.locator('.product-card .product-link').filter({ hasText: 'Cedar Perfume' }).tap();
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
    const search = page.getByRole('combobox', { name: 'Search products' });
    await search.fill('Cedar');
    await search.press('Enter');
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
    await page.locator('.product-card .product-link').filter({ hasText: 'Cedar Perfume' }).click();
    await expect(page.locator('h1')).toHaveText('Cedar Perfume');
    await checkWidth();
    await page.locator('.related-categories a').first().click();
    await expect(page.locator('h1')).toHaveText('Perfumes');
    await page.locator('.language-link').click();
    await expect(page.locator('h1')).toHaveText('Ətirlər');
    await checkWidth();
    const search = page.getByRole('combobox', { name: 'Məhsul axtar' });
    await search.fill('Sidr');
    await search.press('Enter');
    await page.locator('.product-card .product-link').filter({ hasText: 'Sidr ətri' }).click();
    await page.getByRole('radio', { name: '60 ml' }).check();
    await page.getByRole('button', { name: 'Səbətə əlavə et', exact: true }).click();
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
