using System;
using System.Collections.Generic;

namespace RentConnect.Api.Data;

public partial class Invoice
{
    public int Id { get; set; }

    public int ContractId { get; set; }

    public int RoomId { get; set; }

    public int TenantId { get; set; }

    public int LandlordId { get; set; }

    public string Period { get; set; } = null!;

    public long RentAmt { get; set; }

    public int ElecUsed { get; set; }

    public long ElecAmt { get; set; }

    public int WaterUsed { get; set; }

    public long WaterAmt { get; set; }

    public long FeeAmt { get; set; }

    public long Adjust { get; set; }

    public string AdjustReason { get; set; } = null!;

    public long Total { get; set; }

    public string Status { get; set; } = null!;

    public DateTime CreatedAt { get; set; }

    public virtual Contract Contract { get; set; } = null!;

    public virtual ICollection<InvoiceLog> InvoiceLogs { get; set; } = new List<InvoiceLog>();

    public virtual User Landlord { get; set; } = null!;

    public virtual Room Room { get; set; } = null!;

    public virtual User Tenant { get; set; } = null!;
}
