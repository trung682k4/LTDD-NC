using System;
using System.Collections.Generic;

namespace RentConnect.Api.Data;

public partial class Ticket
{
    public int Id { get; set; }

    public int RoomId { get; set; }

    public int TenantId { get; set; }

    public int LandlordId { get; set; }

    public string Category { get; set; } = null!;

    public string Priority { get; set; } = null!;

    public string Description { get; set; } = null!;

    public string Status { get; set; } = null!;

    public DateTime CreatedAt { get; set; }

    public virtual User Landlord { get; set; } = null!;

    public virtual Room Room { get; set; } = null!;

    public virtual User Tenant { get; set; } = null!;

    public virtual ICollection<TicketLog> TicketLogs { get; set; } = new List<TicketLog>();

    public virtual ICollection<TicketPhoto> TicketPhotoes { get; set; } = new List<TicketPhoto>();
}
