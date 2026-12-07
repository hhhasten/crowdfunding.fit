using CrowdfundingPlatform.Models;
using CrowdfundingPlatform.Models.Entities;
using CrowdfundingPlatform.Models.Enums;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace CrowdfundingPlatform.Data;

public static class DbSeeder
{
    public static async Task SeedAsync(IServiceProvider serviceProvider)
    {
        using var scope = serviceProvider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        
        await context.Database.MigrateAsync();

        // створюємо ролі
        string[] roles = [Roles.Admin, Roles.Moderator, Roles.User];
        foreach (var role in roles)
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                await roleManager.CreateAsync(new IdentityRole(role));
            }
        }

        // створюємо базового адміна, для тесту
        const string adminEmail = "admin@test.ua";
        var adminUser = await userManager.FindByEmailAsync(adminEmail);

        if (adminUser == null)
        {
            adminUser = new ApplicationUser
            {
                UserName = adminEmail,
                Email = adminEmail,
                EmailConfirmed = true,
                RegisteredAt = DateTime.UtcNow
            };

            var result = await userManager.CreateAsync(adminUser, "admin1");
            if (result.Succeeded)
            {
                await userManager.AddToRoleAsync(adminUser, Roles.Admin);
                await userManager.AddToRoleAsync(adminUser, Roles.Moderator);
            }
        }

        // тестові акаунти для перевірки ролей
        await EnsureUserAsync(userManager, "moderator@test.ua", "moderator1", Roles.Moderator);
        await EnsureUserAsync(userManager, "user@test.ua", "user123", Roles.User);

        // заповнимо базові категорії
        if (!await context.Categories.AnyAsync())
        {
            context.Categories.AddRange(
                new Category { Name = "Технології", Description = "ІТ-проєкти, гаджети та ПЗ" },
                new Category { Name = "Ігри", Description = "Настільні та комп'ютерні ігри" },
                new Category { Name = "Творчість", Description = "Музика, фільми, література та мистецтво" },
                new Category { Name = "Соціальні", Description = "Благодійні та громадські ініціативи" }
            );
            await context.SaveChangesAsync();
        }

        // демонстраційні дані — лише для порожньої бази
        if (!await context.Projects.AnyAsync())
        {
            await SeedDemoDataAsync(context, userManager);
        }
    }

    private static async Task EnsureUserAsync(
        UserManager<ApplicationUser> userManager,
        string email,
        string password,
        string role)
    {
        var user = await userManager.FindByEmailAsync(email);
        if (user == null)
        {
            user = new ApplicationUser
            {
                UserName = email,
                Email = email,
                EmailConfirmed = true,
                RegisteredAt = DateTime.UtcNow
            };

            var result = await userManager.CreateAsync(user, password);
            if (!result.Succeeded) return;
        }

        if (!await userManager.IsInRoleAsync(user, role))
        {
            await userManager.AddToRoleAsync(user, role);
        }
    }

    // узгоджений набір даних, щоб усі таблиці містили записи для перевірки CRUD
    private static async Task SeedDemoDataAsync(
        AppDbContext context,
        UserManager<ApplicationUser> userManager)
    {
        var author = await userManager.FindByEmailAsync("user@test.ua");
        var sponsor = await userManager.FindByEmailAsync("moderator@test.ua");
        if (author == null || sponsor == null) return;

        var tech = await context.Categories.FirstAsync(c => c.Name == "Технології");
        var games = await context.Categories.FirstAsync(c => c.Name == "Ігри");
        var art = await context.Categories.FirstAsync(c => c.Name == "Творчість");

        var now = DateTime.UtcNow;

        // 1. активний проєкт із винагородами та внесками
        var greenhouse = new Project
        {
            Title = "Розумна теплиця",
            Description = "Комплект датчиків і контролер для автоматичного поливу та клімат-контролю.",
            GoalAmount = 50000m,
            RaisedAmount = 2500m,
            Currency = Currency.UAH,
            FundingModel = FundingModel.AllOrNothing,
            Status = ProjectStatus.Active,
            CreatedAt = now.AddDays(-12),
            StartDate = now.AddDays(-10),
            EndDate = now.AddDays(20),
            DurationDays = 30,
            AuthorId = author.Id,
            Author = author,
            CategoryId = tech.Id,
            Category = tech
        };

        var thanks = new Reward
        {
            Title = "Подяка на сайті",
            Description = "Ім'я спонсора в розділі подяк.",
            MinAmount = 500m,
            RequiresDelivery = false,
            IsAvailable = true,
            Project = greenhouse
        };

        var sensors = new Reward
        {
            Title = "Комплект датчиків",
            Description = "Готовий набір датчиків вологості та температури.",
            MinAmount = 2000m,
            RequiresDelivery = true,
            QuantityLimit = 10,
            QuantityReserved = 1,
            EstimatedDeliveryDate = now.AddDays(45),
            IsAvailable = true,
            Project = greenhouse
        };

        var contribution1 = new Contribution
        {
            Project = greenhouse,
            SponsorId = sponsor.Id,
            Sponsor = sponsor,
            Reward = sensors,
            RewardQuantity = 1,
            Amount = 2000m,
            Currency = Currency.UAH,
            Status = ContributionStatus.Paid,
            CreatedAt = now.AddDays(-5)
        };

        var contribution2 = new Contribution
        {
            Project = greenhouse,
            SponsorId = sponsor.Id,
            Sponsor = sponsor,
            RewardQuantity = 0,
            Amount = 500m,
            Currency = Currency.UAH,
            Status = ContributionStatus.Paid,
            CreatedAt = now.AddDays(-3)
        };

        var delivery = new DeliveryDetails
        {
            Contribution = contribution1,
            RecipientFullName = "Пуш Владислав Сергійович",
            Phone = "+380501112233",
            City = "Київ",
            AddressOrBranch = "Відділення №12, вул. Хрещатик, 22",
            Status = DeliveryStatus.AwaitingShipment
        };

        var payment1 = new Transaction
        {
            Contribution = contribution1,
            Amount = 2000m,
            Currency = Currency.UAH,
            Type = TransactionType.Payment,
            Status = TransactionStatus.Succeeded,
            ExternalPaymentId = "TX-DEMO0001",
            CreatedAt = now.AddDays(-5)
        };

        var payment2 = new Transaction
        {
            Contribution = contribution2,
            Amount = 500m,
            Currency = Currency.UAH,
            Type = TransactionType.Payment,
            Status = TransactionStatus.Succeeded,
            ExternalPaymentId = "TX-DEMO0002",
            CreatedAt = now.AddDays(-3)
        };

        var update = new ProjectUpdate
        {
            Project = greenhouse,
            Title = "Перші прототипи готові",
            Content = "Зібрано два прототипи контролера, тривають тести в реальній теплиці.",
            IsSponsorsOnly = false,
            PublishedDate = now.AddDays(-2)
        };

        // 2. проєкт на модерації
        var boardGame = new Project
        {
            Title = "Настільна гра «Київ»",
            Description = "Стратегічна гра про історію міста для 2–5 гравців.",
            GoalAmount = 80000m,
            Currency = Currency.UAH,
            FundingModel = FundingModel.AllOrNothing,
            Status = ProjectStatus.UnderModeration,
            CreatedAt = now.AddDays(-2),
            DurationDays = 45,
            AuthorId = author.Id,
            Author = author,
            CategoryId = games.Id,
            Category = games
        };

        // 3. успішно завершений проєкт із рішенням модерації та виплатою
        var album = new Project
        {
            Title = "Альбом «Весна»",
            Description = "Запис і видання музичного альбому молодого гурту.",
            GoalAmount = 30000m,
            RaisedAmount = 30000m,
            Currency = Currency.UAH,
            FundingModel = FundingModel.AllOrNothing,
            Status = ProjectStatus.Successful,
            CreatedAt = now.AddDays(-60),
            StartDate = now.AddDays(-55),
            EndDate = now.AddDays(-5),
            DurationDays = 50,
            AuthorId = author.Id,
            Author = author,
            CategoryId = art.Id,
            Category = art
        };

        var albumContribution = new Contribution
        {
            Project = album,
            SponsorId = sponsor.Id,
            Sponsor = sponsor,
            RewardQuantity = 0,
            Amount = 30000m,
            Currency = Currency.UAH,
            Status = ContributionStatus.Paid,
            CreatedAt = now.AddDays(-40)
        };

        var albumPayment = new Transaction
        {
            Contribution = albumContribution,
            Amount = 30000m,
            Currency = Currency.UAH,
            Type = TransactionType.Payment,
            Status = TransactionStatus.Succeeded,
            ExternalPaymentId = "TX-DEMO0003",
            CreatedAt = now.AddDays(-40)
        };

        var payout = new Transaction
        {
            Project = album,
            Amount = 30000m,
            Currency = Currency.UAH,
            Type = TransactionType.Payout,
            Status = TransactionStatus.Succeeded,
            ExternalPaymentId = "PAYOUT-DEMO01",
            CreatedAt = now.AddDays(-5)
        };

        var decision = new ModerationDecision
        {
            Project = album,
            ModeratorId = sponsor.Id,
            Moderator = sponsor,
            Verdict = ModerationVerdict.Approved,
            Comment = "Проєкт відповідає правилам платформи.",
            DecisionDate = now.AddDays(-55)
        };

        // 4. чернетка
        var pythonCourse = new Project
        {
            Title = "Курс з Python",
            Description = "Серія відеолекцій із практичними завданнями для початківців.",
            GoalAmount = 20000m,
            Currency = Currency.UAH,
            FundingModel = FundingModel.Flexible,
            Status = ProjectStatus.Draft,
            CreatedAt = now.AddDays(-1),
            DurationDays = 30,
            AuthorId = author.Id,
            Author = author,
            CategoryId = tech.Id,
            Category = tech
        };

        context.Projects.AddRange(greenhouse, boardGame, album, pythonCourse);
        context.Rewards.AddRange(thanks, sensors);
        context.Contributions.AddRange(contribution1, contribution2, albumContribution);
        context.DeliveryDetails.Add(delivery);
        context.Transactions.AddRange(payment1, payment2, albumPayment, payout);
        context.ProjectUpdates.Add(update);
        context.ModerationDecisions.Add(decision);

        await context.SaveChangesAsync();
    }
}
