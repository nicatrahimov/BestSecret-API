ALTER TABLE products ADD COLUMN import_image_urls text[];
ALTER TABLE product_images ADD COLUMN is_imported boolean NOT NULL DEFAULT false;
