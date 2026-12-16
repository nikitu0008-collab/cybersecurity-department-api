-- ============================================================================
-- Миграция 05/07. Мероприятия по устранению уязвимостей
-- ----------------------------------------------------------------------------
-- Выделено из ненормализованного журнала:
--   * поля "Мероприятие (название, приоритет, исполнитель, срок, статус)"
--     разбиты на атомарные;
--   * мероприятие связано с уязвимостью и исполнителем внешними ключами;
--   * дубликат мероприятия "Установить патч" (строки 1-2) хранится один раз.
-- ============================================================================

BEGIN;

CREATE TABLE IF NOT EXISTS measures (
    id BIGSERIAL PRIMARY KEY,
    vulnerability_id BIGINT NOT NULL,
    assignee_employee_id BIGINT NULL,
    title VARCHAR(200) NOT NULL,
    description TEXT NULL,
    priority VARCHAR(20) NOT NULL,
    status VARCHAR(20) NOT NULL,
    due_date DATE NOT NULL,
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    completed_at TIMESTAMPTZ NULL,

    CONSTRAINT fk_measures_vulnerability
        FOREIGN KEY (vulnerability_id) REFERENCES vulnerabilities (id) ON DELETE CASCADE,
    CONSTRAINT fk_measures_assignee_employee
        FOREIGN KEY (assignee_employee_id) REFERENCES employees (id) ON DELETE SET NULL,
    CONSTRAINT chk_measures_priority
        CHECK (priority IN ('low', 'medium', 'high')),
    CONSTRAINT chk_measures_status
        CHECK (status IN ('planned', 'in_progress', 'done')),
    CONSTRAINT chk_measures_completed_at CHECK (
        (status = 'done' AND completed_at IS NOT NULL)
        OR (status <> 'done' AND completed_at IS NULL)
    ),
    CONSTRAINT chk_measures_title_not_blank
        CHECK (btrim(title) <> '')
);

COMMENT ON TABLE measures IS 'Мероприятия по устранению уязвимостей';
COMMENT ON COLUMN measures.completed_at IS 'Дата выполнения; заполнена только для статуса done';

COMMIT;
