using System;
using System.Collections.Generic;

namespace RentConnect.Api.Data;

public partial class TicketLog
{
    public int Id { get; set; }

    public int TicketId { get; set; }

    public DateTime CreatedAt { get; set; }

    public string Text { get; set; } = null!;

    public virtual Ticket Ticket { get; set; } = null!;
}
