-- ============================================================================
-- 08. Индексы по внешним ключам и полям фильтрации (ТЗ, раздел 6.3)
-- ============================================================================

BEGIN;

-- Внешние ключи --------------------------------------------------------------
CREATE INDEX IF NOT EXISTS idx_vulnerabilities_asset_id
    ON vulnerabilities (asset_id);

CREATE INDEX IF NOT EXISTS idx_incidents_asset_id
    ON incidents (asset_id);
CREATE INDEX IF NOT EXISTS idx_incidents_responsible_employee_id
    ON incidents (responsible_employee_id);

CREATE INDEX IF NOT EXISTS idx_measures_vulnerability_id
    ON measures (vulnerability_id);
CREATE INDEX IF NOT EXISTS idx_measures_assignee_employee_id
    ON measures (assignee_employee_id);

CREATE INDEX IF NOT EXISTS idx_access_requests_employee_id
    ON access_requests (employee_id);
CREATE INDEX IF NOT EXISTS idx_access_requests_asset_id
    ON access_requests (asset_id);
CREATE INDEX IF NOT EXISTS idx_access_requests_approver_employee_id
    ON access_requests (approver_employee_id);

CREATE INDEX IF NOT EXISTS idx_security_audits_asset_id
    ON security_audits (asset_id);
CREATE INDEX IF NOT EXISTS idx_security_audits_auditor_employee_id
    ON security_audits (auditor_employee_id);

-- Поля фильтрации ------------------------------------------------------------
CREATE INDEX IF NOT EXISTS idx_vulnerabilities_status
    ON vulnerabilities (status);
CREATE INDEX IF NOT EXISTS idx_vulnerabilities_severity
    ON vulnerabilities (severity);

CREATE INDEX IF NOT EXISTS idx_incidents_status
    ON incidents (status);
CREATE INDEX IF NOT EXISTS idx_incidents_severity
    ON incidents (severity);

CREATE INDEX IF NOT EXISTS idx_measures_status
    ON measures (status);
CREATE INDEX IF NOT EXISTS idx_measures_due_date
    ON measures (due_date);

CREATE INDEX IF NOT EXISTS idx_access_requests_status
    ON access_requests (status);
CREATE INDEX IF NOT EXISTS idx_access_requests_access_level
    ON access_requests (access_level);

CREATE INDEX IF NOT EXISTS idx_security_audits_status
    ON security_audits (status);
CREATE INDEX IF NOT EXISTS idx_security_audits_audit_type
    ON security_audits (audit_type);
CREATE INDEX IF NOT EXISTS idx_security_audits_planned_date
    ON security_audits (planned_date);

-- Поиск сотрудников по ФИО и должности (ТЗ, раздел 4.1) ---------------------
CREATE INDEX IF NOT EXISTS idx_employees_full_name
    ON employees (lower(full_name));
CREATE INDEX IF NOT EXISTS idx_employees_position
    ON employees (lower(position));

COMMIT;
