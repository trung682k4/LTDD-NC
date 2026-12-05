/* ================= 1. TẠO DATABASE ================= */
USE master;
GO
IF DB_ID(N'RentConnectDb') IS NULL
    CREATE DATABASE RentConnectDb COLLATE Vietnamese_CI_AS;
GO
USE RentConnectDb;
GO
SET QUOTED_IDENTIFIER ON;
SET NOCOUNT ON;
GO

/* ================= 2. XÓA BẢNG CŨ (để chạy lại được) ================= */
DROP TABLE IF EXISTS dbo.PendingRegistrations, dbo.Notifs, dbo.TicketLogs, dbo.TicketPhotos, dbo.Tickets,
    dbo.InvoiceLogs, dbo.Invoices, dbo.MeterReadings, dbo.Contracts, dbo.SupportAttachments, dbo.SupportTickets,
    dbo.Messages, dbo.Viewings, dbo.RoomImages, dbo.RoomAmenities, dbo.RoomFees, dbo.Rooms,
    dbo.Amenities, dbo.Locations, dbo.Users;
GO

/* ================= 3. TẠO BẢNG ================= */
CREATE TABLE dbo.Users (
    Id           INT IDENTITY(1,1) CONSTRAINT PK_Users PRIMARY KEY,
    Name         NVARCHAR(100) NOT NULL,
    IdNumber     VARCHAR(20)   NOT NULL,
    Contact      NVARCHAR(120) NOT NULL,
    PasswordHash VARCHAR(255)  NOT NULL,
    Role         VARCHAR(10)   NOT NULL CONSTRAINT CK_Users_Role CHECK (Role IN ('TENANT','LANDLORD','ADMIN')),
    BankName     NVARCHAR(60)  NOT NULL DEFAULT N'',
    BankBin      VARCHAR(10)   NOT NULL DEFAULT '',
    BankAcc      VARCHAR(30)   NOT NULL DEFAULT '',
    CreatedAt    DATETIME2(3)  NOT NULL DEFAULT SYSUTCDATETIME(),
    CONSTRAINT UQ_Users_Contact UNIQUE (Contact)
);

CREATE TABLE dbo.Locations (
    Id       INT IDENTITY(1,1) CONSTRAINT PK_Locations PRIMARY KEY,
    Province NVARCHAR(60) NOT NULL,
    District NVARCHAR(60) NOT NULL,
    Ward     NVARCHAR(60) NOT NULL,
    CONSTRAINT UQ_Locations UNIQUE (Province, District, Ward)
);

CREATE TABLE dbo.Amenities (Name NVARCHAR(40) CONSTRAINT PK_Amenities PRIMARY KEY);

CREATE TABLE dbo.Rooms (
    Id         INT IDENTITY(1,1) CONSTRAINT PK_Rooms PRIMARY KEY,
    OwnerId    INT NOT NULL CONSTRAINT FK_Rooms_Owner REFERENCES dbo.Users(Id),
    Title      NVARCHAR(200) NOT NULL,
    Province   NVARCHAR(60)  NOT NULL,
    District   NVARCHAR(60)  NOT NULL,
    Ward       NVARCHAR(60)  NOT NULL DEFAULT N'',
    Address    NVARCHAR(200) NOT NULL DEFAULT N'',
    Area       INT    NOT NULL CHECK (Area > 0),
    Capacity   INT    NOT NULL CHECK (Capacity > 0),
    Rent       BIGINT NOT NULL CHECK (Rent > 0),
    Deposit    BIGINT NOT NULL DEFAULT 0 CHECK (Deposit >= 0),
    ElecPrice  BIGINT NOT NULL CHECK (ElecPrice > 0),
    WaterPrice BIGINT NOT NULL CHECK (WaterPrice > 0),
    Status     VARCHAR(12) NOT NULL DEFAULT 'PENDING'
               CONSTRAINT CK_Rooms_Status CHECK (Status IN ('PENDING','ACTIVE','REJECTED','NEED_INFO')),
    AdminNote  NVARCHAR(500) NOT NULL DEFAULT N'',
    CreatedAt  DATETIME2(3)  NOT NULL DEFAULT SYSUTCDATETIME()
);

