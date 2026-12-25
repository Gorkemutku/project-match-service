using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Sharing.Service.Data;
using Sharing.Service.Models;

namespace Sharing.Service.Controllers;

// Bir ilanın en fazla bir fotoğrafı olur.
[ApiController]
[Authorize]
[Route("api/listings")]
public sealed class PhotoController(SharingDbContext dbContext) : ControllerBase
{
    private const int MaxPhotoBytes = 3 * 1024 * 1024;

    private Guid CurrentUserId => Guid.Parse(User.FindFirst("sub")!.Value);

    [HttpGet("photos/{photoId:guid}")]
    public async Task<IActionResult> Get(Guid photoId, CancellationToken cancellationToken)
    {
        var photo = await dbContext.Photos.AsNoTracking().FirstOrDefaultAsync(p => p.Id == photoId, cancellationToken);
        if (photo is null)
        {
            return NotFound("Fotoğraf bulunamadı.");
        }

        // Fotoğraf değişince Id de değişir; bu yüzden aynı adresi tarayıcı bir gün saklayabilir.
        Response.Headers.CacheControl = "private, max-age=86400";
        Response.Headers.XContentTypeOptions = "nosniff"; // Tarayıcı dosyayı görselden başka bir şey saymasın.
        return File(photo.Content, photo.ContentType);
    }

    // Fotoğraf ekler; varsa eskisinin yerine geçer.
    [HttpPut("{listingId:guid}/photo")]
    public async Task<IActionResult> Upload(Guid listingId, IFormFile photo, CancellationToken cancellationToken)
    {
        var (listing, problem) = await FindEditableAsync(listingId, cancellationToken);
        if (listing is null)
        {
            return problem!;
        }

        if (photo.Length > MaxPhotoBytes)
        {
            return BadRequest("Fotoğraf en fazla 3 MB olabilir.");
        }

        using var buffer = new MemoryStream();
        await photo.CopyToAsync(buffer, cancellationToken);
        var content = buffer.ToArray();

        var contentType = DetectImageType(content);
        if (contentType is null)
        {
            return BadRequest("Yalnızca JPG, PNG veya WEBP fotoğraf yüklenebilir.");
        }

        // Eskisini silme ve yenisini ekleme birlikte olur ya da hiç olmaz.
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        await dbContext.Photos.Where(p => p.ListingId == listingId).ExecuteDeleteAsync(cancellationToken);

        var newPhoto = new ListingPhoto { ListingId = listingId, Content = content, ContentType = contentType };
        dbContext.Photos.Add(newPhoto);
        listing.PhotoId = newPhoto.Id;

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            return Conflict("Bu ilana aynı anda başka bir fotoğraf yüklendi. Tekrar deneyin.");
        }

        await transaction.CommitAsync(cancellationToken);
        return NoContent();
    }

    [HttpDelete("{listingId:guid}/photo")]
    public async Task<IActionResult> Delete(Guid listingId, CancellationToken cancellationToken)
    {
        var (listing, problem) = await FindEditableAsync(listingId, cancellationToken);
        if (listing is null)
        {
            return problem!;
        }

        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        await dbContext.Photos.Where(p => p.ListingId == listingId).ExecuteDeleteAsync(cancellationToken);
        listing.PhotoId = null;
        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return NoContent();
    }

    private async Task<(Listing? Listing, IActionResult? Problem)> FindEditableAsync(
        Guid listingId,
        CancellationToken cancellationToken)
    {
        var listing = await dbContext.Listings.FirstOrDefaultAsync(l => l.Id == listingId, cancellationToken);
        if (listing is null)
        {
            return (null, NotFound("İlan bulunamadı."));
        }

        if (listing.OwnerUserId != CurrentUserId)
        {
            return (null, Forbid());
        }

        return listing.Status == ListingStatus.Open
            ? (listing, null)
            : (null, Conflict("Kapalı ilan düzenlenemez. Önce ilanı yeniden açın."));
    }

    // Dosya adı "foto.jpg" yazsa da içi başka olabilir; türü dosyanın ilk baytlarından anlarız.
    private static string? DetectImageType(ReadOnlySpan<byte> content)
    {
        if (content.StartsWith((ReadOnlySpan<byte>)[0xFF, 0xD8, 0xFF]))
        {
            return "image/jpeg";
        }

        if (content.StartsWith((ReadOnlySpan<byte>)[0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A]))
        {
            return "image/png";
        }

        return content.Length > 12 && content.StartsWith("RIFF"u8) && content[8..].StartsWith("WEBP"u8)
            ? "image/webp"
            : null;
    }
}
