-- ============================================================================
-- Миграция 04/07. Инциденты информационной безопасности
-- ----------------------------------------------------------------------------
-- Выделено из ненормализованного журнала:
--   * поля "Инцидент (название, критичность, статус, ответственный, дата)"
--     разбиты на атомарные;
--   * ответственный сотрудник хранится по ФИО в журнале и заменён
--     внешним ключом responsible_employee_id.
-- ============================================================================

BEGIN;

CREATE TABLE IF NOT EXISTS incidents (
    id BIGSERIAL PRIMARY KEY,
    asset_id BIGINT NOT NULL,
    responsible_employee_id BIGINT NULL,
    title VARCHAR(200) NOT NULL,
    description TEXT NULL,
    severity VARCHAR(20) NOT NULL,
    status VARCHAR(20) NOT NULL,
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    closed_at TIMESTAMPTZ NULL,

    CONSTRAINT fk_incidents_asset
        FOREIGN KEY (asset_id) REFERENCES assets (id) ON DELETE RESTRICT,
    CONSTRAINT fk_incidents_responsible_employee
        FOREIGN KEY (responsible_employee_id) REFERENCES employees (id) ON DELETE SET NULL,
    CONSTRAINT chk_incidents_severity
        CHECK (severity IN ('low', 'medium', 'high', 'critical')),
    CONSTRAINT chk_incidents_status
        CHECK (status IN ('new', 'investigating', 'contained', 'resolved', 'closed')),
    CONSTRAINT chk_incidents_closed_at
        CHECK (status <> 'closed' OR closed_at IS NOT NULL),
    CONSTRAINT chk_incidents_title_not_blank
        CHECK (btrim(title) <> '')
);

COMMENT ON TABLE incidents IS 'Инциденты информационной безопасности';
COMMENT ON COLUMN incidents.created_at IS 'Дата создания (в журнале — дата инцидента)';
COMMENT ON COLUMN incidents.closed_at IS 'Дата закрытия; обязательна для статуса closed';

COMMIT;
