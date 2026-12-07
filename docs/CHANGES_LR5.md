# ЛР5 — что изменено

Коротко: доработки по ACID, ролям и исправление найденных багов. Журналы `Transactions` и `ModerationDecisions` оставлены read-only.

## Изменения в коде

| Файл | Что сделано | Зачем |
|---|---|---|
| `Controllers/ContributionsController.cs` | `RaisedAmount` теперь = сумма всех `Paid`-взносов, а не `+= amount` | Consistency |
| `Controllers/AdminController.cs` — `EditContribution` | `RaisedAmount` пересчитывается из оплаченных взносов; сумма связанных `Payment`-транзакций синхронизируется с новой суммой взноса | Consistency |
| `Controllers/AdminController.cs` — `DeleteContribution` | `RaisedAmount` пересчитывается без удалённого взноса (было вычитание дельты) | Consistency |
| `Services/ProjectClosingService.cs` | Весь пакет просроченных проектов в одной транзакции + один `SaveChanges`; после возвратов `RaisedAmount` пересчитывается (становится 0) | Atomicity + Consistency |
| `Controllers/AdminController.cs` — `EditUser` | Снятие/выдача ролей + ротация security stamp в одной транзакции | Atomicity |
| `Controllers/AdminController.cs` — `BlockUser` | `IsBlocked` + security stamp в одной транзакции | Atomicity |
| `Controllers/AdminController.cs` — `EditUser` | Исправлено `View()` → `View("UserForm")` (страница падала с 500) | Баг |
| `Controllers/AccountController.cs` + `Views/Account/AccessDenied.cshtml` | Добавлена страница «Доступ заборонено» | Роли |
| `Program.cs` | Явно заданы `LoginPath` и `AccessDeniedPath` | Роли |
| `Data/DbSeeder.cs` | Тестовые аккаунты + демо-данные для пустой БД | Демонстрация |

## Тестовые аккаунты

| Email | Пароль | Роль |
|---|---|---|
| `admin@test.ua` | `admin1` | Admin + Moderator |
| `moderator@test.ua` | `moderator1` | Moderator |
| `user@test.ua` | `user123` | User |

## Демо-данные в сидере

Добавляются **только если таблица `Projects` пустая**. Существующую БД не трогают.

Если нужна «красивая» БД для скриншотов: сделай бэкап `CrowdfundingPlatform/crowdfunding.db` и удали его (вместе с `-wal`/`-shm`) — при следующем запуске создастся чистая БД с демо-данными.

- 4 проекта: Active, UnderModeration, Successful, Draft;
- 2 награды, 3 взноса, 4 транзакции, 1 доставка, 1 новость, 1 решение модерации;
- данные согласованы: `RaisedAmount` = сумме `Paid`-взносов.

## Что специально НЕ делали

- `Transactions`, `ModerationDecisions` — без Update/Delete: это append-only журналы.
- Нет optimistic concurrency token: для SQLite + один инстанс достаточно транзакций.
- Явные транзакции вокруг одиночного `SaveChanges` не добавляли — EF делает это сам.

## Как проверить

1. **Миграции не нужны**, просто `dotnet run --project CrowdfundingPlatform`.
2. Админ → «Внески» → изменить сумму оплаченного взноса → в БД `Projects.RaisedAmount` и сумма `Payment`-транзакции совпадают.
3. Админ → «Внески» → удалить оплаченный взнос → `RaisedAmount` уменьшился ровно на его сумму.
4. Админ → «Користувачи» → сменить роль user ↔ moderator → роль меняется без ошибок (раньше был 500).
5. Зайти `moderator@test.ua` → `/Admin` → страница «Доступ заборонено», `/Moderation` открывается.
6. Зайти `user@test.ua` → `/Admin` → «Доступ заборонено», `/Profile` открывается.
7. Заблокировать пользователя → его вход блокируется, активная сессия разлогинивается; разблокировать.
8. Проверить возврат: у активного проекта с оплаченным взносом выставить `EndDate` в прошлом → в течение минуты статус `Failed`, взнос `Refunded`, `RaisedAmount = 0`, добавлена `Refund`-транзакция.
