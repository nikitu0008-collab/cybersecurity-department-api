-- ============================================================================
-- 09. Миграция данных: ненормализованный журнал -> 7 нормализованных таблиц
-- ----------------------------------------------------------------------------
-- Источник: raw_customer_journal (скрипт 00).
-- Приёмник: employees, assets, vulnerabilities, incidents, measures,
--           access_requests, security_audits (скрипты 01-07).
--
-- Правила преобразования:
--   1. Составные ячейки журнала разбираются на атомарные значения.
--   2. Дубликаты устраняются:
--        * сотрудники — по email;
--        * активы — по названию и IP-адресу;
--        * уязвимости — по активу и CVE (или названию); при конфликте
--          статусов выбирается более продвинутый: open < in_progress <
--          resolved / accepted;
--        * инциденты — по активу, названию и ответственному;
--        * мероприятия — по уязвимости, названию, исполнителю, сроку;
--        * заявки — по заявителю, активу, уровню и статусу;
--        * проверки — по активу, названию, типу, плановой дате и статусу.
--   3. Ссылки по именам (ФИО, название актива) заменяются внешними ключами.
--   4. Отсутствующие в журнале поля заполняются значениями по умолчанию
--      или выводятся из доступных данных (см. docs/normalization.md).
--
-- Скрипт выполняется один раз на пустой схеме; повторный запуск пересобирает
-- нормализованные таблицы из исходного журнала.
-- ============================================================================

BEGIN;

TRUNCATE TABLE
    access_requests,
    security_audits,
    measures,
    incidents,
    vulnerabilities,
    assets,
    employees
RESTART IDENTITY CASCADE;

-- ----------------------------------------------------------------------------
-- 1. Сотрудники
--    "Иванов И.И., инженер, ivanov@example.ru, +7 900 100-10-10"
-- ----------------------------------------------------------------------------
CREATE TEMP TABLE stg_employees ON COMMIT DROP AS
SELECT DISTINCT ON (email)
       row_no,
       full_name,
       position,
       email,
       phone
FROM (
    SELECT row_no,
           btrim(split_part(employee_info, ',', 1)) AS full_name,
           btrim(split_part(employee_info, ',', 2)) AS position,
           btrim(split_part(employee_info, ',', 3)) AS email,
           NULLIF(btrim(split_part(employee_info, ',', 4)), '') AS phone
    FROM raw_customer_journal
) AS parsed
ORDER BY email, row_no;

INSERT INTO employees (full_name, position, email, phone)
SELECT full_name, position, email, phone
FROM stg_employees
ORDER BY row_no;

-- ----------------------------------------------------------------------------
-- 2. Активы
--    "Сервер БД, сервер, критическая, 10.0.1.10"
-- ----------------------------------------------------------------------------
CREATE TEMP TABLE stg_assets ON COMMIT DROP AS
SELECT DISTINCT ON (name, ip_address)
       row_no,
       name,
       asset_type,
       criticality,
       ip_address
FROM (
    SELECT row_no,
           btrim(split_part(asset_info, ',', 1)) AS name,
           btrim(split_part(asset_info, ',', 2)) AS asset_type,
           CASE btrim(split_part(asset_info, ',', 3))
               WHEN 'низкая' THEN 'low'
               WHEN 'средняя' THEN 'medium'
               WHEN 'высокая' THEN 'high'
               WHEN 'критическая' THEN 'critical'
               ELSE btrim(split_part(asset_info, ',', 3))
           END AS criticality,
           NULLIF(btrim(split_part(asset_info, ',', 4)), '') AS ip_address
    FROM raw_customer_journal
) AS parsed
ORDER BY name, ip_address, row_no;

INSERT INTO assets (name, asset_type, criticality, ip_address)
SELECT name, asset_type, criticality, ip_address
FROM stg_assets
ORDER BY row_no;

-- ----------------------------------------------------------------------------
-- 3. Уязвимости
--    "CVE-2026-1234 «SQL-инъекция», высокая, open, 10.02.2026"
-- ----------------------------------------------------------------------------
CREATE TEMP TABLE stg_vulnerabilities_raw ON COMMIT DROP AS
SELECT row_no,
       asset_name,
       asset_ip,
       title,
       cve,
       severity,
       status,
       discovered_at
