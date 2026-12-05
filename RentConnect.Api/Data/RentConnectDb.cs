using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore;

namespace RentConnect.Api.Data;

public partial class RentConnectDb : DbContext
{
    public RentConnectDb(DbContextOptions<RentConnectDb> options)
        : base(options)
    {
    }

    public virtual DbSet<Amenity> Amenities { get; set; }

    public virtual DbSet<Contract> Contracts { get; set; }

    public virtual DbSet<Invoice> Invoices { get; set; }

    public virtual DbSet<InvoiceLog> InvoiceLogs { get; set; }

    public virtual DbSet<Location> Locations { get; set; }

    public virtual DbSet<Message> Messages { get; set; }

    public virtual DbSet<MeterReading> MeterReadings { get; set; }

    public virtual DbSet<Notif> Notifs { get; set; }

    public virtual DbSet<PendingRegistration> PendingRegistrations { get; set; }

    public virtual DbSet<Room> Rooms { get; set; }

    public virtual DbSet<RoomAmenity> RoomAmenities { get; set; }

    public virtual DbSet<RoomFee> RoomFees { get; set; }

    public virtual DbSet<RoomImage> RoomImages { get; set; }

    public virtual DbSet<SupportAttachment> SupportAttachments { get; set; }

    public virtual DbSet<SupportTicket> SupportTickets { get; set; }

    public virtual DbSet<Ticket> Tickets { get; set; }

    public virtual DbSet<TicketLog> TicketLogs { get; set; }

    public virtual DbSet<TicketPhoto> TicketPhotos { get; set; }

    public virtual DbSet<User> Users { get; set; }

