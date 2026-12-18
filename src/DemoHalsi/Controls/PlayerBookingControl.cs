using System.Drawing;
using System.Windows.Forms;
using DemoHalsi.Core.Models;
using DemoHalsi.Core.Services;

namespace DemoHalsi.Controls;

/// <summary>
/// Oyuncu randevu oluşturma akışını yöneten modüler kullanıcı kontrolü.
/// </summary>
public sealed class PlayerBookingControl : UserControl
{
    private readonly ReservationService _service;
    private readonly ComboBox _cmbField;
    private readonly DateTimePicker _dtpDate;
    private readonly SlotOccupancyStrip _occupancyStrip;
    private readonly ComboBox _cmbTimeSlots;
    private readonly Label _lblSlotStatus;
    private readonly TextBox _txtName;
    private readonly TextBox _txtPhone;
    private readonly TextBox _txtNotes;
    private readonly Label _lblValidationError;
    private readonly Button _btnBook;

    private bool _isRefreshing;

    public PlayerBookingControl(ReservationService service)
    {
        _service = service ?? throw new ArgumentNullException(nameof(service));

        Dock = DockStyle.Fill;
        BackColor = Color.White;
        Padding = new Padding(20);
        Font = new Font("Segoe UI", 9.5f);

        var rootLayout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3
        };
        rootLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        rootLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        rootLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        var lblHeader = new Label
        {
            Text = "Yeni Halı Saha Randevusu Oluştur",
            Font = new Font("Segoe UI", 12f, FontStyle.Bold),
            ForeColor = Color.FromArgb(24, 92, 42),
            AutoSize = true,
            Margin = new Padding(0, 0, 0, 10)
        };
        rootLayout.Controls.Add(lblHeader, 0, 0);

        _occupancyStrip = new SlotOccupancyStrip
        {
            Dock = DockStyle.Top,
            AllowSelection = true
        };
        _occupancyStrip.SlotSelected += OnOccupancySlotSelected;
        rootLayout.Controls.Add(_occupancyStrip, 0, 1);

