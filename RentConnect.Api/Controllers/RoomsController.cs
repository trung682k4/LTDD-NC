using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RentConnect.Api.Data;

namespace RentConnect.Api.Controllers;

[ApiController, Authorize, Route("api/rooms")]
public class RoomsController : ApiBase
{
    private readonly RentConnectDb _db;
    public RoomsController(RentConnectDb db) => _db = db;

    public record FeeReq(string Name, long Amount);
    public record RoomReq(string? Title, string? Province, string? District, string? Ward, string? Address,
        int Area, int Capacity, long Rent, long Deposit, long ElecPrice, long WaterPrice,
        List<FeeReq>? Fees, List<string>? Amenities, List<string>? Images);
    public record ModerateReq(string? Status, string? Note);

    [HttpPost, Authorize(Roles = "LANDLORD")]
    public async Task<IActionResult> Submit(RoomReq r)
    {
        if (string.IsNullOrWhiteSpace(r.Title)) return Err("Vui lòng nhập tiêu đề tin đăng.");
        if (string.IsNullOrWhiteSpace(r.Province) || string.IsNullOrWhiteSpace(r.District))
            return Err("Vui lòng chọn Tỉnh/Thành phố và Quận/Huyện.");
        if (r.Area <= 0 || r.Capacity <= 0) return Err("Diện tích và sức chứa phải lớn hơn 0.");
        if (r.Rent <= 0) return Err("Vui lòng nhập giá thuê.");
        if (r.ElecPrice <= 0 || r.WaterPrice <= 0) return Err("Vui lòng nhập đơn giá điện và nước.");

        await using var tx = await _db.Database.BeginTransactionAsync();
        var room = new Room
        {
            OwnerId = Uid, Title = r.Title.Trim(), Province = r.Province, District = r.District,
            Ward = r.Ward ?? "", Address = r.Address ?? "", Area = r.Area, Capacity = r.Capacity,
            Rent = r.Rent, Deposit = r.Deposit, ElecPrice = r.ElecPrice, WaterPrice = r.WaterPrice,
            Status = "PENDING", AdminNote = "", CreatedAt = DateTime.UtcNow
        };
        _db.Rooms.Add(room);
        await _db.SaveChangesAsync();   // lấy room.Id

        _db.RoomFees.AddRange((r.Fees ?? new()).Select(f => new RoomFee { RoomId = room.Id, Name = f.Name, Amount = f.Amount }));
        _db.RoomAmenities.AddRange((r.Amenities ?? new()).Distinct().Select(a => new RoomAmenity { RoomId = room.Id, Amenity = a }));
        _db.RoomImages.AddRange((r.Images ?? new()).Select((u, i) => new RoomImage { RoomId = room.Id, Url = Rel(u), SortOrder = i }));
        foreach (var adminId in await _db.Users.Where(u => u.Role == "ADMIN").Select(u => u.Id).ToListAsync())
            Notify(_db, adminId, $"Tin đăng mới \"{room.Title}\" đang chờ kiểm duyệt.");
        await _db.SaveChangesAsync();
        await tx.CommitAsync();
        return Ok(new { id = S(room.Id) });
    }

    [HttpPost("{id:int}/moderate"), Authorize(Roles = "ADMIN")]
    public async Task<IActionResult> Moderate(int id, ModerateReq r)
    {
        if (r.Status is not ("ACTIVE" or "REJECTED" or "NEED_INFO")) return Err("Trạng thái không hợp lệ.");
        var room = await _db.Rooms.FindAsync(id);
        if (room == null) return NotFound();
        var note = (r.Note ?? "").Trim();
        room.Status = r.Status; room.AdminNote = note;
        var msg = r.Status switch
        {
            "ACTIVE"   => $"Tin đăng \"{room.Title}\" đã được phê duyệt và đang hiển thị.",
            "REJECTED" => $"Tin đăng \"{room.Title}\" bị từ chối. {note}".Trim(),
            _          => $"Tin đăng \"{room.Title}\" cần bổ sung: {note}".Trim()
        };
        Notify(_db, room.OwnerId, msg);
        await _db.SaveChangesAsync();
        return Ok();
    }
}