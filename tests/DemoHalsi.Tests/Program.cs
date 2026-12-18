using DemoHalsi.Core.Models;
using DemoHalsi.Core.Services;

namespace DemoHalsi.Tests;

internal static class Program
{
    private static int Main()
    {
        string tempDir = Path.Combine(Path.GetTempPath(), $"DemoHalsi_Tests_{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempDir);

        int passed = 0;
        int failed = 0;

        try
        {
            var tests = new (string Name, Action Run)[]
            {
                ("1. Geçerli rezervasyon oluşturma ve boş saatlerin azalması", () => TestCreateValidReservation(tempDir)),
                ("2. Aynı saha+tarih+saat çifte rezervasyon engelleme", () => TestDuplicateBookingPrevented(tempDir)),
                ("3. Farklı sahada aynı saat için rezervasyon alabilme", () => TestDifferentFieldSameSlotAllowed(tempDir)),
                ("4. Geçersiz ad-soyad doğrulama reddi", () => TestInvalidCustomerNameRejected(tempDir)),
                ("5. Telefon formatı doğrulama ve normalizasyon", () => TestPhoneValidationAndNormalization(tempDir)),
                ("6. Geçmiş tarihe rezervasyon engelleme", () => TestPastDateRejected(tempDir)),
                ("7. GetOccupancy doluluk sayısının doğruluğu", () => TestOccupancyCount(tempDir)),
                ("8. Rezervasyon iptalinin saati tekrar boşa çıkarması", () => TestCancelFreesTimeSlot(tempDir)),
                ("9. JSON dosya kalıcılığı", () => TestJsonPersistence(tempDir)),
                ("10. Müşteri/telefon araması ve tarih/saha filtreleme", () => TestSearchAndFilters(tempDir))
            };

            foreach ((string name, Action run) in tests)
            {
                try
                {
                    run();
                    Console.WriteLine($"[PASS] {name}");
                    passed++;
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"[FAIL] {name} -> {ex.Message}");
                    failed++;
                }
            }
        }
        finally
        {
            if (Directory.Exists(tempDir))
            {
                Directory.Delete(tempDir, recursive: true);
            }
        }

        Console.WriteLine($"\nToplam: {passed + failed} | Başarılı: {passed} | Başarısız: {failed}");
        return failed == 0 ? 0 : 1;
    }

    private static ReservationService CreateIsolatedService(string tempDir, string testId)
        => new(Path.Combine(tempDir, $"{testId}.json"));

    private static void Assert(bool condition, string message)
    {
        if (!condition)
        {
            throw new InvalidOperationException(message);
        }
    }

    private static void TestCreateValidReservation(string tempDir)
    {
        ReservationService service = CreateIsolatedService(tempDir, "t1");
        Field field = service.GetFields()[0];
        DateOnly today = new(2026, 12, 18);
        int initialCount = service.GetAvailableTimeSlots(field.Id, today).Count;

        (ValidationResult validation, Reservation? reservation) = service.CreateReservation(
            field,
            today,
            "18:00 - 19:00",
            "Ahmet Yılmaz",
            "05551234567",
            "Kaleci eldiveni",
            today);

        Assert(validation.IsValid, $"Geçerli rezervasyon başarısız oldu: {validation.ErrorMessage}");
        Assert(reservation is not null, "Reservation nesnesi null döndü.");
        Assert(service.GetAvailableTimeSlots(field.Id, today).Count == initialCount - 1, "Boş saat sayısı 1 azalmadı.");
    }

    private static void TestDuplicateBookingPrevented(string tempDir)
    {
        ReservationService service = CreateIsolatedService(tempDir, "t2");
        Field field = service.GetFields()[0];
        DateOnly today = new(2026, 12, 18);

        (ValidationResult first, _) = service.CreateReservation(field, today, "19:00 - 20:00", "Mehmet Kaya", "05551112233", null, today);
        Assert(first.IsValid, "İlk rezervasyon başarısız.");

        (ValidationResult second, Reservation? secondRes) = service.CreateReservation(field, today, "19:00 - 20:00", "Ali Demir", "05554445566", null, today);
        Assert(!second.IsValid && secondRes is null, "Aynı saat için ikinci rezervasyona izin verilmemeliydi.");
    }

    private static void TestDifferentFieldSameSlotAllowed(string tempDir)
    {
        ReservationService service = CreateIsolatedService(tempDir, "t3");
        Field field1 = service.GetFields()[0];
        Field field2 = service.GetFields()[1];
        DateOnly today = new(2026, 12, 18);

        (ValidationResult r1, _) = service.CreateReservation(field1, today, "20:00 - 21:00", "Can Öz", "05551112233", null, today);
        (ValidationResult r2, _) = service.CreateReservation(field2, today, "20:00 - 21:00", "Berk Aydın", "05553334455", null, today);

        Assert(r1.IsValid && r2.IsValid, "Farklı sahalarda aynı saat dilimi rezerve edilebilmeli.");
    }

    private static void TestInvalidCustomerNameRejected(string tempDir)
    {
        ReservationService service = CreateIsolatedService(tempDir, "t4");
        Field field = service.GetFields()[0];
        DateOnly today = new(2026, 12, 18);

        (ValidationResult emptyName, _) = service.CreateReservation(field, today, "18:00 - 19:00", "   ", "05551234567", null, today);
        (ValidationResult shortName, _) = service.CreateReservation(field, today, "18:00 - 19:00", "Al", "05551234567", null, today);
        (ValidationResult digitName, _) = service.CreateReservation(field, today, "18:00 - 19:00", "Ahmet 123", "05551234567", null, today);

        Assert(!emptyName.IsValid, "Boş ad reddedilmeli.");
        Assert(!shortName.IsValid, "2 karakterli ad reddedilmeli.");
        Assert(!digitName.IsValid, "Rakam içeren ad reddedilmeli.");
    }

