using System;
using System.Collections.Generic;

namespace RentConnect.Api.Data;

public partial class Viewing
{
    public int Id { get; set; }

    public int RoomId { get; set; }

    public int TenantId { get; set; }

    public DateOnly ViewDate { get; set; }

    public string Slot { get; set; } = null!;

    public string Phone { get; set; } = null!;

    public string Note { get; set; } = null!;

    public string Status { get; set; } = null!;

    public string Response { get; set; } = null!;

    public DateTime CreatedAt { get; set; }

    public virtual Room Room { get; set; } = null!;

    public virtual User Tenant { get; set; } = null!;
}
