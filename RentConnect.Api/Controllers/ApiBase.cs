using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using RentConnect.Api.Data;

namespace RentConnect.Api.Controllers;

public abstract class ApiBase : ControllerBase
{
    protected int Uid => int.Parse(User.FindFirst("uid")!.Value);
    protected IActionResult Err(string msg) => BadRequest(new { error = msg });

    protected static string S(int id) => id.ToString(CultureInfo.InvariantCulture);
    protected static long Ms(DateTime d) =>
        new DateTimeOffset(DateTime.SpecifyKind(d, DateTimeKind.Utc)).ToUnixTimeMilliseconds();
    protected static string D(DateOnly d) => d.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);

    // Ảnh: DB lưu đường dẫn tương đối "/files/x.jpg"; trả cho app dạng URL tuyệt đối.
    protected string Abs(string p) => p.StartsWith("/files/") ? $"{Request.Scheme}://{Request.Host}{p}" : p;
    protected static string Rel(string u) =>
        Uri.TryCreate(u, UriKind.Absolute, out var x) && x.AbsolutePath.StartsWith("/files/") ? x.AbsolutePath : u;

    protected static void Notify(RentConnectDb db, int userId, string text) =>
        db.Notifs.Add(new Notif { UserId = userId, Text = text, IsRead = false, CreatedAt = DateTime.UtcNow });

        protected static DateOnly? ParseDate(string? s) =>
            DateOnly.TryParseExact((s ?? "").Trim(), "dd/MM/yyyy", CultureInfo.InvariantCulture,
                DateTimeStyles.None, out var d) ? d : null;

        protected static int Digits(string s) => s.Count(char.IsDigit);

        protected static string Money(long v) => v.ToString("#,##0", CultureInfo.InvariantCulture).Replace(',', '.') + " đ";
}

public static class Billing   // Port từ Billing.java
{
    public static int Consumption(int o, int n) => n >= o ? n - o : 0;
    public static long Rent(long perMonth, int cycle) => perMonth * Math.Max(cycle, 1);
    public static long Utility(int o, int n, long price) => (long)Consumption(o, n) * price;
    public static long Fees(long sumFees, int cycle) => sumFees * Math.Max(cycle, 1);
    public static long Total(long rent, long e, long w, long f, long adj) => rent + e + w + f + adj;
}