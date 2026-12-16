# Нормализация данных заказчика

Документ описывает разбор исходного ненормализованного журнала заказчика
(раздел 5 ТЗ) и его преобразование в 7 нормализованных таблиц
(`employees`, `assets`, `vulnerabilities`, `incidents`, `measures`,
`access_requests`, `security_audits`).

## 1. Исходные данные

Заказчик ведёт учёт в одном общем журнале — одной широкой таблице из 3 строк
и 8 столбцов. В каждой строке одновременно хранятся сведения о сотруднике,
активе, уязвимости, инциденте, мероприятии, заявке на доступ и проверке.
Составные сведения записаны в одну ячейку через запятую.

- Изображение журнала: [`docs/unnormalized-data.png`](./unnormalized-data.png)
- SQL-скрипт с исходной таблицей: [`sql/00_create_raw_journal.sql`](../src/cybersecurity-department-api.Migrator/sql/00_create_raw_journal.sql)

| № | Сотрудник | Актив | Уязвимость | Инцидент | Мероприятие | Заявка | Проверка |
|---|---|---|---|---|---|---|---|
| 1 | Иванов И.И., инженер, ivanov@example.ru, +7 900 100-10-10 | Сервер БД, сервер, критическая, 10.0.1.10 | CVE-2026-1234 «SQL-инъекция», высокая, open, 10.02.2026 | «Попытка несанкционированного доступа», высокая, investigating, Петров П.П., 11.02.2026 | «Установить патч», высокий, Петров П.П., 20.02.2026, planned | Петров П.П., admin, approved | «Плановая проверка сервера БД», planned, 25.02.2026, planned, — |
| 2 | Петров П.П., аналитик, petrov@example.ru, +7 900 200-20-20 | Сервер БД, сервер, критическая, 10.0.1.10 | CVE-2026-1234 «SQL-инъекция», высокая, in_progress, 10.02.2026 | — | «Установить патч», высокий, Петров П.П., 20.02.2026, planned | Иванов И.И., write, pending | «Плановая проверка сервера БД», planned, 25.02.2026, planned, — |
| 3 | Иванов И.И., инженер, ivanov@example.ru, +7 900 100-10-10 | Сервер БД, сервер, критическая, 10.0.1.10 | CVE-2026-5678 «Слабые пароли», средняя, open, 12.02.2026 | «Утечка учётных данных», средняя, new, Петров П.П., 13.02.2026 | — | — | «Внеплановая проверка», unscheduled, 15.02.2026, in_progress, — |

## 2. Проблемы исходного журнала

| Проблема | Пример из журнала | Последствие |
|---|---|---|
| Нарушение 1НФ: составные значения в одной ячейке | `Иванов И.И., инженер, ivanov@example.ru, +7 900 100-10-10` | Невозможно обратиться к отдельному полю, фильтровать и валидировать |
| Нарушение 1НФ: несколько сущностей в одной ячейке | `CVE-2026-1234 «SQL-инъекция»` | Идентификатор CVE и название уязвимости смешаны |
| Дублирование строк (повторяющиеся группы) | строки 1 и 3 — один и тот же сотрудник; строки 1–3 — один и тот же актив | Данные противоречат друг другу при изменении, растёт объём |
| Дублирование сущностей с разными состояниями | CVE-2026-1234: строка 1 — `open`, строка 2 — `in_progress` | Не определено актуальное состояние уязвимости |
| Отсутствие первичных ключей | нет `id` ни у одной сущности | Невозможно однозначно сослаться на запись |
| Связи по именам вместо ключей | `Петров П.П.`, `Сервер БД` | Ошибки при переименовании, нет ссылочной целостности |
| Отсутствие ограничений целостности | статусы, критичность, email записаны свободным текстом | Можно записать недопустимое значение |
| Часть полей целевой модели отсутствует | `hired_at`, `description`, `approver_employee_id`, `auditor_employee_id` | Требуются правила заполнения по умолчанию |

## 3. Приведение к нормальным формам

### 3.1. Первая нормальная форма (1НФ)

Требование: все атрибуты атомарны, нет повторяющихся групп, у каждой строки
есть первичный ключ.

Выполненные действия:

1. Введён суррогатный ключ строки журнала `row_no` (1, 2, 3).
2. Ячейка «Сотрудник» разделена на 4 атомарных атрибута:
   `full_name`, `position`, `email`, `phone`.
3. Ячейка «Актив» разделена на 4 атомарных атрибута:
   `name`, `asset_type`, `criticality`, `ip_address`.
4. Ячейка «Уязвимость» разделена на `cve`, `title`, `severity`, `status`,
   `discovered_at` (CVE отделён от названия).
