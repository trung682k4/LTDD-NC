# RentConnect – Ứng dụng hỗ trợ thuê trọ (BTL Lập trình di động nâng cao)

Ứng dụng Android (Java) đa người dùng kết nối Back-End **ASP.NET Core Web API** và cơ sở dữ liệu **Microsoft SQL Server**.

## 1. Kiến trúc

```
Android (Retrofit/OkHttp, Glide)  ──HTTP/JWT──▶  ASP.NET Core API (EF Core)  ──▶  SQL Server (RentConnectDb)
```

- Vai trò: Người thuê (TENANT), Chủ trọ (LANDLORD), Quản trị (ADMIN).
- Đồng bộ dữ liệu: app tải snapshot `GET /api/sync` theo vai trò, làm mới mỗi 30 giây.
- Ghi chỉ số điện nước hoạt động ngoại tuyến (hàng đợi cục bộ), tự đồng bộ khi có mạng.
- Hai cảm biến: cảm biến ánh sáng (tự chỉnh độ sáng màn hình) và gia tốc kế (lắc máy để báo sự cố).
- Bảo mật: mật khẩu BCrypt, JWT, phân quyền kiểm tra ở server, token lưu mã hóa bằng Android Keystore, đăng nhập sinh trắc học.

## 2. Yêu cầu môi trường

- Android Studio (JDK 17), Android Emulator (ví dụ Pixel 6a)
- .NET SDK (phiên bản trùng `TargetFramework` trong `RentConnect.Api/RentConnect.Api.csproj`)
- SQL Server 2019+ và SQL Server Management Studio (SSMS)

## 3. Cài đặt cơ sở dữ liệu

1. Mở SSMS, kết nối instance SQL Server.
2. Chạy toàn bộ script `database/RentConnectDb.sql` (tạo database `RentConnectDb`, bảng, ràng buộc và dữ liệu mẫu).
3. Kiểm tra: `SELECT COUNT(*) FROM dbo.Users;` trả về `4`.

## 4. Chạy API

1. Tạo cấu hình từ file mẫu:
   ```
   cd RentConnect.Api
   copy appsettings.example.json appsettings.json
   ```
2. Mở `appsettings.json`, sửa:
    - `ConnectionStrings:Default` cho đúng máy của bạn.
    - `Jwt:Key` thành chuỗi ngẫu nhiên từ 32 ký tự trở lên.
3. Chạy:
   ```
   dotnet run --urls http://0.0.0.0:5080
   ```
4. Thử nhanh:
   ```
   curl -X POST http://localhost:5080/api/auth/login -H "Content-Type: application/json" -d "{\"contact\":\"chutro@rent.vn\",\"password\":\"123456\"}"
   ```
   Kết quả đúng là JSON có `token` và `userId`.

> API cần chạy ở môi trường `Development` (mặc định của `dotnet run`) để mã OTP đăng ký được hiển thị khi demo.

## 5. Chạy ứng dụng

### Thứ tự chạy khi demo (bắt buộc)

App chỉ đăng nhập và lấy dữ liệu được khi Back-End đang chạy, nên luôn làm theo thứ tự:

1. **Bật SQL Server** (dịch vụ `SQL Server (MSSQLSERVER)` hoặc instance bạn dùng) và chắc rằng database `RentConnectDb` đã tạo (xem mục 3).
2. **Chạy API** trong một cửa sổ Terminal riêng và **để cửa sổ này mở suốt buổi demo**:
   ```
   cd RentConnect.Api
   dotnet run --urls http://0.0.0.0:5080
   ```
   Đợi đến khi thấy dòng `Now listening on: http://0.0.0.0:5080`.
3. **Kiểm tra API sống** (tùy chọn nhưng nên làm):
   ```
   curl -X POST http://localhost:5080/api/auth/login -H "Content-Type: application/json" -d "{\"contact\":\"chutro@rent.vn\",\"password\":\"123456\"}"
   ```
   Kết quả đúng là JSON có `token`.
4. **Mở ứng dụng** (Run trong Android Studio hoặc mở app trên emulator) rồi đăng nhập bằng tài khoản demo ở mục 6.

Nếu tắt API giữa chừng, app sẽ báo "Không kết nối được máy chủ". Chạy lại `dotnet run` là dùng tiếp được, không cần cài lại app.

### Emulator

Mở thư mục dự án bằng Android Studio, bấm Run. App gọi `http://10.0.2.2:5080/` (đã cấu hình trong `app/build.gradle.kts`).

### Điện thoại thật