    public virtual DbSet<Viewing> Viewings { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.UseCollation("Vietnamese_CI_AS");

        modelBuilder.Entity<Amenity>(entity =>
        {
            entity.HasKey(e => e.Name);

            entity.Property(e => e.Name).HasMaxLength(40);
        });

        modelBuilder.Entity<Contract>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__Contract__3214EC07201797BD");

            entity.HasIndex(e => e.LandlordId, "IX_Contracts_Land");

            entity.HasIndex(e => e.TenantId, "IX_Contracts_Tenant");

            entity.HasIndex(e => e.RoomId, "UX_Contracts_ActivePerRoom")
                .IsUnique()
                .HasFilter("([Status]='ACTIVE')");

            entity.Property(e => e.BillingDay).HasDefaultValue(5);
            entity.Property(e => e.CreatedAt)
                .HasPrecision(3)
                .HasDefaultValueSql("(sysutcdatetime())");
            entity.Property(e => e.CycleMonths).HasDefaultValue(1);
            entity.Property(e => e.Status)
                .HasMaxLength(8)
                .IsUnicode(false)
                .HasDefaultValue("DRAFT");
            entity.Property(e => e.Terms)
                .HasMaxLength(2000)
                .HasDefaultValue("");

            entity.HasOne(d => d.Landlord).WithMany(p => p.ContractLandlords)
                .HasForeignKey(d => d.LandlordId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__Contracts__Landl__75A278F5");

            entity.HasOne(d => d.Room).WithOne(p => p.Contract)
                .HasForeignKey<Contract>(d => d.RoomId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__Contracts__RoomI__74AE54BC");

            entity.HasOne(d => d.Tenant).WithMany(p => p.ContractTenants)
                .HasForeignKey(d => d.TenantId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__Contracts__Tenan__76969D2E");
        });

        modelBuilder.Entity<Invoice>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__Invoices__3214EC07B3E2A2E6");

            entity.HasIndex(e => e.LandlordId, "IX_Invoices_Land");

            entity.HasIndex(e => e.TenantId, "IX_Invoices_Tenant");

            entity.HasIndex(e => new { e.RoomId, e.Period }, "UQ_Invoices_RoomPeriod").IsUnique();

            entity.Property(e => e.AdjustReason)
                .HasMaxLength(300)
                .HasDefaultValue("");
            entity.Property(e => e.CreatedAt)
                .HasPrecision(3)
                .HasDefaultValueSql("(sysutcdatetime())");
            entity.Property(e => e.Period)
                .HasMaxLength(7)
                .IsUnicode(false)
                .IsFixedLength();
            entity.Property(e => e.Status)
                .HasMaxLength(8)
                .IsUnicode(false)
                .HasDefaultValue("DRAFT");

            entity.HasOne(d => d.Contract).WithMany(p => p.Invoices)
                .HasForeignKey(d => d.ContractId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__Invoices__Contra__0F624AF8");

            entity.HasOne(d => d.Landlord).WithMany(p => p.InvoiceLandlords)
                .HasForeignKey(d => d.LandlordId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__Invoices__Landlo__123EB7A3");

            entity.HasOne(d => d.Room).WithMany(p => p.Invoices)
                .HasForeignKey(d => d.RoomId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__Invoices__RoomId__10566F31");

            entity.HasOne(d => d.Tenant).WithMany(p => p.InvoiceTenants)
                .HasForeignKey(d => d.TenantId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__Invoices__Tenant__114A936A");
        });

        modelBuilder.Entity<InvoiceLog>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__InvoiceL__3214EC070E2F5FE1");

            entity.Property(e => e.CreatedAt)
                .HasPrecision(3)
                .HasDefaultValueSql("(sysutcdatetime())");
            entity.Property(e => e.Text).HasMaxLength(300);

            entity.HasOne(d => d.Invoice).WithMany(p => p.InvoiceLogs)
                .HasForeignKey(d => d.InvoiceId)
                .HasConstraintName("FK__InvoiceLo__Invoi__1AD3FDA4");
        });

        modelBuilder.Entity<Location>(entity =>
        {
            entity.HasIndex(e => new { e.Province, e.District, e.Ward }, "UQ_Locations").IsUnique();

            entity.Property(e => e.District).HasMaxLength(60);
            entity.Property(e => e.Province).HasMaxLength(60);
            entity.Property(e => e.Ward).HasMaxLength(60);
        });

        modelBuilder.Entity<Message>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__Messages__3214EC075AFE977F");

            entity.HasIndex(e => new { e.FromId, e.ToId, e.CreatedAt }, "IX_Messages_Pair");

            entity.Property(e => e.CreatedAt)
                .HasPrecision(3)
                .HasDefaultValueSql("(sysutcdatetime())");
            entity.Property(e => e.Text).HasMaxLength(2000);

            entity.HasOne(d => d.From).WithMany(p => p.MessageFroms)
                .HasForeignKey(d => d.FromId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__Messages__FromId__68487DD7");

            entity.HasOne(d => d.To).WithMany(p => p.MessageToes)
                .HasForeignKey(d => d.ToId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__Messages__ToId__693CA210");
        });

        modelBuilder.Entity<MeterReading>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__MeterRea__3214EC070437F31F");

            entity.HasIndex(e => new { e.RoomId, e.Period }, "UQ_Readings_RoomPeriod").IsUnique();

            entity.Property(e => e.CreatedAt)
                .HasPrecision(3)
                .HasDefaultValueSql("(sysutcdatetime())");
            entity.Property(e => e.ElecPhoto)
                .HasMaxLength(400)
                .HasDefaultValue("");
            entity.Property(e => e.Period)
                .HasMaxLength(7)
                .IsUnicode(false)
                .IsFixedLength();
            entity.Property(e => e.Synced).HasDefaultValue(true);
            entity.Property(e => e.WaterPhoto)
                .HasMaxLength(400)
                .HasDefaultValue("");

            entity.HasOne(d => d.Room).WithMany(p => p.MeterReadings)
                .HasForeignKey(d => d.RoomId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__MeterRead__RoomI__05D8E0BE");
        });

        modelBuilder.Entity<Notif>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__Notifs__3214EC0721B7A825");

            entity.HasIndex(e => new { e.UserId, e.IsRead }, "IX_Notifs_User");

            entity.Property(e => e.CreatedAt)
                .HasPrecision(3)
                .HasDefaultValueSql("(sysutcdatetime())");
            entity.Property(e => e.Text).HasMaxLength(500);

            entity.HasOne(d => d.User).WithMany(p => p.Notifs)
                .HasForeignKey(d => d.UserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__Notifs__UserId__2EDAF651");
        });

        modelBuilder.Entity<PendingRegistration>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__PendingR__3214EC07EC6A323D");

            entity.HasIndex(e => e.Contact, "UQ__PendingR__F7C046654D766569").IsUnique();