FROM (
    SELECT row_no,
           btrim(split_part(asset_info, ',', 1)) AS asset_name,
           NULLIF(btrim(split_part(asset_info, ',', 4)), '') AS asset_ip,
           btrim(
               regexp_replace(
                   btrim(split_part(vulnerability_info, ',', 1)),
                   '^CVE-[0-9]{4}-[0-9]+[[:space:]]*',
                   ''
               ),
               ' «»'
           ) AS title,
           CASE
               WHEN btrim(split_part(vulnerability_info, ',', 1))
                    ~ '^CVE-[0-9]{4}-[0-9]+'
               THEN split_part(btrim(split_part(vulnerability_info, ',', 1)), ' ', 1)
               ELSE NULL
           END AS cve,
           CASE btrim(split_part(vulnerability_info, ',', 2))
               WHEN 'низкая' THEN 'low'
               WHEN 'средняя' THEN 'medium'
               WHEN 'высокая' THEN 'high'
               WHEN 'критическая' THEN 'critical'
               ELSE btrim(split_part(vulnerability_info, ',', 2))
           END AS severity,
           btrim(split_part(vulnerability_info, ',', 3)) AS status,
           to_date(btrim(split_part(vulnerability_info, ',', 4)), 'DD.MM.YYYY') AS discovered_at
    FROM raw_customer_journal
    WHERE NULLIF(btrim(vulnerability_info), '—') IS NOT NULL
) AS parsed;

CREATE TEMP TABLE stg_vulnerabilities ON COMMIT DROP AS
SELECT DISTINCT ON (asset_name, COALESCE(asset_ip, ''), COALESCE(cve, title))
       asset_name,
       asset_ip,
       title,
       cve,
       severity,
       status,
       discovered_at
FROM stg_vulnerabilities_raw
ORDER BY asset_name,
         COALESCE(asset_ip, ''),
         COALESCE(cve, title),
         CASE status
             WHEN 'resolved' THEN 4
             WHEN 'accepted' THEN 4
             WHEN 'in_progress' THEN 2
             WHEN 'open' THEN 1
             ELSE 0
         END DESC,
         row_no;

INSERT INTO vulnerabilities (
    asset_id,
    title,
    cve,
    severity,
    status,
    discovered_at,
    resolved_at
)
SELECT a.id,
       v.title,
       v.cve,
       v.severity,
       v.status,
       v.discovered_at,
       CASE WHEN v.status = 'resolved' THEN NOW() ELSE NULL END
FROM stg_vulnerabilities v
JOIN assets a
  ON a.name = v.asset_name
 AND COALESCE(a.ip_address, '') = COALESCE(v.asset_ip, '')
ORDER BY v.cve NULLS LAST, v.title;

-- ----------------------------------------------------------------------------
-- 4. Инциденты
--    "«Попытка несанкционированного доступа», высокая, investigating,
--     Петров П.П., 11.02.2026"
-- ----------------------------------------------------------------------------
CREATE TEMP TABLE stg_incidents_raw ON COMMIT DROP AS
SELECT row_no,
       btrim(split_part(asset_info, ',', 1)) AS asset_name,
       NULLIF(btrim(split_part(asset_info, ',', 4)), '') AS asset_ip,
       btrim(split_part(incident_info, ',', 1), ' «»') AS title,
       CASE btrim(split_part(incident_info, ',', 2))
           WHEN 'низкая' THEN 'low'
           WHEN 'средняя' THEN 'medium'
           WHEN 'высокая' THEN 'high'
           WHEN 'критическая' THEN 'critical'
           ELSE btrim(split_part(incident_info, ',', 2))
       END AS severity,
       btrim(split_part(incident_info, ',', 3)) AS status,
       NULLIF(btrim(split_part(incident_info, ',', 4)), '—') AS responsible_name,
       to_date(btrim(split_part(incident_info, ',', 5)), 'DD.MM.YYYY') AS incident_date
FROM raw_customer_journal
WHERE NULLIF(btrim(incident_info), '—') IS NOT NULL;

