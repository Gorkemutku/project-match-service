namespace Sharing.Service.Models;

public enum ListingType
{
    Offer, // Veriyorum
    Wanted // Arıyorum
}

public enum ListingCategory
{
    Book,
    Electronics,
    CourseMaterial,
    Other
}

public enum ListingStatus
{
    Open,
    Closed // Eşya verildi ya da bulundu
}

public class Listing
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid OwnerUserId { get; set; }
    public string OwnerName { get; set; } = string.Empty;

    public ListingType Type { get; set; }
    public ListingCategory Category { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string ContactEmail { get; set; } = string.Empty; // Kişinin seçtiği adres; yalnızca seçilen kişi görür

    public Guid? PhotoId { get; set; } // Photos tablosundaki fotoğraf; yoksa null

    public ListingStatus Status { get; set; } = ListingStatus.Open;
    public DateTimeOffset CreatedAt { get; set; }

    public List<ListingRequest> Requests { get; set; } = [];

    // Açık ve henüz kimse seçilmemiş. Requests yüklenmiş olmalı (en azından seçilen).
    public bool AcceptsRequests =>
        Status == ListingStatus.Open && Requests.All(r => r.Status != RequestStatus.Accepted);
}
