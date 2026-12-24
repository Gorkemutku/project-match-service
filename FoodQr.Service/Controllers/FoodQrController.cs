using System.Text.Json;
using FoodQr.Service.Contracts;
using FoodQr.Service.Data;
using FoodQr.Service.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace FoodQr.Service.Controllers;

[ApiController]
[Authorize]
[Route("api/food-qr")]
public sealed class FoodQrController(
    FoodQrDbContext dbContext,
    IWebHostEnvironment environment) : ControllerBase
{
    private static readonly HashSet<string> AllowedExtensions =
        new(StringComparer.OrdinalIgnoreCase) { ".png", ".jpg", ".jpeg", ".webp" };

    private const long MaxFileSizeBytes = 5 * 1024 * 1024;

    // İmzası doğrulanmış token'dan okunur; istemci bu değeri değiştiremez.
    private Guid CurrentUserId => Guid.Parse(User.FindFirst("sub")!.Value);
    private string CurrentUserName => User.FindFirst("name")!.Value;

    private const string ChangedMessage = "Kayıt az önce değişti. Listeyi yenileyip tekrar deneyin.";

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<FoodQrOfferListItemDto>>> GetOffers(
        [FromQuery] DateOnly? mealDate,
        CancellationToken cancellationToken)
    {
        var now = DateTimeOffset.UtcNow;
        var query = dbContext.MealQrOffers
            .AsNoTracking()
            .Where(o => o.Status == MealQrOfferStatus.Available && o.ExpiresAt > now);

        if (mealDate.HasValue)
        {
            query = query.Where(o => o.MealDate == mealDate.Value);
        }

        var items = await query
            .OrderByDescending(o => o.CreatedAt)
            .Select(o => new FoodQrOfferListItemDto(
                o.Id,
                o.SellerUserId,
                o.SellerName,
                o.MealDate,
                o.MealPeriod,
                o.DiningHall,
                o.ExpiresAt,
                o.Status,
                o.CreatedAt,
                dbContext.MealQrComplaints
                    .Where(c => c.SellerUserId == o.SellerUserId && c.DismissedAt == null)
                    .Select(c => c.ReporterUserId)
                    .Distinct()
                    .Count()))
            .ToListAsync(cancellationToken);

        return Ok(items);
    }

    [HttpGet("mine")]
    public async Task<ActionResult<IReadOnlyList<MyFoodQrOfferDto>>> GetMyOffers(CancellationToken cancellationToken)
    {
        var userId = CurrentUserId;

        var items = await dbContext.MealQrOffers
            .AsNoTracking()
            .Where(o => o.SellerUserId == userId)
            .OrderByDescending(o => o.CreatedAt)
            .Select(o => new MyFoodQrOfferDto(
                o.Id,
                o.MealDate,
                o.MealPeriod,
                o.DiningHall,
                o.ExpiresAt,
                o.Status,
                o.Requests
                    .OrderBy(r => r.CreatedAt)
                    .Select(r => new IncomingFoodQrRequestDto(r.Id, r.RequesterName, r.Status, r.CreatedAt))
                    .ToList()))
            .ToListAsync(cancellationToken);

        return Ok(items);
    }

    [HttpGet("my-requests")]
    public async Task<ActionResult<IReadOnlyList<MyFoodQrRequestDto>>> GetMyRequests(CancellationToken cancellationToken)
    {
        var userId = CurrentUserId;

        var items = await dbContext.MealQrRequests
            .AsNoTracking()
            .Where(r => r.RequesterUserId == userId)
            .OrderByDescending(r => r.CreatedAt)
            .Select(r => new
            {
                Request = r,
                Offer = r.Offer!,
                HasComplaint = dbContext.MealQrComplaints.Any(c => c.OfferId == r.OfferId && c.ReporterUserId == userId)
            })
            .ToListAsync(cancellationToken);

        var now = DateTimeOffset.UtcNow;
        return Ok(items.Select(x => new MyFoodQrRequestDto(
            x.Request.Id,
            x.Offer.Id,
            x.Offer.SellerName,
            x.Offer.MealDate,
            x.Offer.MealPeriod,
            x.Offer.DiningHall,
            x.Offer.ExpiresAt,
            x.Request.Status,
            x.Offer.Status,
            x.HasComplaint,
            CanComplain: x.Offer.BuyerUserId == userId && !x.HasComplaint && IsComplaintWindowOpen(x.Offer, now)))
            .ToList());
    }

    [HttpGet("{id:guid}/qr")]
    public async Task<IActionResult> GetQrImage(Guid id, CancellationToken cancellationToken)
    {
        var userId = CurrentUserId;

        var offer = await dbContext.MealQrOffers
            .AsNoTracking()
            .FirstOrDefaultAsync(o => o.Id == id, cancellationToken);

        if (offer is null)
        {
            return NotFound("İlan bulunamadı.");
        }

        // BuyerUserId yalnızca onay anında dolar; bekleyen veya reddedilen kişi buradan geçemez.
        if (offer.SellerUserId != userId && offer.BuyerUserId != userId)
        {
            return StatusCode(StatusCodes.Status403Forbidden, "QR görselini yalnızca ilan sahibi ve yemeği devralan kişi görebilir.");
        }

        var fullPath = GetQrFilePath(offer.QrStorageKey);
        if (!System.IO.File.Exists(fullPath))
        {
            return NotFound("QR görseli bulunamadı.");
        }

        var contentType = Path.GetExtension(fullPath).ToLowerInvariant() switch
        {
            ".png" => "image/png",
            ".webp" => "image/webp",
            _ => "image/jpeg"
        };

        Response.Headers.CacheControl = "no-store"; // Ortak bilgisayarda diskte kopyası kalmasın.
        Response.Headers.XContentTypeOptions = "nosniff"; // Tarayıcı dosyayı görselden başka bir şey saymasın.
        return PhysicalFile(fullPath, contentType);
    }

    [HttpPost]
    [Consumes("multipart/form-data")]
    public async Task<ActionResult<FoodQrOfferCreatedDto>> CreateOffer(
        [FromForm] CreateFoodQrOfferRequest request,
        CancellationToken cancellationToken)
    {
        var userId = CurrentUserId;

        if (request.QrImage is null || request.QrImage.Length == 0)
        {
            return BadRequest("QR ekran görüntüsü zorunludur.");
        }

        if (request.QrImage.Length > MaxFileSizeBytes)
        {
            return BadRequest("QR dosyası en fazla 5 MB olabilir.");
        }

        var extension = Path.GetExtension(request.QrImage.FileName);
        if (string.IsNullOrWhiteSpace(extension) || !AllowedExtensions.Contains(extension))
        {
            return BadRequest("Yalnızca PNG, JPG, JPEG veya WEBP dosyaları kabul edilir.");
        }

        var now = DateTimeOffset.UtcNow;
        var mealPeriod = request.MealPeriod!.Value;
        var expiresAt = MealSchedule.EndsAt(request.MealDate, mealPeriod);
        if (expiresAt <= now)
        {
            return BadRequest("Bu öğünün saati geçmiş, ilan açılamaz.");
        }

        // Güvensiz satıcı kuralı: yeterince farklı kişi şikayet ettiyse yeni ilan açılamaz.
        var complainers = await dbContext.MealQrComplaints
            .Where(c => c.SellerUserId == userId && c.DismissedAt == null)
            .Select(c => c.ReporterUserId)
            .Distinct()
            .CountAsync(cancellationToken);

        if (complainers >= MealQrComplaint.UntrustedThreshold)
        {
            return StatusCode(
                StatusCodes.Status403Forbidden,
                $"{complainers} farklı kişi sizi şikayet ettiği için yeni ilan açamazsınız.");
        }

        // İlanın açıldığı gün kuralı: aynı gün ikinci ilan açılamaz (iptal edilen hariç).
        var today = MealSchedule.TurkeyDate(now);
        var hasOfferedToday = await dbContext.MealQrOffers
            .AnyAsync(o =>
                o.SellerUserId == userId &&
                o.OfferedOn == today &&
                o.Status != MealQrOfferStatus.Cancelled,
                cancellationToken);

        if (hasOfferedToday)
        {
            return Conflict("Bugün zaten bir ilan açtınız. Yeni ilanı yarın açabilirsiniz.");
        }

        // Günde 1 öğün kuralı: satıcının o gün aktif/transfer/tamamlanmış ilanı var mı?
        var hasSellerMealOnDate = await dbContext.MealQrOffers
            .AnyAsync(o =>
                o.SellerUserId == userId &&
                o.MealDate == request.MealDate &&
                o.Status != MealQrOfferStatus.Cancelled &&
                o.Status != MealQrOfferStatus.Expired,
                cancellationToken);

        if (hasSellerMealOnDate)
        {
            return Conflict("Bu tarih için zaten aktif veya tamamlanmış bir öğün kaydınız bulunuyor.");
        }

        // Aynı gün alıcı olarak bekleyen/onaylı talebi varsa da çakışmayı engelle
        var hasBuyerRequestOnDate = await dbContext.MealQrRequests
            .AnyAsync(r =>
                r.RequesterUserId == userId &&
                r.Offer != null &&
                r.Offer.MealDate == request.MealDate &&
                (r.Status == MealQrRequestStatus.Approved ||
                 (r.Status == MealQrRequestStatus.Pending &&
                  r.Offer.Status == MealQrOfferStatus.Available &&
                  r.Offer.ExpiresAt > now)),
                cancellationToken);

        if (hasBuyerRequestOnDate)
        {
            return Conflict("Bu tarih için zaten aktif bir öğün talebiniz bulunuyor.");
        }

        var storageKey = $"qr-private/{request.MealDate:yyyy-MM-dd}/{Guid.NewGuid()}{extension}";
        var fullPath = GetQrFilePath(storageKey);

        Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);

        await using (var stream = new FileStream(fullPath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
        {
            await request.QrImage.CopyToAsync(stream, cancellationToken);
        }

        var offer = new MealQrOffer
        {
            Id = Guid.NewGuid(),
            SellerUserId = userId,
            SellerName = CurrentUserName,
            MealDate = request.MealDate,
            MealPeriod = mealPeriod,
            OfferedOn = today,
            DiningHall = MealSchedule.DiningHall,
            ExpiresAt = expiresAt,
            QrStorageKey = storageKey,
            Status = MealQrOfferStatus.Available,
            CreatedAt = now
        };

        dbContext.MealQrOffers.Add(offer);

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            if (System.IO.File.Exists(fullPath))
            {
                System.IO.File.Delete(fullPath);
            }

            return Conflict("Günlük ilan veya öğün sınırı nedeniyle kayıt oluşturulamadı.");
        }

        var dto = new FoodQrOfferCreatedDto(offer.Id, offer.SellerUserId, offer.MealDate, offer.MealPeriod, offer.Status);
        return CreatedAtAction(nameof(GetOffers), new { mealDate = offer.MealDate }, dto);
    }

    [HttpPost("{id:guid}/requests")]
    public async Task<ActionResult<FoodQrRequestCreatedDto>> CreateRequest(
        Guid id,
        CancellationToken cancellationToken)
    {
        var userId = CurrentUserId;

        var offer = await dbContext.MealQrOffers
            .FirstOrDefaultAsync(o => o.Id == id, cancellationToken);

        if (offer is null)
        {
            return NotFound("İlan bulunamadı.");
        }

        if (offer.Status != MealQrOfferStatus.Available)
        {
            return Conflict("Bu ilan artık talep almıyor.");
        }

        var now = DateTimeOffset.UtcNow;
        if (offer.ExpiresAt <= now)
        {
            return Conflict("Bu öğünün saati geçti.");
        }

        if (offer.SellerUserId == userId)
        {
            return BadRequest("Kendi açtığınız ilana talep gönderemezsiniz.");
        }

        var hasExistingRequest = await dbContext.MealQrRequests
            .AnyAsync(r => r.OfferId == id && r.RequesterUserId == userId, cancellationToken);

        if (hasExistingRequest)
        {
            return Conflict("Bu ilan için zaten talebiniz bulunuyor.");
        }

        // Günde 1 öğün kuralı: aynı gün satıcı/alıcı kaydı veya aktif talebi var mı?
        var hasSameDayMeal = await dbContext.MealQrOffers
            .AnyAsync(o =>
                o.MealDate == offer.MealDate &&
                (o.SellerUserId == userId || o.BuyerUserId == userId) &&
                o.Status != MealQrOfferStatus.Cancelled &&
                o.Status != MealQrOfferStatus.Expired,
                cancellationToken);

        if (hasSameDayMeal)
        {
            return Conflict("Bu tarih için zaten bir öğün kaydınız veya transferiniz bulunuyor.");
        }

        var hasSameDayRequest = await dbContext.MealQrRequests
            .AnyAsync(r =>
                r.RequesterUserId == userId &&
                r.Offer != null &&
                r.Offer.MealDate == offer.MealDate &&
                (r.Status == MealQrRequestStatus.Approved ||
                 (r.Status == MealQrRequestStatus.Pending &&
                  r.Offer.Status == MealQrOfferStatus.Available &&
                  r.Offer.ExpiresAt > now)),
                cancellationToken);

        if (hasSameDayRequest)
        {
            return Conflict("Bu tarih için zaten bekleyen veya onaylı bir talebiniz bulunuyor.");
        }

        var qrRequest = new MealQrRequest
        {
            Id = Guid.NewGuid(),
            OfferId = offer.Id,
            RequesterUserId = userId,
            RequesterName = CurrentUserName,
            Status = MealQrRequestStatus.Pending,
            CreatedAt = DateTimeOffset.UtcNow
        };

        dbContext.MealQrRequests.Add(qrRequest);

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            return Conflict("Günde 1 öğün kuralı nedeniyle talep oluşturulamadı.");
        }

        return Ok(new FoodQrRequestCreatedDto(
            qrRequest.Id,
            qrRequest.OfferId,
            qrRequest.RequesterUserId,
            qrRequest.Status));
    }

    [HttpPost("requests/{requestId:guid}/approve")]
    public async Task<ActionResult<FoodQrTransferredDto>> ApproveRequest(
        Guid requestId,
        CancellationToken cancellationToken)
    {
        var userId = CurrentUserId;

        await using var tx = await dbContext.Database.BeginTransactionAsync(cancellationToken);

        var qrRequest = await dbContext.MealQrRequests
            .Include(r => r.Offer)
            .FirstOrDefaultAsync(r => r.Id == requestId, cancellationToken);

        if (qrRequest is null || qrRequest.Offer is null)
        {
            return NotFound("Talep bulunamadı.");
        }

        var offer = qrRequest.Offer;

        if (offer.SellerUserId != userId)
        {
            return StatusCode(StatusCodes.Status403Forbidden, "Bu talebi yalnızca ilan sahibi onaylayabilir.");
        }

        if (offer.Status != MealQrOfferStatus.Available || qrRequest.Status != MealQrRequestStatus.Pending)
        {
            return Conflict("Talep veya ilan onaylanabilir durumda değil.");
        }

        if (offer.ExpiresAt <= DateTimeOffset.UtcNow)
        {
            return Conflict("Bu öğünün saati geçti, devir yapılamaz.");
        }

        qrRequest.Status = MealQrRequestStatus.Approved;
        offer.Status = MealQrOfferStatus.Transferred;
        offer.BuyerUserId = qrRequest.RequesterUserId;

        var otherRequests = await dbContext.MealQrRequests
            .Where(r => r.OfferId == offer.Id && r.Id != qrRequest.Id && r.Status == MealQrRequestStatus.Pending)
            .ToListAsync(cancellationToken);

        foreach (var other in otherRequests)
        {
            other.Status = MealQrRequestStatus.Rejected;
        }

        // Mesaj devirle aynı transaction'da kaydedilir: ya ikisi birden olur ya hiçbiri.
        // RabbitMQ'ya OutboxDispatcher gönderir.
        var now = DateTimeOffset.UtcNow;
        var transferredEvent = new MealQrTransferredEvent(
            OfferId: offer.Id,
            SellerUserId: offer.SellerUserId,
            BuyerUserId: qrRequest.RequesterUserId,
            MealDate: offer.MealDate,
            DiningHall: offer.DiningHall,
            TransferredAt: now);

        dbContext.OutboxMessages.Add(new OutboxMessage
        {
            Payload = JsonSerializer.Serialize(transferredEvent),
            CreatedAt = now
        });

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
            await tx.CommitAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            await tx.RollbackAsync(cancellationToken);
            return Conflict(ChangedMessage);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            await tx.RollbackAsync(cancellationToken);
            return Conflict("Günde 1 öğün kuralı nedeniyle transfer tamamlanamadı.");
        }

        return Ok(new FoodQrTransferredDto(
            OfferId: offer.Id,
            RequestId: qrRequest.Id,
            SellerUserId: offer.SellerUserId,
            BuyerUserId: qrRequest.RequesterUserId,
            MealDate: offer.MealDate,
            OfferStatus: offer.Status));
    }

    [HttpPost("requests/{requestId:guid}/reject")]
    public async Task<IActionResult> RejectRequest(Guid requestId, CancellationToken cancellationToken)
    {
        var qrRequest = await dbContext.MealQrRequests
            .Include(r => r.Offer)
            .FirstOrDefaultAsync(r => r.Id == requestId, cancellationToken);

        if (qrRequest?.Offer is null)
        {
            return NotFound("Talep bulunamadı.");
        }

        if (qrRequest.Offer.SellerUserId != CurrentUserId)
        {
            return StatusCode(StatusCodes.Status403Forbidden, "Bu talebi yalnızca ilan sahibi reddedebilir.");
        }

        if (qrRequest.Status != MealQrRequestStatus.Pending)
        {
            return Conflict("Yalnızca bekleyen talep reddedilebilir.");
        }

        qrRequest.Status = MealQrRequestStatus.Rejected;
        return await SaveOrConflictAsync(cancellationToken);
    }

    [HttpDelete("requests/{requestId:guid}")]
    public async Task<IActionResult> WithdrawRequest(Guid requestId, CancellationToken cancellationToken)
    {
        var qrRequest = await dbContext.MealQrRequests
            .FirstOrDefaultAsync(r => r.Id == requestId, cancellationToken);

        if (qrRequest is null)
        {
            return NotFound("Talep bulunamadı.");
        }

        if (qrRequest.RequesterUserId != CurrentUserId)
        {
            return StatusCode(StatusCodes.Status403Forbidden, "Yalnızca kendi talebinizi geri çekebilirsiniz.");
        }

        if (qrRequest.Status != MealQrRequestStatus.Pending)
        {
            return Conflict("Yalnızca bekleyen talep geri çekilebilir.");
        }

        dbContext.MealQrRequests.Remove(qrRequest);
        return await SaveOrConflictAsync(cancellationToken);
    }

    [HttpPost("{id:guid}/cancel")]
    public async Task<IActionResult> CancelOffer(Guid id, CancellationToken cancellationToken)
    {
        var offer = await dbContext.MealQrOffers
            .Include(o => o.Requests)
            .FirstOrDefaultAsync(o => o.Id == id, cancellationToken);

        if (offer is null)
        {
            return NotFound("İlan bulunamadı.");
        }

        if (offer.SellerUserId != CurrentUserId)
        {
            return StatusCode(StatusCodes.Status403Forbidden, "Yalnızca kendi ilanınızı iptal edebilirsiniz.");
        }

        if (offer.Status != MealQrOfferStatus.Available || offer.ExpiresAt <= DateTimeOffset.UtcNow)
        {
            return Conflict("Devredilmiş, iptal edilmiş veya süresi geçmiş ilan iptal edilemez.");
        }

        offer.Status = MealQrOfferStatus.Cancelled;
        foreach (var pending in offer.Requests.Where(r => r.Status == MealQrRequestStatus.Pending))
        {
            pending.Status = MealQrRequestStatus.Rejected;
        }

        return await SaveOrConflictAsync(cancellationToken);
    }

    [HttpPost("{id:guid}/complaints")]
    public async Task<IActionResult> CreateComplaint(
        Guid id,
        [FromBody] CreateComplaintRequest request,
        CancellationToken cancellationToken)
    {
        var userId = CurrentUserId;

        var offer = await dbContext.MealQrOffers
            .AsNoTracking()
            .FirstOrDefaultAsync(o => o.Id == id, cancellationToken);

        if (offer is null)
        {
            return NotFound("İlan bulunamadı.");
        }

        if (offer.BuyerUserId != userId)
        {
            return StatusCode(StatusCodes.Status403Forbidden, "Yalnızca yemeği devralan kişi şikayet edebilir.");
        }

        var now = DateTimeOffset.UtcNow;
        if (!IsComplaintWindowOpen(offer, now))
        {
            return Conflict("Şikayet, öğün başladıktan sonra ve bitişinden en geç 24 saat sonra yapılabilir.");
        }

        dbContext.MealQrComplaints.Add(new MealQrComplaint
        {
            OfferId = offer.Id,
            SellerUserId = offer.SellerUserId,
            ReporterUserId = userId,
            Reason = request.Reason!.Value,
            CreatedAt = now
        });

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            return Conflict("Bu devir için zaten şikayette bulundunuz.");
        }

        return NoContent();
    }

    private static bool IsComplaintWindowOpen(MealQrOffer offer, DateTimeOffset now) =>
        now >= MealSchedule.StartsAt(offer.MealDate, offer.MealPeriod) &&
        now <= offer.ExpiresAt + MealQrComplaint.GracePeriod;

    // Dosyalar wwwroot dışında durur; adresi bilen biri doğrudan indiremez.
    private string GetQrFilePath(string storageKey) =>
        Path.Combine(environment.ContentRootPath, "App_Data", storageKey.Replace('/', Path.DirectorySeparatorChar));

    // Okuduğumuz satırı bu arada başka bir istek değiştirdiyse üzerine yazmak yerine 409 döner.
    private async Task<IActionResult> SaveOrConflictAsync(CancellationToken cancellationToken)
    {
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
            return NoContent();
        }
        catch (DbUpdateConcurrencyException)
        {
            return Conflict(ChangedMessage);
        }
    }
}
