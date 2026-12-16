-- ============================================================================
-- 04. Примеры запросов, отчёты (ТЗ, раздел 4.8) и проверка нормализации
-- ----------------------------------------------------------------------------
-- Файл не является миграцией и запускается вручную после применения
-- скриптов 00-09.
-- ============================================================================

-- Проверка результата нормализации исходного журнала (3 строки):
-- ожидается: employees = 2, assets = 1, vulnerabilities = 2, incidents = 2,
--            measures = 1, access_requests = 2, security_audits = 2.
SELECT 'employees'         AS table_name, COUNT(*) AS rows_count FROM employees
UNION ALL
SELECT 'assets',            COUNT(*) FROM assets
UNION ALL
SELECT 'vulnerabilities',   COUNT(*) FROM vulnerabilities
UNION ALL
SELECT 'incidents',         COUNT(*) FROM incidents
UNION ALL
SELECT 'measures',          COUNT(*) FROM measures
UNION ALL
SELECT 'access_requests',   COUNT(*) FROM access_requests
UNION ALL
SELECT 'security_audits',   COUNT(*) FROM security_audits;

-- ----------------------------------------------------------------------------
-- Отчёт 1. Количество открытых уязвимостей по критичности и активам
-- ----------------------------------------------------------------------------
SELECT a.id AS asset_id,
       a.name AS asset_name,
       v.severity,
       COUNT(*) AS open_vulnerabilities
FROM vulnerabilities v
JOIN assets a ON a.id = v.asset_id
WHERE v.status IN ('open', 'in_progress')
GROUP BY a.id, a.name, v.severity
ORDER BY a.name, v.severity;

-- ----------------------------------------------------------------------------
-- Отчёт 2. Количество инцидентов по статусам за период
-- ----------------------------------------------------------------------------
SELECT status,
       COUNT(*) AS incidents_count
FROM incidents
WHERE created_at >= TIMESTAMPTZ '2026-02-01 00:00:00+00'
  AND created_at <  TIMESTAMPTZ '2026-03-01 00:00:00+00'
GROUP BY status
ORDER BY status;

-- ----------------------------------------------------------------------------
-- Отчёт 3. Список просроченных мероприятий с уязвимостью и исполнителем
-- ----------------------------------------------------------------------------
SELECT m.id,
       m.title AS measure_title,
       m.due_date,
       m.status,
       v.title AS vulnerability_title,
       e.full_name AS assignee
FROM measures m
JOIN vulnerabilities v ON v.id = m.vulnerability_id
LEFT JOIN employees e ON e.id = m.assignee_employee_id
WHERE m.status <> 'done'
  AND m.due_date < CURRENT_DATE
ORDER BY m.due_date;

-- ----------------------------------------------------------------------------
-- Отчёт 4. Активы с открытыми уязвимостями уровня «высокая» или «критическая»
-- ----------------------------------------------------------------------------
SELECT a.id AS asset_id,
       a.name AS asset_name,
       a.asset_type,
       a.criticality,
       COUNT(v.id) AS high_critical_open_vulnerabilities
FROM assets a
JOIN vulnerabilities v ON v.asset_id = a.id
WHERE v.status IN ('open', 'in_progress')
  AND v.severity IN ('high', 'critical')
GROUP BY a.id, a.name, a.asset_type, a.criticality
HAVING COUNT(v.id) > 0
ORDER BY a.name;

-- ----------------------------------------------------------------------------
-- Отчёт 5. Нагрузка по сотрудникам: инциденты и мероприятия
-- ----------------------------------------------------------------------------
SELECT e.id AS employee_id,
       e.full_name,
       e.position,
       COUNT(DISTINCT i.id) AS incidents_count,
       COUNT(DISTINCT m.id) AS measures_count
FROM employees e
LEFT JOIN incidents i ON i.responsible_employee_id = e.id
LEFT JOIN measures m ON m.assignee_employee_id = e.id
GROUP BY e.id, e.full_name, e.position
ORDER BY e.full_name;

-- ----------------------------------------------------------------------------
-- Отчёт 6. Действующие доступы сотрудников к активам
-- ----------------------------------------------------------------------------
SELECT ar.id AS access_request_id,
       e.full_name AS employee,
       a.name AS asset,
       ar.access_level,
       ar.reviewed_at
FROM access_requests ar
JOIN employees e ON e.id = ar.employee_id
JOIN assets a ON a.id = ar.asset_id
WHERE ar.status = 'approved'
  AND ar.revoked_at IS NULL
ORDER BY e.full_name, a.name;

-- ----------------------------------------------------------------------------
-- Отчёт 7. Количество проверок по статусам и результатам за период
-- ----------------------------------------------------------------------------
SELECT status,
       result,
       COUNT(*) AS audits_count
FROM security_audits
WHERE planned_date BETWEEN DATE '2026-02-01' AND DATE '2026-02-28'
GROUP BY status, result
ORDER BY status, result;
