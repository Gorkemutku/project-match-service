namespace Sharing.Service.Models;

// Ayrı tablo: ilanlar listelenirken fotoğrafların bütün baytları da yüklenmesin.
public class ListingPhoto
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ListingId { get; set; }
    public byte[] Content { get; set; } = [];
    public string ContentType { get; set; } = string.Empty;
}
