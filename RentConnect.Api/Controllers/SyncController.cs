using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RentConnect.Api.Data;

namespace RentConnect.Api.Controllers;

[ApiController, Authorize, Route("api/sync")]
public class SyncController : ApiBase
{
    private readonly RentConnectDb _db;
    public SyncController(RentConnectDb db) => _db = db;

    [HttpGet]
    public async Task<IActionResult> Get()
    {
        int uid = Uid;
        var me = await _db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == uid);
        if (me == null) return Unauthorized();
        bool admin = me.Role == "ADMIN";

        var rooms = await _db.Rooms.AsNoTracking().Where(r => admin || r.OwnerId == uid
            || (r.Status == "ACTIVE" && !_db.Contracts.Any(c => c.RoomId == r.Id && c.Status == "ACTIVE"))
            || _db.Contracts.Any(c => c.RoomId == r.Id && (c.TenantId == uid || c.LandlordId == uid))).ToListAsync();
        var roomIds = rooms.Select(r => r.Id).ToList();
        var fees = await _db.RoomFees.AsNoTracking().Where(f => roomIds.Contains(f.RoomId)).ToListAsync();
        var amen = await _db.RoomAmenities.AsNoTracking().Where(a => roomIds.Contains(a.RoomId)).ToListAsync();
        var imgs = await _db.RoomImages.AsNoTracking().Where(i => roomIds.Contains(i.RoomId)).ToListAsync();

        var users = await _db.Users.AsNoTracking().ToListAsync();
        var viewings = await _db.Viewings.AsNoTracking().Where(v => admin || v.TenantId == uid
            || _db.Rooms.Any(r => r.Id == v.RoomId && r.OwnerId == uid)).ToListAsync();
        var messages = await _db.Messages.AsNoTracking().Where(m => m.FromId == uid || m.ToId == uid).ToListAsync();
        var supports = await _db.SupportTickets.AsNoTracking().Where(s => admin || s.UserId == uid).ToListAsync();
        var supIds = supports.Select(s => s.Id).ToList();
        var atts = await _db.SupportAttachments.AsNoTracking().Where(a => supIds.Contains(a.SupportTicketId)).ToListAsync();
        var contracts = await _db.Contracts.AsNoTracking()
            .Where(c => admin || c.TenantId == uid || c.LandlordId == uid).ToListAsync();
        var readings = await _db.MeterReadings.AsNoTracking().Where(m => admin
            || _db.Rooms.Any(r => r.Id == m.RoomId && r.OwnerId == uid)
            || _db.Contracts.Any(c => c.RoomId == m.RoomId && c.TenantId == uid)).ToListAsync();
        var invoices = await _db.Invoices.AsNoTracking().Where(i => admin || i.LandlordId == uid
            || (i.TenantId == uid && i.Status != "DRAFT")).ToListAsync();
        var invIds = invoices.Select(i => i.Id).ToList();
        var invLogs = await _db.InvoiceLogs.AsNoTracking().Where(l => invIds.Contains(l.InvoiceId)).ToListAsync();
        var tickets = await _db.Tickets.AsNoTracking()
            .Where(t => admin || t.TenantId == uid || t.LandlordId == uid).ToListAsync();
        var tkIds = tickets.Select(t => t.Id).ToList();
        var tkPhotos = await _db.TicketPhotos.AsNoTracking().Where(p => tkIds.Contains(p.TicketId)).ToListAsync();
        var tkLogs = await _db.TicketLogs.AsNoTracking().Where(l => tkIds.Contains(l.TicketId)).ToListAsync();
        var notifs = await _db.Notifs.AsNoTracking().Where(n => n.UserId == uid).ToListAsync();

