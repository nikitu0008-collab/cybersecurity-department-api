-- ============================================================================
-- Миграция 02/07. Информационные активы
-- ----------------------------------------------------------------------------
-- Выделено из ненормализованного журнала:
--   * поля "Актив (название, тип, критичность, IP)" разбиты на атомарные;
--   * повторяющиеся сведения о сервере БД (строки 1-3) хранятся один раз.
-- ============================================================================

BEGIN;

CREATE TABLE IF NOT EXISTS assets (
    id BIGSERIAL PRIMARY KEY,
    name VARCHAR(150) NOT NULL,
    asset_type VARCHAR(50) NOT NULL,
    criticality VARCHAR(20) NOT NULL,
    ip_address VARCHAR(45) NULL,
    description TEXT NULL,
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),

    CONSTRAINT chk_assets_type CHECK (
        asset_type IN (
            'сервер',
            'рабочая станция',
            'сетевое устройство',
            'приложение',
            'база данных',
            'другое'
        )
    ),
    CONSTRAINT chk_assets_criticality CHECK (
        criticality IN ('low', 'medium', 'high', 'critical')
    ),
    CONSTRAINT chk_assets_name_not_blank CHECK (btrim(name) <> '')
);

COMMENT ON TABLE assets IS 'Информационные активы отдела';
COMMENT ON COLUMN assets.asset_type IS 'Тип актива: сервер, рабочая станция, сетевое устройство, приложение, база данных, другое';
COMMENT ON COLUMN assets.criticality IS 'Критичность: low, medium, high, critical';
COMMENT ON COLUMN assets.ip_address IS 'IP-адрес (необязательно)';

COMMIT;