    private static void TestPhoneValidationAndNormalization(string tempDir)
    {
        ReservationService service = CreateIsolatedService(tempDir, "t5");
        Field field = service.GetFields()[0];
        DateOnly today = new(2026, 12, 18);

        (ValidationResult invalidPhone, _) = service.CreateReservation(field, today, "18:00 - 19:00", "Kerem Şen", "12345", null, today);
        Assert(!invalidPhone.IsValid, "Geçersiz telefon reddedilmeli.");

        (ValidationResult formattedPhone, Reservation? res1) = service.CreateReservation(field, today, "18:00 - 19:00", "Kerem Şen", "0555 123 45 67", null, today);
        (ValidationResult tenDigitPhone, Reservation? res2) = service.CreateReservation(field, today, "19:00 - 20:00", "Emre Çelik", "5551234567", null, today);

        Assert(formattedPhone.IsValid && res1?.Phone == "05551234567", "Boşluklu 11 haneli telefon normalize edilip kabul edilmeli.");
        Assert(tenDigitPhone.IsValid && res2?.Phone == "5551234567", "10 haneli 5 ile başlayan telefon kabul edilmeli.");
    }

    private static void TestPastDateRejected(string tempDir)
    {
        ReservationService service = CreateIsolatedService(tempDir, "t6");
        Field field = service.GetFields()[0];
        DateOnly today = new(2026, 12, 18);
        DateOnly yesterday = today.AddDays(-1);

        (ValidationResult pastResult, _) = service.CreateReservation(field, yesterday, "18:00 - 19:00", "Yusuf Koç", "05551234567", null, today);
        Assert(!pastResult.IsValid, "Geçmiş tarihe randevu engellenmeli.");
    }

    private static void TestOccupancyCount(string tempDir)
    {
        ReservationService service = CreateIsolatedService(tempDir, "t7");
        Field field = service.GetFields()[0];
        DateOnly today = new(2026, 12, 18);

        service.CreateReservation(field, today, "17:00 - 18:00", "Oyuncu Bir", "05551110001", null, today);
        service.CreateReservation(field, today, "21:00 - 22:00", "Oyuncu İki", "05551110002", null, today);

        (int booked, int total) = service.GetOccupancy(field.Id, today);
        Assert(booked == 2 && total == 7, $"Doluluk 2/7 beklenirken {booked}/{total} geldi.");
    }

    private static void TestCancelFreesTimeSlot(string tempDir)
    {
        ReservationService service = CreateIsolatedService(tempDir, "t8");
        Field field = service.GetFields()[0];
        DateOnly today = new(2026, 12, 18);
        const string slot = "20:00 - 21:00";

        (_, Reservation? created) = service.CreateReservation(field, today, slot, "Burak Aslan", "05559998877", null, today);
        Assert(created is not null && service.IsSlotBooked(field.Id, today, slot), "Slot dolu görünmeli.");

        bool cancelled = service.CancelReservation(created!.Id);
        Assert(cancelled, "İptal işlemi true dönmeli.");
        Assert(!service.IsSlotBooked(field.Id, today, slot), "İptal sonrası slot tekrar boşa çıkmalı.");
    }

    private static void TestJsonPersistence(string tempDir)
    {
        string path = Path.Combine(tempDir, "t9.json");
        var writerService = new ReservationService(path);
        Field field = writerService.GetFields()[1];
        DateOnly today = new(2026, 12, 18);

        (_, Reservation? created) = writerService.CreateReservation(field, today, "22:00 - 23:00", "Deniz Yıldız", "05557776655", "Forma lazım", today);
        Assert(created is not null, "Kayıt oluşturulamadı.");

        var readerService = new ReservationService(path);
        IReadOnlyList<Reservation> loaded = readerService.GetAllReservations();
        Assert(loaded.Count == 1 && loaded[0].Id == created!.Id && loaded[0].CustomerName == "Deniz Yıldız",
            "Yeni servis örneği JSON kaydını geri yüklemeli.");
    }

    private static void TestSearchAndFilters(string tempDir)
    {
        ReservationService service = CreateIsolatedService(tempDir, "t10");
        Field field1 = service.GetFields()[0];
        Field field2 = service.GetFields()[1];
        DateOnly day1 = new(2026, 12, 18);
        DateOnly day2 = new(2026, 12, 19);

        service.CreateReservation(field1, day1, "18:00 - 19:00", "Murat Şahin", "05321112233", null, day1);
        service.CreateReservation(field2, day2, "19:00 - 20:00", "Selin Acar", "05449990011", null, day1);

        Assert(service.GetReservations(date: day1).Count == 1, "Tarih filtresi 1 kayıt dönmeli.");
        Assert(service.GetReservations(fieldId: field2.Id).Count == 1, "Saha filtresi 1 kayıt dönmeli.");
        Assert(service.GetReservations(searchQuery: "murat").Count == 1, "İsim araması büyük/küçük harf duyarsız çalışmalı.");
        Assert(service.GetReservations(searchQuery: "544999").Count == 1, "Telefon araması eşleşmeli.");
    }
}