        return Ok(new
        {
            seq = 0,
            users = users.Select(u =>
            {
                bool full = admin || u.Id == uid;
                bool bank = full || u.Role == "LANDLORD";
                return new
                {
                    id = S(u.Id), name = u.Name,
                    idNumber = full ? u.IdNumber : "", contact = full ? u.Contact : "", passHash = "",
                    role = u.Role,
                    bankName = bank ? u.BankName : "", bankBin = bank ? u.BankBin : "", bankAcc = bank ? u.BankAcc : ""
                };
            }),
            rooms = rooms.Select(r => new
            {
                id = S(r.Id), ownerId = S(r.OwnerId), title = r.Title, province = r.Province, district = r.District,
                ward = r.Ward, address = r.Address, area = r.Area, capacity = r.Capacity, rent = r.Rent,
                deposit = r.Deposit, elecPrice = r.ElecPrice, waterPrice = r.WaterPrice,
                fees = fees.Where(f => f.RoomId == r.Id).Select(f => new { name = f.Name, amount = f.Amount }),
                amenities = amen.Where(a => a.RoomId == r.Id).Select(a => a.Amenity),
                images = imgs.Where(i => i.RoomId == r.Id).OrderBy(i => i.SortOrder).Select(i => Abs(i.Url)),
                status = r.Status, adminNote = r.AdminNote, createdAt = Ms(r.CreatedAt)
            }),
            viewings = viewings.Select(v => new
            {
                id = S(v.Id), roomId = S(v.RoomId), tenantId = S(v.TenantId), date = D(v.ViewDate), slot = v.Slot,
                phone = v.Phone, note = v.Note, status = v.Status, response = v.Response, createdAt = Ms(v.CreatedAt)
            }),
            messages = messages.Select(m => new
                { id = S(m.Id), fromId = S(m.FromId), toId = S(m.ToId), text = m.Text, ts = Ms(m.CreatedAt) }),
            supports = supports.Select(s => new
            {
                id = S(s.Id), userId = S(s.UserId), content = s.Content,
                attachments = atts.Where(a => a.SupportTicketId == s.Id).Select(a => Abs(a.Url)),
                ts = Ms(s.CreatedAt), reply = s.Reply, replyTs = s.ReplyAt == null ? 0L : Ms(s.ReplyAt.Value)
            }),
            contracts = contracts.Select(c => new
            {
                id = S(c.Id), roomId = S(c.RoomId), landlordId = S(c.LandlordId), tenantId = S(c.TenantId),
                start = D(c.StartDate), end = D(c.EndDate), rent = c.Rent, deposit = c.Deposit,
                cycleMonths = c.CycleMonths, billingDay = c.BillingDay, terms = c.Terms,
                status = c.Status, createdAt = Ms(c.CreatedAt)
            }),
            readings = readings.Select(m => new
            {
                id = S(m.Id), roomId = S(m.RoomId), period = m.Period, elecOld = m.ElecOld, elecNew = m.ElecNew,
                waterOld = m.WaterOld, waterNew = m.WaterNew, elecPhoto = Abs(m.ElecPhoto),
                waterPhoto = Abs(m.WaterPhoto), ts = Ms(m.CreatedAt), synced = true
            }),
            invoices = invoices.Select(i => new
            {
                id = S(i.Id), contractId = S(i.ContractId), roomId = S(i.RoomId), tenantId = S(i.TenantId),
                landlordId = S(i.LandlordId), period = i.Period, rentAmt = i.RentAmt, elecUsed = i.ElecUsed,
                elecAmt = i.ElecAmt, waterUsed = i.WaterUsed, waterAmt = i.WaterAmt, feeAmt = i.FeeAmt,
                adjust = i.Adjust, adjustReason = i.AdjustReason, total = i.Total, status = i.Status,
                history = invLogs.Where(l => l.InvoiceId == i.Id).OrderBy(l => l.CreatedAt)
                    .Select(l => new { ts = Ms(l.CreatedAt), text = l.Text })
            }),
            tickets = tickets.Select(t => new
            {
                id = S(t.Id), roomId = S(t.RoomId), tenantId = S(t.TenantId), landlordId = S(t.LandlordId),
                category = t.Category, priority = t.Priority, desc = t.Description,
                photos = tkPhotos.Where(p => p.TicketId == t.Id).Select(p => Abs(p.Url)),
                status = t.Status,
                history = tkLogs.Where(l => l.TicketId == t.Id).OrderBy(l => l.CreatedAt)
                    .Select(l => new { ts = Ms(l.CreatedAt), text = l.Text })
            }),
            notifs = notifs.Select(n => new
                { id = S(n.Id), userId = S(n.UserId), text = n.Text, ts = Ms(n.CreatedAt), read = n.IsRead })
        });
    }
}