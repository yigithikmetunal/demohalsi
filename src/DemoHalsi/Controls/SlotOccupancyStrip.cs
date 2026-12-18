using System.Drawing;
using System.Windows.Forms;
using DemoHalsi.Core.Models;
using DemoHalsi.Core.Services;

namespace DemoHalsi.Controls;

/// <summary>
/// Seçili saha ve tarih için tüm saat dilimlerinin doluluk durumunu görsel rozetlerle gösterir.
/// </summary>
public sealed class SlotOccupancyStrip : UserControl
{
    private readonly Label _lblSummary;
    private readonly FlowLayoutPanel _flowSlots;
    private readonly List<Button> _slotButtons = [];

    public SlotOccupancyStrip()
    {
        Height = 98;
        Margin = new Padding(0, 4, 0, 8);
        BackColor = Color.FromArgb(247, 250, 248);
        BorderStyle = BorderStyle.FixedSingle;
        Padding = new Padding(10, 8, 10, 8);

        _lblSummary = new Label
        {
            Dock = DockStyle.Top,
            Height = 22,
            Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
            ForeColor = Color.FromArgb(30, 80, 45),
            Text = "Saatlik Doluluk Durumu"
        };

        _flowSlots = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = true,
            AutoScroll = true,
            Padding = new Padding(0, 4, 0, 0)
        };

        Controls.Add(_flowSlots);
        Controls.Add(_lblSummary);
    }

    public bool AllowSelection { get; set; }

    public event EventHandler<string>? SlotSelected;

    public void RefreshOccupancy(ReservationService service, Field? field, DateOnly date, string? selectedSlot = null)
    {
        _flowSlots.SuspendLayout();
        _flowSlots.Controls.Clear();
        _slotButtons.Clear();

        if (field is null)
        {
            _lblSummary.Text = "Doluluk bilgisi için saha seçiniz.";
            _flowSlots.ResumeLayout();
            return;
        }

        IReadOnlyList<string> allSlots = service.GetAllTimeSlots();
        (int booked, int total) = service.GetOccupancy(field.Id, date);
        int percentage = total == 0 ? 0 : (int)Math.Round(booked * 100.0 / total);

        _lblSummary.Text = $"{field.Name} — {date:dd.MM.yyyy} | Doluluk: {booked} / {total} (%{percentage})";

        foreach (string slot in allSlots)
        {
            bool isBooked = service.IsSlotBooked(field.Id, date, slot);
            bool isSelected = !isBooked && string.Equals(slot, selectedSlot, StringComparison.Ordinal);

            var btn = new Button
            {
                Text = isBooked ? $"{slot}\nDOLU" : $"{slot}\nBOŞ",
                Width = 104,
                Height = 46,
                Margin = new Padding(0, 0, 6, 6),
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 8f, isSelected ? FontStyle.Bold : FontStyle.Regular),
                Tag = slot,
                Enabled = AllowSelection && !isBooked,
                Cursor = AllowSelection && !isBooked ? Cursors.Hand : Cursors.Default
            };

            if (isBooked)
            {
                btn.BackColor = Color.FromArgb(253, 232, 232);
                btn.ForeColor = Color.FromArgb(165, 39, 39);
                btn.FlatAppearance.BorderColor = Color.FromArgb(229, 165, 165);
                btn.FlatAppearance.BorderSize = 1;
            }
            else if (isSelected)
            {
                btn.BackColor = Color.FromArgb(30, 126, 52);
                btn.ForeColor = Color.White;
                btn.FlatAppearance.BorderColor = Color.FromArgb(20, 90, 36);
                btn.FlatAppearance.BorderSize = 2;
            }
            else
            {
                btn.BackColor = Color.FromArgb(226, 245, 232);
                btn.ForeColor = Color.FromArgb(24, 100, 42);
                btn.FlatAppearance.BorderColor = Color.FromArgb(132, 204, 152);
                btn.FlatAppearance.BorderSize = 1;
            }

            if (AllowSelection && !isBooked)
            {
                btn.Click += (_, _) => SlotSelected?.Invoke(this, slot);
            }

            _slotButtons.Add(btn);
            _flowSlots.Controls.Add(btn);
        }

        _flowSlots.ResumeLayout();
    }
}
