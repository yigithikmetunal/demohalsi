using System.Drawing;
using System.Windows.Forms;
using DemoHalsi.Core.Models;
using DemoHalsi.Core.Services;

namespace DemoHalsi.Controls;

/// <summary>
/// İşletme yöneticisinin saha doluluğunu ve rezervasyonları takip edip iptal edebildiği panel.
/// </summary>
public sealed class AdminDashboardControl : UserControl
{
    private readonly ReservationService _service;
    private readonly ComboBox _cmbFieldFilter;
    private readonly CheckBox _chkDateFilter;
    private readonly DateTimePicker _dtpDateFilter;
    private readonly TextBox _txtSearch;
    private readonly Button _btnClearFilters;
    private readonly SlotOccupancyStrip _occupancyStrip;
    private readonly Label _lblSummaryStats;
    private readonly DataGridView _gridReservations;
    private readonly Button _btnCancelReservation;

    private bool _isRefreshing;

    public AdminDashboardControl(ReservationService service)
    {
        _service = service ?? throw new ArgumentNullException(nameof(service));

        Dock = DockStyle.Fill;
        BackColor = Color.White;
        Padding = new Padding(16);
        Font = new Font("Segoe UI", 9.5f);

        var rootLayout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 4
        };
        rootLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        rootLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        rootLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        rootLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        // 1. Filtre Çubuğu
        var filterPanel = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = true,
            Padding = new Padding(0, 0, 0, 8)
        };

        var lblField = new Label
        {
            Text = "Saha:",
            AutoSize = true,
            Margin = new Padding(0, 6, 6, 0)
        };

        _cmbFieldFilter = new ComboBox
        {
            DropDownStyle = ComboBoxStyle.DropDownList,
            Width = 210,
            Margin = new Padding(0, 2, 14, 0)
        };
        _cmbFieldFilter.Items.Add("Tüm Sahalar");
        foreach (Field field in _service.GetFields())
        {
            _cmbFieldFilter.Items.Add(field);
        }
        _cmbFieldFilter.SelectedIndex = 0;
        _cmbFieldFilter.SelectedIndexChanged += (_, _) =>
        {
            if (!_isRefreshing)
            {
                RefreshDashboard();
            }
        };

        _chkDateFilter = new CheckBox
        {
            Text = "Tarihe Göre:",
            AutoSize = true,
            Checked = false,
            Margin = new Padding(0, 5, 6, 0)
        };

        _dtpDateFilter = new DateTimePicker
        {
            Format = DateTimePickerFormat.Short,
            Value = DateTime.Today,
            Width = 125,
            Enabled = false,
            Margin = new Padding(0, 2, 14, 0)
        };

        _chkDateFilter.CheckedChanged += (_, _) =>
        {
            _dtpDateFilter.Enabled = _chkDateFilter.Checked;
            if (!_isRefreshing)
            {
                RefreshDashboard();
            }
        };
        _dtpDateFilter.ValueChanged += (_, _) =>
        {
            if (!_isRefreshing)
            {
                RefreshDashboard();
            }
        };

        var lblSearch = new Label
        {
            Text = "Ara:",
            AutoSize = true,
            Margin = new Padding(0, 6, 6, 0)
        };

        _txtSearch = new TextBox
        {
            Width = 180,
            PlaceholderText = "Ad veya telefon...",
            Margin = new Padding(0, 2, 10, 0)
        };
        _txtSearch.TextChanged += (_, _) =>
        {
            if (!_isRefreshing)
            {
                RefreshDashboard();
            }
        };

        _btnClearFilters = new Button
        {
            Text = "Filtreleri Sıfırla",
            Width = 120,
            Height = 28,
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(242, 244, 247),
            Margin = new Padding(0, 1, 0, 0)
        };
        _btnClearFilters.Click += (_, _) => ClearFilters();

        filterPanel.Controls.Add(lblField);
        filterPanel.Controls.Add(_cmbFieldFilter);
        filterPanel.Controls.Add(_chkDateFilter);
        filterPanel.Controls.Add(_dtpDateFilter);
        filterPanel.Controls.Add(lblSearch);
        filterPanel.Controls.Add(_txtSearch);
        filterPanel.Controls.Add(_btnClearFilters);

        rootLayout.Controls.Add(filterPanel, 0, 0);

        // 2. Anlık Doluluk Göstergesi (salt okunur)
        _occupancyStrip = new SlotOccupancyStrip
        {
            Dock = DockStyle.Top,
            AllowSelection = false
        };
        rootLayout.Controls.Add(_occupancyStrip, 0, 1);

        // 3. Randevular Tablosu
        _gridReservations = new DataGridView
        {
            Dock = DockStyle.Fill,
            ReadOnly = true,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            AllowUserToResizeRows = false,
            MultiSelect = false,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            RowHeadersVisible = false,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
            BackgroundColor = Color.White,
            BorderStyle = BorderStyle.FixedSingle,
            EnableHeadersVisualStyles = false
        };
        _gridReservations.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(24, 92, 42);
        _gridReservations.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
        _gridReservations.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
        _gridReservations.ColumnHeadersHeight = 32;
        _gridReservations.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(246, 250, 247);
        _gridReservations.SelectionChanged += (_, _) => UpdateActionButtons();

        _gridReservations.Columns.Add(new DataGridViewTextBoxColumn
        {
            Name = "Id",
            Visible = false
        });
        _gridReservations.Columns.Add(new DataGridViewTextBoxColumn
        {
            Name = "Date",
            HeaderText = "Tarih",
            FillWeight = 13
        });
        _gridReservations.Columns.Add(new DataGridViewTextBoxColumn
        {
            Name = "TimeSlot",
            HeaderText = "Saat Dilimi",
            FillWeight = 16
        });
        _gridReservations.Columns.Add(new DataGridViewTextBoxColumn
        {
            Name = "FieldName",
            HeaderText = "Saha",
            FillWeight = 18
        });
        _gridReservations.Columns.Add(new DataGridViewTextBoxColumn
        {
            Name = "CustomerName",
            HeaderText = "Müşteri",
            FillWeight = 20
        });
        _gridReservations.Columns.Add(new DataGridViewTextBoxColumn
        {
            Name = "Phone",
            HeaderText = "Telefon",
            FillWeight = 14
        });
        _gridReservations.Columns.Add(new DataGridViewTextBoxColumn
        {
            Name = "Price",
            HeaderText = "Ücret",
            FillWeight = 10
        });
        _gridReservations.Columns.Add(new DataGridViewTextBoxColumn
        {
            Name = "Notes",
            HeaderText = "Not",
            FillWeight = 19
        });

        rootLayout.Controls.Add(_gridReservations, 0, 2);

        // 4. Alt Özet ve İptal Çubuğu
        var footerPanel = new Panel
        {
            Dock = DockStyle.Bottom,
            Height = 46,
            Padding = new Padding(0, 8, 0, 0)
        };

        _lblSummaryStats = new Label
        {
            AutoSize = true,
            Location = new Point(0, 14),
            Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
            ForeColor = Color.FromArgb(40, 50, 45)
        };

        _btnCancelReservation = new Button
        {
            Text = "Seçili Randevuyu İptal Et",
            Width = 210,
            Height = 34,
            Dock = DockStyle.Right,
            BackColor = Color.FromArgb(185, 28, 28),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
            Enabled = false,
            Cursor = Cursors.Hand
        };
        _btnCancelReservation.FlatAppearance.BorderSize = 0;
        _btnCancelReservation.Click += OnCancelReservationClick;

        footerPanel.Controls.Add(_lblSummaryStats);
        footerPanel.Controls.Add(_btnCancelReservation);
        rootLayout.Controls.Add(footerPanel, 0, 3);

        Controls.Add(rootLayout);

        _service.ReservationsChanged += OnReservationsChanged;
        Disposed += (_, _) => _service.ReservationsChanged -= OnReservationsChanged;

        RefreshDashboard();
    }

    private void OnReservationsChanged(object? sender, EventArgs e)
    {
        if (InvokeRequired)
        {
            BeginInvoke(RefreshDashboard);
            return;
        }

        RefreshDashboard();
    }

    private void ClearFilters()
    {
        _isRefreshing = true;
        try
        {
            _cmbFieldFilter.SelectedIndex = 0;
            _chkDateFilter.Checked = false;
            _dtpDateFilter.Enabled = false;
            _dtpDateFilter.Value = DateTime.Today;
            _txtSearch.Clear();
        }
        finally
        {
            _isRefreshing = false;
        }

        RefreshDashboard();
    }

    private void RefreshDashboard()
    {
        Field? selectedField = _cmbFieldFilter.SelectedItem as Field;
        DateOnly? filterDate = _chkDateFilter.Checked
            ? DateOnly.FromDateTime(_dtpDateFilter.Value)
            : null;
        string search = _txtSearch.Text;

        DateOnly stripDate = filterDate ?? DateOnly.FromDateTime(DateTime.Today);
        Field? stripField = selectedField ?? _service.GetFields().FirstOrDefault();
        _occupancyStrip.RefreshOccupancy(_service, stripField, stripDate);

        IReadOnlyList<Reservation> filtered = _service.GetReservations(
            filterDate,
            selectedField?.Id,
            search);

        _gridReservations.Rows.Clear();
        decimal totalRevenue = 0m;

        foreach (Reservation r in filtered)
        {
            _gridReservations.Rows.Add(
                r.Id,
                r.Date.ToString("dd.MM.yyyy"),
                r.TimeSlot,
                r.FieldName,
                r.CustomerName,
                r.Phone,
                $"{r.Price:N0} TL",
                string.IsNullOrWhiteSpace(r.Notes) ? "-" : r.Notes);
            totalRevenue += r.Price;
        }

        _lblSummaryStats.Text = $"Listelenen Randevu: {filtered.Count} | Toplam Tutar: {totalRevenue:N0} TL";
        UpdateActionButtons();
    }

    private void UpdateActionButtons()
    {
        bool hasSelection = _gridReservations.SelectedRows.Count > 0;
        _btnCancelReservation.Enabled = hasSelection;
        _btnCancelReservation.BackColor = hasSelection
            ? Color.FromArgb(185, 28, 28)
            : Color.Gray;
    }

    private void OnCancelReservationClick(object? sender, EventArgs e)
    {
        if (_gridReservations.SelectedRows.Count == 0)
        {
            return;
        }

        DataGridViewRow row = _gridReservations.SelectedRows[0];
        if (row.Cells["Id"].Value is not Guid reservationId)
        {
            return;
        }

        string customer = row.Cells["CustomerName"].Value?.ToString() ?? string.Empty;
        string dateText = row.Cells["Date"].Value?.ToString() ?? string.Empty;
        string slotText = row.Cells["TimeSlot"].Value?.ToString() ?? string.Empty;

        DialogResult confirm = MessageBox.Show(
            $"{customer} adına {dateText} ({slotText}) randevusunu iptal etmek istediğinize emin misiniz?\n\n" +
            "İptal edilen saat dilimi Oyuncu Ekranında tekrar boşa çıkacaktır.",
            "Randevu İptal Onayı",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Question);

        if (confirm != DialogResult.Yes)
        {
            return;
        }

        _service.CancelReservation(reservationId);
    }
}
