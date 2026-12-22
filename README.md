# IT-отдел кибербезопасности

Учебный проект по дисциплине **«Учебная практика»**.

**Выполнил:** Яровой Никита Евгеньевич, группа **РПО-3**.

## О проекте

Информационная система для автоматизации учёта работы IT-отдела кибербезопасности. Система предназначена для ведения сотрудников отдела, информационных активов, уязвимостей, инцидентов информационной безопасности, мероприятий по их устранению, заявок на доступ и проверок информационной безопасности.

## Стек

- **Язык:** C#
- **Платформа:** .NET 11 (SDK 11.0.100)
- **Фреймворк:** ASP.NET Core Web API
- **База данных:** PostgreSQL (SQL-запросы и схема пишутся вручную)
- **Доступ к данным:** ADO.NET (`Npgsql`), без ORM (Entity Framework Core не используется)
- **Документация API:** Swagger / OpenAPI (Swashbuckle)
- **Сайт (дополнительно):** статические файлы в `wwwroot` (HTML, CSS, JS), без отдельного фронтенд-фреймворка
- **Автоматические тесты:** пока не предусмотрены

## Документация

- [Техническое задание](./ТЗ.md)
- [Нормализация данных](./docs/normalization.md)
- [ER-диаграмма (draw.io)](./docs/ER-diagram.drawio) · [PNG-превью](./docs/ER-diagram.png)
- [Фото исходных ненормализованных данных](./docs/unnormalized-data.png)
- [Ручная проверка API](./docs/manual-testing.md)
- [Примеры запросов для Swagger/Postman/REST Client](./docs/api.http)

## Статус

- Данные заказчика разобраны и приведены к 3НФ, спроектированы 7 таблиц.
- Подготовлены ER-диаграмма (draw.io) и изображение исходного журнала.
- Готовы SQL-миграции: исходный журнал, 7 миграций по сущностям, индексы, перенос данных журнала в нормализованные таблицы и запросы отчётов.
- Реализован консольный мигратор `cybersecurity-department-api.Migrator` (применяет SQL-файлы по порядку и ведёт учёт в `schema_migrations`).
- Реализовано API: CRUD для всех 7 сущностей, фильтры, допустимые переходы статусов, автозаполнение дат, 7 отчётов и обработка ошибок в формате ProblemDetails.
- Проверены сборка проекта, запуск API, доступность Swagger, CRUD всех сущностей, бизнес-правила и все 7 отчётов на локальном PostgreSQL (чек-лист — в [docs/manual-testing.md](./docs/manual-testing.md)).
- Дополнительно (сверх ТЗ) сделан небольшой сайт для регистрации и входа: форма с email, паролем, подтверждением пароля, ФИО и телефоном. Добавлены таблица `users` (миграция `11_create_users.sql`) и эндпоинты `/api/auth/register` и `/api/auth/login`.

## Структура проекта

```text
.
├── README.md
├── ТЗ.md
├── cybersecurity-department-api.slnx
├── docs/
│   ├── normalization.md          # разбор и нормализация данных (1НФ → 2НФ → 3НФ)
│   ├── unnormalized-data.png     # фото исходного ненормализованного журнала
│   ├── ER-diagram.drawio         # ER-диаграмма для draw.io
│   ├── ER-diagram.png            # превью ER-диаграммы
│   ├── manual-testing.md         # чек-лист ручной проверки API
│   └── api.http                  # примеры HTTP-запросов
└── src/
    ├── cybersecurity-department-api.Api/
    │   ├── Controllers/          # контроллеры сущностей, ReportsController и AuthController
    │   ├── Services/             # бизнес-правила и проверки, AuthService, PasswordHasher
    │   ├── Repositories/         # параметризованные SQL-запросы через Npgsql, UserRepository
    │   ├── Models/               # модели сущностей, StatusUpdateRequest, модели авторизации
    │   ├── Validation/           # допустимые значения полей
    │   ├── Exceptions/           # NotFoundException, ValidationException, ConflictException, UnauthorizedException
    │   ├── Middleware/           # глобальная обработка ошибок (ProblemDetails)
    │   ├── Data/                 # подключение к PostgreSQL
    │   ├── wwwroot/              # сайт: index.html, style.css, app.js
    │   ├── Properties/
    │   │   └── launchSettings.json
    │   ├── Program.cs
    │   ├── appsettings.json
    │   └── cybersecurity-department-api.Api.csproj
    └── cybersecurity-department-api.Migrator/
        ├── Program.cs            # применение SQL-миграций через Npgsql
        ├── appsettings.json      # строка подключения к PostgreSQL
        └── sql/
            ├── 00_create_raw_journal.sql       # исходный ненормализованный журнал
            ├── 01_create_employees.sql         # миграция 1/7
            ├── 02_create_assets.sql            # миграция 2/7
            ├── 03_create_vulnerabilities.sql   # миграция 3/7
            ├── 04_create_incidents.sql         # миграция 4/7
            ├── 05_create_measures.sql          # миграция 5/7
            ├── 06_create_access_requests.sql   # миграция 6/7
            ├── 07_create_security_audits.sql   # миграция 7/7
            ├── 08_create_indexes.sql           # индексы
            ├── 09_migrate_raw_journal.sql      # миграция данных журнала в 7 таблиц
            ├── 10_unique_employee_email_ci.sql # уникальность email без учёта регистра
            ├── 11_create_users.sql             # пользователи сайта (регистрация и вход)
            └── queries/
                └── 04_queries.sql              # проверочные запросы и 7 отчётов
```

