using System;
using System.Collections.Generic;

namespace RentConnect.Api.Data;

public partial class MeterReading
{
    public int Id { get; set; }

    public int RoomId { get; set; }

    public string Period { get; set; } = null!;

    public int ElecOld { get; set; }

    public int ElecNew { get; set; }

    public int WaterOld { get; set; }

    public int WaterNew { get; set; }

    public string ElecPhoto { get; set; } = null!;

    public string WaterPhoto { get; set; } = null!;

    public bool Synced { get; set; }

    public DateTime CreatedAt { get; set; }

    public virtual Room Room { get; set; } = null!;
}
