using System;
using System.Collections.Generic;

namespace RentConnect.Api.Data;

public partial class SupportAttachment
{
    public int Id { get; set; }

    public int SupportTicketId { get; set; }

    public string Url { get; set; } = null!;

    public virtual SupportTicket SupportTicket { get; set; } = null!;
}