1. Điện thoại và máy tính cùng mạng Wi-Fi; lấy IP máy tính bằng `ipconfig`.
2. Sửa `API_BASE_URL` trong `app/build.gradle.kts` thành `http://<IP-máy-tính>:5080/`.
3. Sửa IP tương ứng trong `app/src/debug/res/xml/network_security_config.xml`.
4. Mở cổng tường lửa (CMD quyền Administrator):
   ```
   netsh advfirewall firewall add rule name="RentConnect API" dir=in action=allow protocol=TCP localport=5080
   ```
5. Chạy API trước (bước 1 đến 3 ở trên), rồi mới cài và mở app.
## 6. Tài khoản demo (mật khẩu chung: `123456`)

| Vai trò | Tài khoản |
|---|---|
| Quản trị | `admin@rent.vn` |
| Chủ trọ | `chutro@rent.vn` |
| Người thuê (có hợp đồng phòng 301) | `thue@rent.vn` |
| Người thuê (chưa có hợp đồng) | `0912345678` |

## 7. Kịch bản demo (hai emulator cùng lúc)

Mở hai emulator: **A** đăng nhập người thuê, **B** đăng nhập chủ trọ. Dữ liệu làm mới tối đa sau 30 giây.

1. **Đặt lịch xem phòng:** A (`0912345678`) vào Tìm phòng → chọn phòng → Đặt lịch. B nhận thông báo và xác nhận lịch. A nhận thông báo kết quả. Thử đặt trùng khung giờ sẽ báo xung đột.
2. **Ghi chỉ số điện nước:** B vào Điện nước → phòng 301 → nhập chỉ số mới (không nhỏ hơn 245 điện, 17 nước) và chụp hai ảnh công tơ. Server tự tạo hóa đơn nháp.
3. **Hóa đơn và thanh toán:** B duyệt và xuất hóa đơn. A (`thue@rent.vn`) thấy hóa đơn, thanh toán bằng mã VietQR. B xác nhận đã nhận tiền, hóa đơn chuyển sang đã thanh toán.
4. **Báo sự cố:** A tạo phiếu sự cố có ảnh. B đổi trạng thái xử lý, A nhận thông báo.
5. **Kiểm duyệt tin:** đăng nhập `admin@rent.vn`, duyệt tin "Căn hộ mini 401" đang chờ. Chủ trọ nhận thông báo.
6. **Ngoại tuyến:** B bật "Chế độ ngoại tuyến" ở tab Thêm, ghi chỉ số, rồi tắt công tắc. Bản ghi tự đẩy lên server.
7. **Cảm biến:** che hoặc chiếu sáng vào cảm biến ánh sáng để độ sáng màn hình thay đổi. Với tài khoản người thuê có hợp đồng, lắc máy (hoặc dùng *Extended controls → Virtual sensors* trên emulator) để hiện hộp thoại báo sự cố khẩn.
8. **Phân quyền:** mở SSMS cho thấy dữ liệu bảng `Viewings`, `Invoices`, `Notifs` thay đổi theo thao tác. Gọi API của chủ trọ bằng token người thuê sẽ nhận `403`.

## 8. Xử lý sự cố

| Triệu chứng | Cách xử lý |
|---|---|
| `Không kết nối được máy chủ` | API chưa chạy, hoặc sai `API_BASE_URL`; điện thoại thật cần IP LAN và mở cổng 5080 |
| `CLEARTEXT communication not permitted` | Đang chạy bản release hoặc IP không có trong `network_security_config.xml` |
| API không khởi động | Thiếu `appsettings.json` hoặc `Jwt:Key` |
| Không thấy mã OTP khi đăng ký | API không chạy ở môi trường `Development` |
| Danh sách rỗng sau đăng nhập | Chưa chạy script SQL hoặc sai chuỗi kết nối |

## 9. Cấu trúc thư mục

```
app/                     Ứng dụng Android (Java)
  src/main/java/.../net  Lớp gọi API (ApiClient, ApiService, TokenStore, Uploads)
  src/main/java/.../ui   Các Fragment giao diện
  src/debug/             Cấu hình mạng chỉ cho bản debug
RentConnect.Api/         ASP.NET Core Web API (Controllers, Data)
database/                Script T-SQL tạo CSDL và dữ liệu mẫu
```

## 10. Hạn chế đã biết

- Ảnh tải lên được phục vụ công khai qua `/files/...` (tên file là GUID khó đoán); hướng cải thiện là endpoint có kiểm tra quyền.
- Cập nhật dữ liệu theo cơ chế polling 30 giây; có thể thay bằng Firebase Cloud Messaging hoặc SignalR.
- Mã OTP chỉ hiển thị ở chế độ phát triển, chưa tích hợp dịch vụ gửi SMS/email.