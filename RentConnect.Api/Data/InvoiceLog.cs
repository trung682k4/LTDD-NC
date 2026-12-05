using System;
using System.Collections.Generic;

namespace RentConnect.Api.Data;

public partial class InvoiceLog
{
    public int Id { get; set; }

    public int InvoiceId { get; set; }

    public DateTime CreatedAt { get; set; }

    public string Text { get; set; } = null!;

    public virtual Invoice Invoice { get; set; } = null!;
}
