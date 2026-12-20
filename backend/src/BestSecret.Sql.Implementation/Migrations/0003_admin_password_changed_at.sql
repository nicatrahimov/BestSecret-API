ALTER TABLE admin_users ADD COLUMN password_changed_at timestamptz NOT NULL DEFAULT now();
