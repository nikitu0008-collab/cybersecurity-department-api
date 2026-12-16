-- ============================================================================
-- Миграция 01/07. Сотрудники IT-отдела кибербезопасности
-- ----------------------------------------------------------------------------
-- Выделено из ненормализованного журнала:
--   * поля "Сотрудник (ФИО, должность, email, телефон)" разбиты на атомарные;
--   * дубликаты строк 1 и 3 (Иванов И.И.) устраняются в миграции 09
--     по уникальному ключу email.
-- ============================================================================

BEGIN;

CREATE TABLE IF NOT EXISTS employees (
    id BIGSERIAL PRIMARY KEY,
    full_name VARCHAR(150) NOT NULL,
    position VARCHAR(100) NOT NULL,
    email VARCHAR(255) NOT NULL,
    phone VARCHAR(30) NULL,
    hired_at DATE NOT NULL DEFAULT CURRENT_DATE,
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),

    CONSTRAINT uq_employees_email UNIQUE (email),
    CONSTRAINT chk_employees_email_format
        CHECK (email ~* '^[A-Za-z0-9._%+-]+@[A-Za-z0-9.-]+\.[A-Za-z]{2,}$'),
    CONSTRAINT chk_employees_full_name_not_blank
        CHECK (btrim(full_name) <> ''),
    CONSTRAINT chk_employees_position_not_blank
        CHECK (btrim(position) <> '')
);

COMMENT ON TABLE employees IS 'Сотрудники IT-отдела кибербезопасности';
COMMENT ON COLUMN employees.full_name IS 'ФИО сотрудника';
COMMENT ON COLUMN employees.position IS 'Должность';
COMMENT ON COLUMN employees.email IS 'Электронная почта (уникальна)';
COMMENT ON COLUMN employees.phone IS 'Телефон (необязательно)';
COMMENT ON COLUMN employees.hired_at IS 'Дата приёма на работу';

COMMIT;
