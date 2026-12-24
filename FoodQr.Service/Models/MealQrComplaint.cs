using System.Text.Json.Serialization;

namespace FoodQr.Service.Models;

[JsonConverter(typeof(JsonStringEnumConverter<ComplaintReason>))]
public enum ComplaintReason
{
    AlreadyUsed, // QR daha önce kullanılmış
    InvalidQr    // QR geçersiz ya da sahte
}

public class MealQrComplaint
{
    // Bu kadar farklı kişi şikayet edince satıcı güvensiz sayılır.
    public const int UntrustedThreshold = 2;

    // Öğün bittikten sonra şikayet için tanınan süre.
    public static readonly TimeSpan GracePeriod = TimeSpan.FromHours(24);

    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid OfferId { get; set; }
    public MealQrOffer? Offer { get; set; }

    public Guid SellerUserId { get; set; }   // Şikayet edilen
    public Guid ReporterUserId { get; set; } // Şikayet eden
    public ComplaintReason Reason { get; set; }
    public DateTimeOffset CreatedAt { get; set; }

    // Yönetici geçersiz saydıysa dolu; böyle şikayetler satıcının sayısına katılmaz.
    public DateTimeOffset? DismissedAt { get; set; }
    public Guid? DismissedByUserId { get; set; }
    public string? DismissedByName { get; set; }
}
