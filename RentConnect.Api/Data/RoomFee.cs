using System;
using System.Collections.Generic;

namespace RentConnect.Api.Data;

public partial class RoomFee
{
    public int Id { get; set; }

    public int RoomId { get; set; }

    public string Name { get; set; } = null!;

    public long Amount { get; set; }

    public virtual Room Room { get; set; } = null!;
}