        var formPanel = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            ColumnCount = 2,
            Padding = new Padding(0, 8, 0, 0)
        };
        formPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 160));
        formPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        _cmbField = new ComboBox
        {
            DropDownStyle = ComboBoxStyle.DropDownList,
            Width = 320
        };
        foreach (Field field in _service.GetFields())
        {
            _cmbField.Items.Add(field);
        }
        if (_cmbField.Items.Count > 0)
        {
            _cmbField.SelectedIndex = 0;
        }
        _cmbField.SelectedIndexChanged += (_, _) =>
        {
            if (!_isRefreshing)
            {
                RefreshAvailableSlots();
            }
        };

        _dtpDate = new DateTimePicker
        {
            Format = DateTimePickerFormat.Short,
            MinDate = DateTime.Today,
            Value = DateTime.Today,
            Width = 180
        };
        _dtpDate.ValueChanged += (_, _) =>
        {
            if (!_isRefreshing)
            {
                RefreshAvailableSlots();
            }
        };

        var slotPanel = new FlowLayoutPanel
        {
            AutoSize = true,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            Margin = new Padding(0)
        };

        _cmbTimeSlots = new ComboBox
        {
            DropDownStyle = ComboBoxStyle.DropDownList,
            Width = 220,
            Margin = new Padding(0, 3, 12, 3)
        };
        _cmbTimeSlots.SelectedIndexChanged += (_, _) =>
        {
            if (!_isRefreshing)
            {
                RefreshOccupancyStripOnly();
            }
        };

        _lblSlotStatus = new Label
        {
            AutoSize = true,
            ForeColor = Color.FromArgb(80, 90, 85),
            Margin = new Padding(0, 7, 0, 0)
        };

        slotPanel.Controls.Add(_cmbTimeSlots);
        slotPanel.Controls.Add(_lblSlotStatus);

        _txtName = new TextBox
        {
            Width = 320,
            PlaceholderText = "Örn. Ahmet Yılmaz"
        };

        _txtPhone = new TextBox
        {
            Width = 220,
            PlaceholderText = "05XX XXX XX XX"
        };

        _txtNotes = new TextBox
        {
            Width = 420,
            PlaceholderText = "Opsiyonel (örn. kaleci eldiveni, nakit ödeme)"
        };

        _lblValidationError = new Label
        {
            AutoSize = true,
            MaximumSize = new Size(560, 0),
            ForeColor = Color.FromArgb(185, 28, 28),
            Font = new Font("Segoe UI", 9f, FontStyle.Bold),
            Visible = false,
            Margin = new Padding(0, 6, 0, 6)
        };

        _btnBook = new Button
        {
            Text = "Randevuyu Onayla",
            Width = 220,
            Height = 42,
            BackColor = Color.FromArgb(30, 126, 52),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Segoe UI", 10f, FontStyle.Bold),
            Cursor = Cursors.Hand,
            Margin = new Padding(0, 8, 0, 0)
        };
        _btnBook.FlatAppearance.BorderSize = 0;
        _btnBook.Click += OnBookClick;

        AddFormRow(formPanel, 0, "Saha Seçimi:", _cmbField);
        AddFormRow(formPanel, 1, "Maç Tarihi:", _dtpDate);
        AddFormRow(formPanel, 2, "Boş Saatler:", slotPanel);
        AddFormRow(formPanel, 3, "Adınız Soyadınız:", _txtName);
        AddFormRow(formPanel, 4, "Telefon Numarası:", _txtPhone);
        AddFormRow(formPanel, 5, "Not (Opsiyonel):", _txtNotes);
        AddFormRow(formPanel, 6, string.Empty, _lblValidationError);
        AddFormRow(formPanel, 7, string.Empty, _btnBook);

        rootLayout.Controls.Add(formPanel, 0, 2);
        Controls.Add(rootLayout);

        _service.ReservationsChanged += OnReservationsChanged;
        Disposed += (_, _) => _service.ReservationsChanged -= OnReservationsChanged;

        RefreshAvailableSlots();
    }

    private static void AddFormRow(TableLayoutPanel panel, int rowIndex, string labelText, Control control)
    {
        panel.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        var lbl = new Label
        {
            Text = labelText,
            AutoSize = true,
            Anchor = AnchorStyles.Left,
            Margin = new Padding(0, 9, 10, 9),
            ForeColor = Color.FromArgb(45, 55, 50)
        };

        control.Margin = new Padding(0, 5, 0, 5);
        panel.Controls.Add(lbl, 0, rowIndex);
        panel.Controls.Add(control, 1, rowIndex);
    }

    private void OnReservationsChanged(object? sender, EventArgs e)
    {
        if (InvokeRequired)
        {
            BeginInvoke(RefreshAvailableSlots);
            return;
        }

        RefreshAvailableSlots();
    }

    private void OnOccupancySlotSelected(object? sender, string slot)
    {
        int index = _cmbTimeSlots.Items.IndexOf(slot);
        if (index >= 0)
        {
            _cmbTimeSlots.SelectedIndex = index;
        }
    }

    private void RefreshAvailableSlots()
    {
        _isRefreshing = true;
        try
        {
            Field? selectedField = _cmbField.SelectedItem as Field;
            DateOnly selectedDate = DateOnly.FromDateTime(_dtpDate.Value);
            string? previousSlot = _cmbTimeSlots.SelectedItem as string;

            _cmbTimeSlots.Items.Clear();

            if (selectedField is null)
            {
                _btnBook.Enabled = false;
                _lblSlotStatus.Text = "Saha bulunamadı.";
                _occupancyStrip.RefreshOccupancy(_service, null, selectedDate);
                return;
            }

            IReadOnlyList<string> available = _service.GetAvailableTimeSlots(selectedField.Id, selectedDate);
            foreach (string slot in available)
            {
                _cmbTimeSlots.Items.Add(slot);
            }

            if (_cmbTimeSlots.Items.Count > 0)
            {
                int restoreIndex = previousSlot is not null ? _cmbTimeSlots.Items.IndexOf(previousSlot) : -1;
                _cmbTimeSlots.SelectedIndex = restoreIndex >= 0 ? restoreIndex : 0;
                _cmbTimeSlots.Enabled = true;
                _btnBook.Enabled = true;
                _btnBook.BackColor = Color.FromArgb(30, 126, 52);
                _lblSlotStatus.Text = $"{available.Count} boş saat dilimi mevcut (tıklayarak da seçebilirsiniz).";
                _lblSlotStatus.ForeColor = Color.FromArgb(65, 95, 75);
            }
            else
            {
                _cmbTimeSlots.Enabled = false;
                _btnBook.Enabled = false;
                _btnBook.BackColor = Color.Gray;
                _lblSlotStatus.Text = "Seçilen tarih ve saha için tüm saatler doludur.";
                _lblSlotStatus.ForeColor = Color.FromArgb(185, 28, 28);
            }

            _occupancyStrip.RefreshOccupancy(
                _service,
                selectedField,
                selectedDate,
                _cmbTimeSlots.SelectedItem as string);
        }
        finally
        {
            _isRefreshing = false;
        }
    }

    private void RefreshOccupancyStripOnly()
    {
        Field? selectedField = _cmbField.SelectedItem as Field;
        DateOnly selectedDate = DateOnly.FromDateTime(_dtpDate.Value);
        _occupancyStrip.RefreshOccupancy(
            _service,
            selectedField,
            selectedDate,
            _cmbTimeSlots.SelectedItem as string);
    }

    private void OnBookClick(object? sender, EventArgs e)
    {
        _lblValidationError.Visible = false;

        Field? selectedField = _cmbField.SelectedItem as Field;
        DateOnly selectedDate = DateOnly.FromDateTime(_dtpDate.Value);
        string? selectedSlot = _cmbTimeSlots.SelectedItem as string;

        (ValidationResult validation, Reservation? reservation) = _service.CreateReservation(
            selectedField,
            selectedDate,
            selectedSlot,
            _txtName.Text,
            _txtPhone.Text,
            _txtNotes.Text);

        if (!validation.IsValid || reservation is null)
        {
            _lblValidationError.Text = validation.ErrorMessage;
            _lblValidationError.Visible = true;
            return;
        }

        MessageBox.Show(
            $"Randevunuz onaylandı!\n\n" +
            $"Saha: {reservation.FieldName}\n" +
            $"Tarih: {reservation.Date:dd.MM.yyyy}\n" +
            $"Saat: {reservation.TimeSlot}\n" +
            $"Müşteri: {reservation.CustomerName}\n" +
            $"Ücret: {reservation.Price:N0} TL",
            "Randevu Onaylandı",
            MessageBoxButtons.OK,
            MessageBoxIcon.Information);

        _txtName.Clear();
        _txtPhone.Clear();
        _txtNotes.Clear();
        _lblValidationError.Visible = false;
        _txtName.Focus();
    }
}
