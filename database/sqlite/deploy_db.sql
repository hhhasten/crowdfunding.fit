-- ============================================================================
-- Файл розгортання бази даних
-- Проєкт: CrowdfundingPlatform
-- СУБД: SQLite
-- ============================================================================

PRAGMA foreign_keys = ON;

-- ----------------------------------------------------------------------------
-- 1. ТАБЛИЦІ
-- ----------------------------------------------------------------------------
-- Таблиці ASP.NET Core Identity
-- ----------------------------------------------------------------------------

CREATE TABLE IF NOT EXISTS "AspNetRoles" (
    "Id" TEXT NOT NULL CONSTRAINT "PK_AspNetRoles" PRIMARY KEY,
    "Name" TEXT NULL,
    "NormalizedName" TEXT NULL,
    "ConcurrencyStamp" TEXT NULL
);

CREATE TABLE IF NOT EXISTS "AspNetUsers" (
    "Id" TEXT NOT NULL CONSTRAINT "PK_AspNetUsers" PRIMARY KEY,
    "AvatarUrl" TEXT NULL,
    "IsBlocked" INTEGER NOT NULL DEFAULT 0,
    "RegisteredAt" TEXT NOT NULL,
    "UserName" TEXT NULL,
    "NormalizedUserName" TEXT NULL,
    "Email" TEXT NULL,
    "NormalizedEmail" TEXT NULL,
    "EmailConfirmed" INTEGER NOT NULL DEFAULT 0,
    "PasswordHash" TEXT NULL,
    "SecurityStamp" TEXT NULL,
    "ConcurrencyStamp" TEXT NULL,
    "PhoneNumber" TEXT NULL,
    "PhoneNumberConfirmed" INTEGER NOT NULL DEFAULT 0,
    "TwoFactorEnabled" INTEGER NOT NULL DEFAULT 0,
    "LockoutEnd" TEXT NULL,
    "LockoutEnabled" INTEGER NOT NULL DEFAULT 1,
    "AccessFailedCount" INTEGER NOT NULL DEFAULT 0
);

CREATE TABLE IF NOT EXISTS "AspNetRoleClaims" (
    "Id" INTEGER NOT NULL CONSTRAINT "PK_AspNetRoleClaims" PRIMARY KEY AUTOINCREMENT,
    "RoleId" TEXT NOT NULL,
    "ClaimType" TEXT NULL,
    "ClaimValue" TEXT NULL,
    CONSTRAINT "FK_AspNetRoleClaims_AspNetRoles_RoleId" FOREIGN KEY ("RoleId")
        REFERENCES "AspNetRoles" ("Id") ON DELETE CASCADE
);

CREATE TABLE IF NOT EXISTS "AspNetUserClaims" (
    "Id" INTEGER NOT NULL CONSTRAINT "PK_AspNetUserClaims" PRIMARY KEY AUTOINCREMENT,
    "UserId" TEXT NOT NULL,
    "ClaimType" TEXT NULL,
    "ClaimValue" TEXT NULL,
    CONSTRAINT "FK_AspNetUserClaims_AspNetUsers_UserId" FOREIGN KEY ("UserId")
        REFERENCES "AspNetUsers" ("Id") ON DELETE CASCADE
);

CREATE TABLE IF NOT EXISTS "AspNetUserLogins" (
    "LoginProvider" TEXT NOT NULL,
    "ProviderKey" TEXT NOT NULL,
    "ProviderDisplayName" TEXT NULL,
    "UserId" TEXT NOT NULL,
    CONSTRAINT "PK_AspNetUserLogins" PRIMARY KEY ("LoginProvider", "ProviderKey"),
    CONSTRAINT "FK_AspNetUserLogins_AspNetUsers_UserId" FOREIGN KEY ("UserId")
        REFERENCES "AspNetUsers" ("Id") ON DELETE CASCADE
);

CREATE TABLE IF NOT EXISTS "AspNetUserRoles" (
    "UserId" TEXT NOT NULL,
    "RoleId" TEXT NOT NULL,
    CONSTRAINT "PK_AspNetUserRoles" PRIMARY KEY ("UserId", "RoleId"),
    CONSTRAINT "FK_AspNetUserRoles_AspNetRoles_RoleId" FOREIGN KEY ("RoleId")
        REFERENCES "AspNetRoles" ("Id") ON DELETE CASCADE,
    CONSTRAINT "FK_AspNetUserRoles_AspNetUsers_UserId" FOREIGN KEY ("UserId")
        REFERENCES "AspNetUsers" ("Id") ON DELETE CASCADE
);

