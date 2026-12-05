using System;
using System.Collections.Generic;

namespace RentConnect.Api.Data;

public partial class User
{
    public int Id { get; set; }

    public string Name { get; set; } = null!;

    public string IdNumber { get; set; } = null!;

    public string Contact { get; set; } = null!;

    public string PasswordHash { get; set; } = null!;

    public string Role { get; set; } = null!;

    public string BankName { get; set; } = null!;

    public string BankBin { get; set; } = null!;

    public string BankAcc { get; set; } = null!;

    public DateTime CreatedAt { get; set; }

    public virtual ICollection<Contract> ContractLandlords { get; set; } = new List<Contract>();

    public virtual ICollection<Contract> ContractTenants { get; set; } = new List<Contract>();

    public virtual ICollection<Invoice> InvoiceLandlords { get; set; } = new List<Invoice>();

    public virtual ICollection<Invoice> InvoiceTenants { get; set; } = new List<Invoice>();

    public virtual ICollection<Message> MessageFroms { get; set; } = new List<Message>();

    public virtual ICollection<Message> MessageToes { get; set; } = new List<Message>();

    public virtual ICollection<Notif> Notifs { get; set; } = new List<Notif>();

    public virtual ICollection<Room> Rooms { get; set; } = new List<Room>();

    public virtual ICollection<SupportTicket> SupportTickets { get; set; } = new List<SupportTicket>();

    public virtual ICollection<Ticket> TicketLandlords { get; set; } = new List<Ticket>();

    public virtual ICollection<Ticket> TicketTenants { get; set; } = new List<Ticket>();

    public virtual ICollection<Viewing> Viewings { get; set; } = new List<Viewing>();
}
