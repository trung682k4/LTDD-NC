using System;
using System.Collections.Generic;

namespace RentConnect.Api.Data;

public partial class Message
{
    public int Id { get; set; }

    public int FromId { get; set; }

    public int ToId { get; set; }

    public string Text { get; set; } = null!;

    public DateTime CreatedAt { get; set; }

    public virtual User From { get; set; } = null!;

    public virtual User To { get; set; } = null!;
}