CREATE TABLE IF NOT EXISTS "AspNetUserTokens" (
    "UserId" TEXT NOT NULL,
    "LoginProvider" TEXT NOT NULL,
    "Name" TEXT NOT NULL,
    "Value" TEXT NULL,
    CONSTRAINT "PK_AspNetUserTokens" PRIMARY KEY ("UserId", "LoginProvider", "Name"),
    CONSTRAINT "FK_AspNetUserTokens_AspNetUsers_UserId" FOREIGN KEY ("UserId")
        REFERENCES "AspNetUsers" ("Id") ON DELETE CASCADE
);

-- ----------------------------------------------------------------------------
-- Прикладні таблиці
-- ----------------------------------------------------------------------------

-- Категорії краудфандингових проєктів
CREATE TABLE IF NOT EXISTS "Categories" (
    "Id" INTEGER NOT NULL CONSTRAINT "PK_Categories" PRIMARY KEY AUTOINCREMENT,
    "Name" TEXT NOT NULL,
    "Description" TEXT NULL
);

-- Проєкти
CREATE TABLE IF NOT EXISTS "Projects" (
    "Id" INTEGER NOT NULL CONSTRAINT "PK_Projects" PRIMARY KEY AUTOINCREMENT,
    "Title" TEXT NOT NULL,
    "Description" TEXT NOT NULL,
    "GoalAmount" TEXT NOT NULL,        -- decimal зберігається як TEXT (EF Core + SQLite)
    "RaisedAmount" TEXT NOT NULL,
    "Currency" INTEGER NOT NULL,       -- 0 = UAH, 1 = USD, 2 = EUR
    "FundingModel" INTEGER NOT NULL,   -- 0 = AllOrNothing, 1 = Flexible
    "Status" INTEGER NOT NULL,         -- 0..7 (ProjectStatus)
    "CreatedAt" TEXT NOT NULL,
    "StartDate" TEXT NULL,
    "EndDate" TEXT NULL,
    "DurationDays" INTEGER NOT NULL DEFAULT 30,
    "AuthorId" TEXT NOT NULL,
    "CategoryId" INTEGER NOT NULL,
    CONSTRAINT "FK_Projects_AspNetUsers_AuthorId" FOREIGN KEY ("AuthorId")
        REFERENCES "AspNetUsers" ("Id") ON DELETE RESTRICT,
    CONSTRAINT "FK_Projects_Categories_CategoryId" FOREIGN KEY ("CategoryId")
        REFERENCES "Categories" ("Id") ON DELETE CASCADE,
    CONSTRAINT "CHK_Projects_GoalAmount" CHECK (CAST("GoalAmount" AS REAL) > 0),
    CONSTRAINT "CHK_Projects_RaisedAmount" CHECK (CAST("RaisedAmount" AS REAL) >= 0),
    CONSTRAINT "CHK_Projects_DurationDays" CHECK ("DurationDays" BETWEEN 7 AND 90)
);

-- Винагороди за внески
CREATE TABLE IF NOT EXISTS "Rewards" (
    "Id" INTEGER NOT NULL CONSTRAINT "PK_Rewards" PRIMARY KEY AUTOINCREMENT,
    "Title" TEXT NOT NULL,
    "Description" TEXT NOT NULL,
    "MinAmount" TEXT NOT NULL,
    "RequiresDelivery" INTEGER NOT NULL DEFAULT 0,
    "QuantityLimit" INTEGER NULL,
    "QuantityReserved" INTEGER NOT NULL DEFAULT 0,
    "EstimatedDeliveryDate" TEXT NULL,
    "IsAvailable" INTEGER NOT NULL DEFAULT 1,
    "ProjectId" INTEGER NOT NULL,
    CONSTRAINT "FK_Rewards_Projects_ProjectId" FOREIGN KEY ("ProjectId")
        REFERENCES "Projects" ("Id") ON DELETE CASCADE,
    CONSTRAINT "CHK_Rewards_MinAmount" CHECK (CAST("MinAmount" AS REAL) > 0),
    CONSTRAINT "CHK_Rewards_Quantity" CHECK (
        "QuantityReserved" >= 0
        AND ("QuantityLimit" IS NULL OR "QuantityReserved" <= "QuantityLimit")
    )
);

