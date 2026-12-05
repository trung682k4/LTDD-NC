using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RentConnect.Api.Data;

namespace RentConnect.Api.Controllers;

[ApiController, Authorize(Roles = "ADMIN"), Route("api/admin")]
public class AdminController : ApiBase
{
    private readonly RentConnectDb _db;
    public AdminController(RentConnectDb db) => _db = db;

    [HttpPost("mock")]
    public async Task<IActionResult> Mock()
    {
        if (await _db.Users.AnyAsync(u => u.Contact == "chu1@mock.vn")) return Err("Dữ liệu mẫu đã tồn tại.");

        var locs = await _db.Locations.AsNoTracking().Where(l => l.District != "Hai Bà Trưng").OrderBy(l => l.Id).ToListAsync();
        var amenityNames = await _db.Amenities.AsNoTracking().OrderBy(a => a.Name).Select(a => a.Name).ToListAsync();
        if (locs.Count == 0 || amenityNames.Count == 0) return Err("Thiếu dữ liệu Locations/Amenities.");

        var provinces = locs.Select(l => l.Province).Distinct().ToList();
        var rnd = new Random(42);
        var hash = BCrypt.Net.BCrypt.HashPassword("123456");

        await using var tx = await _db.Database.BeginTransactionAsync();

        var owners = Enumerable.Range(0, 20).Select(i => new User
        {
            Name = $"Chủ trọ mẫu {i + 1}", IdNumber = $"0010{1000 + i}", Contact = $"chu{i + 1}@mock.vn",
            PasswordHash = hash, Role = "LANDLORD", CreatedAt = DateTime.UtcNow
        }).ToList();
        var tenants = Enumerable.Range(0, 130).Select(i => new User
        {
            Name = $"Người thuê mẫu {i + 1}", IdNumber = $"0011{1000 + i}", Contact = $"09{10000000 + i}",
            PasswordHash = hash, Role = "TENANT", CreatedAt = DateTime.UtcNow
        }).ToList();
        _db.Users.AddRange(owners);
        _db.Users.AddRange(tenants);
        await _db.SaveChangesAsync();   // lấy Id của chủ trọ

        for (int i = 0; i < 50; i++)
        {
            var p = provinces[rnd.Next(provinces.Count)];
            var districts = locs.Where(l => l.Province == p).Select(l => l.District).Distinct().ToList();
            var d = districts[rnd.Next(districts.Count)];
            var wards = locs.Where(l => l.Province == p && l.District == d).Select(l => l.Ward).ToList();
            var w = wards[rnd.Next(wards.Count)];
            long rent = (2 + rnd.Next(7)) * 1_000_000L + rnd.Next(2) * 500_000L;
            var am = amenityNames.Where(_ => rnd.Next(2) == 1).ToList();
            if (am.Count == 0) am.Add("Điều hòa");

            var room = new Room
            {
                OwnerId = owners[i % owners.Count].Id, Title = $"Phòng trọ mẫu #{i + 1} – {d}",
                Province = p, District = d, Ward = w, Address = $"Số {1 + rnd.Next(200)} đường {w}",
                Area = 15 + rnd.Next(30), Capacity = 1 + rnd.Next(4), Rent = rent, Deposit = rent,
                ElecPrice = 3500, WaterPrice = 20000, AdminNote = "", CreatedAt = DateTime.UtcNow,
                Status = i % 7 == 0 ? "PENDING" : "ACTIVE"
            };
            _db.Rooms.Add(room);
            await _db.SaveChangesAsync();   // lấy room.Id (50 lần, chấp nhận được cho dữ liệu mẫu)

            _db.RoomFees.AddRange(new RoomFee { RoomId = room.Id, Name = "Rác", Amount = 30000 },
                                  new RoomFee { RoomId = room.Id, Name = "Wifi", Amount = 100000 });
            _db.RoomAmenities.AddRange(am.Select(a => new RoomAmenity { RoomId = room.Id, Amenity = a }));
        }
        await _db.SaveChangesAsync();
        await tx.CommitAsync();
        return Ok();
    }
}