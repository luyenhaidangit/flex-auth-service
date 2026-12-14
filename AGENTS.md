# Flex Auth Service

## Lệnh

Chạy từ repository root:

```powershell
dotnet build Flex.Auth.sln
dotnet test Flex.Auth.sln
dotnet run --project src/Flex.Auth/Flex.Auth.csproj
```

## Quy tắc

- Giữ controller mỏng, xử lý nghiệp vụ và validation trong service, truy cập dữ liệu trong repository; không để domain phụ thuộc API hoặc infrastructure.
- Dùng constructor injection, EF Core async và truyền `CancellationToken` khi nguồn gọi cung cấp. Dùng `AsNoTracking()` cho query chỉ đọc trừ khi cần tracking.
- Khi thêm entity, đối chiếu `IdentityDbContext` và EF configuration hiện có; map tên bảng và cột Oracle tường minh, giữ constraint và converter phù hợp schema.
- Ưu tiên LINQ; nếu cần raw SQL, parameterize giá trị, không ghép input vào câu lệnh. Whitelist identifier, filter và sort động.
- Dùng `Result` cho API response và `ValidationException` với `ResponseCode` cho lỗi nghiệp vụ; để middleware xử lý exception. Không tiết lộ chi tiết nhạy cảm trong lỗi.
- Giữ xác thực JWT kiểm tra issuer, audience, lifetime và signing key; `MapInboundClaims = false` là có chủ đích. Không tiết lộ username hay password nào sai.
- Giữ audit đăng nhập qua domain event/outbox, correlation ID qua các downstream call, và structured logging. Không log password, token, connection string, Oracle Wallet hay dữ liệu cá nhân nhạy cảm; body logging phải được kiểm soát bằng cấu hình và path whitelist.
- Không đưa credential vào source control hoặc sao chép giá trị nhạy cảm từ `appsettings.json` vào tài liệu, log hay ví dụ. Dùng environment variable hoặc secret manager.
- Không thêm package khi BCL hoặc infrastructure hiện có đáp ứng; hỏi khi contract public hoặc schema chưa rõ phạm vi tương thích.
- Khi thay đổi hành vi, bổ sung hoặc cập nhật test liên quan và chạy `dotnet test Flex.Auth.sln`.
