using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RentConnect.Api.Data;

namespace RentConnect.Api.Controllers;

[ApiController, Authorize, Route("api/viewings")]
public class ViewingsController : ApiBase
{
    private readonly RentConnectDb _db;
    public ViewingsController(RentConnectDb db) => _db = db;

    public record BookReq(int RoomId, string? Date, string? Slot, string? Phone, string? Note);
    public record RespondReq(string? Status, string? Response);

    private const string SlotTakenMsg = "Xung đột lịch: khung giờ này đã có người đặt. Vui lòng chọn khung giờ khác.";

    [HttpPost]
    public async Task<IActionResult> Book(BookReq r)
    {
        if (string.IsNullOrWhiteSpace(r.Date) || string.IsNullOrWhiteSpace(r.Slot))
            return Err("Vui lòng chọn ngày và khung giờ.");
        if (Digits(r.Phone ?? "") < 9) return Err("Số điện thoại liên hệ không hợp lệ.");
        var date = ParseDate(r.Date);
        if (date == null) return Err("Ngày không hợp lệ (dd/MM/yyyy).");
        var room = await _db.Rooms.FindAsync(r.RoomId);
        if (room == null) return Err("Không tìm thấy phòng.");

        bool taken = await _db.Viewings.AnyAsync(v => v.RoomId == room.Id && v.ViewDate == date.Value
            && v.Slot == r.Slot && (v.Status == "PENDING" || v.Status == "CONFIRMED"));
        if (taken) return Err(SlotTakenMsg);

        var tenant = await _db.Users.FindAsync(Uid);
        _db.Viewings.Add(new Viewing
        {
            RoomId = room.Id, TenantId = Uid, ViewDate = date.Value, Slot = r.Slot!, Phone = r.Phone!.Trim(),
            Note = (r.Note ?? "").Trim(), Status = "PENDING", Response = "", CreatedAt = DateTime.UtcNow
        });
        Notify(_db, room.OwnerId, $"{tenant?.Name} đặt lịch xem \"{room.Title}\" lúc {r.Slot} ngày {r.Date!.Trim()}.");
        try { await _db.SaveChangesAsync(); }
        catch (DbUpdateException) { return Err(SlotTakenMsg); }
        return Ok();
    }

    [HttpPost("{id:int}/respond")]
    public async Task<IActionResult> Respond(int id, RespondReq r)
    {
        if (r.Status is not ("CONFIRMED" or "CANCELLED" or "COMPLETED")) return Err("Trạng thái không hợp lệ.");
        var v = await _db.Viewings.FindAsync(id);
        if (v == null) return NotFound();
        var room = await _db.Rooms.FindAsync(v.RoomId);
        if (room == null) return NotFound();

        int uid = Uid;
        bool isOwner = room.OwnerId == uid;
        bool isAdmin = User.IsInRole("ADMIN");
        bool isTenantCancel = v.TenantId == uid && r.Status == "CANCELLED";
        if (!isOwner && !isAdmin && !isTenantCancel) return Forbid();

        var response = (r.Response ?? "").Trim();
        var date = D(v.ViewDate);
        v.Status = r.Status; v.Response = response;
        var text = r.Status switch
        {
            "CONFIRMED" => $"Lịch xem \"{room.Title}\" ngày {date} ({v.Slot}) đã được xác nhận.",
            "CANCELLED" => $"Lịch xem \"{room.Title}\" ngày {date} bị từ chối. {response}".Trim(),
            _           => $"Lịch xem \"{room.Title}\" đã hoàn tất."
        };
        Notify(_db, isTenantCancel && !isOwner ? room.OwnerId : v.TenantId, text);
        await _db.SaveChangesAsync();
        return Ok();
    }
}