-- Внески спонсорів
CREATE TABLE IF NOT EXISTS "Contributions" (
    "Id" INTEGER NOT NULL CONSTRAINT "PK_Contributions" PRIMARY KEY AUTOINCREMENT,
    "Amount" TEXT NOT NULL,
    "Currency" INTEGER NOT NULL,
    "RewardQuantity" INTEGER NOT NULL DEFAULT 1,
    "Status" INTEGER NOT NULL,         -- 0 = PendingPayment, 1 = Paid, 2 = Refunded, 3 = Cancelled
    "CreatedAt" TEXT NOT NULL,
    "SponsorId" TEXT NOT NULL,
    "ProjectId" INTEGER NOT NULL,
    "RewardId" INTEGER NULL,
    CONSTRAINT "FK_Contributions_AspNetUsers_SponsorId" FOREIGN KEY ("SponsorId")
        REFERENCES "AspNetUsers" ("Id") ON DELETE RESTRICT,
    CONSTRAINT "FK_Contributions_Projects_ProjectId" FOREIGN KEY ("ProjectId")
        REFERENCES "Projects" ("Id") ON DELETE CASCADE,
    CONSTRAINT "FK_Contributions_Rewards_RewardId" FOREIGN KEY ("RewardId")
        REFERENCES "Rewards" ("Id"),
    CONSTRAINT "CHK_Contributions_Amount" CHECK (CAST("Amount" AS REAL) > 0),
    CONSTRAINT "CHK_Contributions_RewardQuantity" CHECK ("RewardQuantity" >= 0)
);

-- Дані доставки для внесків із фізичною винагородою
CREATE TABLE IF NOT EXISTS "DeliveryDetails" (
    "Id" INTEGER NOT NULL CONSTRAINT "PK_DeliveryDetails" PRIMARY KEY AUTOINCREMENT,
    "RecipientFullName" TEXT NOT NULL,
    "Phone" TEXT NOT NULL,
    "City" TEXT NOT NULL,
    "AddressOrBranch" TEXT NOT NULL,
    "TrackingNumber" TEXT NULL,
    "Status" INTEGER NOT NULL,         -- 0 = AwaitingShipment, 1 = Shipped, 2 = Delivered
    "ShippedDate" TEXT NULL,
    "DeliveredDate" TEXT NULL,
    "ContributionId" INTEGER NOT NULL,
    CONSTRAINT "FK_DeliveryDetails_Contributions_ContributionId" FOREIGN KEY ("ContributionId")
        REFERENCES "Contributions" ("Id") ON DELETE CASCADE
);

-- Історія модерації проєктів
CREATE TABLE IF NOT EXISTS "ModerationDecisions" (
    "Id" INTEGER NOT NULL CONSTRAINT "PK_ModerationDecisions" PRIMARY KEY AUTOINCREMENT,
    "Verdict" INTEGER NOT NULL,        -- 0 = Approved, 1 = NeedsRevision, 2 = Rejected
    "Comment" TEXT NOT NULL,
    "DecisionDate" TEXT NOT NULL,
    "ProjectId" INTEGER NOT NULL,
    "ModeratorId" TEXT NOT NULL,
    CONSTRAINT "FK_ModerationDecisions_AspNetUsers_ModeratorId" FOREIGN KEY ("ModeratorId")
        REFERENCES "AspNetUsers" ("Id") ON DELETE RESTRICT,
    CONSTRAINT "FK_ModerationDecisions_Projects_ProjectId" FOREIGN KEY ("ProjectId")
        REFERENCES "Projects" ("Id") ON DELETE CASCADE
);

-- Новинки / оновлення проєктів
CREATE TABLE IF NOT EXISTS "ProjectUpdates" (
    "Id" INTEGER NOT NULL CONSTRAINT "PK_ProjectUpdates" PRIMARY KEY AUTOINCREMENT,
    "Title" TEXT NOT NULL,
    "Content" TEXT NOT NULL,
    "IsSponsorsOnly" INTEGER NOT NULL DEFAULT 0,
    "PublishedDate" TEXT NOT NULL,
    "ProjectId" INTEGER NOT NULL,
    CONSTRAINT "FK_ProjectUpdates_Projects_ProjectId" FOREIGN KEY ("ProjectId")
        REFERENCES "Projects" ("Id") ON DELETE CASCADE
);

-- Фінансові транзакції (платежі, повернення, виплати авторам)
CREATE TABLE IF NOT EXISTS "Transactions" (
    "Id" INTEGER NOT NULL CONSTRAINT "PK_Transactions" PRIMARY KEY AUTOINCREMENT,
    "ExternalPaymentId" TEXT NULL,
    "Amount" TEXT NOT NULL,
    "Currency" INTEGER NOT NULL,
    "Type" INTEGER NOT NULL,           -- 0 = Payment, 1 = Refund, 2 = Payout
    "Status" INTEGER NOT NULL,         -- 0 = Processing, 1 = Succeeded, 2 = Failed
    "CreatedAt" TEXT NOT NULL,
    "ContributionId" INTEGER NULL,
    "ProjectId" INTEGER NULL,
    CONSTRAINT "FK_Transactions_Contributions_ContributionId" FOREIGN KEY ("ContributionId")
        REFERENCES "Contributions" ("Id"),
    CONSTRAINT "FK_Transactions_Projects_ProjectId" FOREIGN KEY ("ProjectId")
        REFERENCES "Projects" ("Id") ON DELETE RESTRICT,
    CONSTRAINT "CHK_Transactions_Amount" CHECK (CAST("Amount" AS REAL) > 0)
);

