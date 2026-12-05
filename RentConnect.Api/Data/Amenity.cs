using System;
using System.Collections.Generic;

namespace RentConnect.Api.Data;

public partial class Amenity
{
    public string Name { get; set; } = null!;

    public virtual ICollection<RoomAmenity> RoomAmenities { get; set; } = new List<RoomAmenity>();
}
