# Best Secret storefront

Use Node 24.15 or newer within the Node 24 release line. Start the Development API on port 5080 using the repository instructions. From this directory run:

```sh
npm ci
npm start
```

Open http://localhost:4200 or http://localhost:4200/en. The development server proxies public API requests to the local backend. To verify the application:

```sh
npm run lint
npm run format:check
npm test -- --watch=false
npm run build
```

Open http://localhost:4200/admin for the admin panel. Use the account seeded by the Development API. The API sets the session cookie on the same origin through the development proxy. The admin language is remembered in the browser.

The production SSR process defaults to port 4000. Configure `SITE_URL` for canonical links and `API_INTERNAL_URL` for the server's API origin. On deployment, the same public host routes `/api/*`, `/sitemap.xml` and `/robots.txt` to the API and serves uploaded `/images/*` through the reverse proxy. The built-in fragrance image is served by Angular. Run the built SSR process with `npm run serve:ssr:best-secret`.

The production build accepts `bestsecret.az`, `localhost` and `127.0.0.1`. Set `NG_ALLOWED_HOSTS` to the comma-separated hostnames for additional environments, such as `preview.bestsecret.az`.

The default hero reuses the [fragrance photograph](https://images.unsplash.com/photo-1594035910387-fea47794261f) and [cosmetics photograph](https://images.unsplash.com/photo-1596462502278-27bfdc403348) from the original POC. Cormorant Garamond and Jost are served locally. A Noto Sans subset supplies the Azerbaijani letters Ə and ə in body text. Font licenses ship under `/licenses/`.

To preview locally uploaded product, audience and category images, set `DEV_IMAGE_ROOT` to the API image storage directory before starting Angular. The development handler serves the generated WebP sizes from that directory. The storefront uses the images managed in the API and shows a placeholder for products without photographs.

The audience cards use the POC photos for [men](https://images.unsplash.com/photo-1507003211169-0a1dd7228f2d), [women](https://images.unsplash.com/photo-1487412947147-5cebf100ffc2) and [kids](https://images.unsplash.com/photo-1503944583220-79d8926ad5e2) when no audience image is configured.

The cart stores variant IDs and quantities in `bestsecret.cart.v1`. Opening the drawer and selecting checkout both fetch a live API quote. Changed prices or availability are shown before the shopper confirms again. WhatsApp receives the currently available lines and API totals from the confirmed quote.
