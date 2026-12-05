using System;
using System.Collections.Generic;

namespace RentConnect.Api.Data;

public partial class Location
{
    public int Id { get; set; }

    public string Province { get; set; } = null!;

    public string District { get; set; } = null!;

    public string Ward { get; set; } = null!;
}
