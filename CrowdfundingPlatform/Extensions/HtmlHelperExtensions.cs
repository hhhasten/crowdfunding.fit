using CrowdfundingPlatform.Models.Enums;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace CrowdfundingPlatform.Extensions;

public static class HtmlHelperExtensions
{
    public static string ProjectStatusText(this IHtmlHelper html, ProjectStatus status)
        => status switch
        {
            ProjectStatus.Draft => "Чернетка",
            ProjectStatus.UnderModeration => "На модерації",
            ProjectStatus.NeedsRevision => "На доопрацюванні",
            ProjectStatus.AwaitingStart => "Очікує запуску",
            ProjectStatus.Active => "Активний",
            ProjectStatus.Successful => "Успішно завершено",
            ProjectStatus.Failed => "Не досяг цілі",
            ProjectStatus.Blocked => "Заблоковано",
            _ => status.ToString()
        };

    public static string ModerationVerdictText(this IHtmlHelper html, ModerationVerdict verdict)
        => verdict switch
        {
            ModerationVerdict.Approved => "Схвалено",
            ModerationVerdict.NeedsRevision => "На доопрацювання",
            ModerationVerdict.Rejected => "Відхилено",
            _ => verdict.ToString()
        };

    public static string DeliveryStatusText(this IHtmlHelper html, DeliveryStatus status)
        => status switch
        {
            DeliveryStatus.AwaitingShipment => "Очікує відправки",
            DeliveryStatus.Shipped => "Відправлено",
            DeliveryStatus.Delivered => "Отримано",
            _ => status.ToString()
        };

    public static string ContributionStatusText(this IHtmlHelper html, ContributionStatus status)
        => status switch
        {
            ContributionStatus.PendingPayment => "Очікує оплати",
            ContributionStatus.Paid => "Оплачено",
            ContributionStatus.Refunded => "Повернено",
            ContributionStatus.Cancelled => "Скасовано",
            _ => status.ToString()
        };

    public static string FundingModelText(this IHtmlHelper html, FundingModel model)
        => model switch
        {
            FundingModel.AllOrNothing => "Все або нічого",
            FundingModel.Flexible => "Гнучка (KeepItAll)",
            _ => model.ToString()
        };
}