-- Журнал подій (заповнюється тригерами)
CREATE TABLE IF NOT EXISTS "AuditLog" (
    "Id" INTEGER NOT NULL CONSTRAINT "PK_AuditLog" PRIMARY KEY AUTOINCREMENT,
    "EventType" TEXT NOT NULL,
    "TableName" TEXT NOT NULL,
    "RecordId" INTEGER NOT NULL,
    "Details" TEXT NOT NULL,
    "CreatedAt" TEXT NOT NULL DEFAULT (datetime('now'))
);

-- Службові таблиці EF Core (щоб застосунок не намагався створити схему повторно)
CREATE TABLE IF NOT EXISTS "__EFMigrationsHistory" (
    "MigrationId" TEXT NOT NULL CONSTRAINT "PK___EFMigrationsHistory" PRIMARY KEY,
    "ProductVersion" TEXT NOT NULL
);

CREATE TABLE IF NOT EXISTS "__EFMigrationsLock" (
    "Id" INTEGER NOT NULL CONSTRAINT "PK___EFMigrationsLock" PRIMARY KEY,
    "Timestamp" TEXT NOT NULL
);

-- ----------------------------------------------------------------------------
-- 2. ІНДЕКСИ
-- ----------------------------------------------------------------------------

CREATE UNIQUE INDEX IF NOT EXISTS "RoleNameIndex" ON "AspNetRoles" ("NormalizedName");
CREATE UNIQUE INDEX IF NOT EXISTS "UserNameIndex" ON "AspNetUsers" ("NormalizedUserName");
CREATE INDEX IF NOT EXISTS "EmailIndex" ON "AspNetUsers" ("NormalizedEmail");
CREATE INDEX IF NOT EXISTS "IX_AspNetRoleClaims_RoleId" ON "AspNetRoleClaims" ("RoleId");
CREATE INDEX IF NOT EXISTS "IX_AspNetUserClaims_UserId" ON "AspNetUserClaims" ("UserId");
CREATE INDEX IF NOT EXISTS "IX_AspNetUserLogins_UserId" ON "AspNetUserLogins" ("UserId");
CREATE INDEX IF NOT EXISTS "IX_AspNetUserRoles_RoleId" ON "AspNetUserRoles" ("RoleId");

CREATE INDEX IF NOT EXISTS "IX_Projects_AuthorId" ON "Projects" ("AuthorId");
CREATE INDEX IF NOT EXISTS "IX_Projects_CategoryId" ON "Projects" ("CategoryId");
CREATE INDEX IF NOT EXISTS "IX_Projects_Status" ON "Projects" ("Status");
CREATE INDEX IF NOT EXISTS "IX_Projects_EndDate" ON "Projects" ("EndDate");

CREATE INDEX IF NOT EXISTS "IX_Rewards_ProjectId" ON "Rewards" ("ProjectId");

CREATE INDEX IF NOT EXISTS "IX_Contributions_ProjectId" ON "Contributions" ("ProjectId");
CREATE INDEX IF NOT EXISTS "IX_Contributions_SponsorId" ON "Contributions" ("SponsorId");
CREATE INDEX IF NOT EXISTS "IX_Contributions_RewardId" ON "Contributions" ("RewardId");
CREATE INDEX IF NOT EXISTS "IX_Contributions_Status" ON "Contributions" ("Status");

CREATE UNIQUE INDEX IF NOT EXISTS "IX_DeliveryDetails_ContributionId"
    ON "DeliveryDetails" ("ContributionId");

CREATE INDEX IF NOT EXISTS "IX_ModerationDecisions_ProjectId" ON "ModerationDecisions" ("ProjectId");
CREATE INDEX IF NOT EXISTS "IX_ModerationDecisions_ModeratorId" ON "ModerationDecisions" ("ModeratorId");

CREATE INDEX IF NOT EXISTS "IX_ProjectUpdates_ProjectId" ON "ProjectUpdates" ("ProjectId");

CREATE INDEX IF NOT EXISTS "IX_Transactions_ContributionId" ON "Transactions" ("ContributionId");
CREATE INDEX IF NOT EXISTS "IX_Transactions_ProjectId" ON "Transactions" ("ProjectId");

-- ----------------------------------------------------------------------------
-- 3. ТРИГЕРИ
-- ----------------------------------------------------------------------------

-- Тригер 1: сума внеску повинна бути додатною
DROP TRIGGER IF EXISTS "trg_contribution_validate_amount";
CREATE TRIGGER "trg_contribution_validate_amount"
BEFORE INSERT ON "Contributions"
FOR EACH ROW
WHEN CAST(NEW."Amount" AS REAL) <= 0
BEGIN
    SELECT RAISE(ABORT, 'Сума внеску повинна бути більшою за 0');
END;

