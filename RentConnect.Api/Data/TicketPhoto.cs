using System;
using System.Collections.Generic;

namespace RentConnect.Api.Data;

public partial class TicketPhoto
{
    public int Id { get; set; }

    public int TicketId { get; set; }

    public string Url { get; set; } = null!;

    public virtual Ticket Ticket { get; set; } = null!;
}
