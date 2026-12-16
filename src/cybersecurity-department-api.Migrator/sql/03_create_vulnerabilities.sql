-- ============================================================================
-- Миграция 03/07. Уязвимости информационных активов
-- ----------------------------------------------------------------------------
-- Выделено из ненормализованного журнала:
--   * ячейка "CVE-2026-1234 «SQL-инъекция»" разделена на cve и title;
--   * уязвимость ссылается на актив через внешний ключ asset_id;
--   * дубликат CVE-2026-1234 (строки 1-2, статусы open и in_progress)
--     объединяется в миграции 09 с выбором более продвинутого статуса.
-- ============================================================================

BEGIN;

CREATE TABLE IF NOT EXISTS vulnerabilities (
    id BIGSERIAL PRIMARY KEY,
    asset_id BIGINT NOT NULL,
    title VARCHAR(200) NOT NULL,
    cve VARCHAR(30) NULL,
    description TEXT NULL,
    severity VARCHAR(20) NOT NULL,
    status VARCHAR(20) NOT NULL,
    discovered_at DATE NOT NULL DEFAULT CURRENT_DATE,
    resolved_at TIMESTAMPTZ NULL,
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),

    CONSTRAINT fk_vulnerabilities_asset
        FOREIGN KEY (asset_id) REFERENCES assets (id) ON DELETE RESTRICT,
    CONSTRAINT chk_vulnerabilities_severity
        CHECK (severity IN ('low', 'medium', 'high', 'critical')),
    CONSTRAINT chk_vulnerabilities_status
        CHECK (status IN ('open', 'in_progress', 'resolved', 'accepted')),
    CONSTRAINT chk_vulnerabilities_resolved_at
        CHECK (status <> 'resolved' OR resolved_at IS NOT NULL),
    CONSTRAINT chk_vulnerabilities_title_not_blank
        CHECK (btrim(title) <> '')
);

COMMENT ON TABLE vulnerabilities IS 'Уязвимости информационных активов';
COMMENT ON COLUMN vulnerabilities.status IS 'Статус: open, in_progress, resolved, accepted';
COMMENT ON COLUMN vulnerabilities.resolved_at IS 'Дата устранения; обязательна для статуса resolved';

COMMIT;