-- Тригер 2: кількість винагород не може бути від'ємною
DROP TRIGGER IF EXISTS "trg_contribution_validate_reward_quantity";
CREATE TRIGGER "trg_contribution_validate_reward_quantity"
BEFORE INSERT ON "Contributions"
FOR EACH ROW
WHEN NEW."RewardQuantity" < 0
BEGIN
    SELECT RAISE(ABORT, 'Кількість винагород не може бути від''ємною');
END;

-- Тригер 3: журналювання створення внеску
DROP TRIGGER IF EXISTS "trg_contribution_after_insert";
CREATE TRIGGER "trg_contribution_after_insert"
AFTER INSERT ON "Contributions"
FOR EACH ROW
BEGIN
    INSERT INTO "AuditLog" ("EventType", "TableName", "RecordId", "Details")
    VALUES (
        'CONTRIBUTION_CREATED',
        'Contributions',
        NEW."Id",
        'Створено внесок на суму ' || NEW."Amount" || ' (проєкт #' || NEW."ProjectId" || ')'
    );
END;

-- Тригер 4: журналювання зміни статусу внеску
DROP TRIGGER IF EXISTS "trg_contribution_after_status_update";
CREATE TRIGGER "trg_contribution_after_status_update"
AFTER UPDATE OF "Status" ON "Contributions"
FOR EACH ROW
WHEN OLD."Status" <> NEW."Status"
BEGIN
    INSERT INTO "AuditLog" ("EventType", "TableName", "RecordId", "Details")
    VALUES (
        'CONTRIBUTION_STATUS_CHANGED',
        'Contributions',
        NEW."Id",
        'Статус внеску змінено з ' || OLD."Status" || ' на ' || NEW."Status"
    );
END;

-- Тригер 5: журналювання фінансових транзакцій
DROP TRIGGER IF EXISTS "trg_transaction_after_insert";
CREATE TRIGGER "trg_transaction_after_insert"
AFTER INSERT ON "Transactions"
FOR EACH ROW
BEGIN
    INSERT INTO "AuditLog" ("EventType", "TableName", "RecordId", "Details")
    VALUES (
        CASE NEW."Type"
            WHEN 0 THEN 'PAYMENT_CREATED'
            WHEN 1 THEN 'REFUND_CREATED'
            WHEN 2 THEN 'PAYOUT_CREATED'
            ELSE 'TRANSACTION_CREATED'
        END,
        'Transactions',
        NEW."Id",
        'Транзакція на суму ' || NEW."Amount" || ', статус ' || NEW."Status"
    );
END;

-- Тригер 6: заборона видалення проєкту, до якого вже є внески
DROP TRIGGER IF EXISTS "trg_project_prevent_delete_with_contributions";
CREATE TRIGGER "trg_project_prevent_delete_with_contributions"
BEFORE DELETE ON "Projects"
FOR EACH ROW
WHEN EXISTS (SELECT 1 FROM "Contributions" WHERE "ProjectId" = OLD."Id")
BEGIN
    SELECT RAISE(ABORT, 'Неможливо видалити проєкт, до якого вже є внески');
END;

-- Тригер 7: заборона зменшення зібраної суми нижче нуля
DROP TRIGGER IF EXISTS "trg_project_validate_raised_amount";
CREATE TRIGGER "trg_project_validate_raised_amount"
BEFORE UPDATE OF "RaisedAmount" ON "Projects"
FOR EACH ROW
WHEN CAST(NEW."RaisedAmount" AS REAL) < 0
BEGIN
    SELECT RAISE(ABORT, 'Зібрана сума не може бути від''ємною');
END;

-- ----------------------------------------------------------------------------
-- 4. ПРЕДСТАВЛЕННЯ (VIEWS)
-- ----------------------------------------------------------------------------

DROP VIEW IF EXISTS "v_project_summary";
CREATE VIEW "v_project_summary" AS
SELECT
    p."Id"                                                    AS "ProjectId",
    p."Title"                                                 AS "Title",
    c."Name"                                                  AS "CategoryName",
    u."Email"                                                 AS "AuthorEmail",
    p."GoalAmount"                                            AS "GoalAmount",
    p."RaisedAmount"                                          AS "RaisedAmount",
    ROUND(CAST(p."RaisedAmount" AS REAL) * 100.0
          / CAST(p."GoalAmount" AS REAL), 2)                  AS "ProgressPercent",
    p."Status"                                                AS "Status",
    p."StartDate"                                             AS "StartDate",
    p."EndDate"                                               AS "EndDate",
    COUNT(DISTINCT ct."Id")                                   AS "ContributionsCount"
