using System;
using System.Collections.Generic;

namespace RentConnect.Api.Data;

public partial class Contract
{
    public int Id { get; set; }

    public int RoomId { get; set; }

    public int LandlordId { get; set; }

    public int TenantId { get; set; }

    public DateOnly StartDate { get; set; }

    public DateOnly EndDate { get; set; }

    public long Rent { get; set; }

    public long Deposit { get; set; }

    public int CycleMonths { get; set; }

    public int BillingDay { get; set; }

    public string Terms { get; set; } = null!;

    public string Status { get; set; } = null!;

    public DateTime CreatedAt { get; set; }

    public virtual ICollection<Invoice> Invoices { get; set; } = new List<Invoice>();

    public virtual User Landlord { get; set; } = null!;

    public virtual Room Room { get; set; } = null!;

    public virtual User Tenant { get; set; } = null!;
}
