-- ============================================================================
-- Миграция 10. Пользователи сайта (регистрация и вход)
-- ============================================================================

BEGIN;

CREATE TABLE IF NOT EXISTS users (
    id BIGSERIAL PRIMARY KEY,
    email VARCHAR(255) NOT NULL,
    password_hash TEXT NOT NULL,
    full_name VARCHAR(150) NOT NULL,
    phone VARCHAR(30) NULL,
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),

    CONSTRAINT uq_users_email UNIQUE (email),
    CONSTRAINT chk_users_email_format
        CHECK (email ~* '^[A-Za-z0-9._%+-]+@[A-Za-z0-9.-]+\.[A-Za-z]{2,}$'),
    CONSTRAINT chk_users_full_name_not_blank
        CHECK (btrim(full_name) <> '')
);

COMMENT ON TABLE users IS 'Пользователи сайта для регистрации и входа';
COMMENT ON COLUMN users.email IS 'Email (уникальный)';
COMMENT ON COLUMN users.password_hash IS 'Хэш пароля (PBKDF2-SHA256 с солью)';
COMMENT ON COLUMN users.full_name IS 'ФИО';
COMMENT ON COLUMN users.phone IS 'Телефон (необязательно)';

COMMIT;
