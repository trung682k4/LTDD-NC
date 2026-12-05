using System;
using System.Collections.Generic;

namespace RentConnect.Api.Data;

public partial class RoomAmenity
{
    public int Id { get; set; }

    public int RoomId { get; set; }

    public string Amenity { get; set; } = null!;

    public virtual Amenity AmenityNavigation { get; set; } = null!;

    public virtual Room Room { get; set; } = null!;
}
