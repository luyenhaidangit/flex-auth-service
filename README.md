# flex-auth-service

## Chạy local

Mật khẩu trong `appsettings*.json` chỉ là giá trị giữ chỗ. Đặt giá trị thật bằng biến môi trường trước khi chạy, không ghi vào file:

- `ConnectionStrings__DefaultConnection`: chuỗi kết nối PostgreSQL đầy đủ.
- `JwtSettings__SecretKey`: tối thiểu 32 ký tự.
- `RabbitMQ__Password`, `RabbitMQConsumer__Password`: chỉ cần khi có RabbitMQ.

Trên dev, chuỗi kết nối và khóa JWT lấy từ OpenBao, xem mục "Đổi bí mật" trong `flex-k8s/README.md`.