CREATE TEMP TABLE stg_incidents ON COMMIT DROP AS
SELECT DISTINCT ON (
           asset_name,
           COALESCE(asset_ip, ''),
           title,
           COALESCE(responsible_name, '')
       )
       asset_name,
       asset_ip,
       title,
       severity,
       status,
       responsible_name,
       incident_date
FROM stg_incidents_raw
ORDER BY asset_name,
         COALESCE(asset_ip, ''),
         title,
         COALESCE(responsible_name, ''),
         row_no;

INSERT INTO incidents (
    asset_id,
    responsible_employee_id,
    title,
    severity,
    status,
    created_at
)
SELECT a.id,
       e.id,
       i.title,
       i.severity,
       i.status,
       (i.incident_date::timestamp AT TIME ZONE 'UTC')
FROM stg_incidents i
JOIN assets a
  ON a.name = i.asset_name
 AND COALESCE(a.ip_address, '') = COALESCE(i.asset_ip, '')
LEFT JOIN employees e
  ON e.full_name = i.responsible_name
ORDER BY i.incident_date, i.title;

-- ----------------------------------------------------------------------------
-- 5. Мероприятия
--    "«Установить патч», высокий, Петров П.П., 20.02.2026, planned"
-- ----------------------------------------------------------------------------
CREATE TEMP TABLE stg_measures_raw ON COMMIT DROP AS
SELECT row_no,
       btrim(split_part(asset_info, ',', 1)) AS asset_name,
       NULLIF(btrim(split_part(asset_info, ',', 4)), '') AS asset_ip,
       NULLIF(btrim(split_part(vulnerability_info, ',', 1)), '—') AS vuln_head,
       btrim(split_part(measure_info, ',', 1), ' «»') AS title,
       CASE btrim(split_part(measure_info, ',', 2))
           WHEN 'низкий' THEN 'low'
           WHEN 'средний' THEN 'medium'
           WHEN 'высокий' THEN 'high'
           ELSE btrim(split_part(measure_info, ',', 2))
       END AS priority,
       NULLIF(btrim(split_part(measure_info, ',', 3)), '—') AS assignee_name,
       to_date(btrim(split_part(measure_info, ',', 4)), 'DD.MM.YYYY') AS due_date,
       btrim(split_part(measure_info, ',', 5)) AS status
FROM raw_customer_journal
WHERE NULLIF(btrim(measure_info), '—') IS NOT NULL;

CREATE TEMP TABLE stg_measures ON COMMIT DROP AS
SELECT DISTINCT ON (
           asset_name,
           COALESCE(asset_ip, ''),
           vuln_head,
           title,
           COALESCE(assignee_name, ''),
           due_date
       )
       asset_name,
       asset_ip,
       vuln_head,
       title,
       priority,
       assignee_name,
       due_date,
       status
FROM stg_measures_raw
ORDER BY asset_name,
         COALESCE(asset_ip, ''),
         vuln_head,
         title,
         COALESCE(assignee_name, ''),
         due_date,
         row_no;

INSERT INTO measures (
    vulnerability_id,
    assignee_employee_id,
    title,
    priority,
    status,
    due_date
)
SELECT v.id,
       e.id,
       m.title,
       m.priority,
       m.status,
       m.due_date
FROM stg_measures m
JOIN assets a
  ON a.name = m.asset_name
 AND COALESCE(a.ip_address, '') = COALESCE(m.asset_ip, '')
JOIN vulnerabilities v
  ON v.asset_id = a.id
 AND (
        (
            m.vuln_head ~ '^CVE-[0-9]{4}-[0-9]+'
            AND v.cve = split_part(m.vuln_head, ' ', 1)
        )
        OR
        (
            m.vuln_head !~ '^CVE-[0-9]{4}-[0-9]+'
            AND v.title = btrim(m.vuln_head, ' «»')
        )
     )
LEFT JOIN employees e
  ON e.full_name = m.assignee_name
ORDER BY m.due_date, m.title;

