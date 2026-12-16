-- ============================================================================
-- Миграция 06/07. Заявки на доступ к информационным активам
-- ----------------------------------------------------------------------------
-- Выделено из ненормализованного журнала:
--   * поля "Заявка на доступ (сотрудник, уровень, статус)" разбиты на атомарные;
--   * сотрудник-заявитель, актив и согласующий сотрудник задаются
--     внешними ключами; в исходном журнале согласующий не указан (NULL).
-- ============================================================================

BEGIN;

CREATE TABLE IF NOT EXISTS access_requests (
    id BIGSERIAL PRIMARY KEY,
    employee_id BIGINT NOT NULL,
    asset_id BIGINT NOT NULL,
    approver_employee_id BIGINT NULL,
    access_level VARCHAR(20) NOT NULL,
    status VARCHAR(20) NOT NULL,
    reason TEXT NULL,
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    reviewed_at TIMESTAMPTZ NULL,
    revoked_at TIMESTAMPTZ NULL,

    CONSTRAINT fk_access_requests_employee
        FOREIGN KEY (employee_id) REFERENCES employees (id) ON DELETE CASCADE,
    CONSTRAINT fk_access_requests_asset
        FOREIGN KEY (asset_id) REFERENCES assets (id) ON DELETE RESTRICT,
    CONSTRAINT fk_access_requests_approver
        FOREIGN KEY (approver_employee_id) REFERENCES employees (id) ON DELETE SET NULL,
    CONSTRAINT chk_access_requests_access_level
        CHECK (access_level IN ('read', 'write', 'admin')),
    CONSTRAINT chk_access_requests_status
        CHECK (status IN ('pending', 'approved', 'rejected', 'revoked')),
    CONSTRAINT chk_access_requests_reviewed_at CHECK (
        (status = 'pending' AND reviewed_at IS NULL)
        OR (status <> 'pending' AND reviewed_at IS NOT NULL)
    ),
    CONSTRAINT chk_access_requests_revoked_at CHECK (
        (status = 'revoked' AND revoked_at IS NOT NULL)
        OR (status <> 'revoked' AND revoked_at IS NULL)
    )
);

COMMENT ON TABLE access_requests IS 'Заявки на доступ сотрудников к информационным активам';
COMMENT ON COLUMN access_requests.reviewed_at IS 'Дата рассмотрения (approved / rejected / revoked)';
COMMENT ON COLUMN access_requests.revoked_at IS 'Дата отзыва (только для статуса revoked)';

COMMIT;
