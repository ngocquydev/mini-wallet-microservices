# MiniWallet

Dự án ví điện tử theo kiến trúc microservices, sử dụng .NET 10. Repository đang ở giai đoạn xây dựng nền tảng: mô hình ví, lưu trữ PostgreSQL, API documentation và observability.

## Trạng thái triển khai

| Thành phần | Hiện có |
| --- | --- |
| Wallet.API | Domain Wallet/LedgerEntry, EF Core DbContext, migration PostgreSQL, Scalar |
| ApiGateway | Tích hợp YARP; chưa cấu hình route/cluster trong appsettings |
| Transfer.API | API mẫu `/weatherforecast`; chưa triển khai chuyển tiền |
| Notification.Worker | Background worker ghi log định kỳ; chưa consume sự kiện |
| Shared.Observability | Serilog, OpenTelemetry traces/metrics và OTLP cho Wallet.API, Gateway |
| Infrastructure | Docker Compose: PostgreSQL, Redis, RabbitMQ, Aspire Dashboard |
| Tests | xUnit và PostgreSQL Testcontainers kiểm tra tạo ví đồng thời, idempotency và rollback |

Redis và RabbitMQ hiện được chuẩn bị ở tầng hạ tầng; chưa có luồng cache hoặc publish/consume nghiệp vụ.

## Cấu trúc thư mục

```text
src/
  BuildingBlocks/
    Shared.Contracts/
    Shared.Observability/
  Gateways/ApiGateway/
  Services/
    Wallet.API/
      Domain/                    # Entity, enum, domain exception
      Infrastructure/Persistence/ # DbContext, mapping, migration
    Transfer.API/
    Notification.Worker/
tests/Wallet.Tests/
docker-compose.yml
MiniWallet.slnx
```

## Yêu cầu

- .NET SDK 10.
- Docker Engine và Docker Compose (hoặc Docker Desktop).
- Git; PowerShell cho các lệnh bên dưới.

Solution sử dụng định dạng **`.slnx`**. Các lệnh restore/build/test phải trỏ tới `MiniWallet.slnx`.

## Khởi động local

### 1. Lấy source và restore

```powershell
git clone https://github.com/ngocquydev/mini-wallet-microservices.git
cd mini-wallet-microservices
dotnet restore MiniWallet.slnx
```

### 2. Cấu hình hạ tầng

```powershell
Copy-Item .env.example .env.local
```

Điền `.env.local`, ví dụ dành cho máy phát triển:

```dotenv
POSTGRES_USER=miniwallet
POSTGRES_PASSWORD=replace-with-local-password
POSTGRES_DB=miniwallet
RABBITMQ_USER=miniwallet
RABBITMQ_PASS=replace-with-local-rabbitmq-password
OTEL_EXPORTER_OTLP_ENDPOINT=http://localhost:4317
```

Thay các mật khẩu mẫu trước khi chạy. `.env.local` đã được Git bỏ qua.

```powershell
docker compose --env-file .env.local up -d
docker compose --env-file .env.local ps
```

| Dịch vụ | Địa chỉ từ máy host |
| --- | --- |
| PostgreSQL | `localhost:5433` (container dùng `5432`) |
| Redis | `localhost:6379` |
| RabbitMQ AMQP | `localhost:5672` |
| RabbitMQ Management | http://localhost:15672 |
| Aspire Dashboard | http://localhost:18888 |
| OTLP gRPC | `http://localhost:4317` |

RabbitMQ Management dùng tài khoản trong `.env.local`. Aspire Dashboard đang cho phép truy cập ẩn danh để phát triển local.

### 3. Cấu hình kết nối Wallet.API

Chạy trong terminal sẽ dùng để migration và khởi động API:

```powershell
$env:ConnectionStrings__WalletDb="Host=localhost;Port=5433;Database=miniwallet;Username=miniwallet;Password=replace-with-local-password"
$env:OTEL_EXPORTER_OTLP_ENDPOINT="http://localhost:4317"
```

