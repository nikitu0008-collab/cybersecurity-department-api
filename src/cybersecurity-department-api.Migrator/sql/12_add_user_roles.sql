-- ============================================================================
-- Миграция 12. Роли пользователей (admin/manager)
-- ============================================================================

BEGIN;

ALTER TABLE users
    ADD COLUMN IF NOT EXISTS role VARCHAR(20) NOT NULL DEFAULT 'manager';

DO $$
BEGIN
    IF NOT EXISTS (
        SELECT 1 FROM pg_constraint WHERE conname = 'chk_users_role'
    ) THEN
        ALTER TABLE users
            ADD CONSTRAINT chk_users_role CHECK (role IN ('admin', 'manager'));
    END IF;
END $$;

COMMENT ON COLUMN users.role IS 'Роль пользователя: admin или manager';

COMMIT;
