using CrowdfundingPlatform.Models.Enums;

namespace CrowdfundingPlatform.Models.Entities;

public class DeliveryDetails
{
    public int Id { get; set; }

    public string RecipientFullName { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;
    public string AddressOrBranch { get; set; } = string.Empty;
    public string? TrackingNumber { get; set; }

    public DeliveryStatus Status { get; set; } = DeliveryStatus.AwaitingShipment;
    public DateTime? ShippedDate { get; set; }
    public DateTime? DeliveredDate { get; set; }

    public int ContributionId { get; set; }
    public Contribution Contribution { get; set; } = null!;
    
    public void ChangeRecipient(string recipientFullName, string phone)
    {
        RecipientFullName = recipientFullName;
        Phone = phone;
    }

    public void ChangeAddress(string city, string address)
    {
        City = city;
        AddressOrBranch = address;
    }

    public void RegisterTracking(string trackingNumber)
    {
        TrackingNumber = trackingNumber;
        Status = DeliveryStatus.Shipped;
        ShippedDate = DateTime.UtcNow;
    }

    public void ConfirmReceipt()
    {
        Status = DeliveryStatus.Delivered;
        DeliveredDate = DateTime.UtcNow;
    }
}