# GAM106 – Đề thi thử 2: Quản lý Bang hội

Web API quản lý bang hội cho game online, xây dựng bằng **ASP.NET Core Web API (.NET 9)**, **EF Core 9 + Pomelo MySQL**, JWT lưu trong cookie **HttpOnly**.

## 1. Yêu cầu môi trường

- .NET SDK 9.0 trở lên (runtime `Microsoft.AspNetCore.App 9.x`)
- MySQL 8.0 trở lên (đã kiểm thử với MySQL 9.7)
- Tài khoản MySQL có quyền tạo database `gam106_guild`

## 2. Chạy từ clone sạch

```bash
git clone <repo-url>
cd "Đề thi thử 2"
```

Sửa `Password=` trong `ConnectionStrings:Default` của `GuildApi/appsettings.json` thành mật khẩu MySQL thật:

```json
"Default": "Server=localhost;Port=3306;Database=gam106_guild;User ID=root;Password=MAT_KHAU_THAT;AllowPublicKeyRetrieval=True;"
```

Chạy ứng dụng:

```bash
dotnet run --project GuildApi
# hoặc: cd GuildApi && dotnet run
```

Tùy chọn (không bắt buộc): nếu không muốn ghi mật khẩu vào `appsettings.json`, dùng user-secrets:

```bash
cd GuildApi
dotnet user-secrets init
dotnet user-secrets set "ConnectionStrings:Default" "Server=localhost;Port=3306;Database=gam106_guild;User ID=root;Password=MAT_KHAU_THAT;AllowPublicKeyRetrieval=True;"
```

Swagger: <http://localhost:5000/swagger> (hoặc cổng hiển thị trong console).

Lần chạy đầu tiên ứng dụng tự động:

1. `Database.MigrateAsync()` – tạo database `gam106_guild` và toàn bộ bảng theo sơ đồ.
2. Seed dữ liệu mẫu (chỉ khi bảng `Player` đang trống).

Lưu ý: `Jwt:Key` trong `appsettings.json` là **key demo 71 ký tự dùng cho bài thi**; môi trường Production thật phải thay bằng `Jwt__Key` (tối thiểu 32 byte, ứng dụng từ chối khởi động nếu thiếu/ngắn).

## 3. Tài khoản test

Mật khẩu chung: `Abc@123`. Mọi tài khoản có 1000 Gold.

| Username | Vai trò | Bang |
|---|---|---|
| admin | Admin | Không tham gia bang |
| player01 | Player | Long Môn – Leader |
| player02 | Player | Long Môn – Officer |
| player03 | Player | Long Môn – Member |
| player04 | Player | Long Môn – Member |
| player05 | Player | Phượng Hoàng – Leader |
| player06 | Player | Phượng Hoàng – Officer |
| player07 | Player | Phượng Hoàng – Member |
| player08 | Player | Chưa có bang |
| player09 | Player | Chưa có bang (đơn Pending vào Long Môn) |
| player10 | Player | Chưa có bang (đơn Pending vào Phượng Hoàng) |

Đơn có sẵn: player04 → Long Môn (Accepted), player08 → Phượng Hoàng (Rejected), player09 → Long Môn (Pending), player10 → Phượng Hoàng (Pending).

## 4. Thử bằng Swagger với cookie

1. Gọi `POST /api/auth/login` với ví dụ:
   ```json
   { "username": "player01", "password": "Abc@123" }
   ```
2. Token JWT được set tự động vào cookie `access_token` (HttpOnly, SameSite=Strict). Swagger UI của trình duyệt tự gửi cookie cho các request sau; không cần copy token.
3. Gọi `POST /api/auth/logout` để đăng xuất (token bị thu hồi và cookie bị xóa).

## 5. Danh sách endpoint

