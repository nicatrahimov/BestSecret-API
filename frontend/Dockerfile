FROM node:24-bookworm-slim AS build
WORKDIR /app
COPY package.json package-lock.json ./
RUN npm ci --engine-strict
COPY . .
# The SSR response replaces this build-time marker with a per-response CSP nonce.
RUN sed -i 's/<app-root>/<app-root ngCspNonce="__BESTSECRET_CSP_NONCE__">/' src/index.html \
    && npm run build

FROM node:24-bookworm-slim AS runtime
ENV NODE_ENV=production PORT=4000 ENABLE_CSP=true
WORKDIR /app
COPY --from=build /app/dist/best-secret/ ./dist/
EXPOSE 4000
USER node
CMD ["node", "dist/server/server.mjs"]
