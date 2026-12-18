using DemoHalsi.Core.Models;

namespace DemoHalsi.Core.Services;

/// <summary>
/// Rezervasyon girdilerini doğrulayan yardımcı sınıf.
/// </summary>
public static class ReservationValidator
{
    /// <summary>
    /// Telefon numarasındaki boşluk ve ayraç karakterlerini temizler.
    /// </summary>
    public static string NormalizePhone(string? phone)
    {
        if (string.IsNullOrWhiteSpace(phone))
        {
            return string.Empty;
        }

        return phone
            .Trim()
            .Replace(" ", string.Empty)
            .Replace("-", string.Empty)
            .Replace("(", string.Empty)
            .Replace(")", string.Empty);
    }

    /// <summary>
    /// Saha, tarih, saat dilimi, müşteri adı ve telefon bilgilerini doğrular.
    /// </summary>
    public static ValidationResult Validate(
        Field? field,
        DateOnly date,
        string? timeSlot,
        string? customerName,
        string? phone,
        DateOnly today)
    {
        if (field is null)
        {
            return ValidationResult.Fail("Lütfen bir saha seçiniz.");
        }

        if (date < today)
        {
            return ValidationResult.Fail("Geçmiş bir tarih için rezervasyon yapılamaz.");
        }

        if (string.IsNullOrWhiteSpace(timeSlot))
        {
            return ValidationResult.Fail("Lütfen boş bir saat dilimi seçiniz.");
        }

        string trimmedName = customerName?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(trimmedName))
        {
            return ValidationResult.Fail("Lütfen adınızı ve soyadınızı giriniz.");
        }

        if (trimmedName.Length < 3 || trimmedName.Length > 60)
        {
            return ValidationResult.Fail("Ad soyad 3 ile 60 karakter arasında olmalıdır.");
        }

        foreach (char ch in trimmedName)
        {
            if (!char.IsLetter(ch) && ch != ' ')
            {
                return ValidationResult.Fail("Ad soyad yalnızca harf ve boşluk içerebilir.");
            }
        }

        string normalizedPhone = NormalizePhone(phone);
        if (!IsValidTurkishMobilePhone(normalizedPhone))
        {
            return ValidationResult.Fail("Lütfen geçerli bir telefon numarası giriniz (ör. 05XX XXX XX XX).");
        }

        return ValidationResult.Ok();
    }

    private static bool IsValidTurkishMobilePhone(string normalizedPhone)
    {
        if (string.IsNullOrEmpty(normalizedPhone))
        {
            return false;
        }

        foreach (char ch in normalizedPhone)
        {
            if (!char.IsDigit(ch))
            {
                return false;
            }
        }

        if (normalizedPhone.Length == 11 && normalizedPhone.StartsWith("05", StringComparison.Ordinal))
        {
            return true;
        }

        return normalizedPhone.Length == 10 && normalizedPhone.StartsWith('5');
    }
}
