using System.ComponentModel.DataAnnotations;
using FoodQr.Service.Data;
using FoodQr.Service.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FoodQr.Service.Controllers;

// Rol, Identity.Service'in imzaladığı token'dan okunur. Yönetici olmayan 403 alır.
[ApiController]
[Authorize(Roles = "Admin")]
[Route("api/admin/complaints")]
public sealed class AdminComplaintController(FoodQrDbContext dbContext) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<AdminComplaintDto>>> GetAll(CancellationToken cancellationToken)
    {
        var items = await dbContext.MealQrComplaints
            .AsNoTracking()
            .OrderByDescending(c => c.CreatedAt)
            .Select(c => new AdminComplaintDto(
                c.Id,
                c.Offer!.SellerName,
                c.Offer.Requests
                    .Where(r => r.RequesterUserId == c.ReporterUserId)
                    .Select(r => r.RequesterName)
                    .FirstOrDefault() ?? "",
                c.Reason,
                c.Offer.MealDate,
                c.Offer.MealPeriod,
                c.CreatedAt,
                c.DismissedAt,
                c.DismissedByName,
                dbContext.MealQrComplaints
                    .Where(x => x.SellerUserId == c.SellerUserId && x.DismissedAt == null)
                    .Select(x => x.ReporterUserId)
                    .Distinct()
                    .Count()))
            .ToListAsync(cancellationToken);

        return Ok(items);
    }

    // Şikayet silinmez, geçersiz işaretlenir; yanlış karar geri alınabilir.
    [HttpPatch("{id:guid}/status")]
    public async Task<IActionResult> UpdateStatus(
        Guid id,
        [FromBody] UpdateComplaintStatusRequest request,
        CancellationToken cancellationToken)
    {
        var complaint = await dbContext.MealQrComplaints.FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
        if (complaint is null)
        {
            return NotFound("Şikayet bulunamadı.");
        }

        var isDismissed = complaint.DismissedAt != null;
        if (isDismissed != request.IsDismissed!.Value)
        {
            complaint.DismissedAt = isDismissed ? null : DateTimeOffset.UtcNow;
            complaint.DismissedByUserId = isDismissed ? null : Guid.Parse(User.FindFirst("sub")!.Value);
            complaint.DismissedByName = isDismissed ? null : User.FindFirst("name")!.Value;
            await dbContext.SaveChangesAsync(cancellationToken);
        }

        return NoContent();
    }
}

public sealed record AdminComplaintDto(
    Guid Id,
    string SellerName,
    string ReporterName,
    ComplaintReason Reason,
    DateOnly MealDate,
    MealPeriod MealPeriod,
    DateTimeOffset CreatedAt,
    DateTimeOffset? DismissedAt,
    string? DismissedByName,
    int SellerComplaintCount)
{
    public bool SellerIsUntrusted => SellerComplaintCount >= MealQrComplaint.UntrustedThreshold;
}

public sealed class UpdateComplaintStatusRequest
{
    [Required]
    public bool? IsDismissed { get; set; }
}
