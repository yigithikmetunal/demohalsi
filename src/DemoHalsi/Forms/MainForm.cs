using System.Drawing;
using System.Windows.Forms;
using DemoHalsi.Controls;
using DemoHalsi.Core.Services;

namespace DemoHalsi.Forms;

/// <summary>
/// Oyuncu ve yönetici akışlarını sekmeli modüler yapıda sunan ana uygulama penceresi.
/// </summary>
public sealed class MainForm : Form
{
    private readonly ReservationService _service;
    private readonly ToolStripStatusLabel _statusLabel;

    public MainForm(ReservationService service)
    {
        _service = service ?? throw new ArgumentNullException(nameof(service));

        Text = "DEMOhalsı — Halı Saha Rezervasyon Otomasyonu";
        Size = new Size(920, 660);
        MinimumSize = new Size(840, 600);
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Color.White;
        Font = new Font("Segoe UI", 9.5f);

        var headerPanel = new Panel
        {
            Dock = DockStyle.Top,
            Height = 64,
            BackColor = Color.FromArgb(24, 92, 42),
            Padding = new Padding(18, 10, 18, 10)
        };

        var lblTitle = new Label
        {
            Text = "DEMOhalsı — Halı Saha Rezervasyon Otomasyonu",
            Font = new Font("Segoe UI", 14f, FontStyle.Bold),
            ForeColor = Color.White,
            AutoSize = true,
            Location = new Point(18, 10)
        };

        var lblSubtitle = new Label
        {
            Text = "Saha doluluk takibi ve randevu yönetimi masaüstü demo uygulaması",
            Font = new Font("Segoe UI", 9f),
            ForeColor = Color.FromArgb(215, 240, 222),
            AutoSize = true,
            Location = new Point(20, 38)
        };

        headerPanel.Controls.Add(lblTitle);
        headerPanel.Controls.Add(lblSubtitle);

        var tabControl = new TabControl
        {
            Dock = DockStyle.Fill,
            Font = new Font("Segoe UI", 10f)
        };

        var tabPlayer = new TabPage("Oyuncu Ekranı (Randevu Al)");
        tabPlayer.Controls.Add(new PlayerBookingControl(_service));

        var tabAdmin = new TabPage("Yönetici Ekranı (Doluluk & Randevular)");
        tabAdmin.Controls.Add(new AdminDashboardControl(_service));

        tabControl.TabPages.Add(tabPlayer);
        tabControl.TabPages.Add(tabAdmin);

        var statusStrip = new StatusStrip
        {
            BackColor = Color.FromArgb(244, 246, 245)
        };
        _statusLabel = new ToolStripStatusLabel();
        statusStrip.Items.Add(_statusLabel);

        Controls.Add(tabControl);
        Controls.Add(headerPanel);
        Controls.Add(statusStrip);

        _service.ReservationsChanged += OnReservationsChanged;
        Disposed += (_, _) => _service.ReservationsChanged -= OnReservationsChanged;

        UpdateStatusBar();
    }

    private void OnReservationsChanged(object? sender, EventArgs e)
    {
        if (InvokeRequired)
        {
            BeginInvoke(UpdateStatusBar);
            return;
        }

        UpdateStatusBar();
    }

    private void UpdateStatusBar()
    {
        int count = _service.GetAllReservations().Count;
        _statusLabel.Text = $"Aktif Randevu: {count}   |   Kayıt Dosyası: {_service.StorageFilePath}";
    }
}