            entity.Property(e => e.Contact).HasMaxLength(120);
            entity.Property(e => e.ExpiresAt).HasPrecision(3);
            entity.Property(e => e.IdNumber)
                .HasMaxLength(20)
                .IsUnicode(false);
            entity.Property(e => e.Name).HasMaxLength(100);
            entity.Property(e => e.OtpCode)
                .HasMaxLength(6)
                .IsUnicode(false)
                .IsFixedLength();
            entity.Property(e => e.PasswordHash)
                .HasMaxLength(255)
                .IsUnicode(false);
            entity.Property(e => e.Role)
                .HasMaxLength(10)
                .IsUnicode(false);
        });

        modelBuilder.Entity<Room>(entity =>
        {
            entity.HasIndex(e => e.OwnerId, "IX_Rooms_Owner");

            entity.HasIndex(e => e.Status, "IX_Rooms_Status");

            entity.Property(e => e.Address)
                .HasMaxLength(200)
                .HasDefaultValue("");
            entity.Property(e => e.AdminNote)
                .HasMaxLength(500)
                .HasDefaultValue("");
            entity.Property(e => e.CreatedAt)
                .HasPrecision(3)
                .HasDefaultValueSql("(sysutcdatetime())");
            entity.Property(e => e.District).HasMaxLength(60);
            entity.Property(e => e.Province).HasMaxLength(60);
            entity.Property(e => e.Status)
                .HasMaxLength(12)
                .IsUnicode(false)
                .HasDefaultValue("PENDING");
            entity.Property(e => e.Title).HasMaxLength(200);
            entity.Property(e => e.Ward)
                .HasMaxLength(60)
                .HasDefaultValue("");

            entity.HasOne(d => d.Owner).WithMany(p => p.Rooms)
                .HasForeignKey(d => d.OwnerId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Rooms_Owner");
        });

        modelBuilder.Entity<RoomAmenity>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__RoomAmen__3214EC075D27741F");

            entity.HasIndex(e => new { e.RoomId, e.Amenity }, "UQ_RoomAmenities").IsUnique();

            entity.Property(e => e.Amenity).HasMaxLength(40);

            entity.HasOne(d => d.AmenityNavigation).WithMany(p => p.RoomAmenities)
                .HasForeignKey(d => d.Amenity)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__RoomAmeni__Ameni__59063A47");

            entity.HasOne(d => d.Room).WithMany(p => p.RoomAmenities)
                .HasForeignKey(d => d.RoomId)
                .HasConstraintName("FK__RoomAmeni__RoomI__5812160E");
        });

        modelBuilder.Entity<RoomFee>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__RoomFees__3214EC07AD5D210F");

            entity.Property(e => e.Name).HasMaxLength(60);

            entity.HasOne(d => d.Room).WithMany(p => p.RoomFees)
                .HasForeignKey(d => d.RoomId)
                .HasConstraintName("FK__RoomFees__RoomId__534D60F1");
        });

        modelBuilder.Entity<RoomImage>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__RoomImag__3214EC076BC9D4BF");

            entity.Property(e => e.Url).HasMaxLength(400);

            entity.HasOne(d => d.Room).WithMany(p => p.RoomImages)
                .HasForeignKey(d => d.RoomId)
                .HasConstraintName("FK__RoomImage__RoomI__5BE2A6F2");
        });

        modelBuilder.Entity<SupportAttachment>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__SupportA__3214EC07D7B39719");

            entity.Property(e => e.Url).HasMaxLength(400);

            entity.HasOne(d => d.SupportTicket).WithMany(p => p.SupportAttachments)
                .HasForeignKey(d => d.SupportTicketId)
                .HasConstraintName("FK__SupportAt__Suppo__71D1E811");
        });

        modelBuilder.Entity<SupportTicket>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__SupportT__3214EC078D9BB11A");

            entity.Property(e => e.Content).HasMaxLength(2000);
            entity.Property(e => e.CreatedAt)
                .HasPrecision(3)
                .HasDefaultValueSql("(sysutcdatetime())");
            entity.Property(e => e.Reply)
                .HasMaxLength(2000)
                .HasDefaultValue("");
            entity.Property(e => e.ReplyAt).HasPrecision(3);

            entity.HasOne(d => d.User).WithMany(p => p.SupportTickets)
                .HasForeignKey(d => d.UserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__SupportTi__UserI__6D0D32F4");
        });

        modelBuilder.Entity<Ticket>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__Tickets__3214EC07223C07E4");

            entity.HasIndex(e => e.LandlordId, "IX_Tickets_Land");

            entity.HasIndex(e => e.TenantId, "IX_Tickets_Tenant");

            entity.Property(e => e.Category).HasMaxLength(30);
            entity.Property(e => e.CreatedAt)
                .HasPrecision(3)
                .HasDefaultValueSql("(sysutcdatetime())");
            entity.Property(e => e.Description).HasMaxLength(2000);
            entity.Property(e => e.Priority).HasMaxLength(20);
            entity.Property(e => e.Status)
                .HasMaxLength(12)
                .IsUnicode(false)
                .HasDefaultValue("OPEN");

            entity.HasOne(d => d.Landlord).WithMany(p => p.TicketLandlords)
                .HasForeignKey(d => d.LandlordId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__Tickets__Landlor__208CD6FA");

            entity.HasOne(d => d.Room).WithMany(p => p.Tickets)
                .HasForeignKey(d => d.RoomId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__Tickets__RoomId__1EA48E88");

            entity.HasOne(d => d.Tenant).WithMany(p => p.TicketTenants)
                .HasForeignKey(d => d.TenantId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__Tickets__TenantI__1F98B2C1");
        });

        modelBuilder.Entity<TicketLog>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__TicketLo__3214EC07ABB24DA8");

            entity.Property(e => e.CreatedAt)
                .HasPrecision(3)
                .HasDefaultValueSql("(sysutcdatetime())");
            entity.Property(e => e.Text).HasMaxLength(300);

            entity.HasOne(d => d.Ticket).WithMany(p => p.TicketLogs)
                .HasForeignKey(d => d.TicketId)
                .HasConstraintName("FK__TicketLog__Ticke__2B0A656D");
        });

        modelBuilder.Entity<TicketPhoto>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__TicketPh__3214EC07D7120021");

            entity.Property(e => e.Url).HasMaxLength(400);

            entity.HasOne(d => d.Ticket).WithMany(p => p.TicketPhotoes)
                .HasForeignKey(d => d.TicketId)
                .HasConstraintName("FK__TicketPho__Ticke__282DF8C2");
        });

        modelBuilder.Entity<User>(entity =>
        {
            entity.HasIndex(e => e.Contact, "UQ_Users_Contact").IsUnique();

            entity.Property(e => e.BankAcc)
                .HasMaxLength(30)
                .IsUnicode(false)
                .HasDefaultValue("");
            entity.Property(e => e.BankBin)
                .HasMaxLength(10)
                .IsUnicode(false)
                .HasDefaultValue("");
            entity.Property(e => e.BankName)
                .HasMaxLength(60)
                .HasDefaultValue("");
            entity.Property(e => e.Contact).HasMaxLength(120);
            entity.Property(e => e.CreatedAt)
                .HasPrecision(3)
                .HasDefaultValueSql("(sysutcdatetime())");
            entity.Property(e => e.IdNumber)
                .HasMaxLength(20)
                .IsUnicode(false);
            entity.Property(e => e.Name).HasMaxLength(100);
            entity.Property(e => e.PasswordHash)
                .HasMaxLength(255)
                .IsUnicode(false);
            entity.Property(e => e.Role)
                .HasMaxLength(10)
                .IsUnicode(false);
        });

        modelBuilder.Entity<Viewing>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__Viewings__3214EC0747B5E8B9");

            entity.HasIndex(e => e.TenantId, "IX_Viewings_Tenant");

            entity.HasIndex(e => new { e.RoomId, e.ViewDate, e.Slot }, "UX_Viewings_Slot")
                .IsUnique()
                .HasFilter("([Status] IN ('PENDING', 'CONFIRMED'))");

            entity.Property(e => e.CreatedAt)
                .HasPrecision(3)
                .HasDefaultValueSql("(sysutcdatetime())");
            entity.Property(e => e.Note)
                .HasMaxLength(500)
                .HasDefaultValue("");
            entity.Property(e => e.Phone)
                .HasMaxLength(20)
                .IsUnicode(false);
            entity.Property(e => e.Response)
                .HasMaxLength(500)
                .HasDefaultValue("");
            entity.Property(e => e.Slot).HasMaxLength(20);
            entity.Property(e => e.Status)
                .HasMaxLength(10)
                .IsUnicode(false)
                .HasDefaultValue("PENDING");

            entity.HasOne(d => d.Room).WithMany(p => p.Viewings)
                .HasForeignKey(d => d.RoomId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__Viewings__RoomId__5FB337D6");

            entity.HasOne(d => d.Tenant).WithMany(p => p.Viewings)
                .HasForeignKey(d => d.TenantId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__Viewings__Tenant__60A75C0F");
        });

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