CREATE TABLE dbo.RoomFees (
    Id     INT IDENTITY(1,1) PRIMARY KEY,
    RoomId INT NOT NULL REFERENCES dbo.Rooms(Id) ON DELETE CASCADE,
    Name   NVARCHAR(60) NOT NULL,
    Amount BIGINT NOT NULL CHECK (Amount >= 0)
);
CREATE TABLE dbo.RoomAmenities (
    Id      INT IDENTITY(1,1) PRIMARY KEY,
    RoomId  INT NOT NULL REFERENCES dbo.Rooms(Id) ON DELETE CASCADE,
    Amenity NVARCHAR(40) NOT NULL REFERENCES dbo.Amenities(Name),
    CONSTRAINT UQ_RoomAmenities UNIQUE (RoomId, Amenity)
);
CREATE TABLE dbo.RoomImages (
    Id        INT IDENTITY(1,1) PRIMARY KEY,
    RoomId    INT NOT NULL REFERENCES dbo.Rooms(Id) ON DELETE CASCADE,
    Url       NVARCHAR(400) NOT NULL,
    SortOrder INT NOT NULL DEFAULT 0
);

CREATE TABLE dbo.Viewings (
    Id        INT IDENTITY(1,1) PRIMARY KEY,
    RoomId    INT NOT NULL REFERENCES dbo.Rooms(Id),
    TenantId  INT NOT NULL REFERENCES dbo.Users(Id),
    ViewDate  DATE NOT NULL,
    Slot      NVARCHAR(20)  NOT NULL,
    Phone     VARCHAR(20)   NOT NULL,
    Note      NVARCHAR(500) NOT NULL DEFAULT N'',
    Status    VARCHAR(10)   NOT NULL DEFAULT 'PENDING'
              CONSTRAINT CK_Viewings_Status CHECK (Status IN ('PENDING','CONFIRMED','CANCELLED','COMPLETED')),
    Response  NVARCHAR(500) NOT NULL DEFAULT N'',
    CreatedAt DATETIME2(3)  NOT NULL DEFAULT SYSUTCDATETIME()
);
CREATE UNIQUE INDEX UX_Viewings_Slot ON dbo.Viewings (RoomId, ViewDate, Slot)
    WHERE Status IN ('PENDING','CONFIRMED');          -- chống trùng lịch (bookViewing)

CREATE TABLE dbo.Messages (
    Id        INT IDENTITY(1,1) PRIMARY KEY,
    FromId    INT NOT NULL REFERENCES dbo.Users(Id),
    ToId      INT NOT NULL REFERENCES dbo.Users(Id),
    Text      NVARCHAR(2000) NOT NULL,
    CreatedAt DATETIME2(3)   NOT NULL DEFAULT SYSUTCDATETIME()
);

CREATE TABLE dbo.SupportTickets (
    Id        INT IDENTITY(1,1) PRIMARY KEY,
    UserId    INT NOT NULL REFERENCES dbo.Users(Id),
    Content   NVARCHAR(2000) NOT NULL,
    Reply     NVARCHAR(2000) NOT NULL DEFAULT N'',
    CreatedAt DATETIME2(3)   NOT NULL DEFAULT SYSUTCDATETIME(),
    ReplyAt   DATETIME2(3)   NULL
);
CREATE TABLE dbo.SupportAttachments (
    Id              INT IDENTITY(1,1) PRIMARY KEY,
    SupportTicketId INT NOT NULL REFERENCES dbo.SupportTickets(Id) ON DELETE CASCADE,
    Url             NVARCHAR(400) NOT NULL
);

