using System.Globalization;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RentConnect.Api.Data;

namespace RentConnect.Api.Controllers;

[ApiController, Authorize, Route("api/readings")]
public class ReadingsController : ApiBase
{
    private readonly RentConnectDb _db;
    public ReadingsController(RentConnectDb db) => _db = db;

    public record ReadingReq(int RoomId, int? ElecNew, int? WaterNew, string? ElecPhoto, string? WaterPhoto,
                             string? Period, long? Ts);

    [HttpPost]
    public async Task<IActionResult> Submit(ReadingReq r)
    {
        var room = await _db.Rooms.FindAsync(r.RoomId);
        if (room == null || room.OwnerId != Uid) return Forbid();

        var last = await _db.MeterReadings.Where(m => m.RoomId == room.Id)
            .OrderByDescending(m => m.CreatedAt).FirstOrDefaultAsync();
        int eo = last?.ElecNew ?? 0, wo = last?.WaterNew ?? 0;
        if (r.ElecNew is null || r.WaterNew is null) return Err("Vui lòng nhập chỉ số điện và nước mới.");
        int en = r.ElecNew.Value, wn = r.WaterNew.Value;
        if (en < eo) return Err($"Chỉ số điện mới ({en}) nhỏ hơn chỉ số cũ ({eo}).");
        if (wn < wo) return Err($"Chỉ số nước mới ({wn}) nhỏ hơn chỉ số cũ ({wo}).");
        if (string.IsNullOrWhiteSpace(r.ElecPhoto) || string.IsNullOrWhiteSpace(r.WaterPhoto))
            return Err("Vui lòng chụp ảnh công tơ điện và nước làm minh chứng.");

        var period = Regex.IsMatch(r.Period ?? "", @"^(0[1-9]|1[0-2])/\d{4}$")
            ? r.Period! : DateTime.Now.ToString("MM/yyyy", CultureInfo.InvariantCulture);
        if (await _db.MeterReadings.AnyAsync(m => m.RoomId == room.Id && m.Period == period))
            return Err($"Phòng đã được chốt chỉ số kỳ {period}.");

        var at = r.Ts is > 0 ? DateTimeOffset.FromUnixTimeMilliseconds(r.Ts.Value).UtcDateTime : DateTime.UtcNow;
        _db.MeterReadings.Add(new MeterReading
        {
            RoomId = room.Id, Period = period, ElecOld = eo, ElecNew = en, WaterOld = wo, WaterNew = wn,
            ElecPhoto = Rel(r.ElecPhoto), WaterPhoto = Rel(r.WaterPhoto), Synced = true, CreatedAt = at
        });

        var c = await _db.Contracts.FirstOrDefaultAsync(x => x.RoomId == room.Id && x.Status == "ACTIVE");
        if (c != null)
        {
            Notify(_db, c.TenantId, $"Chỉ số điện nước kỳ {period} của \"{room.Title}\" đã được cập nhật. Vui lòng đối chiếu.");
            if (!await _db.Invoices.AnyAsync(i => i.RoomId == room.Id && i.Period == period))
            {
                long feeSum = await _db.RoomFees.Where(f => f.RoomId == room.Id).SumAsync(f => f.Amount);
                long rent = Billing.Rent(c.Rent, c.CycleMonths);
                long elec = Billing.Utility(eo, en, room.ElecPrice);
                long water = Billing.Utility(wo, wn, room.WaterPrice);
                long fees = Billing.Fees(feeSum, c.CycleMonths);
                var inv = new Invoice
                {
                    ContractId = c.Id, RoomId = room.Id, TenantId = c.TenantId, LandlordId = c.LandlordId,
                    Period = period, RentAmt = rent, ElecUsed = Billing.Consumption(eo, en), ElecAmt = elec,
                    WaterUsed = Billing.Consumption(wo, wn), WaterAmt = water, FeeAmt = fees, Adjust = 0,
                    AdjustReason = "", Total = Billing.Total(rent, elec, water, fees, 0),
                    Status = "DRAFT", CreatedAt = DateTime.UtcNow
                };
                _db.Invoices.Add(inv);
                await _db.SaveChangesAsync();
                _db.InvoiceLogs.Add(new InvoiceLog { InvoiceId = inv.Id, CreatedAt = DateTime.UtcNow, Text = "Hệ thống tạo bản nháp hóa đơn" });
                Notify(_db, c.LandlordId, $"Bản nháp hóa đơn kỳ {period} của \"{room.Title}\" đã sẵn sàng để duyệt.");
            }
        }
        await _db.SaveChangesAsync();
        return Ok();
    }
}