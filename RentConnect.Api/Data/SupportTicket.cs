using System;
using System.Collections.Generic;

namespace RentConnect.Api.Data;

public partial class SupportTicket
{
    public int Id { get; set; }

    public int UserId { get; set; }

    public string Content { get; set; } = null!;

    public string Reply { get; set; } = null!;

    public DateTime CreatedAt { get; set; }

    public DateTime? ReplyAt { get; set; }

    public virtual ICollection<SupportAttachment> SupportAttachments { get; set; } = new List<SupportAttachment>();

    public virtual User User { get; set; } = null!;
}