CREATE TABLE dbo.Contracts (
    Id          INT IDENTITY(1,1) PRIMARY KEY,
    RoomId      INT NOT NULL REFERENCES dbo.Rooms(Id),
    LandlordId  INT NOT NULL REFERENCES dbo.Users(Id),
    TenantId    INT NOT NULL REFERENCES dbo.Users(Id),
    StartDate   DATE   NOT NULL,
    EndDate     DATE   NOT NULL,
    Rent        BIGINT NOT NULL CHECK (Rent > 0),
    Deposit     BIGINT NOT NULL DEFAULT 0 CHECK (Deposit >= 0),
    CycleMonths INT    NOT NULL DEFAULT 1 CHECK (CycleMonths >= 1),
    BillingDay  INT    NOT NULL DEFAULT 5 CHECK (BillingDay BETWEEN 1 AND 31),
    Terms       NVARCHAR(2000) NOT NULL DEFAULT N'',
    Status      VARCHAR(8) NOT NULL DEFAULT 'DRAFT'
                CONSTRAINT CK_Contracts_Status CHECK (Status IN ('DRAFT','ACTIVE')),
    CreatedAt   DATETIME2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
    CONSTRAINT CK_Contracts_Dates CHECK (EndDate > StartDate)
);
CREATE UNIQUE INDEX UX_Contracts_ActivePerRoom ON dbo.Contracts (RoomId) WHERE Status = 'ACTIVE';

CREATE TABLE dbo.MeterReadings (
    Id         INT IDENTITY(1,1) PRIMARY KEY,
    RoomId     INT NOT NULL REFERENCES dbo.Rooms(Id),
    Period     CHAR(7) NOT NULL,                       -- 'MM/yyyy'
    ElecOld    INT NOT NULL, ElecNew  INT NOT NULL,
    WaterOld   INT NOT NULL, WaterNew INT NOT NULL,
    ElecPhoto  NVARCHAR(400) NOT NULL DEFAULT N'',
    WaterPhoto NVARCHAR(400) NOT NULL DEFAULT N'',
    Synced     BIT NOT NULL DEFAULT 1,
    CreatedAt  DATETIME2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
    CONSTRAINT CK_Readings_Elec  CHECK (ElecNew  >= ElecOld),
    CONSTRAINT CK_Readings_Water CHECK (WaterNew >= WaterOld),
    CONSTRAINT UQ_Readings_RoomPeriod UNIQUE (RoomId, Period)
);

CREATE TABLE dbo.Invoices (
    Id           INT IDENTITY(1,1) PRIMARY KEY,
    ContractId   INT NOT NULL REFERENCES dbo.Contracts(Id),
    RoomId       INT NOT NULL REFERENCES dbo.Rooms(Id),
    TenantId     INT NOT NULL REFERENCES dbo.Users(Id),
    LandlordId   INT NOT NULL REFERENCES dbo.Users(Id),
    Period       CHAR(7) NOT NULL,
    RentAmt      BIGINT NOT NULL,
    ElecUsed     INT    NOT NULL, ElecAmt  BIGINT NOT NULL,
    WaterUsed    INT    NOT NULL, WaterAmt BIGINT NOT NULL,
    FeeAmt       BIGINT NOT NULL,
    Adjust       BIGINT NOT NULL DEFAULT 0,
    AdjustReason NVARCHAR(300) NOT NULL DEFAULT N'',
    Total        BIGINT NOT NULL CHECK (Total >= 0),
    Status       VARCHAR(8) NOT NULL DEFAULT 'DRAFT'
                 CONSTRAINT CK_Invoices_Status CHECK (Status IN ('DRAFT','ISSUED','PAID')),
    CreatedAt    DATETIME2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
    CONSTRAINT UQ_Invoices_RoomPeriod UNIQUE (RoomId, Period)
);
CREATE TABLE dbo.InvoiceLogs (
    Id        INT IDENTITY(1,1) PRIMARY KEY,
    InvoiceId INT NOT NULL REFERENCES dbo.Invoices(Id) ON DELETE CASCADE,
    CreatedAt DATETIME2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
    Text      NVARCHAR(300) NOT NULL
);

