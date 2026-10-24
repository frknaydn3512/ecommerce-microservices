# E-Commerce Microservices

ASP.NET Core, RabbitMQ ve React ile yazılmış, iki servisten oluşan küçük bir e-ticaret uygulaması. Sipariş servisi ile stok servisi birbirini doğrudan çağırmaz, **RabbitMQ üzerinden mesajla** haberleşir. Proje bir Windows Server 2022 sanal makinesine (IIS + Windows Service) deploy edilerek de denenmiştir.

## Mimari

```mermaid
flowchart LR
    UI[React + TypeScript<br/>shop-ui] -->|HTTP + JWT| API[ShopApi<br/>ASP.NET Core]
    API -->|OrderCreated| MQ{{RabbitMQ}}
    MQ -->|OrderCreated| STOCK[StockService<br/>Worker]
    STOCK -->|StockReserved / StockRejected| MQ
    MQ -->|StockReserved / StockRejected| API
    API --> DB[(SQL Server)]
    STOCK --> DB
```

Sipariş akışı:

1. Kullanıcı sipariş verir, `ShopApi` siparişi `Pending` olarak kaydeder ve `OrderCreated` mesajı yayınlar.
2. `StockService` mesajı alır, stok yeterliyse düşer ve `StockReserved`, yetersizse `StockRejected` yayınlar.
3. `ShopApi` sonucu dinler, siparişi `Completed` veya `Cancelled` (sebebiyle birlikte) yapar.
4. Arayüz `Pending` sipariş varken sonucu kısa aralıklarla sorgulayıp durumu canlı gösterir.

Stok servisi kapalıyken bile sipariş alınabilir. Mesaj kuyrukta bekler, servis açılınca işlenir.

## Kullanılan teknolojiler

| Katman | Teknoloji |
| --- | --- |
| API | ASP.NET Core (.NET 10), Entity Framework Core, JWT |
| Mesajlaşma | RabbitMQ, MassTransit |
| Stok servisi | .NET Worker Service (Windows Service olarak çalışabilir) |
| Veritabanı | SQL Server (LocalDB / Express) |
| Arayüz | React, TypeScript, Vite, React Router |
| Deploy | IIS, Windows Server 2022 (Hyper-V) |

## Özellikler

- Kayıt ve giriş (JWT), `Customer` ve `Admin` rolleri
- Ürün ve kategori yönetimi (yazma işlemleri sadece Admin)
- Sepet ve sipariş verme, sipariş geçmişi
- Asenkron stok düşme, sipariş durumu: `Pending`, `Completed`, `Cancelled`
- Global hata yakalama (`IExceptionHandler` + `ProblemDetails`)
- Scalar ile API dokümantasyonu (geliştirme ortamında)

## Tasarım kararları

- **DTO kullanımı:** Entity'ler dışarıya açılmaz, kullanıcı listesi gibi yerlerde `PasswordHash` hiç çekilmez.
- **Fiyat kopyalanır:** Sipariş satırı ürün adı ve birim fiyatı kendi içinde saklar, ürün fiyatı değişse bile eski siparişin tutarı değişmez.
- **Idempotency:** Aynı `OrderCreated` mesajı iki kez gelirse stok tekrar düşmez. İşlenen siparişler `StockReservations` tablosuna yazılır, sipariş tarafı da sadece `Pending` siparişi günceller.
- **Eşzamanlılık:** Ürünlerde `RowVersion` vardır. Aynı anda iki işlem aynı stoğu değiştirmeye çalışırsa biri çakışma alır ve MassTransit mesajı yeniden dener.
- **Şifreler:** `PasswordHasher` ile tuzlu hash olarak saklanır. Giriş hatasında "e-posta yok" ile "şifre yanlış" aynı mesajı verir.
- **En az yetki:** Sunucuda her uygulama kendi hesabıyla çalışır (`IIS APPPOOL\ShopApi`, `NT SERVICE\StockService`), stok servisine sadece okuma/yazma yetkisi verilir.

## Lokalde çalıştırma

Gereksinimler: .NET 10 SDK, Node.js 18+, Docker, SQL Server LocalDB (Visual Studio ile gelir).

```bash
git clone https://github.com/frknaydn3512/ecommerce-microservices.git
cd ecommerce-microservices
```

**1. RabbitMQ'yu başlat**

```bash
docker run -d --name rabbitmq -p 5672:5672 -p 15672:15672 rabbitmq:4-management
```

Yönetim paneli: http://localhost:15672 (kullanıcı `guest`, şifre `guest`)

**2. API ayarlarını oluştur**

`ShopApi/appsettings.Development.example.json` dosyasını `ShopApi/appsettings.Development.json` olarak kopyalayıp anahtar ve admin şifresini kendine göre değiştir (JWT anahtarı en az 32 karakter olmalı).

**3. Veritabanını oluştur ve API'yi başlat**

```bash
cd ShopApi
dotnet ef database update
dotnet watch
```

API: http://localhost:5164, dokümantasyon: http://localhost:5164/scalar/v1

**4. Stok servisini başlat** (yeni terminal)

```bash
cd StockService
dotnet run
```

**5. Arayüzü başlat** (yeni terminal)

`shop-ui` içine `.env` dosyası oluştur:

```
VITE_API_URL=http://localhost:5164
```

```bash
cd shop-ui
npm install
npm run dev
```

Arayüz: http://localhost:5173

İlk giriş için `appsettings.Development.json` içinde tanımladığın admin hesabını kullanabilirsin. Ürün ve kategori eklemek için Scalar ekranını kullanabilirsin.

## Sunucuya deploy (özet)

- **ShopApi:** `dotnet publish -c Release`, IIS'te "No Managed Code" uygulama havuzu ve .NET Hosting Bundle ile yayınlanır.
- **StockService:** `Microsoft.Extensions.Hosting.WindowsServices` ile Windows servisi olarak kurulur (`New-Service`).
- **shop-ui:** `npm run build`, çıktı (`dist`) IIS'te statik site olarak yayınlanır, `HashRouter` kullanıldığı için ek yönlendirme ayarı gerekmez.
- Gizli ayarlar (JWT anahtarı, şifreler) repoda tutulmaz, sunucuda `appsettings.Production.json` ile verilir.

## Bilinen eksikler ve yol haritası

- **Outbox pattern:** Sipariş kaydedildikten sonra mesaj gitmeden uygulama çökerse sipariş `Pending` kalır. MassTransit'in EF Core outbox desteği ile çözülebilir.
- **Ayrı veritabanları:** Servisler şu an aynı veritabanını paylaşıyor, gerçek mikroservis yaklaşımında her servisin kendi veritabanı olmalı.
- **Canlı bildirim:** Sipariş durumu şu an polling ile güncelleniyor, SignalR ile sunucudan itilebilir.
- Admin için ürün/kategori yönetim ekranı
- Otomatik testler ve CI
