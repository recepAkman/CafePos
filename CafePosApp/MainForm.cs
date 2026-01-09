using System.Drawing.Drawing2D;
using CafePosApp.Data;
using CafePosApp.Models;

namespace CafePosApp;

public sealed class MainForm : Form
{
    private readonly FlowLayoutPanel _tablePanel;
    private readonly FlowLayoutPanel _productPanel;
    private ListView _orderList = null!;
    private readonly TextBox _searchBox;
    private readonly List<Product> _products;

    public MainForm()
    {
        Text = "Cafe POS";
        MinimumSize = new Size(1200, 700);
        BackColor = Color.FromArgb(245, 246, 248);
        Font = new Font("Segoe UI", 10F, FontStyle.Regular, GraphicsUnit.Point);

        SqliteDatabase.EnsureSchema();

        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3,
            BackColor = BackColor
        };
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 56));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 80));
        Controls.Add(root);

        var searchPanel = BuildSearchPanel();
        root.Controls.Add(searchPanel, 0, 0);

        var contentPanel = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 3,
            BackColor = BackColor
        };
        contentPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 220));
        contentPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        contentPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 320));
        root.Controls.Add(contentPanel, 0, 1);

        _tablePanel = BuildTablePanel();
        contentPanel.Controls.Add(_tablePanel, 0, 0);

        _productPanel = BuildProductPanel();
        contentPanel.Controls.Add(_productPanel, 1, 0);

        var orderPanel = BuildOrderPanel();
        contentPanel.Controls.Add(orderPanel, 2, 0);

        var paymentPanel = BuildPaymentPanel();
        root.Controls.Add(paymentPanel, 0, 2);

        _products = BuildSampleProducts();
        RenderProducts(_products);
    }

    private Panel BuildSearchPanel()
    {
        var panel = new Panel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(24, 12, 24, 12),
            BackColor = Color.White
        };

        var title = new Label
        {
            Text = "Sipariş Ekranı",
            AutoSize = true,
            Font = new Font(Font, FontStyle.Bold),
            ForeColor = Color.FromArgb(44, 62, 80),
            Dock = DockStyle.Left,
            Padding = new Padding(0, 6, 0, 0)
        };

        _searchBox = new TextBox
        {
            PlaceholderText = "Ürün ara...",
            Width = 320,
            Dock = DockStyle.Right,
            BorderStyle = BorderStyle.FixedSingle
        };
        _searchBox.TextChanged += (_, _) => ApplySearchFilter();

        panel.Controls.Add(_searchBox);
        panel.Controls.Add(title);
        return panel;
    }

    private FlowLayoutPanel BuildTablePanel()
    {
        var panel = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(16),
            AutoScroll = true,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            BackColor = Color.FromArgb(237, 240, 243)
        };

        panel.Controls.Add(new Label
        {
            Text = "Masalar",
            AutoSize = true,
            Font = new Font(Font, FontStyle.Bold),
            ForeColor = Color.FromArgb(74, 85, 104),
            Margin = new Padding(4, 4, 4, 12)
        });

        for (var i = 1; i <= 12; i++)
        {
            var button = new Button
            {
                Text = $"Masa {i}",
                Width = 160,
                Height = 44,
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.White,
                ForeColor = Color.FromArgb(45, 55, 72),
                Margin = new Padding(4, 0, 4, 10)
            };
            button.FlatAppearance.BorderColor = Color.FromArgb(216, 220, 226);
            panel.Controls.Add(button);
        }

        return panel;
    }

    private FlowLayoutPanel BuildProductPanel()
    {
        var panel = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(16, 20, 16, 16),
            AutoScroll = true,
            BackColor = BackColor,
            WrapContents = true
        };
        return panel;
    }

    private Panel BuildOrderPanel()
    {
        var panel = new Panel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(16),
            BackColor = Color.White
        };

        var header = new Label
        {
            Text = "Adisyon",
            AutoSize = true,
            Font = new Font(Font, FontStyle.Bold),
            ForeColor = Color.FromArgb(74, 85, 104),
            Dock = DockStyle.Top,
            Padding = new Padding(0, 0, 0, 12)
        };

        _orderList = new ListView
        {
            Dock = DockStyle.Fill,
            View = View.Details,
            FullRowSelect = true,
            GridLines = false,
            BorderStyle = BorderStyle.None,
            BackColor = Color.White
        };
        _orderList.Columns.Add("Ürün", 160);
        _orderList.Columns.Add("Adet", 60, HorizontalAlignment.Center);
        _orderList.Columns.Add("Fiyat", 80, HorizontalAlignment.Right);

        panel.Controls.Add(_orderList);
        panel.Controls.Add(header);
        return panel;
    }

    private Panel BuildPaymentPanel()
    {
        var panel = new Panel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(24, 12, 24, 12),
            BackColor = Color.White
        };

        var buttons = new FlowLayoutPanel
        {
            Dock = DockStyle.Left,
            AutoSize = true,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            Padding = new Padding(0),
            Margin = new Padding(0)
        };

        var cashButton = BuildPaymentButton("Nakit Ödeme", Color.FromArgb(56, 161, 105));
        var cardButton = BuildPaymentButton("Kart Ödeme", Color.FromArgb(66, 153, 225));
        cardButton.Margin = new Padding(12, 0, 0, 0);

        buttons.Controls.Add(cashButton);
        buttons.Controls.Add(cardButton);
        panel.Controls.Add(buttons);

        return panel;
    }

    private Button BuildPaymentButton(string text, Color accentColor)
    {
        var button = new Button
        {
            Text = text,
            Height = 48,
            Width = 180,
            FlatStyle = FlatStyle.Flat,
            BackColor = accentColor,
            ForeColor = Color.White
        };
        button.FlatAppearance.BorderSize = 0;
        return button;
    }

    private List<Product> BuildSampleProducts()
    {
        return new List<Product>
        {
            new() { Id = 1, Name = "Latte", Price = 95 },
            new() { Id = 2, Name = "Americano", Price = 80 },
            new() { Id = 3, Name = "Cappuccino", Price = 90 },
            new() { Id = 4, Name = "Mocha", Price = 100 },
            new() { Id = 5, Name = "Soğuk Kahve", Price = 110 },
            new() { Id = 6, Name = "Cheesecake", Price = 120 },
            new() { Id = 7, Name = "Brownie", Price = 95 },
            new() { Id = 8, Name = "Sandviç", Price = 105 },
            new() { Id = 9, Name = "Limonata", Price = 70 },
            new() { Id = 10, Name = "Çay", Price = 45 },
            new() { Id = 11, Name = "Bitki Çayı", Price = 60 },
            new() { Id = 12, Name = "Su", Price = 25 }
        };
    }

    private void ApplySearchFilter()
    {
        var keyword = _searchBox.Text.Trim();
        if (string.IsNullOrWhiteSpace(keyword))
        {
            RenderProducts(_products);
            return;
        }

        var filtered = _products
            .Where(product => product.Name.Contains(keyword, StringComparison.CurrentCultureIgnoreCase))
            .ToList();
        RenderProducts(filtered);
    }

    private void RenderProducts(IEnumerable<Product> products)
    {
        _productPanel.SuspendLayout();
        _productPanel.Controls.Clear();

        foreach (var product in products)
        {
            _productPanel.Controls.Add(BuildProductCard(product));
        }

        _productPanel.ResumeLayout();
    }

    private Control BuildProductCard(Product product)
    {
        var card = new Panel
        {
            Width = 180,
            Height = 200,
            Margin = new Padding(10),
            BackColor = Color.White,
            Padding = new Padding(10)
        };
        card.Paint += (_, args) =>
        {
            args.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using var pen = new Pen(Color.FromArgb(229, 231, 235));
            var rect = new Rectangle(0, 0, card.Width - 1, card.Height - 1);
            args.Graphics.DrawRoundedRectangle(pen, rect, 12);
        };

        var image = new PictureBox
        {
            Dock = DockStyle.Top,
            Height = 90,
            BackColor = Color.FromArgb(243, 244, 246),
            SizeMode = PictureBoxSizeMode.Zoom
        };
        if (!string.IsNullOrWhiteSpace(product.ImagePath) && File.Exists(product.ImagePath))
        {
            image.Image = Image.FromFile(product.ImagePath);
        }

        var nameLabel = new Label
        {
            Text = product.Name,
            AutoSize = false,
            Dock = DockStyle.Top,
            Height = 32,
            TextAlign = ContentAlignment.MiddleLeft,
            Font = new Font(Font, FontStyle.Bold),
            ForeColor = Color.FromArgb(31, 41, 55)
        };

        var priceLabel = new Label
        {
            Text = $"{product.Price:0} ₺",
            AutoSize = false,
            Dock = DockStyle.Top,
            Height = 24,
            TextAlign = ContentAlignment.MiddleLeft,
            ForeColor = Color.FromArgb(107, 114, 128)
        };

        var addButton = new Button
        {
            Text = "Ekle",
            Dock = DockStyle.Bottom,
            Height = 32,
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(99, 102, 241),
            ForeColor = Color.White
        };
        addButton.FlatAppearance.BorderSize = 0;
        addButton.Click += (_, _) => AddToOrder(product);

        card.Controls.Add(addButton);
        card.Controls.Add(priceLabel);
        card.Controls.Add(nameLabel);
        card.Controls.Add(image);

        return card;
    }

    private void AddToOrder(Product product)
    {
        foreach (ListViewItem item in _orderList.Items)
        {
            if (!string.Equals(item.Text, product.Name, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            var quantity = int.Parse(item.SubItems[1].Text);
            quantity++;
            item.SubItems[1].Text = quantity.ToString();
            item.SubItems[2].Text = $"{product.Price * quantity:0} ₺";
            return;
        }

        var newItem = new ListViewItem(product.Name);
        newItem.SubItems.Add("1");
        newItem.SubItems.Add($"{product.Price:0} ₺");
        _orderList.Items.Add(newItem);
    }
}

internal static class GraphicsExtensions
{
    public static void DrawRoundedRectangle(this Graphics graphics, Pen pen, Rectangle bounds, int radius)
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