FROM "Projects" p
JOIN "Categories" c       ON c."Id" = p."CategoryId"
JOIN "AspNetUsers" u      ON u."Id" = p."AuthorId"
LEFT JOIN "Contributions" ct ON ct."ProjectId" = p."Id"
GROUP BY p."Id", p."Title", c."Name", u."Email",
         p."GoalAmount", p."RaisedAmount", p."Status",
         p."StartDate", p."EndDate";

DROP VIEW IF EXISTS "v_active_projects";
CREATE VIEW "v_active_projects" AS
SELECT
    p."Id"          AS "ProjectId",
    p."Title"       AS "Title",
    c."Name"        AS "CategoryName",
    p."GoalAmount"  AS "GoalAmount",
    p."RaisedAmount" AS "RaisedAmount",
    p."EndDate"     AS "EndDate"
FROM "Projects" p
JOIN "Categories" c ON c."Id" = p."CategoryId"
WHERE p."Status" = 4;   -- ProjectStatus.Active

DROP VIEW IF EXISTS "v_sponsor_summary";
CREATE VIEW "v_sponsor_summary" AS
SELECT
    u."Id"                                              AS "SponsorId",
    COALESCE(u."UserName", u."Email")                   AS "SponsorName",
    COUNT(ct."Id")                                      AS "ContributionsCount",
    COALESCE(SUM(CASE WHEN ct."Status" = 1
                      THEN CAST(ct."Amount" AS REAL)
                      ELSE 0 END), 0)                   AS "TotalPaid"
FROM "AspNetUsers" u
LEFT JOIN "Contributions" ct ON ct."SponsorId" = u."Id"
GROUP BY u."Id", u."UserName", u."Email";

DROP VIEW IF EXISTS "v_reward_availability";
CREATE VIEW "v_reward_availability" AS
SELECT
    r."Id"          AS "RewardId",
    r."Title"       AS "Title",
    p."Title"       AS "ProjectTitle",
    r."MinAmount"   AS "MinAmount",
    r."QuantityLimit" AS "QuantityLimit",
    r."QuantityReserved" AS "QuantityReserved",
    CASE
        WHEN r."QuantityLimit" IS NULL THEN NULL
        ELSE r."QuantityLimit" - r."QuantityReserved"
    END             AS "QuantityLeft",
    r."IsAvailable" AS "IsAvailable"
FROM "Rewards" r
JOIN "Projects" p ON p."Id" = r."ProjectId";

-- ----------------------------------------------------------------------------
-- 5. ПОЧАТКОВІ ДАНІ
-- ----------------------------------------------------------------------------

-- Службовий запис EF Core: міграція вже застосована
INSERT OR IGNORE INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20261015192143_InitialCreate', '10.0.12');

-- Ролі
INSERT OR IGNORE INTO "AspNetRoles" ("Id", "Name", "NormalizedName", "ConcurrencyStamp") VALUES
    ('aaaaaaaa-0000-0000-0000-000000000001', 'Admin',     'ADMIN',     'role-admin'),
    ('aaaaaaaa-0000-0000-0000-000000000002', 'Moderator', 'MODERATOR', 'role-moderator'),
    ('aaaaaaaa-0000-0000-0000-000000000003', 'User',      'USER',      'role-user');

-- Користувачі.
-- Пароль для всіх демонстраційних користувачів: admin1
-- (хеш відповідає стандартному ASP.NET Core Identity PasswordHasher)
INSERT OR IGNORE INTO "AspNetUsers" (
    "Id", "AvatarUrl", "IsBlocked", "RegisteredAt",
    "UserName", "NormalizedUserName", "Email", "NormalizedEmail",
    "EmailConfirmed", "PasswordHash", "SecurityStamp", "ConcurrencyStamp",
    "PhoneNumber", "PhoneNumberConfirmed", "TwoFactorEnabled",
    "LockoutEnd", "LockoutEnabled", "AccessFailedCount"
) VALUES
    ('11111111-1111-1111-1111-111111111111', NULL, 0, '2026-10-01 09:00:00',
     'admin@test.ua', 'ADMIN@TEST.UA', 'admin@test.ua', 'ADMIN@TEST.UA',
     1, 'AQAAAAIAAYagAAAAEP0Ez2eTDy1FUibqHlG9oOTHLpgqF3IRFiC1tLLADangvId5GMbGXOmahFG8cyDGXQ==',
     'MWGOWZZX2UPG47E2G2FPRYVHBFORNZIG', '662f1bbf-2672-418f-8e02-0e04ffe08b3e',
     NULL, 0, 0, NULL, 1, 0),
    ('22222222-2222-2222-2222-222222222222', NULL, 0, '2026-10-02 10:00:00',
     'author@test.ua', 'AUTHOR@TEST.UA', 'author@test.ua', 'AUTHOR@TEST.UA',
     1, 'AQAAAAIAAYagAAAAEP0Ez2eTDy1FUibqHlG9oOTHLpgqF3IRFiC1tLLADangvId5GMbGXOmahFG8cyDGXQ==',
     'AUTHOR0000000000000000000000000000000001', 'author-concurrency-stamp',
     NULL, 0, 0, NULL, 1, 0),
    ('33333333-3333-3333-3333-333333333333', NULL, 0, '2026-10-03 11:00:00',
     'sponsor@test.ua', 'SPONSOR@TEST.UA', 'sponsor@test.ua', 'SPONSOR@TEST.UA',
     1, 'AQAAAAIAAYagAAAAEP0Ez2eTDy1FUibqHlG9oOTHLpgqF3IRFiC1tLLADangvId5GMbGXOmahFG8cyDGXQ==',
     'SPONSOR000000000000000000000000000000001', 'sponsor-concurrency-stamp',
     NULL, 0, 0, NULL, 1, 0);

