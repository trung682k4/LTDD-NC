using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.AspNetCore.Mvc;
using RentConnect.Api.Data;

namespace RentConnect.Api.Controllers;

[ApiController, Route("api/auth")]
public class AuthController : ApiBase
{
    private readonly RentConnectDb _db;
    private readonly IConfiguration _cfg;
    private readonly IHostEnvironment _env;
    public AuthController(RentConnectDb db, IConfiguration cfg, IHostEnvironment env)
    { _db = db; _cfg = cfg; _env = env; }

    public record LoginReq(string? Contact, string? Password);
    public record RegisterReq(string? Name, string? IdNumber, string? Contact, string? Password, string? Role);
    public record OtpReq(string? Contact, string? Code);

    private string Token(User u)
    {
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_cfg["Jwt:Key"]!));
        var jwt = new JwtSecurityToken(
            claims: new[] { new Claim("uid", u.Id.ToString()), new Claim("role", u.Role) },
            expires: DateTime.UtcNow.AddDays(7),
            signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256));
        return new JwtSecurityTokenHandler().WriteToken(jwt);
    }

    private static bool Verify(User u, string pw)
    {
        if (!u.PasswordHash.StartsWith("$2"))   // hash cũ: SHA-256("u<id>:<password>")
        {
            var legacy = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes($"u{u.Id}:{pw}"))).ToLowerInvariant();
            if (legacy != u.PasswordHash) return false;
            u.PasswordHash = BCrypt.Net.BCrypt.HashPassword(pw);   // nâng cấp
            return true;
        }
        return BCrypt.Net.BCrypt.Verify(pw, u.PasswordHash);
    }

    private static bool ValidContact(string c)
    {
        bool email = c.Contains('@') && c.Contains('.') && c.Length >= 6;
        bool phone = c.All(char.IsDigit) && c.Length is >= 9 and <= 11;
        return email || phone;
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login(LoginReq r)
    {
        var c = (r.Contact ?? "").Trim().ToLowerInvariant();
        var u = await _db.Users.FirstOrDefaultAsync(x => x.Contact == c);
        if (u == null) return Err("Tài khoản không tồn tại.");
        if (!Verify(u, r.Password ?? "")) return Err("Sai mật khẩu.");
        await _db.SaveChangesAsync();   // lưu hash đã nâng cấp (nếu có)
        return Ok(new { token = Token(u), userId = S(u.Id) });
    }

    [HttpPost("register")]
    public async Task<IActionResult> Register(RegisterReq r)
    {
        if (string.IsNullOrWhiteSpace(r.Name)) return Err("Vui lòng nhập thông tin cá nhân (họ tên).");
        if ((r.IdNumber ?? "").Length < 9) return Err("Thông tin định danh (CCCD/CMND) không hợp lệ.");
        var c = (r.Contact ?? "").Trim().ToLowerInvariant();
        if (!ValidContact(c)) return Err("Email hoặc số điện thoại không hợp lệ.");
        if ((r.Password ?? "").Length < 6) return Err("Mật khẩu tối thiểu 6 ký tự.");
        if (r.Role == "ADMIN") return Err("Không thể tự đăng ký vai trò Admin.");
        if (r.Role is not ("TENANT" or "LANDLORD")) return Err("Vai trò không hợp lệ.");
        if (await _db.Users.AnyAsync(x => x.Contact == c)) return Err("Tài khoản đã tồn tại.");

        _db.PendingRegistrations.RemoveRange(_db.PendingRegistrations.Where(p => p.Contact == c));
        var otp = RandomNumberGenerator.GetInt32(100000, 1000000).ToString();
        _db.PendingRegistrations.Add(new PendingRegistration
        {
            Name = r.Name!.Trim(), IdNumber = r.IdNumber!.Trim(), Contact = c, Role = r.Role!,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(r.Password!),
            OtpCode = otp, ExpiresAt = DateTime.UtcNow.AddMinutes(10)
        });
        await _db.SaveChangesAsync();
        return Ok(new { otp = _env.IsDevelopment() ? otp : null });
    }

    [HttpPost("verify-otp")]
    public async Task<IActionResult> VerifyOtp(OtpReq r)
    {
        var c = (r.Contact ?? "").Trim().ToLowerInvariant();
        var p = await _db.PendingRegistrations.FirstOrDefaultAsync(x => x.Contact == c);
        if (p == null || p.ExpiresAt < DateTime.UtcNow) return Err("Phiên đăng ký đã hết hạn, vui lòng đăng ký lại.");
        if (p.OtpCode != (r.Code ?? "")) return Err("Mã OTP không đúng.");
        _db.Users.Add(new User { Name = p.Name, IdNumber = p.IdNumber, Contact = p.Contact,
                                 PasswordHash = p.PasswordHash, Role = p.Role, CreatedAt = DateTime.UtcNow });
        _db.PendingRegistrations.Remove(p);
        await _db.SaveChangesAsync();
        return Ok();
    }
}