# Ручная проверка API

Автоматизированные тесты в проекте не предусмотрены (ТЗ, раздел 2). Приёмка выполняется вручную через Swagger UI или Postman.

## Подготовка

1. Применить миграции:

   ```bash
   dotnet run --project src/cybersecurity-department-api.Migrator
   ```

2. Запустить API:

   ```bash
   dotnet run --project src/cybersecurity-department-api.Api
   ```

3. Открыть Swagger UI: <http://localhost:5080/swagger>.

После миграций в базе содержатся исходные данные журнала:

| Таблица | Записей |
|---|---|
| `employees` | 2 |
| `assets` | 1 |
| `vulnerabilities` | 2 |
| `incidents` | 2 |
| `measures` | 1 |
| `access_requests` | 2 |
| `security_audits` | 2 |

## Чек-лист

### 1. CRUD и фильтры

| Ресурс | Проверка | Ожидаемый результат |
|---|---|---|
| `/api/employees` | `GET`, `GET ?search=Петров`, `GET ?search=инженер` | `200`, поиск по ФИО и должности |
| | `POST`, `PUT /{id}`, `DELETE /{id}` | `201` + `Location`, `200`, `204` |
| `/api/assets` | `GET ?type=сервер&criticality=critical`, `GET ?search=10.0.1.10` | `200`, фильтрация по типу/критичности и поиск по названию/IP |
| `/api/vulnerabilities` | `GET ?status=in_progress&severity=high&assetId=1` | `200`, найдена `CVE-2026-1234` |
| `/api/incidents` | `GET ?status=investigating&severity=high&assetId=1&employeeId=2` | `200`, найден инцидент «Попытка несанкционированного доступа» |
| `/api/measures` | `GET ?status=planned&priority=high&employeeId=2&vulnerabilityId=1` | `200`, найдено «Установить патч» |
| `/api/access-requests` | `GET ?status=approved&employeeId=2&assetId=1&accessLevel=admin` | `200`, найдена заявка с уровнем `admin` |
| `/api/security-audits` | `GET ?status=in_progress&auditType=unscheduled&assetId=1` | `200`, найдена «Внеплановая проверка» |

### 2. Валидация (400)

- Отсутствуют обязательные поля (`fullName`, `position`, `email`, `name`, `title`, `severity`, `priority`, `dueDate`, `accessLevel`, `auditType`, `plannedDate`, `status` в `PATCH`).
- Некорректный email (`not-an-email`).
- Неизвестные значения: тип актива, критичность, критичность уязвимости, статус, приоритет, уровень доступа, тип и результат проверки.
- Несуществующие связанные записи: `assetId`, `employeeId`, `approverEmployeeId`, `vulnerabilityId`, `auditorEmployeeId`.
- Некорректные параметры фильтрации и период отчёта, где `from > to`.
- Ответ — `ProblemDetails` с полями `title`, `status`, `detail`, `instance`.
- Неизвестный маршрут, неподдерживаемый HTTP-метод и неверный `Content-Type` также возвращают `ProblemDetails` (`404`, `405`, `415`).

### 3. Ошибки 404 и 409

| Ситуация | Код |
|---|---|
| `GET`/`PUT`/`DELETE`/`PATCH` для несуществующего `id` | `404` |
| Повторный email сотрудника при `POST` и `PUT` (без учёта регистра) | `409` |
| Удаление актива, используемого в уязвимостях, инцидентах, заявках или проверках | `409` |
| Недопустимый переход статуса | `409` |

### 4. Переходы статусов и автоматические даты

| Сущность | Допустимые переходы (`PATCH /{id}/status`) | Автозаполнение |
|---|---|---|
| Инциденты | `new → investigating`; `investigating → contained` или `resolved`; `contained → resolved`; `resolved → closed` | `closed` → `closedAt`; инцидент создаётся в `new` |
| Мероприятия | `planned` / `in_progress` / `done` — переходы между всеми статусами | `done` → `completedAt`; возврат в `planned` или `in_progress` очищает дату; создаётся в `planned` |
| Заявки на доступ | `pending → approved` или `rejected`; `approved → revoked`; `rejected` и `revoked` — конечные | `approved`/`rejected` → `reviewedAt`; `revoked` → `revokedAt`; создаётся в `pending` |
| Проверки | `planned → in_progress` или `canceled`; `in_progress → completed` или `canceled`; `completed` и `canceled` — конечные | `completed` → `completedAt` и обязательный `result` (`passed` / `violations_found`); создаётся в `planned` |
| Уязвимости | Статус задаётся в `POST`/`PUT`: `open`, `in_progress`, `resolved`, `accepted` | `resolved` → `resolvedAt`; возврат в `open`/`in_progress` очищает дату; создаётся в `open` |

Пример запроса:

```http
PATCH /api/incidents/1/status
Content-Type: application/json

{ "status": "contained" }
```

### 5. Отчёты

| Эндпоинт | Проверка |
|---|---|
| `GET /api/reports/open-vulnerabilities` | открытые уязвимости (`open`, `in_progress`) по активам и критичности |
| `GET /api/reports/incidents-by-status` | инциденты по статусам; поддерживается `from`/`to` |
| `GET /api/reports/overdue-measures` | просроченные мероприятия (`due_date < CURRENT_DATE`, статус не `done`) |
| `GET /api/reports/critical-assets` | активы с открытыми уязвимостями `high`/`critical` |
| `GET /api/reports/employee-workload` | число инцидентов и мероприятий по сотрудникам |
| `GET /api/reports/active-accesses` | одобренные и не отозванные доступы |
| `GET /api/reports/audits-by-result` | проверки по статусам и результатам; поддерживается `from`/`to` |

## Результат проверки

Проверка выполнена на локальном экземпляре PostgreSQL: миграции применены с нуля, затем выполнено 161 ручных HTTP-проверки по чек-листу выше. Все проверки пройдены; после удаления тестовых записей в базе остались исходные данные журнала.
