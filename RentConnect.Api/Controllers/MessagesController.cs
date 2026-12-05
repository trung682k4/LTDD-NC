using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RentConnect.Api.Data;

namespace RentConnect.Api.Controllers;

[ApiController, Authorize, Route("api/messages")]
public class MessagesController : ApiBase
{
    private readonly RentConnectDb _db;
    public MessagesController(RentConnectDb db) => _db = db;

    public record SendReq(int ToId, string? Text);

    [HttpPost]
    public async Task<IActionResult> Send(SendReq r)
    {
        var t = (r.Text ?? "").Trim();
        if (t.Length == 0) return Err("Tin nhắn không được để trống.");
        if (t.Length > 2000) t = t[..2000];
        int uid = Uid;
        if (r.ToId == uid) return Err("Không thể nhắn cho chính mình.");
        if (!await _db.Users.AnyAsync(u => u.Id == r.ToId)) return Err("Không tìm thấy người nhận.");

        var me = await _db.Users.FindAsync(uid);
        _db.Messages.Add(new Message { FromId = uid, ToId = r.ToId, Text = t, CreatedAt = DateTime.UtcNow });
        Notify(_db, r.ToId, $"{me?.Name}: {(t.Length > 60 ? t[..60] : t)}");
        await _db.SaveChangesAsync();
        return Ok();
    }
}