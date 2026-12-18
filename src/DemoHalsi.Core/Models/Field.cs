namespace DemoHalsi.Core.Models;

/// <summary>
/// Rezervasyon yapılabilen halı saha bilgisini temsil eder.
/// </summary>
public sealed record Field(int Id, string Name, decimal HourlyPrice)
{
    public override string ToString() => $"{Name} ({HourlyPrice:N0} TL/saat)";
}
