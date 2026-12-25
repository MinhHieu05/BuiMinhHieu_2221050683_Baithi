# QuanlyNN

Ứng dụng ASP.NET Core MVC quản lý sinh viên, sử dụng Entity Framework Core và SQLite.

## Chức năng

- Danh sách, tìm kiếm theo mã sinh viên, họ tên, lớp và ngành.
- Thêm, xem chi tiết, cập nhật và xóa hồ sơ sinh viên.
- Kiểm tra dữ liệu bắt buộc, email, số điện thoại và mã sinh viên duy nhất.
- Tự tạo cơ sở dữ liệu `quanlynn.db` ở lần chạy đầu tiên.

## Chạy ứng dụng

Cần cài .NET 10 SDK và thư viện SQLite hệ thống.

```sh
cd QuanlyNN
dotnet restore
dotnet run
```

Mở địa chỉ HTTP/HTTPS được hiển thị trong terminal. Chuỗi kết nối nằm trong `appsettings.json` và có thể thay bằng cấu hình môi trường `ConnectionStrings__SchoolContext`.

Ứng dụng dùng `SQLitePCLRaw.provider.sqlite3`, vì vậy SQLite được cung cấp bởi hệ điều hành thay vì đóng gói sẵn trong ứng dụng.