5. Ячейки «Инцидент», «Мероприятие», «Заявка», «Проверка» разделены на
   отдельные скалярные атрибуты.
6. Прочерк `—` трактуется как отсутствие значения (`NULL`).
7. Русские значения критичности и приоритета переведены в коды:
   `низкая → low`, `средняя → medium`, `высокая/высокий → high`,
   `критическая → critical`.

### 3.2. Вторая нормальная форма (2НФ)

Требование: таблица во 2НФ, если она в 1НФ и каждый неключевой атрибут
полностью функционально зависит от первичного ключа (нет частичных
зависимостей).

После разбиения ячеек в одной таблице остаются независимые группы атрибутов
с разными естественными ключами:

| Группа | Естественный ключ | Функциональная зависимость |
|---|---|---|
| Сотрудники | `email` | `email → full_name, position, phone` |
| Активы | `(name, ip_address)` | `(name, ip_address) → asset_type, criticality` |
| Уязвимости | `(актив, cve)` | `(asset_id, cve) → title, severity, status, discovered_at` |
| Инциденты | `(актив, title, ответственный)` | `→ severity, status, created_at` |
| Мероприятия | `(уязвимость, title, исполнитель, срок)` | `→ priority, status` |
| Заявки на доступ | `(заявитель, актив, уровень, статус)` | `→ reviewed_at, revoked_at` |
| Проверки | `(актив, title, тип, плановая дата, статус)` | `→ результат` |

Журнал разделяется на 7 таблиц, каждая описывает одну сущность. Ссылки на
сотрудников и активы заменяются суррогатными ключами `id`
(`BIGSERIAL`) и внешними ключами.

### 3.3. Третья нормальная форма (3НФ)

Требование: таблица во 2НФ и каждый неключевой атрибут зависит только от
первичного ключа (нет транзитивных зависимостей).

Устранённые транзитивные зависимости:

- В `vulnerabilities` сведения об активе (`name`, `asset_type`, `criticality`,
  `ip_address`) зависели от `asset_id`, а не от ключа уязвимости → вынесены
  в `assets`.
- В `incidents` ФИО и должность ответственного зависели от
  `responsible_employee_id` → вынесены в `employees`.
- В `measures` сведения об уязвимости и исполнителе зависели от
  `vulnerability_id` и `assignee_employee_id` → вынесены в
  `vulnerabilities` и `employees`.
- В `access_requests` заявитель, согласующий и актив зависят от
  `employee_id`, `approver_employee_id`, `asset_id` → вынесены в
  `employees` и `assets`.
- В `security_audits` аудитор и проверяемый актив зависят от
  `auditor_employee_id`, `asset_id` → вынесены в `employees` и `assets`.

Итог: все 7 таблиц находятся в 3НФ. Неключевые атрибуты не зависят друг от
друга, дублирование сведений о сотрудниках и активах отсутствует.

## 4. Устранение дубликатов и конфликтов

Правила, реализованные в [`09_migrate_raw_journal.sql`](../src/cybersecurity-department-api.Migrator/sql/09_migrate_raw_journal.sql):

| Сущность | Ключ дедупликации | Результат на данных журнала |
|---|---|---|
| `employees` | `email` | 2 записи: Иванов И.И. (строки 1, 3 → одна), Петров П.П. (строка 2) |
| `assets` | `(name, ip_address)` | 1 запись: Сервер БД, 10.0.1.10 (строки 1–3 → одна) |
| `vulnerabilities` | `(asset_id, cve)`, при отсутствии CVE — `(asset_id, title)` | 2 записи: CVE-2026-1234 и CVE-2026-5678 |
| `incidents` | `(asset_id, title, ответственный)` | 2 записи: «Попытка несанкционированного доступа», «Утечка учётных данных» |
| `measures` | `(vulnerability_id, title, исполнитель, due_date)` | 1 запись: «Установить патч» (строки 1–2 → одна) |
| `access_requests` | `(employee_id, asset_id, access_level, status)` | 2 записи: Петров П.П. — admin/approved, Иванов И.И. — write/pending |
| `security_audits` | `(asset_id, title, audit_type, planned_date, status)` | 2 записи: плановая (строки 1–2 → одна), внеплановая |

Конфликт статусов уязвимости `CVE-2026-1234`: в строке 1 указан `open`,
в строке 2 — `in_progress`. Принято правило: выбирается более продвинутый
статус по шкале `open < in_progress < resolved / accepted`. Итог —
`in_progress`. Правило зафиксировано в `ORDER BY` выражения `DISTINCT ON`.

## 5. Соответствие полей журнала и нормализованных таблиц

