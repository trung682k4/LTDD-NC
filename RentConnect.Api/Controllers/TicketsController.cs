using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RentConnect.Api.Data;

namespace RentConnect.Api.Controllers;

[ApiController, Authorize, Route("api/tickets")]
public class TicketsController : ApiBase
{
    private readonly RentConnectDb _db;
    public TicketsController(RentConnectDb db) => _db = db;

    public record CreateReq(string? Category, string? Priority, string? Desc, List<string>? Photos);
    public record StatusReq(string? Status);

    private static readonly string[] Categories = { "Điện", "Nước", "Nội thất", "Kết cấu", "Khác" };
    private static readonly string[] Priorities = { "Bình thường", "Gấp", "Rất gấp" };

    private static string Label(string status) => status switch
    {
        "OPEN" => "Chờ xử lý",
        "IN_PROGRESS" => "Đang xử lý",
        _ => "Đã giải quyết"
    };

    [HttpPost, Authorize(Roles = "TENANT")]
    public async Task<IActionResult> Create(CreateReq r)
    {
        var c = await _db.Contracts.Where(x => x.TenantId == Uid && x.Status == "ACTIVE")
            .OrderByDescending(x => x.CreatedAt).FirstOrDefaultAsync();
        if (c == null) return Err("Bạn chưa có hợp đồng thuê phòng còn hiệu lực để báo sự cố.");
        var desc = (r.Desc ?? "").Trim();
        if (desc.Length == 0) return Err("Vui lòng mô tả tình trạng sự cố.");
        if (r.Category == null || !Categories.Contains(r.Category)) return Err("Loại sự cố không hợp lệ.");
        if (r.Priority == null || !Priorities.Contains(r.Priority)) return Err("Mức độ ưu tiên không hợp lệ.");

        var room = await _db.Rooms.FindAsync(c.RoomId);
        await using var tx = await _db.Database.BeginTransactionAsync();
        var t = new Ticket
        {
            RoomId = c.RoomId, TenantId = Uid, LandlordId = c.LandlordId, Category = r.Category,
            Priority = r.Priority, Description = desc.Length > 2000 ? desc[..2000] : desc,
            Status = "OPEN", CreatedAt = DateTime.UtcNow
        };
        _db.Tickets.Add(t);
        await _db.SaveChangesAsync();   // lấy t.Id

        _db.TicketPhotos.AddRange((r.Photos ?? new()).Select(u => new TicketPhoto { TicketId = t.Id, Url = Rel(u) }));
        _db.TicketLogs.Add(new TicketLog { TicketId = t.Id, CreatedAt = DateTime.UtcNow, Text = "Tenant gửi phiếu – Chờ xử lý" });
        Notify(_db, c.LandlordId, $"Phiếu sự cố mới ({r.Category} – {r.Priority}) tại \"{room?.Title}\".");
        await _db.SaveChangesAsync();
        await tx.CommitAsync();
        return Ok(new { id = S(t.Id) });
    }

    [HttpPost("{id:int}/status")]
    public async Task<IActionResult> SetStatus(int id, StatusReq r)
    {
        if (r.Status is not ("OPEN" or "IN_PROGRESS" or "RESOLVED")) return Err("Trạng thái không hợp lệ.");
        var t = await _db.Tickets.FindAsync(id);
        if (t == null) return NotFound();
        int uid = Uid;
        if (t.TenantId != uid && t.LandlordId != uid) return Forbid();

        var me = await _db.Users.FindAsync(uid);
        t.Status = r.Status;
        _db.TicketLogs.Add(new TicketLog { TicketId = t.Id, CreatedAt = DateTime.UtcNow, Text = $"{me?.Name} → {Label(r.Status)}" });
        int other = t.TenantId == uid ? t.LandlordId : t.TenantId;
        Notify(_db, other, $"Phiếu sự cố ({t.Category}) chuyển sang: {Label(r.Status)}.");
        await _db.SaveChangesAsync();
        return Ok();
    }
}