## Быстрый старт

```bash
# 1. Создайте базу данных (или сделайте это через pgAdmin / DBeaver)
createdb -U postgres cybersecurity_department

# 2. Примените миграции
dotnet run --project src/cybersecurity-department-api.Migrator

# 3. Запустите API
dotnet run --project src/cybersecurity-department-api.Api
```

Swagger UI: <http://localhost:5080/swagger>. Примеры запросов — в [docs/api.http](./docs/api.http), чек-лист приёмки — в [docs/manual-testing.md](./docs/manual-testing.md).

По умолчанию используется строка подключения `Host=localhost;Port=5432;Database=cybersecurity_department;Username=postgres;Password=postgres`. Если параметры отличаются, задайте свою строку подключения через `appsettings.Development.json`, пользовательские секреты или переменную окружения `ConnectionStrings__Postgres`.

## Применение миграций

1. Создайте базу данных `cybersecurity_department` в PostgreSQL.
2. При необходимости измените строку подключения в `src/cybersecurity-department-api.Migrator/appsettings.json` или задайте переменную окружения `ConnectionStrings__Postgres`.
3. Запустите мигратор:

```bash
dotnet run --project src/cybersecurity-department-api.Migrator
```

Мигратор применяет SQL-файлы из `sql/` по порядку номеров и пропускает уже применённые (учёт ведётся в таблице `schema_migrations`). После применения в БД будет 7 нормализованных таблиц с данными, перенесёнными из журнала заказчика: 2 сотрудника, 1 актив, 2 уязвимости, 2 инцидента, 1 мероприятие, 2 заявки на доступ и 2 проверки. Также создаётся таблица `users` для пользователей сайта (миграция `11_create_users.sql`).

## Запуск API

1. Примените миграции, как описано выше.
2. При необходимости измените строку подключения в `src/cybersecurity-department-api.Api/appsettings.json`, создайте `appsettings.Development.json` или задайте переменную окружения `ConnectionStrings__Postgres`.
3. Запустите API из корня репозитория:

```bash
dotnet run --project src/cybersecurity-department-api.Api
```

Проект запускается в режиме Development на `http://localhost:5080`. Сайт для регистрации и входа доступен по адресу `http://localhost:5080/`, Swagger UI — по адресу `http://localhost:5080/swagger`.

## Эндпоинты

| Ресурс | Базовый путь |
|---|---|
| Сотрудники | `/api/employees` |
| Активы | `/api/assets` |
| Уязвимости | `/api/vulnerabilities` |
| Инциденты | `/api/incidents` |
| Мероприятия | `/api/measures` |
| Заявки на доступ | `/api/access-requests` |
| Проверки | `/api/security-audits` |
| Отчёты | `/api/reports` |
| Регистрация и вход на сайте | `/api/auth` |

Для сущностей реализованы `GET`, `GET /{id}`, `POST`, `PUT /{id}` и `DELETE /{id}`. Изменение статусов инцидентов, мероприятий, заявок на доступ и проверок выполняется через `PATCH /{id}/status`. Полное описание методов, фильтров и бизнес-правил приведено в [ТЗ](./ТЗ.md).

Ошибки возвращаются в формате ProblemDetails (`title`, `status`, `detail`): `400` — ошибка валидации, `401` — неверный email или пароль, `404` — запись не найдена, `409` — конфликт или недопустимый переход статуса, `500` — внутренняя ошибка сервера.

## Сайт для регистрации и входа

Сайт сделан дополнительно к API, чтобы удобно проверять вход. Это обычная статика в `src/cybersecurity-department-api.Api/wwwroot/`:

- `index.html` — вкладки «Вход» и «Регистрация», поля email, пароль, подтверждение пароля, ФИО, телефон, кнопки «Войти» и «Зарегаться»;
- `style.css` — простые стили;
- `app.js` — отправка форм на API, показ ошибок и сохранение вошедшего пользователя в `localStorage`.

Как проверить:

1. Запустить PostgreSQL, мигратор и API.
2. Открыть `http://localhost:5080/`.
3. На вкладке «Регистрация» заполнить поля и нажать «Зарегаться».
4. Войти под созданным email и паролем — появится блок «Вы вошли» с ФИО, email и телефоном.
5. Кнопка «Выйти» возвращает форму входа.

Эндпоинты:

| Метод | Путь | Что делает |
|---|---|---|
| `POST` | `/api/auth/register` | Регистрация: `email`, `password`, `confirmPassword`, `fullName`, `phone` (необязательно). Успех — `201` |
| `POST` | `/api/auth/login` | Вход: `email`, `password`. Успех — `200` |

Коды ошибок на сайте показываются вместе с текстом, например:

- `Ошибка 400: Пароли не совпадают` — ошибка валидации;
- `Ошибка 401: Неверный email или пароль` — неправильный email или пароль;
- `Ошибка 409: Пользователь с таким email уже существует` — повторная регистрация.

Пароли не хранятся в открытом виде: в таблице `users` лежит хэш PBKDF2-SHA256 с солью (формат `итерации.соль.хэш`). В ответах API пароль и хэш не возвращаются. Авторизация здесь учебная и упрощённая: JWT и роли не используются, после входа пользователь просто сохраняется в браузере (`localStorage`).