| Столбец журнала | Таблица | Поля | Преобразование |
|---|---|---|---|
| Сотрудник | `employees` | `full_name`, `position`, `email`, `phone` | разбиение по запятой |
| Актив | `assets` | `name`, `asset_type`, `criticality`, `ip_address` | разбиение по запятой, перевод критичности в код |
| Уязвимость | `vulnerabilities` | `asset_id`, `title`, `cve`, `severity`, `status`, `discovered_at` | `asset_id` — поиск актива строки; CVE и название разделены; дата `DD.MM.YYYY` → `DATE` |
| Инцидент | `incidents` | `asset_id`, `responsible_employee_id`, `title`, `severity`, `status`, `created_at` | `asset_id` — актив строки; ответственный — поиск по ФИО; дата → `created_at` 00:00 UTC |
| Мероприятие | `measures` | `vulnerability_id`, `assignee_employee_id`, `title`, `priority`, `status`, `due_date` | уязвимость — по активу и CVE строки; исполнитель — по ФИО; срок → `due_date` |
| Заявка на доступ | `access_requests` | `employee_id`, `asset_id`, `access_level`, `status` | заявитель — по ФИО из ячейки; актив — актив строки |
| Проверка | `security_audits` | `asset_id`, `title`, `audit_type`, `status`, `planned_date` | актив строки; дата → `planned_date` |

## 6. Поля, отсутствующие в исходном журнале

| Поле | Правило заполнения |
|---|---|
| `employees.hired_at` | `DEFAULT CURRENT_DATE` (дата приёма в журнале не указана) |
| `employees.created_at`, `assets.created_at`, `vulnerabilities.created_at`, `measures.created_at`, `access_requests.created_at`, `security_audits.created_at` | `NOW()` |
| `assets.description`, `vulnerabilities.description`, `incidents.description`, `measures.description`, `security_audits.description`, `access_requests.reason` | `NULL` |
| `vulnerabilities.resolved_at` | `NULL`, кроме строк со статусом `resolved` (в исходных данных таких нет) |
| `incidents.closed_at` | `NULL` (статусы `investigating`, `new`) |
| `measures.completed_at` | `NULL` (статус `planned`) |
| `access_requests.approver_employee_id` | `NULL` (согласующий в журнале не указан) |
| `access_requests.reviewed_at` | `NOW()` для статусов `approved`, `rejected`, `revoked`; `NULL` для `pending` |
| `access_requests.revoked_at` | `NOW()` только для статуса `revoked` |
| `security_audits.auditor_employee_id` | `NULL` (аудитор в журнале не указан) |
| `security_audits.completed_at`, `security_audits.result` | `NULL`, пока статус не `completed` |

## 7. Итоговая схема (7 таблиц)

| № | Таблица | Первичный ключ | Внешние ключи |
|---|---|---|---|
| 1 | `employees` | `id` | — |
| 2 | `assets` | `id` | — |
| 3 | `vulnerabilities` | `id` | `asset_id → assets(id)` |
| 4 | `incidents` | `id` | `asset_id → assets(id)`, `responsible_employee_id → employees(id)` |
| 5 | `measures` | `id` | `vulnerability_id → vulnerabilities(id)`, `assignee_employee_id → employees(id)` |
| 6 | `access_requests` | `id` | `employee_id → employees(id)`, `asset_id → assets(id)`, `approver_employee_id → employees(id)` |
| 7 | `security_audits` | `id` | `asset_id → assets(id)`, `auditor_employee_id → employees(id)` |

ER-диаграмма: [`docs/ER-diagram.drawio`](./ER-diagram.drawio),
изображение для просмотра: [`docs/ER-diagram.png`](./ER-diagram.png).

## 8. Миграции

| Файл | Назначение |
|---|---|
| `sql/00_create_raw_journal.sql` | Исходный ненормализованный журнал заказчика (3 строки) |
| `sql/01_create_employees.sql` | Миграция 1/7 — таблица `employees` |
| `sql/02_create_assets.sql` | Миграция 2/7 — таблица `assets` |
| `sql/03_create_vulnerabilities.sql` | Миграция 3/7 — таблица `vulnerabilities` |
| `sql/04_create_incidents.sql` | Миграция 4/7 — таблица `incidents` |
| `sql/05_create_measures.sql` | Миграция 5/7 — таблица `measures` |
| `sql/06_create_access_requests.sql` | Миграция 6/7 — таблица `access_requests` |
| `sql/07_create_security_audits.sql` | Миграция 7/7 — таблица `security_audits` |
| `sql/08_create_indexes.sql` | Индексы по внешним ключам и полям фильтрации |
| `sql/09_migrate_raw_journal.sql` | Миграция данных из журнала в 7 нормализованных таблиц |
| `sql/queries/04_queries.sql` | Проверочные запросы и 7 отчётов (не миграция) |
