using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RentConnect.Api.Data;

namespace RentConnect.Api.Controllers;

[ApiController, Authorize(Roles = "LANDLORD"), Route("api/invoices")]
public class InvoicesController : ApiBase
{
    private readonly RentConnectDb _db;
    public InvoicesController(RentConnectDb db) => _db = db;

    public record IssueReq(long Adjust, string? Reason);

    [HttpPost("{id:int}/issue")]
    public async Task<IActionResult> Issue(int id, IssueReq r)
    {
        var inv = await _db.Invoices.FindAsync(id);
        if (inv == null) return Err("Không tìm thấy hóa đơn.");
        if (inv.LandlordId != Uid) return Forbid();
        if (inv.Status != "DRAFT") return Err("Hóa đơn đã được xuất.");
        var reason = (r.Reason ?? "").Trim();
        if (r.Adjust != 0 && reason.Length == 0) return Err("Vui lòng nhập lý do cho khoản phát sinh/giảm trừ.");

        long total = Billing.Total(inv.RentAmt, inv.ElecAmt, inv.WaterAmt, inv.FeeAmt, r.Adjust);
        if (total < 0) return Err("Tổng tiền không được âm.");

        inv.Adjust = r.Adjust;
        inv.AdjustReason = reason.Length > 300 ? reason[..300] : reason;
        inv.Total = total;
        inv.Status = "ISSUED";
        _db.InvoiceLogs.Add(new InvoiceLog { InvoiceId = inv.Id, CreatedAt = DateTime.UtcNow, Text = "Landlord duyệt & xuất hóa đơn" });
        Notify(_db, inv.TenantId, $"Hóa đơn kỳ {inv.Period} mới: {Money(total)}. Vui lòng thanh toán.");
        await _db.SaveChangesAsync();
        return Ok();
    }

    [HttpPost("{id:int}/paid")]
    public async Task<IActionResult> Paid(int id)
    {
        var inv = await _db.Invoices.FindAsync(id);
        if (inv == null) return Err("Không tìm thấy hóa đơn.");
        if (inv.LandlordId != Uid) return Forbid();
        if (inv.Status != "ISSUED") return Err("Chỉ hóa đơn đã xuất mới xác nhận thanh toán được.");

        inv.Status = "PAID";
        _db.InvoiceLogs.Add(new InvoiceLog { InvoiceId = inv.Id, CreatedAt = DateTime.UtcNow, Text = "Landlord xác nhận đã nhận tiền → Paid" });
        Notify(_db, inv.TenantId, $"Hóa đơn kỳ {inv.Period} đã được xác nhận thanh toán. Cảm ơn bạn!");
        await _db.SaveChangesAsync();
        return Ok();
    }
}