CREATE TABLE dbo.Tickets (
    Id          INT IDENTITY(1,1) PRIMARY KEY,
    RoomId      INT NOT NULL REFERENCES dbo.Rooms(Id),
    TenantId    INT NOT NULL REFERENCES dbo.Users(Id),
    LandlordId  INT NOT NULL REFERENCES dbo.Users(Id),
    Category    NVARCHAR(30) NOT NULL
                CONSTRAINT CK_Tickets_Category CHECK (Category IN (N'Điện',N'Nước',N'Nội thất',N'Kết cấu',N'Khác')),
    Priority    NVARCHAR(20) NOT NULL
                CONSTRAINT CK_Tickets_Priority CHECK (Priority IN (N'Bình thường',N'Gấp',N'Rất gấp')),
    Description NVARCHAR(2000) NOT NULL,
    Status      VARCHAR(12) NOT NULL DEFAULT 'OPEN'
                CONSTRAINT CK_Tickets_Status CHECK (Status IN ('OPEN','IN_PROGRESS','RESOLVED')),
    CreatedAt   DATETIME2(3) NOT NULL DEFAULT SYSUTCDATETIME()
);
CREATE TABLE dbo.TicketPhotos (
    Id       INT IDENTITY(1,1) PRIMARY KEY,
    TicketId INT NOT NULL REFERENCES dbo.Tickets(Id) ON DELETE CASCADE,
    Url      NVARCHAR(400) NOT NULL
);
CREATE TABLE dbo.TicketLogs (
    Id        INT IDENTITY(1,1) PRIMARY KEY,
    TicketId  INT NOT NULL REFERENCES dbo.Tickets(Id) ON DELETE CASCADE,
    CreatedAt DATETIME2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
    Text      NVARCHAR(300) NOT NULL
);

CREATE TABLE dbo.Notifs (
    Id        INT IDENTITY(1,1) PRIMARY KEY,
    UserId    INT NOT NULL REFERENCES dbo.Users(Id),
    Text      NVARCHAR(500) NOT NULL,
    IsRead    BIT NOT NULL DEFAULT 0,
    CreatedAt DATETIME2(3) NOT NULL DEFAULT SYSUTCDATETIME()
);

CREATE TABLE dbo.PendingRegistrations (
    Id           INT IDENTITY(1,1) PRIMARY KEY,
    Name         NVARCHAR(100) NOT NULL,
    IdNumber     VARCHAR(20)   NOT NULL,
    Contact      NVARCHAR(120) NOT NULL UNIQUE,
    PasswordHash VARCHAR(255)  NOT NULL,
    Role         VARCHAR(10)   NOT NULL,
    OtpCode      CHAR(6)       NOT NULL,
    ExpiresAt    DATETIME2(3)  NOT NULL
);

/* Chỉ mục phục vụ truy vấn của /api/sync */
CREATE INDEX IX_Rooms_Owner      ON dbo.Rooms(OwnerId);
CREATE INDEX IX_Rooms_Status     ON dbo.Rooms(Status);
CREATE INDEX IX_Viewings_Tenant  ON dbo.Viewings(TenantId);
CREATE INDEX IX_Messages_Pair    ON dbo.Messages(FromId, ToId, CreatedAt);
CREATE INDEX IX_Contracts_Tenant ON dbo.Contracts(TenantId);
CREATE INDEX IX_Contracts_Land   ON dbo.Contracts(LandlordId);
CREATE INDEX IX_Invoices_Tenant  ON dbo.Invoices(TenantId);
CREATE INDEX IX_Invoices_Land    ON dbo.Invoices(LandlordId);
CREATE INDEX IX_Tickets_Tenant   ON dbo.Tickets(TenantId);
CREATE INDEX IX_Tickets_Land     ON dbo.Tickets(LandlordId);
CREATE INDEX IX_Notifs_User      ON dbo.Notifs(UserId, IsRead);
GO

/* ================= 4. DỮ LIỆU KHỞI TẠO (tương đương Seed.build()) =================
   Thứ tự INSERT quyết định Id (bảng vừa tạo nên Id chạy từ 1). */
