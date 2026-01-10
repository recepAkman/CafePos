using System.Drawing.Drawing2D;

namespace CafePosApp.Controls;

public sealed class ModalDialog : Form
{
    private readonly Label _messageLabel;
    private readonly TextBox? _inputBox;
    private bool _confirmed;

    private ModalDialog(string title, string message, bool showInput, string confirmText, string cancelText)
    {
        Text = title;
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.CenterParent;
        BackColor = Color.White;
        Size = new Size(420, showInput ? 230 : 190);
        Font = new Font("Segoe UI", 10F, FontStyle.Regular, GraphicsUnit.Point);
        Padding = new Padding(20);

        var container = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Color.White
        };
        container.Paint += (_, args) =>
        {
            args.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using var pen = new Pen(Color.FromArgb(229, 231, 235));
            var rect = new Rectangle(0, 0, container.Width - 1, container.Height - 1);
            DrawRoundedRectangle(args.Graphics, pen, rect, 12);
        };

        var titleLabel = new Label
        {
            Text = title,
            AutoSize = true,
            Font = new Font(Font, FontStyle.Bold),
            ForeColor = Color.FromArgb(44, 62, 80),
            Dock = DockStyle.Top,
            Padding = new Padding(0, 0, 0, 10)
        };

        _messageLabel = new Label
        {
            Text = message,
            AutoSize = false,
            Height = 70,
            Dock = DockStyle.Top,
            ForeColor = Color.FromArgb(74, 85, 104)
        };

        _inputBox = showInput
            ? new TextBox
            {
                Dock = DockStyle.Top,
                Height = 32,
                BorderStyle = BorderStyle.FixedSingle
            }
            : null;

        var buttonPanel = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom,
            FlowDirection = FlowDirection.RightToLeft,
            Height = 48,
            Padding = new Padding(0),
            WrapContents = false
        };

        var confirmButton = new Button
        {
            Text = confirmText,
            Height = 36,
            Width = 120,
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(99, 102, 241),
            ForeColor = Color.White,
            Cursor = Cursors.Hand
        };
        confirmButton.FlatAppearance.BorderSize = 0;
        confirmButton.Click += (_, _) =>
        {
            _confirmed = true;
            DialogResult = DialogResult.OK;
            Close();
        };

        var cancelButton = new Button
        {
            Text = cancelText,
            Height = 36,
            Width = 120,
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(237, 242, 247),
            ForeColor = Color.FromArgb(74, 85, 104),
            Cursor = Cursors.Hand
        };
        cancelButton.FlatAppearance.BorderColor = Color.FromArgb(226, 232, 240);
        cancelButton.Click += (_, _) =>
        {
            _confirmed = false;
            DialogResult = DialogResult.Cancel;
            Close();
        };

        buttonPanel.Controls.Add(confirmButton);
        buttonPanel.Controls.Add(cancelButton);

        container.Controls.Add(buttonPanel);
        if (_inputBox != null)
        {
            container.Controls.Add(_inputBox);
        }
        container.Controls.Add(_messageLabel);
        container.Controls.Add(titleLabel);

        Controls.Add(container);
    }

    public static bool ShowConfirm(Form owner, string title, string message)
    {
        using var dialog = new ModalDialog(title, message, false, "Onayla", "Vazgeç");
        return dialog.ShowDialog(owner) == DialogResult.OK && dialog._confirmed;
    }

    public static bool ShowInput(Form owner, string title, string message, out string? input)
    {
        using var dialog = new ModalDialog(title, message, true, "Kaydet", "Vazgeç");
        var result = dialog.ShowDialog(owner) == DialogResult.OK && dialog._confirmed;
        input = dialog._inputBox?.Text.Trim();
        return result;
    }

    public static void ShowInfo(Form owner, string title, string message)
    {
        using var dialog = new ModalDialog(title, message, false, "Tamam", "Kapat");
        dialog.ShowDialog(owner);
    }

    private static void DrawRoundedRectangle(Graphics graphics, Pen pen, Rectangle bounds, int radius)
    {
        using var path = new GraphicsPath();
        var diameter = radius * 2;
        path.AddArc(bounds.X, bounds.Y, diameter, diameter, 180, 90);
        path.AddArc(bounds.Right - diameter, bounds.Y, diameter, diameter, 270, 90);
        path.AddArc(bounds.Right - diameter, bounds.Bottom - diameter, diameter, diameter, 0, 90);
        path.AddArc(bounds.X, bounds.Bottom - diameter, diameter, diameter, 90, 90);
        path.CloseFigure();
        graphics.DrawPath(pen, path);
    }
}
