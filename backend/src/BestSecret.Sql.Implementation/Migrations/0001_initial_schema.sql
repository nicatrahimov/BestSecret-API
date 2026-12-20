CREATE EXTENSION IF NOT EXISTS pg_trgm;
CREATE TABLE categories (
  id uuid PRIMARY KEY, parent_id uuid NULL REFERENCES categories(id) ON DELETE SET NULL,
  sort_order int NOT NULL DEFAULT 0, name_az text NOT NULL, name_en text NOT NULL,
  slug_az text NOT NULL UNIQUE, slug_en text NOT NULL UNIQUE, image_key text NULL,
  is_active boolean NOT NULL DEFAULT true,
  created_at timestamptz NOT NULL DEFAULT now(), updated_at timestamptz NOT NULL DEFAULT now());
CREATE INDEX ix_categories_parent ON categories (parent_id, sort_order);
CREATE TABLE audiences (
  id uuid PRIMARY KEY, code text NOT NULL UNIQUE CHECK (code IN ('men','women','kids')),
  sort_order int NOT NULL, name_az text NOT NULL, name_en text NOT NULL,
  slug_az text NOT NULL UNIQUE, slug_en text NOT NULL UNIQUE,
  tagline_az text NULL, tagline_en text NULL, image_key text NULL,
  created_at timestamptz NOT NULL DEFAULT now(), updated_at timestamptz NOT NULL DEFAULT now());
CREATE TABLE products (
  id uuid PRIMARY KEY, brand text NOT NULL, name_az text NOT NULL DEFAULT '', name_en text NOT NULL DEFAULT '',
  slug_az text NOT NULL UNIQUE, slug_en text NOT NULL UNIQUE,
  description_az text NULL, description_en text NULL,
  is_active boolean NOT NULL DEFAULT false, is_featured boolean NOT NULL DEFAULT false,
  is_best_seller boolean NOT NULL DEFAULT false, is_new boolean NOT NULL DEFAULT false,
  sort_order int NOT NULL DEFAULT 0, search_text text NOT NULL DEFAULT '', external_ref text NULL,
  created_at timestamptz NOT NULL DEFAULT now(), updated_at timestamptz NOT NULL DEFAULT now());
CREATE UNIQUE INDEX ux_products_external_ref ON products (external_ref) WHERE external_ref IS NOT NULL;
CREATE INDEX ix_products_search ON products USING gin (search_text gin_trgm_ops);
CREATE TABLE product_variants (
  id uuid PRIMARY KEY, product_id uuid NOT NULL REFERENCES products(id) ON DELETE CASCADE,
  sort_order int NOT NULL DEFAULT 0, volume text NULL, color_az text NULL, color_en text NULL,
  color_code text NULL, color_hex text NULL CHECK (color_hex IS NULL OR color_hex ~ '^#[0-9a-fA-F]{6}$'),
  price numeric(10,2) NOT NULL CHECK (price > 0), sale_price numeric(10,2) NULL,
  in_stock boolean NOT NULL DEFAULT true, is_default boolean NOT NULL DEFAULT false,
  created_at timestamptz NOT NULL DEFAULT now(), updated_at timestamptz NOT NULL DEFAULT now(),
  CONSTRAINT ck_variant_sale CHECK (sale_price IS NULL OR (sale_price >= 0 AND sale_price < price)));
CREATE UNIQUE INDEX ux_variants_one_default ON product_variants (product_id) WHERE is_default;
CREATE INDEX ix_variants_product ON product_variants (product_id, sort_order);
CREATE TABLE product_images (
  id uuid PRIMARY KEY, product_id uuid NOT NULL REFERENCES products(id) ON DELETE CASCADE,
  sort_order int NOT NULL DEFAULT 0, file_key text NOT NULL, alt_az text NULL, alt_en text NULL,
  width int NOT NULL, height int NOT NULL, created_at timestamptz NOT NULL DEFAULT now());
CREATE INDEX ix_images_product ON product_images (product_id, sort_order);
CREATE TABLE product_categories (
  product_id uuid NOT NULL REFERENCES products(id) ON DELETE CASCADE,
  category_id uuid NOT NULL REFERENCES categories(id) ON DELETE CASCADE, PRIMARY KEY (product_id, category_id));
CREATE INDEX ix_product_categories_category ON product_categories (category_id);
CREATE TABLE product_audiences (
  product_id uuid NOT NULL REFERENCES products(id) ON DELETE CASCADE,
  audience_id uuid NOT NULL REFERENCES audiences(id) ON DELETE CASCADE, PRIMARY KEY (product_id, audience_id));
CREATE INDEX ix_product_audiences_audience ON product_audiences (audience_id);
CREATE TABLE store_settings (
  id smallint PRIMARY KEY CHECK (id = 1), whatsapp_number text NOT NULL CHECK (whatsapp_number ~ '^[0-9]{8,15}$'),
  phone_display text NULL, email text NULL, address_az text NULL, address_en text NULL,
  instagram_url text NULL, facebook_url text NULL, tiktok_url text NULL,
  currency_code text NOT NULL DEFAULT 'AZN', updated_at timestamptz NOT NULL DEFAULT now());
CREATE TABLE banners (
  id uuid PRIMARY KEY, sort_order int NOT NULL DEFAULT 0, is_active boolean NOT NULL DEFAULT true,
  title_az text NULL, title_en text NULL, subtitle_az text NULL, subtitle_en text NULL,
  button_text_az text NULL, button_text_en text NULL, link_url text NULL, image_key text NULL,
  created_at timestamptz NOT NULL DEFAULT now(), updated_at timestamptz NOT NULL DEFAULT now());
CREATE TABLE admin_users (
  id uuid PRIMARY KEY, username text NOT NULL, password_hash text NOT NULL,
  created_at timestamptz NOT NULL DEFAULT now(), last_login_at timestamptz NULL);
CREATE UNIQUE INDEX ux_admin_users_username ON admin_users (lower(username));