-- Призначення ролей
INSERT OR IGNORE INTO "AspNetUserRoles" ("UserId", "RoleId") VALUES
    ('11111111-1111-1111-1111-111111111111', 'aaaaaaaa-0000-0000-0000-000000000001'),
    ('11111111-1111-1111-1111-111111111111', 'aaaaaaaa-0000-0000-0000-000000000002'),
    ('22222222-2222-2222-2222-222222222222', 'aaaaaaaa-0000-0000-0000-000000000003'),
    ('33333333-3333-3333-3333-333333333333', 'aaaaaaaa-0000-0000-0000-000000000003');

-- Категорії
INSERT OR IGNORE INTO "Categories" ("Id", "Name", "Description") VALUES
    (1, 'Технології', 'ІТ-проєкти, гаджети та програмне забезпечення'),
    (2, 'Ігри',       'Настільні та комп''ютерні ігри'),
    (3, 'Творчість',  'Музика, фільми, література та мистецтво'),
    (4, 'Соціальні',  'Благодійні та громадські ініціативи');

-- Проєкти
-- Status: 0 Draft, 1 UnderModeration, 2 NeedsRevision, 3 AwaitingStart,
--         4 Active, 5 Successful, 6 Failed, 7 Blocked
INSERT OR IGNORE INTO "Projects" (
    "Id", "Title", "Description", "GoalAmount", "RaisedAmount",
    "Currency", "FundingModel", "Status", "CreatedAt", "StartDate", "EndDate",
    "DurationDays", "AuthorId", "CategoryId"
) VALUES
    (1, 'Розумний годинник для людей з вадами зору',
        'Годинник з голосовим супроводом, тактильними позначками та GPS-трекером для людей із вадами зору.',
        '150000.0', '75000.0', 0, 0, 4,
        '2026-09-01 09:00:00', '2026-09-05 09:00:00', '2026-10-05 09:00:00',
        30, '22222222-2222-2222-2222-222222222222', 1),

    (2, 'Настільна гра «Козацька доба»',
        'Історична стратегічна гра про добу козацтва: картки, фігурки та ілюстроване поле.',
        '80000.0', '80000.0', 0, 1, 5,
        '2026-08-01 09:00:00', '2026-08-05 09:00:00', '2026-09-04 09:00:00',
        30, '22222222-2222-2222-2222-222222222222', 2),

    (3, 'Аудіокнига для дітей «Казки України»',
        'Запис професійними акторами збірки українських народних казок для дітей 4–10 років.',
        '120000.0', '0.0', 0, 0, 1,
        '2026-10-10 12:00:00', NULL, NULL,
        45, '22222222-2222-2222-2222-222222222222', 3),

    (4, 'Облаштування притулку для тварин',
        'Закупівля корму, медикаментів та будівництво теплих вольєрів для притулку в передмісті.',
        '50000.0', '0.0', 0, 1, 3,
        '2026-10-12 14:00:00', NULL, NULL,
        30, '22222222-2222-2222-2222-222222222222', 4);

-- Винагороди
INSERT OR IGNORE INTO "Rewards" (
    "Id", "Title", "Description", "MinAmount", "RequiresDelivery",
    "QuantityLimit", "QuantityReserved", "EstimatedDeliveryDate",
    "IsAvailable", "ProjectId"
) VALUES
    (1, 'Годинник із доставкою', 'Одна модель годинника з безкоштовною доставкою по Україні.',
        '500.0', 1, 100, 1, '2026-12-01 00:00:00', 1, 1),
    (2, 'Подяка в титрах', 'Ваше ім''я буде згадано на офіційному сайті проєкту.',
        '1000.0', 0, NULL, 0, NULL, 1, 1),
    (3, 'Коробка гри «Козацька доба»', 'Повний комплект настільної гри для 2–4 гравців.',
        '300.0', 1, 50, 1, '2026-10-15 00:00:00', 1, 2),
    (4, 'Цифрова аудіокнига', 'Аудіокнига у форматі MP3 із доступом назавжди.',
        '250.0', 0, NULL, 0, NULL, 1, 3);

