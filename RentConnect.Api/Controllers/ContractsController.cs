using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RentConnect.Api.Data;

namespace RentConnect.Api.Controllers;

[ApiController, Authorize, Route("api/contracts")]
public class ContractsController : ApiBase
{
    private readonly RentConnectDb _db;
    public ContractsController(RentConnectDb db) => _db = db;

    public record CreateReq(int RoomId, int TenantId, string? Start, string? End, long Rent, long Deposit,
                            int CycleMonths, int BillingDay, string? Terms);

    [HttpPost, Authorize(Roles = "LANDLORD")]
    public async Task<IActionResult> Create(CreateReq r)
    {
        var room = await _db.Rooms.FindAsync(r.RoomId);
        if (room == null) return Err("Chưa chọn phòng.");
        if (room.OwnerId != Uid) return Forbid();
        var tenant = await _db.Users.FindAsync(r.TenantId);
        if (tenant == null || tenant.Role != "TENANT") return Err("Chưa chọn người thuê.");

        var s = ParseDate(r.Start);
        if (s == null) return Err("Ngày bắt đầu không hợp lệ (dd/mm/yyyy).");
        var e = ParseDate(r.End);
        if (e == null) return Err("Ngày kết thúc không hợp lệ (dd/mm/yyyy).");
        if (e.Value <= s.Value) return Err("Ngày kết thúc phải sau ngày bắt đầu.");
        if (r.Rent <= 0) return Err("Vui lòng nhập giá thuê.");
        if (r.Deposit < 0) return Err("Tiền cọc không hợp lệ.");
        if (r.CycleMonths < 1) return Err("Chu kỳ thanh toán tối thiểu 1 tháng.");
        if (r.BillingDay is < 1 or > 31) return Err("Ngày chốt hóa đơn phải từ 1 đến 31.");
        if (await _db.Contracts.AnyAsync(c => c.RoomId == room.Id && c.Status == "ACTIVE"))
            return Err("Phòng này đang có hợp đồng còn hiệu lực.");

        var c2 = new Contract
        {
            RoomId = room.Id, LandlordId = Uid, TenantId = tenant.Id, StartDate = s.Value, EndDate = e.Value,
            Rent = r.Rent, Deposit = r.Deposit, CycleMonths = r.CycleMonths, BillingDay = r.BillingDay,
            Terms = (r.Terms ?? "").Trim(), Status = "DRAFT", CreatedAt = DateTime.UtcNow
        };
        _db.Contracts.Add(c2);
        Notify(_db, tenant.Id, $"Bạn có hợp đồng thuê \"{room.Title}\" cần xác nhận.");
        await _db.SaveChangesAsync();
        return Ok(new { id = S(c2.Id) });
    }

    [HttpPost("{id:int}/confirm")]
    public async Task<IActionResult> Confirm(int id)
    {
        var c = await _db.Contracts.FindAsync(id);
        if (c == null) return NotFound();
        if (c.TenantId != Uid) return Forbid();
        if (c.Status != "DRAFT") return Err("Hợp đồng đã được xác nhận, không thể chỉnh sửa.");

        var tenant = await _db.Users.FindAsync(Uid);
        c.Status = "ACTIVE";
        Notify(_db, c.LandlordId, $"{tenant?.Name} đã xác nhận hợp đồng. Hợp đồng có hiệu lực.");
        try { await _db.SaveChangesAsync(); }
        catch (DbUpdateException) { return Err("Phòng này đang có hợp đồng còn hiệu lực."); }
        return Ok();
    }
}