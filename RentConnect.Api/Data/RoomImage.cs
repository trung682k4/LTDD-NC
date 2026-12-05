using System;
using System.Collections.Generic;

namespace RentConnect.Api.Data;

public partial class RoomImage
{
    public int Id { get; set; }

    public int RoomId { get; set; }

    public string Url { get; set; } = null!;

    public int SortOrder { get; set; }

    public virtual Room Room { get; set; } = null!;
}
