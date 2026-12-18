using System.Text.Json;
using DemoHalsi.Core.Models;

namespace DemoHalsi.Core.Services;

/// <summary>
/// Halı saha doluluk takibi, rezervasyon oluşturma/iptal etme ve JSON kalıcılığını yönetir.
/// </summary>
public sealed class ReservationService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true
    };

    private readonly List<Field> _fields =
    [
        new Field(1, "Saha 1 - Açık", 1400m),
        new Field(2, "Saha 2 - Kapalı", 1800m)
    ];

    private readonly List<string> _timeSlots =
    [
        "17:00 - 18:00",
        "18:00 - 19:00",
        "19:00 - 20:00",
        "20:00 - 21:00",
        "21:00 - 22:00",
        "22:00 - 23:00",
        "23:00 - 00:00"
    ];

    private readonly List<Reservation> _reservations = [];

    public ReservationService(string? storageFilePath = null)
    {
        StorageFilePath = string.IsNullOrWhiteSpace(storageFilePath)
            ? Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "DemoHalsi",
                "reservations.json")
            : storageFilePath;

        LoadFromDisk();
    }

    public string StorageFilePath { get; }

    public event EventHandler? ReservationsChanged;

    public IReadOnlyList<Field> GetFields() => _fields.AsReadOnly();

    public IReadOnlyList<string> GetAllTimeSlots() => _timeSlots.AsReadOnly();

    public IReadOnlyList<Reservation> GetAllReservations()
        => _reservations
            .OrderBy(r => r.Date)
            .ThenBy(r => GetTimeSlotOrder(r.TimeSlot))
            .ThenBy(r => r.FieldId)
            .ToList()
            .AsReadOnly();

    public IReadOnlyList<Reservation> GetReservations(
        DateOnly? date = null,
        int? fieldId = null,
        string? searchQuery = null)
    {
        IEnumerable<Reservation> query = _reservations;

        if (date.HasValue)
        {
            query = query.Where(r => r.Date == date.Value);
        }

        if (fieldId.HasValue)
        {
            query = query.Where(r => r.FieldId == fieldId.Value);
        }

        if (!string.IsNullOrWhiteSpace(searchQuery))
        {
            string term = searchQuery.Trim();
            string normalizedTerm = ReservationValidator.NormalizePhone(term);

            query = query.Where(r =>
                r.CustomerName.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                r.Phone.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                (!string.IsNullOrEmpty(normalizedTerm) &&
                 ReservationValidator.NormalizePhone(r.Phone).Contains(normalizedTerm, StringComparison.OrdinalIgnoreCase)));
        }

        return query
            .OrderBy(r => r.Date)
            .ThenBy(r => GetTimeSlotOrder(r.TimeSlot))
            .ThenBy(r => r.FieldId)
            .ToList()
            .AsReadOnly();
    }

    public bool IsSlotBooked(int fieldId, DateOnly date, string timeSlot)
        => _reservations.Any(r =>
            r.FieldId == fieldId &&
            r.Date == date &&
            string.Equals(r.TimeSlot, timeSlot, StringComparison.Ordinal));

    public IReadOnlyList<string> GetAvailableTimeSlots(int fieldId, DateOnly date)
        => _timeSlots
            .Where(slot => !IsSlotBooked(fieldId, date, slot))
            .ToList()
            .AsReadOnly();

    public (int Booked, int Total) GetOccupancy(int fieldId, DateOnly date)
    {
        int booked = _timeSlots.Count(slot => IsSlotBooked(fieldId, date, slot));
        return (booked, _timeSlots.Count);
    }

    public (ValidationResult Validation, Reservation? Reservation) CreateReservation(
        Field? field,
        DateOnly date,
        string? timeSlot,
        string? customerName,
        string? phone,
        string? notes = null,
        DateOnly? todayOverride = null)
    {
        DateOnly today = todayOverride ?? DateOnly.FromDateTime(DateTime.Today);
        ValidationResult validation = ReservationValidator.Validate(
            field,
            date,
            timeSlot,
            customerName,
            phone,
            today);

        if (!validation.IsValid)
        {
            return (validation, null);
        }

        Field selectedField = field!;
        string selectedSlot = timeSlot!.Trim();

        if (!_timeSlots.Contains(selectedSlot, StringComparer.Ordinal))
        {
            return (ValidationResult.Fail("Geçersiz saat dilimi seçildi."), null);
        }

        if (IsSlotBooked(selectedField.Id, date, selectedSlot))
        {
            return (ValidationResult.Fail($"{selectedField.Name} için {selectedSlot} saati zaten doludur."), null);
        }

        var reservation = new Reservation
        {
            Id = Guid.NewGuid(),
            FieldId = selectedField.Id,
            FieldName = selectedField.Name,
            Date = date,
            TimeSlot = selectedSlot,
            CustomerName = customerName!.Trim(),
            Phone = ReservationValidator.NormalizePhone(phone),
            Notes = notes?.Trim() ?? string.Empty,
            Price = selectedField.HourlyPrice,
            CreatedAt = DateTime.Now
        };

        _reservations.Add(reservation);
        SaveToDisk();
        ReservationsChanged?.Invoke(this, EventArgs.Empty);

        return (ValidationResult.Ok(), reservation);
    }

    public bool CancelReservation(Guid reservationId)
    {
        int removed = _reservations.RemoveAll(r => r.Id == reservationId);
        if (removed == 0)
        {
            return false;
        }

        SaveToDisk();
        ReservationsChanged?.Invoke(this, EventArgs.Empty);
        return true;
    }

    private int GetTimeSlotOrder(string timeSlot)
    {
        int index = _timeSlots.IndexOf(timeSlot);
        return index >= 0 ? index : int.MaxValue;
    }

    private void LoadFromDisk()
    {
        _reservations.Clear();

        if (!File.Exists(StorageFilePath))
        {
            return;
        }

        try
        {
            string json = File.ReadAllText(StorageFilePath);
            if (string.IsNullOrWhiteSpace(json))
            {
                return;
            }

            List<Reservation>? loaded = JsonSerializer.Deserialize<List<Reservation>>(json, JsonOptions);
            if (loaded is not null)
            {
                _reservations.AddRange(loaded);
            }
        }
        catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException)
        {
            _reservations.Clear();
        }
    }

    private void SaveToDisk()
    {
        string? directory = Path.GetDirectoryName(StorageFilePath);
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        string json = JsonSerializer.Serialize(_reservations, JsonOptions);
        File.WriteAllText(StorageFilePath, json);
    }
}
