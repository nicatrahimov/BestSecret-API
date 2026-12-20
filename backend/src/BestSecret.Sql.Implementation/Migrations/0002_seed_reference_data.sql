INSERT INTO audiences (id, code, sort_order, name_az, name_en, slug_az, slug_en) VALUES
  (gen_random_uuid(), 'men', 1, 'Kişilər', 'Men', 'kisiler', 'men'),
  (gen_random_uuid(), 'women', 2, 'Qadınlar', 'Women', 'qadinlar', 'women'),
  (gen_random_uuid(), 'kids', 3, 'Uşaqlar', 'Kids', 'usaqlar', 'kids');

INSERT INTO store_settings (id, whatsapp_number, phone_display, currency_code)
VALUES (1, '994703408434', '+994 70 340 84 34', 'AZN');
