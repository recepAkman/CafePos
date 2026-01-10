using CafePosApp.Data;
using CafePosApp.Models;

namespace CafePosApp.Controls;

public sealed class ProductsAdminControl : UserControl
{
    public event EventHandler? ProductsChanged;

    private readonly DataGridView _grid;
    private readonly TextBox _searchBox;
    private readonly TextBox _nameBox;
    private readonly TextBox _priceBox;
    private readonly CheckBox _activeCheck;
    private readonly Label _imageLabel;
    private string? _selectedImagePath;
    private int _selectedProductId;
    private string? _existingImagePath;

    public ProductsAdminControl()
    {
        Dock = DockStyle.Fill;
        BackColor = Color.FromArgb(245, 246, 248);
        Padding = new Padding(24);

        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 65));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 35));

        var leftPanel = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            RowCount = 2
        };
        leftPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 60));
        leftPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        var searchPanel = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Color.White,
            Padding = new Padding(16)
        };
        var searchLabel = new Label
        {
            Text = "Ürün Yönetimi",
            AutoSize = true,
            Font = new Font("Segoe UI", 11F, FontStyle.Bold),
            ForeColor = Color.FromArgb(44, 62, 80),
            Dock = DockStyle.Left,
            Padding = new Padding(0, 6, 0, 0)
        };
        _searchBox = new TextBox
        {
            PlaceholderText = "Ürün ara...",
            Width = 260,
            Dock = DockStyle.Right,
            BorderStyle = BorderStyle.FixedSingle
        };
        _searchBox.TextChanged += (_, _) => LoadProducts();
        searchPanel.Controls.Add(_searchBox);
        searchPanel.Controls.Add(searchLabel);

        _grid = new DataGridView
        {
            Dock = DockStyle.Fill,
            BackgroundColor = Color.White,
            BorderStyle = BorderStyle.None,
            AutoGenerateColumns = false,
            AllowUserToAddRows = false,
            ReadOnly = true,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            RowHeadersVisible = false
        };
        _grid.Columns.Add(new DataGridViewTextBoxColumn
        {
            DataPropertyName = nameof(ProductRow.Name),
            HeaderText = "Ürün",
            Width = 220
        });
        _grid.Columns.Add(new DataGridViewTextBoxColumn
        {
            DataPropertyName = nameof(ProductRow.PriceDisplay),
            HeaderText = "Fiyat",
            Width = 90
        });
        _grid.Columns.Add(new DataGridViewCheckBoxColumn
        {
            DataPropertyName = nameof(ProductRow.IsActive),
            HeaderText = "Aktif",
            Width = 60
        });
        _grid.SelectionChanged += (_, _) => LoadSelection();

        leftPanel.Controls.Add(searchPanel, 0, 0);
        leftPanel.Controls.Add(_grid, 0, 1);

        var formPanel = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Color.White,
            Padding = new Padding(20)
        };

        var formLayout = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            ColumnCount = 1
        };

        formLayout.Controls.Add(BuildFieldLabel("Ürün Adı"));
        _nameBox = new TextBox { Dock = DockStyle.Top, BorderStyle = BorderStyle.FixedSingle };
        formLayout.Controls.Add(_nameBox);

        formLayout.Controls.Add(BuildFieldLabel("Fiyat"));
        _priceBox = new TextBox { Dock = DockStyle.Top, BorderStyle = BorderStyle.FixedSingle };
        formLayout.Controls.Add(_priceBox);

        formLayout.Controls.Add(BuildFieldLabel("Resim"));
        var imageRow = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false
        };
        var imageButton = new Button
        {
            Text = "Resim Seç",
            Width = 120,
            Height = 34,
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(237, 242, 247),
            ForeColor = Color.FromArgb(45, 55, 72),
            Cursor = Cursors.Hand
        };
        imageButton.FlatAppearance.BorderColor = Color.FromArgb(226, 232, 240);
        imageButton.Click += (_, _) => SelectImage();
        _imageLabel = new Label
        {
            Text = "Seçilmedi",
            AutoSize = true,
            Padding = new Padding(8, 8, 0, 0),
            ForeColor = Color.FromArgb(107, 114, 128)
        };
        imageRow.Controls.Add(imageButton);
        imageRow.Controls.Add(_imageLabel);
        formLayout.Controls.Add(imageRow);

        _activeCheck = new CheckBox
        {
            Text = "Aktif",
            Checked = true,
            AutoSize = true,
            ForeColor = Color.FromArgb(74, 85, 104)
        };
        formLayout.Controls.Add(_activeCheck);

        var actionRow = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            FlowDirection = FlowDirection.LeftToRight,
            Padding = new Padding(0, 16, 0, 0)
        };

        var saveButton = new Button
        {
            Text = "Kaydet / Güncelle",
            Width = 160,
            Height = 40,
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(99, 102, 241),
            ForeColor = Color.White,
            Cursor = Cursors.Hand
        };
        saveButton.FlatAppearance.BorderSize = 0;
        saveButton.Click += (_, _) => SaveProduct();

        var deleteButton = new Button
        {
            Text = "Sil",
            Width = 90,
            Height = 40,
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(229, 62, 62),
            ForeColor = Color.White,
            Cursor = Cursors.Hand
        };
        deleteButton.FlatAppearance.BorderSize = 0;
        deleteButton.Click += (_, _) => SoftDeleteProduct();

        actionRow.Controls.Add(saveButton);
        actionRow.Controls.Add(deleteButton);

        formPanel.Controls.Add(actionRow);
        formPanel.Controls.Add(formLayout);

        layout.Controls.Add(leftPanel, 0, 0);
        layout.Controls.Add(formPanel, 1, 0);

        Controls.Add(layout);

        LoadProducts();
    }

    private static Label BuildFieldLabel(string text)
    {
        return new Label
        {
            Text = text,
            AutoSize = true,
            ForeColor = Color.FromArgb(74, 85, 104),
            Padding = new Padding(0, 12, 0, 6)
        };
    }

    private void LoadProducts()
    {
        var products = AppDb.GetProducts(_searchBox.Text.Trim(), includeInactive: true);
        var rows = products.Select(product => new ProductRow(product)).ToList();
        _grid.DataSource = rows;
    }

    private void LoadSelection()
    {
        if (_grid.CurrentRow?.DataBoundItem is not ProductRow row)
        {
            return;
        }

        _selectedProductId = row.Id;
        _nameBox.Text = row.Name;
        _priceBox.Text = row.Price.ToString("0.##");
        _activeCheck.Checked = row.IsActive;
        _existingImagePath = row.ImagePath;
        _selectedImagePath = null;
        _imageLabel.Text = string.IsNullOrWhiteSpace(row.ImagePath) ? "Seçilmedi" : Path.GetFileName(row.ImagePath);
    }

    private void SelectImage()
    {
        using var dialog = new OpenFileDialog
        {
            Filter = "Resim Dosyaları|*.png;*.jpg;*.jpeg;*.bmp",
            Title = "Ürün Resmi Seç"
        };

        if (dialog.ShowDialog(this) == DialogResult.OK)
        {
            _selectedImagePath = dialog.FileName;
            _imageLabel.Text = Path.GetFileName(dialog.FileName);
        }
    }

    private void SaveProduct()
    {
        if (string.IsNullOrWhiteSpace(_nameBox.Text))
        {
            ModalDialog.ShowInfo(FindForm()!, "Eksik Bilgi", "Ürün adı giriniz.");
            return;
        }

        if (!decimal.TryParse(_priceBox.Text, out var price))
        {
            ModalDialog.ShowInfo(FindForm()!, "Geçersiz Fiyat", "Fiyat alanı geçerli bir sayı olmalıdır.");
            return;
        }

        var imagePath = _existingImagePath;
        if (!string.IsNullOrWhiteSpace(_selectedImagePath))
        {
            imagePath = CopyImageToLocal(_selectedImagePath);
        }

        var product = new Product
        {
            Id = _selectedProductId,
            Name = _nameBox.Text.Trim(),
            Price = price,
            ImagePath = imagePath,
            IsActive = _activeCheck.Checked
        };

        AppDb.UpsertProduct(product);
        ClearForm();
        LoadProducts();
        ProductsChanged?.Invoke(this, EventArgs.Empty);
        ModalDialog.ShowInfo(FindForm()!, "Kaydedildi", "Ürün bilgileri güncellendi.");
    }

    private void SoftDeleteProduct()
    {
        if (_selectedProductId == 0)
        {
            ModalDialog.ShowInfo(FindForm()!, "Seçim Yok", "Silmek için bir ürün seçiniz.");
            return;
        }

        var confirm = ModalDialog.ShowConfirm(FindForm()!, "Silme Onayı", "Ürün pasife alınsın mı?");
        if (!confirm)
        {
            return;
        }

        AppDb.SetProductActive(_selectedProductId, false);
        ClearForm();
        LoadProducts();
        ProductsChanged?.Invoke(this, EventArgs.Empty);
    }

    private string CopyImageToLocal(string sourcePath)
    {
        var imageFolder = Path.Combine(AppContext.BaseDirectory, "Images");
        Directory.CreateDirectory(imageFolder);
        var fileName = $"{Guid.NewGuid()}{Path.GetExtension(sourcePath)}";
        var destination = Path.Combine(imageFolder, fileName);
        File.Copy(sourcePath, destination, true);
        return Path.Combine("Images", fileName);
    }

    private void ClearForm()
    {
        _selectedProductId = 0;
        _nameBox.Text = string.Empty;
        _priceBox.Text = string.Empty;
        _activeCheck.Checked = true;
        _selectedImagePath = null;
        _existingImagePath = null;
        _imageLabel.Text = "Seçilmedi";
    }

    private sealed class ProductRow
    {
        public ProductRow(Product product)
        {
            Id = product.Id;
            Name = product.Name;
            Price = product.Price;
            IsActive = product.IsActive;
            ImagePath = product.ImagePath;
        }

        public int Id { get; }
        public string Name { get; }
        public decimal Price { get; }
        public string PriceDisplay => $"{Price:0.##} ₺";
        public bool IsActive { get; }
        public string? ImagePath { get; }
    }
}
