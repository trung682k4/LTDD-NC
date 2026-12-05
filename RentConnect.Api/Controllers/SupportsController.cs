using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RentConnect.Api.Data;

namespace RentConnect.Api.Controllers;

[ApiController, Authorize, Route("api/supports")]
public class SupportsController : ApiBase
{
    private readonly RentConnectDb _db;
    public SupportsController(RentConnectDb db) => _db = db;

    public record CreateReq(string? Content, List<string>? Attachments);
    public record ReplyReq(string? Text);

    [HttpPost]
    public async Task<IActionResult> Create(CreateReq r)
    {
        var content = (r.Content ?? "").Trim();
        if (content.Length == 0) return Err("Vui lòng nhập nội dung yêu cầu.");

        await using var tx = await _db.Database.BeginTransactionAsync();
        var me = await _db.Users.FindAsync(Uid);
        var s = new SupportTicket { UserId = Uid, Content = content, Reply = "", CreatedAt = DateTime.UtcNow };
        _db.SupportTickets.Add(s);
        await _db.SaveChangesAsync();   // lấy s.Id

        _db.SupportAttachments.AddRange((r.Attachments ?? new()).Select(u =>
            new SupportAttachment { SupportTicketId = s.Id, Url = Rel(u) }));
        foreach (var adminId in await _db.Users.Where(u => u.Role == "ADMIN").Select(u => u.Id).ToListAsync())
            Notify(_db, adminId, $"Yêu cầu hỗ trợ mới từ {me?.Name}.");
        await _db.SaveChangesAsync();
        await tx.CommitAsync();
        return Ok(new { id = S(s.Id) });
    }

    [HttpPost("{id:int}/reply"), Authorize(Roles = "ADMIN")]
    public async Task<IActionResult> Reply(int id, ReplyReq r)
    {
        var text = (r.Text ?? "").Trim();
        if (text.Length == 0) return Err("Vui lòng nhập nội dung phản hồi.");
        var s = await _db.SupportTickets.FindAsync(id);
        if (s == null) return NotFound();
        s.Reply = text.Length > 2000 ? text[..2000] : text;
        s.ReplyAt = DateTime.UtcNow;
        Notify(_db, s.UserId, "Admin đã phản hồi yêu cầu hỗ trợ của bạn.");
        await _db.SaveChangesAsync();
        return Ok();
    }
}