| Method | Đường dẫn | Quyền |
|---|---|---|
| POST | /api/auth/register | Anonymous |
| POST | /api/auth/login | Anonymous |
| POST | /api/auth/logout | Đã đăng nhập |
| GET | /api/me | Đã đăng nhập |
| PUT | /api/me/password | Đã đăng nhập |
| GET | /api/me/join-requests | Đã đăng nhập |
| POST | /api/me/join-requests/{requestId}/cancel | Đã đăng nhập |
| GET | /api/guilds?page&pageSize&keyword | Đã đăng nhập (kể cả Admin) |
| POST | /api/guilds | Player |
| POST | /api/guilds/{guildId}/join-requests | Player |
| GET | /api/my-guild/members | Thành viên bang (mọi Rank) |
| POST | /api/my-guild/contributions | Thành viên bang |
| POST | /api/my-guild/leave | Thành viên bang |
| GET | /api/my-guild/join-requests | Officer/Leader |
| POST | /api/my-guild/join-requests/{requestId}/approve | Officer/Leader |
| POST | /api/my-guild/join-requests/{requestId}/reject | Officer/Leader |
| DELETE | /api/my-guild/members/{playerId} | Officer/Leader |
| PUT | /api/my-guild | Leader |
| POST | /api/my-guild/members/{playerId}/promote | Leader |
| POST | /api/my-guild/members/{playerId}/demote | Leader |
| POST | /api/my-guild/transfer-leader | Leader |
| DELETE | /api/my-guild | Leader |
| GET | /api/admin/players?page&pageSize&keyword | Admin |
| POST | /api/admin/players/{playerId}/lock | Admin |
| POST | /api/admin/players/{playerId}/unlock | Admin |

Quyền Leader/Officer/Member được kiểm tra bằng policy + authorization handler **đọc Rank từ CSDL ở mỗi request**, không lấy từ JWT. Vì vậy giáng chức/đuổi/nhường Leader có hiệu lực ngay với phiên đang đăng nhập.

## 6. Quy ước mã lỗi

Mọi lỗi đều trả JSON `{"message": "..."}` tiếng Việt có dấu, kể cả lỗi 401/403/404/405/415 của framework.

| Mã | Ý nghĩa |
|---|---|
| 400 | Dữ liệu sai hoặc vi phạm quy tắc nghiệp vụ |
| 401 | Chưa đăng nhập / sai đăng nhập / token hết hiệu lực (đăng xuất, đổi mật khẩu, bị khóa) |
| 403 | Không đủ quyền (Role/Rank) hoặc tài khoản bị khóa khi đăng nhập |
| 404 | Không tìm thấy tài nguyên (hoặc không thuộc bang của mình) |
| 409 | Trùng dữ liệu (Username, tên bang, đơn Pending, duplicate key khi chạy đồng thời) |
| 500 | Lỗi hệ thống (log lại chi tiết, không lộ thông tin) |

## 7. GIẢ ĐỊNH (tự quyết định, đã đối chiếu đề)

1. **JoinRequest.GuildId cho phép NULL, OnDelete SetNull.** Đề yêu cầu giải tán bang phải chuyển các đơn Pending sang Rejected rồi xóa bang. Nếu GuildId NOT NULL thì buộc phải Restrict (không xóa được bang) hoặc Cascade (mất đơn). Cho phép NULL giữ lại lịch sử đơn Rejected sau khi bang bị xóa; khi hiển thị, đơn có GuildId NULL mang tên bang `"(Bang đã giải tán)"`.
2. **Leader ở một mình không được rời bang**, phải dùng chức năng giải tán. Quy tắc này giữ bất biến "mỗi bang luôn có đúng 1 Leader".
3. **Phân trang sai quy tắc trả 400** (page < 1, pageSize ngoài 1–20), không tự kẹp giá trị.
4. **Admin xem được danh sách bang** (`GET /api/guilds`) vì đề ghi "mọi người chơi đều xem được"; Admin bị chặn ở mọi thao tác tham gia bang.
5. **Hủy đơn có ghi HandledAt** (thời điểm xử lý) dù đề chỉ ghi đổi trạng thái Cancelled.
6. **Denylist đăng xuất nằm trong bộ nhớ (IMemoryCache)**; khởi động lại ứng dụng thì danh sách mất. Token cũ vẫn chết nếu mật khẩu đã đổi (nhờ claim `pwd`), còn token đã đăng xuất trước khi restart thì có thể dùng lại cho tới khi hết hạn.
7. **`Jwt:Key` trong `appsettings.json` chỉ là key demo** cho bài thi; production phải cấp qua `Jwt__Key`.
8. Tìm kiếm theo tên/username dùng `LIKE` có escape `%`, `_`, `\`.
9. Đơn xin gia nhập bị từ chối/duyệt/hủy đều ghi `HandledAt = DateTime.UtcNow`.
10. **DisplayName và GuildName dùng varchar(50) với bộ ký tự utf8mb4 thay cho nvarchar(50).** Trong MySQL, NVARCHAR chỉ là bí danh của utf8mb3 (đã lỗi thời), còn utf8mb4 lưu đủ tiếng Việt và cho phép dùng collation utf8mb4_0900_as_ci để chống trùng tên bang không phân biệt hoa thường.
