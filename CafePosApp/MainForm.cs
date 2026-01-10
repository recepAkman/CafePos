using System.Drawing.Drawing2D;
using CafePosApp.Controls;
using CafePosApp.Data;
using CafePosApp.Models;

namespace CafePosApp;

public sealed class MainForm : Form
{
    private readonly FlowLayoutPanel _tablePanel;
    private readonly FlowLayoutPanel _productPanel;
    private ListView _orderList = null!;
    private readonly TextBox _searchBox;
    private List<Product> _products = new();
    private readonly Dictionary<int, OrderLine> _orderLines = new();
    private int? _selectedTable;
    private readonly TableLayoutPanel _orderLayout;
    private readonly Panel _contentHost;
    private readonly ProductsAdminControl _productsAdminControl;
    private readonly ReportsControl _reportsControl;
    private readonly List<Button> _tableButtons = new();

    public MainForm()
    {
        Text = "Cafe POS";
        MinimumSize = new Size(1200, 700);
        BackColor = Color.FromArgb(245, 246, 248);
        Font = new Font("Segoe UI", 10F, FontStyle.Regular, GraphicsUnit.Point);

        AppDb.EnsureSchema();

        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2,
            BackColor = BackColor
        };
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 52));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        Controls.Add(root);

        var navPanel = BuildNavigationPanel();
        root.Controls.Add(navPanel, 0, 0);

        _contentHost = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = BackColor
        };
        root.Controls.Add(_contentHost, 0, 1);

        _orderLayout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3,
            BackColor = BackColor
        };
        _orderLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 56));
        _orderLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        _orderLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 80));
        _contentHost.Controls.Add(_orderLayout);

        var searchPanel = BuildSearchPanel();
        _orderLayout.Controls.Add(searchPanel, 0, 0);

        var contentPanel = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 3,
            BackColor = BackColor
        };
        contentPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 220));
        contentPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        contentPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 320));
        _orderLayout.Controls.Add(contentPanel, 0, 1);

        _tablePanel = BuildTablePanel();
        contentPanel.Controls.Add(_tablePanel, 0, 0);

        _productPanel = BuildProductPanel();
        contentPanel.Controls.Add(_productPanel, 1, 0);

        var orderPanel = BuildOrderPanel();
        contentPanel.Controls.Add(orderPanel, 2, 0);

        var paymentPanel = BuildPaymentPanel();
        _orderLayout.Controls.Add(paymentPanel, 0, 2);

        _productsAdminControl = new ProductsAdminControl();
        _productsAdminControl.Visible = false;
        _productsAdminControl.ProductsChanged += (_, _) => LoadProducts();
        _contentHost.Controls.Add(_productsAdminControl);

        _reportsControl = new ReportsControl
        {
            Visible = false
        };
        _contentHost.Controls.Add(_reportsControl);

        LoadProducts();
    }

    private Panel BuildNavigationPanel()
    {
        var panel = new Panel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(24, 8, 24, 8),
            BackColor = Color.White
        };

        var navButtons = new FlowLayoutPanel
        {
            Dock = DockStyle.Left,
            AutoSize = true,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false
        };

        var orderButton = BuildNavButton("Sipariş");
        var settingsButton = BuildNavButton("Ayarlar");
        var reportsButton = BuildNavButton("Raporlar");

        orderButton.Click += (_, _) => ShowSection(SectionType.Order);
        settingsButton.Click += (_, _) => ShowSection(SectionType.Settings);
        reportsButton.Click += (_, _) => ShowSection(SectionType.Reports);

        navButtons.Controls.Add(orderButton);
        navButtons.Controls.Add(settingsButton);
        navButtons.Controls.Add(reportsButton);

        panel.Controls.Add(navButtons);
        return panel;
    }

    private Button BuildNavButton(string text)
    {
        var button = new Button
        {
            Text = text,
            Height = 34,
            Width = 110,
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(237, 242, 247),
            ForeColor = Color.FromArgb(45, 55, 72),
            Cursor = Cursors.Hand,
            Margin = new Padding(0, 0, 12, 0)
        };
        button.FlatAppearance.BorderColor = Color.FromArgb(226, 232, 240);
        return button;
    }

    private void ShowSection(SectionType section)
    {
        _orderLayout.Visible = section == SectionType.Order;
        _productsAdminControl.Visible = section == SectionType.Settings;
        _reportsControl.Visible = section == SectionType.Reports;
        if (section == SectionType.Order)
        {
            LoadProducts();
        }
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
                Margin = new Padding(4, 0, 4, 10),
                Cursor = Cursors.Hand
            };
            button.FlatAppearance.BorderColor = Color.FromArgb(216, 220, 226);
            var tableNo = i;
            button.Click += (_, _) => SelectTable(tableNo, button);
            panel.Controls.Add(button);
            _tableButtons.Add(button);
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
        cashButton.Click += (_, _) => CompletePayment("Nakit");
        cardButton.Click += (_, _) => CompletePayment("Kart");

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
            ForeColor = Color.White,
            Cursor = Cursors.Hand
        };
        button.FlatAppearance.BorderSize = 0;
        return button;
    }

    private void LoadProducts()
    {
        _products = AppDb.GetActiveProducts();
        ApplySearchFilter();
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
        var imagePath = ResolveImagePath(product.ImagePath);
        if (!string.IsNullOrWhiteSpace(imagePath) && File.Exists(imagePath))
        {
            image.Image = Image.FromFile(imagePath);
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
            ForeColor = Color.White,
            Cursor = Cursors.Hand
        };
        addButton.FlatAppearance.BorderSize = 0;
        addButton.Click += (_, _) => AddToOrder(product);

        card.Controls.Add(addButton);
        card.Controls.Add(priceLabel);
        card.Controls.Add(nameLabel);
        card.Controls.Add(image);

        return card;
    }

    private void SelectTable(int tableNo, Button button)
    {
        _selectedTable = tableNo;
        foreach (var tableButton in _tableButtons)
        {
            tableButton.BackColor = Color.White;
            tableButton.ForeColor = Color.FromArgb(45, 55, 72);
        }

        button.BackColor = Color.FromArgb(99, 102, 241);
        button.ForeColor = Color.White;
    }

    private void UpdateOrderListItem(OrderLine line)
    {
        foreach (ListViewItem item in _orderList.Items)
        {
            if (item.Tag is not OrderLine tagLine || tagLine.ProductId != line.ProductId)
            {
                continue;
            }

            item.SubItems[1].Text = line.Quantity.ToString();
            item.SubItems[2].Text = $"{line.LineTotal:0} ₺";
            return;
        }
    }

    private void CompletePayment(string paymentType)
    {
        if (_selectedTable is null)
        {
            ModalDialog.ShowInfo(this, "Masa Seçimi", "Ödeme almak için bir masa seçiniz.");
            return;
        }

        if (_orderLines.Count == 0)
        {
            ModalDialog.ShowInfo(this, "Boş Adisyon", "Ödeme almak için ürün ekleyiniz.");
            return;
        }

        var total = _orderLines.Values.Sum(line => line.LineTotal);
        var sale = new Sale
        {
            CreatedAt = DateTime.Now,
            TableNo = _selectedTable.Value,
            PaymentType = paymentType,
            Total = total
        };

        var items = _orderLines.Values.Select(line => new SaleItem
        {
            ProductId = line.ProductId,
            ProductNameSnapshot = line.Name,
            UnitPriceSnapshot = line.UnitPrice,
            Qty = line.Quantity,
            LineTotal = line.LineTotal
        }).ToList();

        AppDb.AddSale(sale, items);
        ClearOrder();
        ModalDialog.ShowInfo(this, "Ödeme Tamamlandı", "Satış kaydı alındı.");
    }

    private void ClearOrder()
    {
        _orderLines.Clear();
        _orderList.Items.Clear();
    }

    private static string? ResolveImagePath(string? imagePath)
    {
        if (string.IsNullOrWhiteSpace(imagePath))
        {
            return null;
        }

        return Path.IsPathRooted(imagePath)
            ? imagePath
            : Path.Combine(AppContext.BaseDirectory, imagePath);
    }

    private void AddToOrder(Product product)
    {
        if (_orderLines.TryGetValue(product.Id, out var line))
        {
            line.Quantity += 1;
            UpdateOrderListItem(line);
            return;
        }

        var orderLine = new OrderLine(product.Id, product.Name, product.Price, 1);
        _orderLines.Add(product.Id, orderLine);

        var newItem = new ListViewItem(product.Name)
        {
            Tag = orderLine
        };
        newItem.SubItems.Add(orderLine.Quantity.ToString());
        newItem.SubItems.Add($"{orderLine.LineTotal:0} ₺");
        _orderList.Items.Add(newItem);
    }
}

public enum SectionType
{
    Order,
    Settings,
    Reports
}

internal sealed class OrderLine
{
    public OrderLine(int productId, string name, decimal unitPrice, int quantity)
    {
        ProductId = productId;
        Name = name;
        UnitPrice = unitPrice;
        Quantity = quantity;
    }

    public int ProductId { get; }
    public string Name { get; }
    public decimal UnitPrice { get; }
    public int Quantity { get; set; }
    public decimal LineTotal => UnitPrice * Quantity;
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
