# GAM106 – Đề thi thử 2: Quản lý Bang hội

Web API quản lý bang hội cho game online.

**Công nghệ:** ASP.NET Core Web API (.NET 9), Entity Framework Core 9 (Pomelo MySQL), JWT lưu trong cookie HttpOnly, Swagger.

## Cài đặt và chạy

Yêu cầu: .NET SDK 9, MySQL 8 trở lên hoặc MariaDB 10.4 trở lên.

**MySQL 5.7 không được hỗ trợ.**

1. Clone repo:
   ```bash
   git clone <link-repo>
   cd <ten-thu-muc-repo>
   ```
2. Điền chuỗi kết nối của máy bạn (nhất là `Password=`) vào `GuildApi/appsettings.Local.json`. File này đã được gitignore và tự động được nạp đè lên `appsettings.json`, nên không cần sửa file chính:
   ```json
   {
     "ConnectionStrings": {
       "Default": "Server=localhost;Port=3306;Database=gam106_guild;User ID=root;Password=mat-khau-cua-ban;AllowPublicKeyRetrieval=True;"
     }
   }
   ```
3. Chạy:
   ```bash
   dotnet run --project GuildApi
   ```
4. Mở Swagger: http://localhost:5000/swagger (hoặc cổng hiện trong console).

Lần chạy đầu, ứng dụng tự chạy Migration để tạo database `gam106_guild` và thêm dữ liệu mẫu.

> `Jwt:Key` trong `appsettings.json` chỉ dùng cho bài thi. Khi triển khai thật cần thay bằng biến môi trường `Jwt__Key` (tối thiểu 32 ký tự).

## Tài khoản có sẵn

Mật khẩu của tất cả tài khoản: `Abc@123`. Mỗi tài khoản có 1000 Gold.

| Username | Vai trò | Bang |
|---|---|---|
| admin | Admin | – |
| player01 | Player | Long Môn (Leader) |
| player02 | Player | Long Môn (Officer) |
| player03, player04 | Player | Long Môn (Member) |
| player05 | Player | Phượng Hoàng (Leader) |
| player06 | Player | Phượng Hoàng (Officer) |
| player07 | Player | Phượng Hoàng (Member) |
| player08 | Player | Chưa có bang |
| player09 | Player | Chưa có bang, có đơn chờ duyệt vào Long Môn |
| player10 | Player | Chưa có bang, có đơn chờ duyệt vào Phượng Hoàng |

Đơn xin gia nhập có sẵn đủ 3 trạng thái: Accepted (player04), Rejected (player08), Pending (player09, player10).

## Đăng nhập trên Swagger

1. Gọi `POST /api/auth/login`:
   ```json
   { "username": "player01", "password": "Abc@123" }
   ```
2. Server tạo phiên và lưu **mã phiên ngẫu nhiên** vào cookie `session_id` (HttpOnly). JWT được giữ phía server, không trả trong body và không nằm trong cookie. Trình duyệt tự gửi cookie ở các request sau.
3. Gọi `POST /api/auth/logout` để đăng xuất.

## Danh sách API

| Method | Đường dẫn | Quyền |
|---|---|---|
| POST | /api/auth/register | Không cần đăng nhập |
| POST | /api/auth/login | Không cần đăng nhập |
| POST | /api/auth/logout | Đã đăng nhập |
| GET | /api/me | Đã đăng nhập |
| PUT | /api/me/password | Đã đăng nhập |
| GET | /api/me/join-requests | Đã đăng nhập |
| POST | /api/me/join-requests/{requestId}/cancel | Đã đăng nhập |
| GET | /api/guilds | Đã đăng nhập |
| POST | /api/guilds | Player |
| POST | /api/guilds/{guildId}/join-requests | Player |
| GET | /api/my-guild/members | Thành viên bang |
| POST | /api/my-guild/contributions | Thành viên bang |
| POST | /api/my-guild/leave | Thành viên bang |
| GET | /api/my-guild/join-requests | Officer, Leader |
| POST | /api/my-guild/join-requests/{requestId}/approve | Officer, Leader |
| POST | /api/my-guild/join-requests/{requestId}/reject | Officer, Leader |
| DELETE | /api/my-guild/members/{playerId} | Officer, Leader |
| PUT | /api/my-guild | Leader |
| POST | /api/my-guild/members/{playerId}/promote | Leader |
| POST | /api/my-guild/members/{playerId}/demote | Leader |
| POST | /api/my-guild/transfer-leader | Leader |
| DELETE | /api/my-guild | Leader |
| GET | /api/admin/players | Admin |
| POST | /api/admin/players/{playerId}/lock | Admin |
| POST | /api/admin/players/{playerId}/unlock | Admin |

Quyền Admin/Player kiểm tra bằng Role. Quyền Leader/Officer/Member kiểm tra bằng policy, Rank được đọc từ CSDL ở mỗi request, nên bị giáng chức, bị đuổi hay nhường Leader thì mất quyền ngay mà không cần đăng nhập lại.

## Mã lỗi

Mọi lỗi trả về dạng `{"message": "..."}` bằng tiếng Việt.

| Mã | Khi nào |
|---|---|
| 400 | Dữ liệu sai hoặc vi phạm quy tắc |
| 401 | Chưa đăng nhập, sai tài khoản/mật khẩu, phiên hết hiệu lực, tài khoản bị khóa khi đang đăng nhập |
| 403 | Không đủ quyền, hoặc đăng nhập vào tài khoản đã bị khóa |
| 404 | Không tìm thấy dữ liệu |
| 409 | Trùng dữ liệu (username, tên bang, đã có đơn chờ duyệt) |

## Một số giả định

1. **`JoinRequest.GuildId` cho phép NULL.** Khi giải tán bang, các đơn Pending phải chuyển Rejected rồi mới xóa bang. Nếu không cho NULL thì hoặc không xóa được bang, hoặc xóa bang sẽ xóa luôn các đơn đó. Đơn của bang đã giải tán hiển thị tên `(Bang đã giải tán)`.
2. **Leader không được rời bang**, kể cả khi chỉ còn một mình; lúc đó phải dùng chức năng giải tán. Như vậy mỗi bang luôn có đúng một Leader.
3. **`DisplayName` và `GuildName` dùng `varchar(50)` bộ mã utf8mb4** thay cho `nvarchar(50)`. Trong MySQL, `nvarchar` là utf8mb3 (cũ). Server đang chạy MariaDB 10.4 nên dùng collation `utf8mb4_unicode_ci` (MariaDB 10.4 không hỗ trợ `utf8mb4_0900_*` của MySQL 8): tên bang không phân biệt hoa thường và không phân biệt dấu — "Long Môn" trùng "Long Mon".
4. **Phân trang sai** (page < 1 hoặc pageSize ngoài 1–20) trả lỗi 400.
5. **Phiên đăng nhập:** cookie chỉ chứa mã phiên ngẫu nhiên; JWT được giữ trong bộ nhớ server. Đăng xuất xóa phiên nên token mất hiệu lực ngay. Khởi động lại server thì mọi phiên bị hủy (người dùng phải đăng nhập lại) — đây là hướng an toàn. **Đổi mật khẩu:** mọi token cũ mất hiệu lực vĩnh viễn, vì token có lưu dấu vân tay của mật khẩu.
6. Admin xem được danh sách bang nhưng không được tạo bang hay gửi đơn.
