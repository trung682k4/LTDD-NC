using System;
using System.Collections.Generic;

namespace RentConnect.Api.Data;

public partial class Room
{
    public int Id { get; set; }

    public int OwnerId { get; set; }

    public string Title { get; set; } = null!;

    public string Province { get; set; } = null!;

    public string District { get; set; } = null!;

    public string Ward { get; set; } = null!;

    public string Address { get; set; } = null!;

    public int Area { get; set; }

    public int Capacity { get; set; }

    public long Rent { get; set; }

    public long Deposit { get; set; }

    public long ElecPrice { get; set; }

    public long WaterPrice { get; set; }

    public string Status { get; set; } = null!;

    public string AdminNote { get; set; } = null!;

    public DateTime CreatedAt { get; set; }

    public virtual Contract? Contract { get; set; }

    public virtual ICollection<Invoice> Invoices { get; set; } = new List<Invoice>();

    public virtual ICollection<MeterReading> MeterReadings { get; set; } = new List<MeterReading>();

    public virtual User Owner { get; set; } = null!;

    public virtual ICollection<RoomAmenity> RoomAmenities { get; set; } = new List<RoomAmenity>();

    public virtual ICollection<RoomFee> RoomFees { get; set; } = new List<RoomFee>();

    public virtual ICollection<RoomImage> RoomImages { get; set; } = new List<RoomImage>();

    public virtual ICollection<Ticket> Tickets { get; set; } = new List<Ticket>();

    public virtual ICollection<Viewing> Viewings { get; set; } = new List<Viewing>();
}
