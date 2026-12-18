# DEMOhalsı — Halı Saha Rezervasyon Otomasyonu

C# / .NET 8 Windows Forms kullanılarak geliştirilmiş, halı saha doluluk takibi ve randevu/rezervasyon süreçlerini sade bir masaüstü arayüzü üzerinden yöneten çalıştırılabilir (`.exe`) demo uygulamasıdır.

## Özellikler

- **Oyuncu Ekranı (Randevu Al):**
  - Saha (`Saha 1 - Açık`, `Saha 2 - Kapalı`), tarih ve boş saat seçimi
  - Tıklanabilir canlı saatlik doluluk şeridi (`Boş` / `Dolu` rozetleri)
  - Aynı saha, tarih ve saat için çifte rezervasyonu otomatik engelleme
  - Temel veri doğrulama (geçmiş tarih engeli, ad-soyad ve Türkiye cep telefonu format kontrolü)
- **Yönetici Ekranı (Doluluk & Randevular):**
  - Saha, tarih ve müşteri adı/telefonuna göre canlı filtreleme ve arama
  - Anlık doluluk oranı ve listelenen toplam gelir özeti
  - Tek tıkla rezervasyon iptali (iptal edilen saat anında Oyuncu Ekranında boşa çıkar)
- **Yerel Kalıcılık:**
  - Rezervasyonlar harici veritabanı kurulumu gerektirmeden `%LocalAppData%\DemoHalsi\reservations.json` dosyasına kaydedilir.

## Klasör Yapısı

```text
demohalsi/
├── DemoHalsi.sln
├── .gitignore
├── README.md
├── src/
│   ├── DemoHalsi.Core/
│   │   ├── Models/          # Field, Reservation, ValidationResult
│   │   └── Services/        # ReservationService, ReservationValidator
│   └── DemoHalsi/
│       ├── Controls/        # PlayerBookingControl, AdminDashboardControl, SlotOccupancyStrip
│       ├── Forms/           # MainForm
│       └── Program.cs
└── tests/
    └── DemoHalsi.Tests/     # Otomatik doğrulama ve iş kuralı testleri
```

## Gereksinimler

- Windows 10 / 11
- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) (veya `.exe` çalıştırmak için .NET 8 Desktop Runtime)

## Kurulum ve Çalıştırma

### Uygulamayı Çalıştırma
```powershell
dotnet run --project src\DemoHalsi\DemoHalsi.csproj
```

### Release `.exe` Üretme
```powershell
dotnet build DemoHalsi.sln -c Release
```
Derleme sonrasında çalıştırılabilir dosya şu konumda oluşturulur:
`src\DemoHalsi\bin\Release\net8.0-windows\DEMOhalsi.exe`

### Testleri Çalıştırma
```powershell
dotnet run --project tests\DemoHalsi.Tests\DemoHalsi.Tests.csproj -c Release
```
