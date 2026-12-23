# IT-отдел кибербезопасности

Учебный проект по дисциплине «Учебная практика».

Выполнил: Провозин Никита Евгеньевич, группа ИСП-3.

## О проекте

Информационная система для автоматизации работы IT-отдела кибербезопасности. Система предназначена для учёта сотрудников отдела, информационных активов, уязвимостей, инцидентов информационной безопасности, мер по их устранению, заявок на доступ и проверок (аудитов) информационной безопасности.

## Стек

- Язык: C#
- Платформа: .NET 11 (SDK 11.0.100)
- Фреймворк: ASP.NET Core Web API
- База данных: PostgreSQL
- Доступ к БД: ADO.NET (`Npgsql`), SQL-запросы в репозиториях
- Тестирование: NUnit (модульные тесты)
- Документация API: Swagger / OpenAPI
- Интерфейс: статический веб-интерфейс (`wwwroot`)

## Что есть в проекте

- PostgreSQL-схема: `employees`, `assets`, `vulnerabilities`, `incidents`, `measures`, `access_requests`, `security_audits`, `users`.
- SQL-миграции в `src/cybersecurity-department-api.Migrator/sql/` (включая роль пользователя и ограничения).
- Мигратор на C#, который применяет SQL-файлы по порядку и ведёт историю в `schema_migrations`.
- REST API на ASP.NET Core с CRUD, фильтрами, отчётами, валидацией и обработкой ошибок (`ProblemDetails`).
- Авторизация/регистрация с ролями `admin` и `manager` (токен сессии Bearer).
- Функционал администратора: просмотр пользователей, смена роли, удаление пользователей.
- Веб-интерфейс (`http://localhost:5080/`) для входа/регистрации и работы с основными сущностями.
- Автоматические модульные тесты NUnit: `src/cybersecurity-department-api.Tests`.
- Документация: ТЗ, нормализация, ER-диаграмма, чек-лист ручного тестирования, HTTP-примеры.

## Структура

```text
cybersecurity-department-api/
├── src/
│   ├── cybersecurity-department-api.Api/          # Web API + wwwroot UI
│   ├── cybersecurity-department-api.Migrator/     # Применение SQL-миграций
│   └── cybersecurity-department-api.Tests/        # NUnit модульные тесты
├── docs/
│   ├── api.http
│   ├── ER-diagram.drawio / ER-diagram.png
│   ├── manual-testing.md
│   ├── normalization.md
│   └── unnormalized-data.png
├── ТЗ.md
└── README.md
```

## Запуск

### 1. Настроить подключение к PostgreSQL

Проверить строку подключения в:
- `src/cybersecurity-department-api.Migrator/appsettings.json`
- `src/cybersecurity-department-api.Api/appsettings.json`

По умолчанию используется:

```text
Host=localhost;Port=5432;Database=cybersecurity_department;Username=postgres;Password=postgres
```

### 2. Применить миграции

```bash
dotnet run --project src/cybersecurity-department-api.Migrator
```

### 3. Запустить API и веб-интерфейс

```bash
dotnet run --project src/cybersecurity-department-api.Api
```

После запуска:
- веб-интерфейс: `http://localhost:5080/`
- Swagger: `http://localhost:5080/swagger`

## Роли и функции

### Менеджер (`manager`)
- вход в систему;
- работа с основными сущностями через UI/API: сотрудники, активы, уязвимости, инциденты, меры, заявки на доступ, аудиты;
- просмотр отчётов API.

### Администратор (`admin`)
- все возможности менеджера;
- просмотр списка пользователей;
- смена роли пользователя;
- удаление пользователя.

Ограничения безопасности: администратор не может удалить собственный аккаунт и не может изменить собственную роль.

## Основные API endpoints

### Авторизация
- `POST /api/auth/register` — регистрация
- `POST /api/auth/login` — вход
- `GET /api/auth/me` — текущий пользователь (Bearer token)
- `POST /api/auth/logout` — выход

### Пользователи (только admin)
- `GET /api/users`
- `PATCH /api/users/{id}/role`
- `DELETE /api/users/{id}`

### Основные сущности (CRUD)
- `/api/employees`
- `/api/assets`
- `/api/vulnerabilities`
- `/api/incidents`
- `/api/measures`
- `/api/access-requests`
- `/api/security-audits`

Для статусов используются PATCH-эндпоинты вида `/api/{resource}/{id}/status`.

### Отчёты
- `GET /api/reports/open-vulnerabilities`
- `GET /api/reports/incidents-by-status?from=&to=`
- `GET /api/reports/overdue-measures`
- `GET /api/reports/critical-assets`
- `GET /api/reports/employee-workload`
- `GET /api/reports/active-accesses`
- `GET /api/reports/audits-by-result?from=&to=`

## Тестирование

### Автоматические модульные тесты (NUnit)

Проект: `src/cybersecurity-department-api.Tests`

Проверяются модули:
- `PasswordHasher` — хеширование/проверка пароля;
- `DomainValues` — валидация доменных значений;
- `StatusTransitions` — допустимые/недопустимые переходы статусов.

Запуск:

```bash
dotnet test cybersecurity-department-api.slnx
```

### Ручное тестирование по сценариям

Сценарии ручной проверки описаны в `docs/manual-testing.md` и `docs/api.http`.

Покрываются:
- CRUD и фильтры;
- валидация (400), не найдено (404), конфликт (409), авторизация/доступ (401/403);
- переходы статусов;
- отчёты;
- админ-сценарии (просмотр/смена роли/удаление пользователей).

## Документация

- `ТЗ.md` — техническое задание.
- `docs/normalization.md` — нормализация данных.
- `docs/ER-diagram.drawio` / `docs/ER-diagram.png` — ER-диаграмма.
- `docs/manual-testing.md` — чек-лист ручного тестирования.
- `docs/api.http` — примеры HTTP-запросов.