-- Внески
-- Status: 0 PendingPayment, 1 Paid, 2 Refunded, 3 Cancelled
INSERT OR IGNORE INTO "Contributions" (
    "Id", "Amount", "Currency", "RewardQuantity", "Status", "CreatedAt",
    "SponsorId", "ProjectId", "RewardId"
) VALUES
    (1, '75000.0', 0, 0, 1, '2026-09-10 10:15:00',
        '33333333-3333-3333-3333-333333333333', 1, NULL),
    (2, '80000.0', 0, 1, 1, '2026-08-10 11:30:00',
        '22222222-2222-2222-2222-222222222222', 2, 3),
    (3, '2500.0', 0, 1, 0, '2026-10-14 16:45:00',
        '33333333-3333-3333-3333-333333333333', 1, 1);

-- Дані доставки
INSERT OR IGNORE INTO "DeliveryDetails" (
    "Id", "RecipientFullName", "Phone", "City", "AddressOrBranch",
    "TrackingNumber", "Status", "ShippedDate", "DeliveredDate", "ContributionId"
) VALUES
    (1, 'Олександр Шевченко', '+380501112233', 'Київ',
        'Відділення №12, вул. Хрещатик, 10', 'UA123456789',
        2, '2026-09-02 10:00:00', '2026-09-05 12:00:00', 2);

-- Історія модерації
INSERT OR IGNORE INTO "ModerationDecisions" (
    "Id", "Verdict", "Comment", "DecisionDate", "ProjectId", "ModeratorId"
) VALUES
    (1, 0, 'Проєкт успішно пройшов перевірку.', '2026-09-04 08:00:00',
        1, '11111111-1111-1111-1111-111111111111'),
    (2, 0, 'Проєкт успішно пройшов перевірку.', '2026-08-04 08:00:00',
        2, '11111111-1111-1111-1111-111111111111'),
    (3, 0, 'Проєкт успішно пройшов перевірку.', '2026-10-11 09:00:00',
        4, '11111111-1111-1111-1111-111111111111');

-- Оновлення проєктів
INSERT OR IGNORE INTO "ProjectUpdates" (
    "Id", "Title", "Content", "IsSponsorsOnly", "PublishedDate", "ProjectId"
) VALUES
    (1, 'Прототип готовий',
        'Ми завершили перший робочий прототип годинника та розпочали тестування.',
        0, '2026-09-20 12:00:00', 1),
    (2, 'Гру відправлено у друкарню',
        'Дякуємо всім, хто підтримав проєкт! Найближчим часом почнемо розсилку.',
        0, '2026-09-06 15:00:00', 2);

-- Фінансові транзакції
INSERT OR IGNORE INTO "Transactions" (
    "Id", "ExternalPaymentId", "Amount", "Currency", "Type", "Status",
    "CreatedAt", "ContributionId", "ProjectId"
) VALUES
    (1, 'TX-000001', '75000.0', 0, 0, 1, '2026-09-10 10:16:00', 1, NULL),
    (2, 'TX-000002', '80000.0', 0, 0, 1, '2026-08-10 11:31:00', 2, NULL),
    (3, 'PAYOUT-000001', '80000.0', 0, 2, 1, '2026-09-04 09:00:00', NULL, 2);

-- ----------------------------------------------------------------------------
-- 6. ПЕРЕВІРКА РОЗГОРТАННЯ
-- ----------------------------------------------------------------------------

-- Таблиці:
--   SELECT name FROM sqlite_master WHERE type = 'table' ORDER BY name;
-- Індекси:
--   SELECT name, tbl_name FROM sqlite_master WHERE type = 'index' AND name NOT LIKE 'sqlite_%';
-- Тригери:
--   SELECT name, tbl_name FROM sqlite_master WHERE type = 'trigger';
-- Представлення:
--   SELECT name FROM sqlite_master WHERE type = 'view';
-- Дані:
--   SELECT * FROM v_project_summary;
--   SELECT * FROM v_sponsor_summary;
--   SELECT * FROM v_reward_availability;
-- Журнал подій (заповнений тригерами):
--   SELECT * FROM AuditLog ORDER BY Id;

-- Демонстрація роботи тригерів (розкоментуйте за потреби):
--   Спроба додати внесок із некоректною сумою:
--     INSERT INTO Contributions (Amount, Currency, RewardQuantity, Status, CreatedAt, SponsorId, ProjectId)
--     VALUES ('-100', 0, 1, 0, datetime('now'), '33333333-3333-3333-3333-333333333333', 1);
--   Спроба видалити проєкт із внесками:
--     DELETE FROM Projects WHERE Id = 1;

-- ============================================================================
-- Розгортання завершено
-- ============================================================================