-- ----------------------------------------------------------------------------
-- 6. Заявки на доступ
--    "Петров П.П., admin, approved"
--    Согласующий в исходном журнале не указан -> approver_employee_id = NULL.
-- ----------------------------------------------------------------------------
CREATE TEMP TABLE stg_access_requests_raw ON COMMIT DROP AS
SELECT row_no,
       btrim(split_part(asset_info, ',', 1)) AS asset_name,
       NULLIF(btrim(split_part(asset_info, ',', 4)), '') AS asset_ip,
       btrim(split_part(access_request_info, ',', 1)) AS requester_name,
       btrim(split_part(access_request_info, ',', 2)) AS access_level,
       btrim(split_part(access_request_info, ',', 3)) AS status
FROM raw_customer_journal
WHERE NULLIF(btrim(access_request_info), '—') IS NOT NULL;

CREATE TEMP TABLE stg_access_requests ON COMMIT DROP AS
SELECT DISTINCT ON (
           requester_name,
           asset_name,
           COALESCE(asset_ip, ''),
           access_level,
           status
       )
       requester_name,
       asset_name,
       asset_ip,
       access_level,
       status
FROM stg_access_requests_raw
ORDER BY requester_name,
         asset_name,
         COALESCE(asset_ip, ''),
         access_level,
         status,
         row_no;

INSERT INTO access_requests (
    employee_id,
    asset_id,
    approver_employee_id,
    access_level,
    status,
    created_at,
    reviewed_at,
    revoked_at
)
SELECT e.id,
       a.id,
       NULL,
       r.access_level,
       r.status,
       NOW(),
       CASE
           WHEN r.status IN ('approved', 'rejected', 'revoked') THEN NOW()
           ELSE NULL
       END,
       CASE
           WHEN r.status = 'revoked' THEN NOW()
           ELSE NULL
       END
FROM stg_access_requests r
JOIN employees e
  ON e.full_name = r.requester_name
JOIN assets a
  ON a.name = r.asset_name
 AND COALESCE(a.ip_address, '') = COALESCE(r.asset_ip, '')
ORDER BY r.requester_name;

-- ----------------------------------------------------------------------------
-- 7. Проверки информационной безопасности
--    "«Плановая проверка сервера БД», planned, 25.02.2026, planned, —"
--    Аудитор в исходном журнале не указан -> auditor_employee_id = NULL.
-- ----------------------------------------------------------------------------
CREATE TEMP TABLE stg_audits_raw ON COMMIT DROP AS
SELECT row_no,
       btrim(split_part(asset_info, ',', 1)) AS asset_name,
       NULLIF(btrim(split_part(asset_info, ',', 4)), '') AS asset_ip,
       btrim(split_part(audit_info, ',', 1), ' «»') AS title,
       btrim(split_part(audit_info, ',', 2)) AS audit_type,
       to_date(btrim(split_part(audit_info, ',', 3)), 'DD.MM.YYYY') AS planned_date,
       btrim(split_part(audit_info, ',', 4)) AS status,
       NULLIF(btrim(split_part(audit_info, ',', 5)), '—') AS result
FROM raw_customer_journal
WHERE NULLIF(btrim(audit_info), '—') IS NOT NULL;

CREATE TEMP TABLE stg_audits ON COMMIT DROP AS
SELECT DISTINCT ON (
           asset_name,
           COALESCE(asset_ip, ''),
           title,
           audit_type,
           planned_date,
           status
       )
       asset_name,
       asset_ip,
       title,
       audit_type,
       planned_date,
       status,
       result
FROM stg_audits_raw
ORDER BY asset_name,
         COALESCE(asset_ip, ''),
         title,
         audit_type,
         planned_date,
         status,
         row_no;

INSERT INTO security_audits (
    asset_id,
    auditor_employee_id,
    title,
    audit_type,
    status,
    planned_date,
    completed_at,
    result
)
SELECT a.id,
       NULL,
       s.title,
       s.audit_type,
       s.status,
       s.planned_date,
       CASE WHEN s.status = 'completed' THEN NOW() ELSE NULL END,
       CASE WHEN s.status = 'completed' THEN s.result ELSE NULL END
FROM stg_audits s
JOIN assets a
  ON a.name = s.asset_name
 AND COALESCE(a.ip_address, '') = COALESCE(s.asset_ip, '')
ORDER BY s.planned_date, s.title;

COMMIT;