DECLARE @pw VARCHAR(10) = '123456';
DECLARE @today DATE = CAST(GETDATE() AS DATE);
DECLARE @m1 DATE = DATEADD(MONTH,-1,@today), @m2 DATE = DATEADD(MONTH,-2,@today);
DECLARE @prev CHAR(7) = FORMAT(@m1,'MM/yyyy','en-US'), @prev2 CHAR(7) = FORMAT(@m2,'MM/yyyy','en-US');
DECLARE @now DATETIME2(3) = SYSUTCDATETIME();

INSERT dbo.Locations (Province, District, Ward) VALUES
 (N'Hà Nội',N'Cầu Giấy',N'Dịch Vọng'),(N'Hà Nội',N'Cầu Giấy',N'Mai Dịch'),(N'Hà Nội',N'Cầu Giấy',N'Nghĩa Tân'),
 (N'Hà Nội',N'Thanh Xuân',N'Khương Đình'),(N'Hà Nội',N'Thanh Xuân',N'Nhân Chính'),(N'Hà Nội',N'Thanh Xuân',N'Hạ Đình'),
 (N'Hà Nội',N'Hà Đông',N'Mộ Lao'),(N'Hà Nội',N'Hà Đông',N'Văn Quán'),(N'Hà Nội',N'Hà Đông',N'Phú La'),
 (N'Hà Nội',N'Hai Bà Trưng',N'Bạch Mai'),   -- dùng bởi phòng mẫu r1 (không có trong Seed.PROVINCES)
 (N'TP. Hồ Chí Minh',N'Thủ Đức',N'Linh Trung'),(N'TP. Hồ Chí Minh',N'Thủ Đức',N'Hiệp Bình Chánh'),
 (N'TP. Hồ Chí Minh',N'Bình Thạnh',N'Phường 25'),(N'TP. Hồ Chí Minh',N'Bình Thạnh',N'Phường 13'),
 (N'Đà Nẵng',N'Hải Châu',N'Thạch Thang'),(N'Đà Nẵng',N'Hải Châu',N'Hòa Cường Bắc'),
 (N'Đà Nẵng',N'Sơn Trà',N'An Hải Bắc'),(N'Đà Nẵng',N'Sơn Trà',N'Mân Thái');

INSERT dbo.Amenities (Name) VALUES (N'Điều hòa'),(N'Nóng lạnh'),(N'Chỗ để xe'),(N'Máy giặt'),(N'Thang máy');

-- Hash mật khẩu demo giống hệt Crypto.hash(pw, id) = SHA-256("u<id>:<pw>"); API sẽ nâng cấp lên BCrypt khi đăng nhập lần đầu.
INSERT dbo.Users (Name, IdNumber, Contact, PasswordHash, Role, BankName, BankBin, BankAcc) VALUES
 (N'Quản trị viên',   '000000000001', N'admin@rent.vn',  LOWER(CONVERT(VARCHAR(64),HASHBYTES('SHA2_256','u1:'+@pw),2)), 'ADMIN',    N'',        '',       ''),
 (N'Nguyễn Văn Chủ',  '001090000002', N'chutro@rent.vn', LOWER(CONVERT(VARCHAR(64),HASHBYTES('SHA2_256','u2:'+@pw),2)), 'LANDLORD', N'MB Bank',  '970422', '0123456789'),
 (N'Trần Thị Thuê',   '001200000003', N'thue@rent.vn',   LOWER(CONVERT(VARCHAR(64),HASHBYTES('SHA2_256','u3:'+@pw),2)), 'TENANT',   N'',        '',       ''),
 (N'Lê Minh Khách',   '001200000004', N'0912345678',     LOWER(CONVERT(VARCHAR(64),HASHBYTES('SHA2_256','u4:'+@pw),2)), 'TENANT',   N'',        '',       '');