Thông tin PostgreSQL phải khớp `.env.local`. ASP.NET Core **không tự đọc `.env.local`**; file này được truyền cho Docker Compose. Biến môi trường trong PowerShell chỉ áp dụng cho terminal hiện tại và các tiến trình được chạy từ đó.

### 4. Áp dụng migration

```powershell
dotnet tool install dotnet-ef --tool-path .tools --version 10.0.15
.\.tools\dotnet-ef database update --project src/Services/Wallet.API --configuration Release
```

Nếu `.tools` đã có `dotnet-ef`, dùng `dotnet tool update` thay cho `install`. Thư mục `.tools` không được commit.

Migration `InitialWallet` tạo:

- `wallets`: số dư khả dụng, số dư tạm giữ, currency, trạng thái; unique index trên UserId.
- `ledger_entries`: các bút toán gắn với ví; foreign key không cho xóa ví đang có bút toán.
- Concurrency token `xmin` của PostgreSQL thông qua thuộc tính `RowVersion`.

Ứng dụng chưa tự chạy migration khi khởi động.

### 5. Chạy Wallet.API

```powershell
dotnet watch --project src/Services/Wallet.API run --launch-profile http
```

`dotnet watch` áp dụng thay đổi khi lưu code và có thể yêu cầu restart cho một số thay đổi.

| Endpoint | Mục đích |
| --- | --- |
| http://localhost:5194/scalar/v1 | Giao diện Scalar để xem và gọi API |
| http://localhost:5194/openapi/v1.json | Tài liệu OpenAPI |
| http://localhost:5194/health | Phản hồi mẫu xác nhận API đang chạy |

Scalar và OpenAPI chỉ bật trong môi trường `Development`. `/health` hiện chưa kiểm tra kết nối PostgreSQL, Redis hoặc RabbitMQ. Chưa có endpoint nạp tiền hay chuyển tiền.

#### Tạo và xem ví

Áp dụng migration `AddWalletIdempotency` bằng lệnh database update ở trên trước khi gọi API.

`POST /wallets/` nhận header bắt buộc `Idempotency-Key` (1–128 ký tự ASCII hiển thị, không chứa khoảng trắng) và body:

```json
{
  "userId": "9fca1492-6bb2-4840-b9d2-96ce8fc0e863",
  "currency": "VND"
}
```

API trả `201` với thông tin ví và header `Location`. Dùng `GET /wallets/{id}` để xem ví (`200` hoặc `404`). Có request mẫu trong `src/Services/Wallet.API/Wallet.API.http`.

- Cùng key và cùng nội dung sau chuẩn hóa: trả lại response ban đầu, kể cả khi gửi đồng thời.
- Cùng key nhưng khác nội dung: `409`.
- Khác key nhưng cùng user đã có ví: `409`.
- UserId rỗng, currency không gồm 3 chữ cái hoặc key không hợp lệ: `400`.

Ví và bản ghi idempotency được commit trong cùng transaction. Unique constraint trên UserId và cặp Scope/Key bảo vệ request đồng thời giữa các instance. Bản ghi idempotency chưa có cơ chế hết hạn; currency hiện chỉ được kiểm tra định dạng, chưa đối chiếu danh sách tiền tệ hỗ trợ.

### 6. Chạy các service khác

Mỗi lệnh chạy trong một terminal riêng:

```powershell
dotnet watch --project src/Gateways/ApiGateway run --launch-profile http
dotnet watch --project src/Services/Transfer.API run --launch-profile http
dotnet watch --project src/Services/Notification.Worker run
```

Gateway nghe tại `http://localhost:5091`; cần bổ sung `ReverseProxy:Routes` và `ReverseProxy:Clusters` để proxy tới service. Transfer.API nghe tại `http://localhost:5046`, có endpoint mẫu `/weatherforecast`.

## Build và chạy Docker image

Mỗi service có Dockerfile riêng. Chạy các lệnh build từ thư mục gốc repository để Docker có thể đọc các project BuildingBlocks:

