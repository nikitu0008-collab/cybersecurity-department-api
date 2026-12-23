# Проверка API

## Автоматические модульные тесты (NUnit)

В проекте предусмотрены автоматические модульные тесты NUnit (`src/cybersecurity-department-api.Tests`).

Запуск:

```bash
dotnet test cybersecurity-department-api.slnx
```

Покрытие на уровне модулей:
- `PasswordHasher` — хеширование и проверка пароля;
- `DomainValues` — проверка допустимых значений/ID;
- `StatusTransitions` — допустимые и недопустимые переходы статусов для инцидентов, мер, заявок на доступ, аудитов и уязвимостей.

## Ручная проверка по сценариям

Ручная проверка выполняется через Swagger UI / Postman / `docs/api.http`.

### Подготовка

1. Применить миграции:

   ```bash
   dotnet run --project src/cybersecurity-department-api.Migrator
   ```

2. Запустить API:

   ```bash
   dotnet run --project src/cybersecurity-department-api.Api
   ```

3. Открыть Swagger UI: <http://localhost:5080/swagger>.

## Чек-лист

### 1. Авторизация и роли

| Сценарий | Ожидание |
|---|---|
| `POST /api/auth/register` (manager/admin) | `201`, возвращается token + user |
| `POST /api/auth/login` | `200`, возвращается token + user |
| `GET /api/auth/me` без токена | `401` |
| `GET /api/auth/me` с Bearer token | `200` |
| `GET /api/users` под manager | `403` |
| `GET /api/users` под admin | `200`, список пользователей |
| `PATCH /api/users/{id}/role` под admin | `200`, роль изменена |
| `DELETE /api/users/{id}` под admin | `204` |
| admin удаляет/меняет сам себя | `409` |

### 2. CRUD и фильтры

Проверить CRUD (GET/POST/PUT/DELETE) и фильтры для:
- `/api/employees`
- `/api/assets`
- `/api/vulnerabilities`
- `/api/incidents`
- `/api/measures`
- `/api/access-requests`
- `/api/security-audits`

### 3. Статусы

Проверить допустимые/недопустимые переходы статусов через PATCH `/{id}/status`:
- incidents: `new -> investigating -> contained/resolved -> closed`
- measures: `planned -> in_progress -> done`
- access-requests: `pending -> approved/rejected`, `approved -> revoked`
- security-audits: `planned -> in_progress/completed/canceled`, `in_progress -> completed/canceled` (для completed нужен `result`)
- vulnerabilities: `open -> in_progress/resolved/accepted`

### 4. Ошибки

| Сценарий | Код |
|---|---|
| Невалидные поля/формат | `400` |
| Несуществующий ресурс | `404` |
| Дубликат/конфликт бизнес-правила/FK | `409` |
| Нет токена/неверный токен | `401` |
| Нет прав администратора | `403` |

### 5. Отчёты

Проверить endpoints `/api/reports/*`:
- `open-vulnerabilities`
- `incidents-by-status?from=&to=`
- `overdue-measures`
- `critical-assets`
- `employee-workload`
- `active-accesses`
- `audits-by-result?from=&to=`