INSERT dbo.Rooms (OwnerId, Title, Province, District, Ward, Address, Area, Capacity, Rent, Deposit, ElecPrice, WaterPrice, Status) VALUES
 (2, N'Phòng 301 – Khép kín, gần ĐH Mở Hà Nội', N'Hà Nội', N'Hai Bà Trưng', N'Bạch Mai',   N'Số 12, ngõ 85 Đại Cồ Việt',   25, 3, 3200000, 3200000, 3500, 20000, 'ACTIVE'),
 (2, N'Phòng 202 – Gác xép, có ban công',       N'Hà Nội', N'Cầu Giấy',     N'Dịch Vọng',  N'Số 5, ngõ 120 Trần Thái Tông', 20, 2, 2800000, 2800000, 3800, 25000, 'ACTIVE'),
 (2, N'Căn hộ mini 401 – Có thang máy',         N'Hà Nội', N'Thanh Xuân',   N'Nhân Chính', N'Số 30 Lê Văn Lương',           32, 4, 4500000, 4500000, 3500, 22000, 'PENDING');

INSERT dbo.RoomFees (RoomId, Name, Amount) VALUES
 (1,N'Rác',30000),(1,N'Wifi',100000),(1,N'Gửi xe',70000),
 (2,N'Rác',30000),(2,N'Wifi',100000),
 (3,N'Rác',30000),(3,N'Wifi',100000),(3,N'Gửi xe',70000);

INSERT dbo.RoomAmenities (RoomId, Amenity) VALUES
 (1,N'Điều hòa'),(1,N'Nóng lạnh'),(1,N'Chỗ để xe'),
 (2,N'Điều hòa'),(2,N'Máy giặt'),
 (3,N'Điều hòa'),(3,N'Nóng lạnh'),(3,N'Thang máy'),(3,N'Máy giặt'),(3,N'Chỗ để xe');

INSERT dbo.Contracts (RoomId, LandlordId, TenantId, StartDate, EndDate, Rent, Deposit, CycleMonths, BillingDay, Terms, Status) VALUES
 (1, 2, 3, DATEFROMPARTS(YEAR(@m2),MONTH(@m2),1), DATEFROMPARTS(YEAR(@today)+1,12,31),
  3200000, 3200000, 1, 5, N'Không nuôi thú cưng. Giữ yên tĩnh sau 23h.', 'ACTIVE');

INSERT dbo.MeterReadings (RoomId, Period, ElecOld, ElecNew, WaterOld, WaterNew, ElecPhoto, WaterPhoto, Synced, CreatedAt) VALUES
 (1, @prev2,   0, 120, 0,  8, N'', N'', 1, DATEADD(DAY,-60,@now)),
 (1, @prev,  120, 245, 8, 17, N'', N'', 1, DATEADD(DAY,-30,@now));

INSERT dbo.Invoices (ContractId, RoomId, TenantId, LandlordId, Period, RentAmt, ElecUsed, ElecAmt, WaterUsed, WaterAmt,
                     FeeAmt, Adjust, AdjustReason, Total, Status, CreatedAt) VALUES
 (1, 1, 3, 2, @prev, 3200000, 125, 437500, 9, 180000, 200000, 0, N'', 4017500, 'PAID', DATEADD(DAY,-29,@now));

INSERT dbo.InvoiceLogs (InvoiceId, CreatedAt, Text) VALUES
 (1, DATEADD(DAY,-29,@now), N'Xuất hóa đơn'),
 (1, DATEADD(DAY,-25,@now), N'Đã thanh toán (Paid)');

INSERT dbo.Notifs (UserId, Text, IsRead, CreatedAt) VALUES
 (3, N'Chào mừng đến RentConnect! Hợp đồng phòng 301 đang có hiệu lực.', 0, DATEADD(DAY,-2,@now)),
 (1, N'Tin đăng "Căn hộ mini 401" đang chờ kiểm duyệt.',                 0, DATEADD(DAY,-1,@now));
GO

/* Kiểm tra nhanh */
SELECT (SELECT COUNT(*) FROM dbo.Users) AS Users, (SELECT COUNT(*) FROM dbo.Rooms) AS Rooms,
       (SELECT COUNT(*) FROM dbo.Contracts) AS Contracts, (SELECT COUNT(*) FROM dbo.Invoices) AS Invoices;