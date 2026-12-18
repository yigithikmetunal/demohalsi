using DemoHalsi.Core.Services;
using DemoHalsi.Forms;

namespace DemoHalsi;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();
        var reservationService = new ReservationService();
        Application.Run(new MainForm(reservationService));
    }
}
