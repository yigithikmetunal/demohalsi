namespace DemoHalsi.Core.Models;

/// <summary>
/// Form ve iş kuralı doğrulama sonucunu taşır.
/// </summary>
public sealed record ValidationResult(bool IsValid, string ErrorMessage)
{
    public static ValidationResult Ok() => new(true, string.Empty);

    public static ValidationResult Fail(string errorMessage) => new(false, errorMessage);
}
