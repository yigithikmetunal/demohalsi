namespace DemoHalsi.Core.Models;

/// <summary>
/// Onaylanmış bir halı saha rezervasyonunu temsil eder.
/// </summary>
public sealed class Reservation
{
    public Guid Id { get; init; }
    public int FieldId { get; init; }
    public string FieldName { get; init; } = string.Empty;
    public DateOnly Date { get; init; }
    public string TimeSlot { get; init; } = string.Empty;
    public string CustomerName { get; init; } = string.Empty;
    public string Phone { get; init; } = string.Empty;
    public string Notes { get; init; } = string.Empty;
    public decimal Price { get; init; }
    public DateTime CreatedAt { get; init; }
}
