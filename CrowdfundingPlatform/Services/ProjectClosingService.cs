using CrowdfundingPlatform.Data;
using CrowdfundingPlatform.Models.Entities;
using CrowdfundingPlatform.Models.Enums;
using Microsoft.EntityFrameworkCore;

namespace CrowdfundingPlatform.Services;

public class ProjectClosingService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<ProjectClosingService> _logger;

    public ProjectClosingService(IServiceScopeFactory scopeFactory, ILogger<ProjectClosingService> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("ProjectClosingService запущено.");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ProcessExpiredProjectsAsync(stoppingToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Помилка при обробці завершених проєктів.");
            }

            await Task.Delay(TimeSpan.FromMinutes(1), stoppingToken);
        }
    }

    private async Task ProcessExpiredProjectsAsync(CancellationToken ct)
    {
        using var scope = _scopeFactory.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        // усі проєкти обробляються в одній транзакції: або всі зміни збережено,
        // або жодної (Atomicity)
        await using var transaction = await context.Database.BeginTransactionAsync(ct);

        var expiredProjects = await context.Projects
            .Include(p => p.Contributions)
                .ThenInclude(c => c.Reward)
            .Where(p => p.Status == ProjectStatus.Active && p.EndDate != null && p.EndDate <= DateTime.UtcNow)
            .ToListAsync(ct);

        foreach (var project in expiredProjects)
        {
            project.CloseProject();

            if (project.Status == ProjectStatus.Failed)
            {
                // повернення коштів для all or nothing
                foreach (var contribution in project.Contributions
                    .Where(c => c.Status == ContributionStatus.Paid))
                {
                    contribution.Refund();

                    if (contribution.Reward != null)
                    {
                        contribution.Reward.Release(contribution.RewardQuantity);
                    }

                    context.Transactions.Add(new Transaction
                    {
                        ContributionId = contribution.Id,
                        Amount = contribution.Amount,
                        Currency = contribution.Currency,
                        Type = TransactionType.Refund,
                        Status = TransactionStatus.Succeeded,
                        ExternalPaymentId = $"REFUND-{Guid.NewGuid().ToString("N")[..8].ToUpper()}",
                        CreatedAt = DateTime.UtcNow
                    });
                }

                // після повернень зібрана сума перераховується з оплачених внесків
                project.RaisedAmount = project.Contributions
                    .Where(c => c.Status == ContributionStatus.Paid)
                    .Sum(c => c.Amount);

                _logger.LogInformation("Проєкт {ProjectId} '{Title}' завершено як Failed. Оформлено повернення.",
                    project.Id, project.Title);
            }
            else if (project.Status == ProjectStatus.Successful)
            {
                // виплата автору
                context.Transactions.Add(new Transaction
                {
                    ProjectId = project.Id,
                    Amount = project.RaisedAmount,
                    Currency = project.Currency,
                    Type = TransactionType.Payout,
                    Status = TransactionStatus.Succeeded,
                    ExternalPaymentId = $"PAYOUT-{Guid.NewGuid().ToString("N")[..8].ToUpper()}",
                    CreatedAt = DateTime.UtcNow
                });

                _logger.LogInformation("Проєкт {ProjectId} '{Title}' завершено як Successful. Виплата автору: {Amount} {Currency}.",
                    project.Id, project.Title, project.RaisedAmount, project.Currency);
            }
        }

        await context.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
    }
}
