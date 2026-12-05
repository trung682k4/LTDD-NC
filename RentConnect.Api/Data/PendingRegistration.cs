using System;
using System.Collections.Generic;

namespace RentConnect.Api.Data;

public partial class PendingRegistration
{
    public int Id { get; set; }

    public string Name { get; set; } = null!;

    public string IdNumber { get; set; } = null!;

    public string Contact { get; set; } = null!;

    public string PasswordHash { get; set; } = null!;

    public string Role { get; set; } = null!;

    public string OtpCode { get; set; } = null!;

    public DateTime ExpiresAt { get; set; }
}
