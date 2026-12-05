using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RentConnect.Api.Data;

namespace RentConnect.Api.Controllers;

[ApiController, Authorize, Route("api")]
public class MeController : ApiBase
{
    private readonly RentConnectDb _db;
    public MeController(RentConnectDb db) => _db = db;

    public record BankReq(string? BankName, string? BankBin, string? BankAcc);

    [HttpPut("me/bank")]
    public async Task<IActionResult> UpdateBank(BankReq r)
    {
        var u = await _db.Users.FindAsync(Uid);
        if (u == null) return Unauthorized();
        u.BankName = (r.BankName ?? "").Trim();
        u.BankBin = (r.BankBin ?? "").Trim();
        u.BankAcc = (r.BankAcc ?? "").Trim();
        await _db.SaveChangesAsync();
        return Ok();
    }

    [HttpPost("notifications/read-all")]
    public async Task<IActionResult> ReadAll()
    {
        int uid = Uid;
        await _db.Notifs.Where(n => n.UserId == uid && !n.IsRead)
            .ExecuteUpdateAsync(s => s.SetProperty(n => n.IsRead, true));
        return Ok();
    }
}