```powershell
docker build -f src/Services/Wallet.API/Dockerfile -t miniwallet/wallet-api:local .
docker build -f src/Services/Transfer.API/Dockerfile -t miniwallet/transfer-api:local .
docker build -f src/Gateways/ApiGateway/Dockerfile -t miniwallet/api-gateway:local .
docker build -f src/Services/Notification.Worker/Dockerfile -t miniwallet/notification-worker:local .
```

Image dùng build nhiều stage, chỉ chứa output publish trong runtime và chạy với user không phải root. Các API nghe HTTP ở cổng container `8080`. Worker không mở cổng HTTP. `.dockerignore` loại bỏ output build, Git và file secret khỏi build context.

Ví dụ chạy Wallet.API khi PostgreSQL đang được publish ở cổng host `5433` bởi Docker Compose:

```powershell
$env:ConnectionStrings__WalletDb="Host=host.docker.internal;Port=5433;Database=miniwallet;Username=miniwallet;Password=replace-with-local-password"
docker run --rm --name miniwallet-wallet-api -p 5194:8080 --add-host host.docker.internal:host-gateway -e ConnectionStrings__WalletDb -e ASPNETCORE_ENVIRONMENT=Development -e OTEL_EXPORTER_OTLP_ENDPOINT=http://host.docker.internal:4317 miniwallet/wallet-api:local
```

Dừng Wallet.API đang chạy trên host trước để tránh trùng cổng `5194`. Trong container, `localhost` chỉ tới container đó; ví dụ trên kết nối hạ tầng qua host. Truy cập Scalar tại http://localhost:5194/scalar/v1. Chạy migration riêng trước khi gọi API; image không tự áp dụng migration. Biến môi trường Development trong ví dụ dùng để bật Scalar khi chạy local.

Docker Compose hiện chỉ khởi động các dịch vụ hạ tầng; các application image được build/chạy riêng bằng các lệnh trên.

## Build và kiểm tra

```powershell
dotnet restore MiniWallet.slnx
dotnet format MiniWallet.slnx --verify-no-changes --no-restore
dotnet build MiniWallet.slnx --configuration Release --no-restore
dotnet test MiniWallet.slnx --configuration Release --no-build
```

GitHub Actions thực hiện các bước này khi push vào `main`/`develop`, hoặc mở Pull Request hướng tới hai nhánh đó. Integration test dùng Testcontainers nên cần Docker hoạt động; test tự tạo và dọn PostgreSQL riêng, không dùng database local của ứng dụng.

## Quy trình đóng góp

```powershell
git switch -c feat/ten-tinh-nang
# Thực hiện thay đổi và kiểm tra
git add <cac-file-can-commit>
git commit -m "feat: mo ta thay doi"
git push -u origin feat/ten-tinh-nang
```

Mở Pull Request vào `main` hoặc `develop`. Hook `.husky/pre-push` chặn push trực tiếp lên `main` và `master` khi được cài đặt. Không đưa mật khẩu hoặc connection string chứa secret vào commit.

## Xử lý lỗi thường gặp

| Hiện tượng | Cách xử lý |
| --- | --- |
| Scalar trả 404 | Dùng `/scalar/v1`, kiểm tra môi trường Development và khởi động lại tiến trình cũ |
| `/` trả 404 | Wallet.API chưa khai báo route gốc; dùng `/health` hoặc `/scalar/v1` |
| Không kết nối PostgreSQL | Kiểm tra container healthy, cổng host `5433` và biến `ConnectionStrings__WalletDb` |
| Sai mật khẩu sau khi sửa `.env.local` | PostgreSQL giữ tài khoản trong volume đã khởi tạo; sửa file môi trường không đổi tài khoản trong database cũ |
| Build báo DLL đang được sử dụng | Dừng service bằng Ctrl+C rồi build lại |
| CI báo không tìm thấy `.sln` | Dùng `MiniWallet.slnx` |

Xem log hoặc dừng hạ tầng:

```powershell
docker compose --env-file .env.local logs -f postgres
docker compose --env-file .env.local down
```

Lệnh `down` giữ volume PostgreSQL để dữ liệu còn lại cho lần chạy sau.
