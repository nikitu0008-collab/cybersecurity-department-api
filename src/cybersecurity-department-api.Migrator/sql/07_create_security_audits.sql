-- ============================================================================
-- Миграция 07/07. Проверки информационной безопасности (аудиты)
-- ----------------------------------------------------------------------------
-- Выделено из ненормализованного журнала:
--   * поля "Проверка (название, тип, дата, статус, результат)" разбиты
--     на атомарные;
--   * проверяемый актив и аудитор задаются внешними ключами
--     (аудитор в исходном журнале не указан — NULL);
--   * дубликат плановой проверки (строки 1-2) хранится один раз.
-- ============================================================================

BEGIN;

CREATE TABLE IF NOT EXISTS security_audits (
    id BIGSERIAL PRIMARY KEY,
    asset_id BIGINT NOT NULL,
    auditor_employee_id BIGINT NULL,
    title VARCHAR(200) NOT NULL,
    audit_type VARCHAR(20) NOT NULL,
    status VARCHAR(20) NOT NULL,
    planned_date DATE NOT NULL,
    completed_at TIMESTAMPTZ NULL,
    result VARCHAR(20) NULL,
    description TEXT NULL,
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),

    CONSTRAINT fk_security_audits_asset
        FOREIGN KEY (asset_id) REFERENCES assets (id) ON DELETE RESTRICT,
    CONSTRAINT fk_security_audits_auditor
        FOREIGN KEY (auditor_employee_id) REFERENCES employees (id) ON DELETE SET NULL,
    CONSTRAINT chk_security_audits_audit_type
        CHECK (audit_type IN ('planned', 'unscheduled', 'external')),
    CONSTRAINT chk_security_audits_status
        CHECK (status IN ('planned', 'in_progress', 'completed', 'canceled')),
    CONSTRAINT chk_security_audits_result
        CHECK (result IN ('passed', 'violations_found')),
    CONSTRAINT chk_security_audits_completion CHECK (
        (
            status = 'completed'
            AND completed_at IS NOT NULL
            AND result IS NOT NULL
        )
        OR (
            status <> 'completed'
            AND completed_at IS NULL
            AND result IS NULL
        )
    ),
    CONSTRAINT chk_security_audits_title_not_blank
        CHECK (btrim(title) <> '')
);

COMMENT ON TABLE security_audits IS 'Проверки информационной безопасности (аудиты)';
COMMENT ON COLUMN security_audits.completed_at IS 'Дата завершения; заполнена только для статуса completed';
COMMENT ON COLUMN security_audits.result IS 'Результат проверки: passed, violations_found';

COMMIT;
