using CafePosApp.Data;
using CafePosApp.Models;
using ClosedXML.Excel;
using QuestPDF.Fluent;
using QuestPDF.Infrastructure;

namespace CafePosApp.Controls;

public sealed class ReportsControl : UserControl
{
    private readonly DateTimePicker _fromPicker;
    private readonly DateTimePicker _toPicker;
    private readonly Label _totalRevenueLabel;
    private readonly Label _cashTotalLabel;
    private readonly Label _cardTotalLabel;
    private readonly DataGridView _productSalesGrid;
    private readonly DataGridView _tableSalesGrid;
    private readonly DataGridView _salesGrid;
    private readonly DataGridView _saleItemsGrid;
    private readonly DataGridView _cancelledGrid;
    private readonly Button _cancelSaleButton;

    public ReportsControl()
    {
        Dock = DockStyle.Fill;
        BackColor = Color.FromArgb(245, 246, 248);
        Padding = new Padding(24);

        QuestPDF.Settings.License = LicenseType.Community;

        var mainLayout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            RowCount = 2
        };
        mainLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 70));
        mainLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        var headerPanel = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Color.White,
            Padding = new Padding(16)
        };

        var titleLabel = new Label
        {
            Text = "Raporlar",
            AutoSize = true,
            Font = new Font("Segoe UI", 11F, FontStyle.Bold),
            ForeColor = Color.FromArgb(44, 62, 80),
            Dock = DockStyle.Left,
            Padding = new Padding(0, 6, 0, 0)
        };

        var filtersPanel = new FlowLayoutPanel
        {
            Dock = DockStyle.Right,
            AutoSize = true,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            Padding = new Padding(0)
        };

        _fromPicker = new DateTimePicker
        {
            Width = 140,
            Format = DateTimePickerFormat.Short
        };
        _toPicker = new DateTimePicker
        {
            Width = 140,
            Format = DateTimePickerFormat.Short
        };
        var refreshButton = BuildActionButton("Yenile", Color.FromArgb(99, 102, 241));
        refreshButton.Click += (_, _) => RefreshReports();
        var excelButton = BuildActionButton("Excel'e Aktar", Color.FromArgb(56, 161, 105));
        excelButton.Click += (_, _) => ExportToExcel();
        var pdfButton = BuildActionButton("PDF Oluştur", Color.FromArgb(66, 153, 225));
        pdfButton.Click += (_, _) => ExportToPdf();

        filtersPanel.Controls.Add(new Label { Text = "Başlangıç", AutoSize = true, Padding = new Padding(0, 6, 0, 0) });
        filtersPanel.Controls.Add(_fromPicker);
        filtersPanel.Controls.Add(new Label { Text = "Bitiş", AutoSize = true, Padding = new Padding(12, 6, 0, 0) });
        filtersPanel.Controls.Add(_toPicker);
        filtersPanel.Controls.Add(refreshButton);
        filtersPanel.Controls.Add(excelButton);
        filtersPanel.Controls.Add(pdfButton);

        headerPanel.Controls.Add(filtersPanel);
        headerPanel.Controls.Add(titleLabel);

        var tabs = new TabControl
        {
            Dock = DockStyle.Fill
        };

        var summaryTab = new TabPage("Ciro Özeti")
        {
            BackColor = Color.FromArgb(245, 246, 248)
        };
        summaryTab.Controls.Add(BuildSummaryPanel());

        var productTab = new TabPage("Ürün Satışları")
        {
            BackColor = Color.FromArgb(245, 246, 248)
        };
        _productSalesGrid = BuildGrid();
        _productSalesGrid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Ürün", DataPropertyName = nameof(ProductSalesSummary.ProductName), Width = 220 });
        _productSalesGrid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Adet", DataPropertyName = nameof(ProductSalesSummary.TotalQty), Width = 80 });
        _productSalesGrid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Tutar", DataPropertyName = nameof(ProductSalesSummary.TotalAmount), Width = 120 });
        productTab.Controls.Add(_productSalesGrid);

        var tableTab = new TabPage("Masa Satışları")
        {
            BackColor = Color.FromArgb(245, 246, 248)
        };
        _tableSalesGrid = BuildGrid();
        _tableSalesGrid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Masa", DataPropertyName = nameof(TableSalesSummary.TableNo), Width = 80 });
        _tableSalesGrid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Toplam", DataPropertyName = nameof(TableSalesSummary.TotalAmount), Width = 120 });
        tableTab.Controls.Add(_tableSalesGrid);

        var salesTab = new TabPage("Satışlar")
        {
            BackColor = Color.FromArgb(245, 246, 248)
        };
        var salesLayout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            RowCount = 2
        };
        salesLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 55));
        salesLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 45));

        _salesGrid = BuildGrid();
        _salesGrid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Tarih", DataPropertyName = nameof(Sale.CreatedAt), Width = 140 });
        _salesGrid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Masa", DataPropertyName = nameof(Sale.TableNo), Width = 60 });
        _salesGrid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Ödeme", DataPropertyName = nameof(Sale.PaymentType), Width = 80 });
        _salesGrid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Toplam", DataPropertyName = nameof(Sale.Total), Width = 100 });
        _salesGrid.SelectionChanged += (_, _) => LoadSaleItems();

        var itemsPanel = new Panel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(0, 12, 0, 0)
        };
        _saleItemsGrid = BuildGrid();
        _saleItemsGrid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Ürün", DataPropertyName = nameof(SaleItem.ProductNameSnapshot), Width = 200 });
        _saleItemsGrid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Adet", DataPropertyName = nameof(SaleItem.Qty), Width = 60 });
        _saleItemsGrid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Tutar", DataPropertyName = nameof(SaleItem.LineTotal), Width = 100 });

        _cancelSaleButton = BuildActionButton("Satışı İptal Et", Color.FromArgb(229, 62, 62));
        _cancelSaleButton.Click += (_, _) => CancelSale();
        _cancelSaleButton.Margin = new Padding(0, 8, 0, 0);

        itemsPanel.Controls.Add(_cancelSaleButton);
        itemsPanel.Controls.Add(_saleItemsGrid);

        salesLayout.Controls.Add(_salesGrid, 0, 0);
        salesLayout.Controls.Add(itemsPanel, 0, 1);
        salesTab.Controls.Add(salesLayout);

        var cancelledTab = new TabPage("İptaller")
        {
            BackColor = Color.FromArgb(245, 246, 248)
        };
        _cancelledGrid = BuildGrid();
        _cancelledGrid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Tarih", DataPropertyName = nameof(CancelledSaleSummary.CreatedAt), Width = 140 });
        _cancelledGrid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Masa", DataPropertyName = nameof(CancelledSaleSummary.TableNo), Width = 60 });
        _cancelledGrid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Toplam", DataPropertyName = nameof(CancelledSaleSummary.Total), Width = 90 });
        _cancelledGrid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Sebep", DataPropertyName = nameof(CancelledSaleSummary.CancelReason), Width = 240 });
        cancelledTab.Controls.Add(_cancelledGrid);

        tabs.TabPages.Add(summaryTab);
        tabs.TabPages.Add(productTab);
        tabs.TabPages.Add(tableTab);
        tabs.TabPages.Add(salesTab);
        tabs.TabPages.Add(cancelledTab);

        mainLayout.Controls.Add(headerPanel, 0, 0);
        mainLayout.Controls.Add(tabs, 0, 1);

        Controls.Add(mainLayout);

        _fromPicker.Value = DateTime.Today.AddDays(-7);
        _toPicker.Value = DateTime.Today;
        RefreshReports();
    }

    private Panel BuildSummaryPanel()
    {
        var panel = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Color.White,
            Padding = new Padding(24)
        };

        var summaryLayout = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            ColumnCount = 3,
            AutoSize = true
        };
        summaryLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33));
        summaryLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33));
        summaryLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 34));

        _totalRevenueLabel = BuildSummaryCard(summaryLayout, "Toplam Ciro");
        _cashTotalLabel = BuildSummaryCard(summaryLayout, "Nakit Toplamı");
        _cardTotalLabel = BuildSummaryCard(summaryLayout, "Kart Toplamı");

        panel.Controls.Add(summaryLayout);
        return panel;
    }

    private Label BuildSummaryCard(TableLayoutPanel layout, string title)
    {
        var card = new Panel
        {
            BackColor = Color.FromArgb(247, 250, 252),
            Padding = new Padding(16),
            Margin = new Padding(8)
        };
        var titleLabel = new Label
        {
            Text = title,
            AutoSize = true,
            ForeColor = Color.FromArgb(107, 114, 128)
        };
        var valueLabel = new Label
        {
            Text = "0 ₺",
            AutoSize = true,
            Font = new Font("Segoe UI", 14F, FontStyle.Bold),
            ForeColor = Color.FromArgb(45, 55, 72),
            Padding = new Padding(0, 12, 0, 0)
        };
        card.Controls.Add(valueLabel);
        card.Controls.Add(titleLabel);
        layout.Controls.Add(card);
        return valueLabel;
    }

    private DataGridView BuildGrid()
    {
        return new DataGridView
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
    }

    private Button BuildActionButton(string text, Color backColor)
    {
        var button = new Button
        {
            Text = text,
            Width = 130,
            Height = 34,
            FlatStyle = FlatStyle.Flat,
            BackColor = backColor,
            ForeColor = Color.White,
            Margin = new Padding(12, 0, 0, 0),
            Cursor = Cursors.Hand
        };
        button.FlatAppearance.BorderSize = 0;
        return button;
    }

    private void RefreshReports()
    {
        var (from, to) = GetRange();
        var summary = AppDb.GetSalesSummary(from, to);
        _totalRevenueLabel.Text = $"{summary.TotalRevenue:0.##} ₺";
        _cashTotalLabel.Text = $"{summary.CashTotal:0.##} ₺";
        _cardTotalLabel.Text = $"{summary.CardTotal:0.##} ₺";

        _productSalesGrid.DataSource = AppDb.GetProductSalesSummary(from, to);
        _tableSalesGrid.DataSource = AppDb.GetTableSalesSummary(from, to);
        _salesGrid.DataSource = AppDb.GetSales(from, to, includeCancelled: false);
        _cancelledGrid.DataSource = AppDb.GetCancelledSales(from, to);
        LoadSaleItems();
    }

    private (DateTime from, DateTime to) GetRange()
    {
        var from = _fromPicker.Value.Date;
        var to = _toPicker.Value.Date.AddDays(1).AddSeconds(-1);
        return (from, to);
    }

    private void LoadSaleItems()
    {
        if (_salesGrid.CurrentRow?.DataBoundItem is not Sale sale)
        {
            _saleItemsGrid.DataSource = new List<SaleItem>();
            _cancelSaleButton.Enabled = false;
            return;
        }

        _saleItemsGrid.DataSource = AppDb.GetSaleItems(sale.Id);
        _cancelSaleButton.Enabled = true;
    }

    private void CancelSale()
    {
        if (_salesGrid.CurrentRow?.DataBoundItem is not Sale sale)
        {
            return;
        }

        if (!ModalDialog.ShowConfirm(FindForm()!, "Satış İptali", "Seçili satış iptal edilsin mi?"))
        {
            return;
        }

        if (!ModalDialog.ShowInput(FindForm()!, "İptal Sebebi", "İptal sebebi giriniz:", out var reason))
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(reason))
        {
            ModalDialog.ShowInfo(FindForm()!, "Eksik Bilgi", "İptal sebebi boş olamaz.");
            return;
        }

        AppDb.CancelSale(sale.Id, reason);
        RefreshReports();
    }

    private void ExportToExcel()
    {
        var (from, to) = GetRange();
        var sales = AppDb.GetSales(from, to, includeCancelled: false);
        var products = AppDb.GetProductSalesSummary(from, to);

        using var dialog = new SaveFileDialog
        {
            Filter = "Excel Dosyası|*.xlsx",
            FileName = $"rapor_{DateTime.Now:yyyyMMdd_HHmm}.xlsx"
        };

        if (dialog.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        using var workbook = new XLWorkbook();
        var salesSheet = workbook.Worksheets.Add("Satislar");
        salesSheet.Cell(1, 1).Value = "Tarih";
        salesSheet.Cell(1, 2).Value = "Masa";
        salesSheet.Cell(1, 3).Value = "Ödeme";
        salesSheet.Cell(1, 4).Value = "Toplam";

        for (var i = 0; i < sales.Count; i++)
        {
            salesSheet.Cell(i + 2, 1).Value = sales[i].CreatedAt;
            salesSheet.Cell(i + 2, 2).Value = sales[i].TableNo;
            salesSheet.Cell(i + 2, 3).Value = sales[i].PaymentType;
            salesSheet.Cell(i + 2, 4).Value = sales[i].Total;
        }
        salesSheet.Columns().AdjustToContents();

        var productSheet = workbook.Worksheets.Add("UrunOzet");
        productSheet.Cell(1, 1).Value = "Ürün";
        productSheet.Cell(1, 2).Value = "Adet";
        productSheet.Cell(1, 3).Value = "Tutar";

        for (var i = 0; i < products.Count; i++)
        {
            productSheet.Cell(i + 2, 1).Value = products[i].ProductName;
            productSheet.Cell(i + 2, 2).Value = products[i].TotalQty;
            productSheet.Cell(i + 2, 3).Value = products[i].TotalAmount;
        }
        productSheet.Columns().AdjustToContents();

        workbook.SaveAs(dialog.FileName);
        ModalDialog.ShowInfo(FindForm()!, "Excel Oluşturuldu", "Excel raporu kaydedildi.");
    }

    private void ExportToPdf()
    {
        var (from, to) = GetRange();
        var sales = AppDb.GetSales(from, to, includeCancelled: false);
        var products = AppDb.GetProductSalesSummary(from, to);

        using var dialog = new SaveFileDialog
        {
            Filter = "PDF Dosyası|*.pdf",
            FileName = $"rapor_{DateTime.Now:yyyyMMdd_HHmm}.pdf"
        };

        if (dialog.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        var summary = AppDb.GetSalesSummary(from, to);

        Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Margin(24);
                page.DefaultTextStyle(x => x.FontSize(11));
                page.Header().Text($"Cafe POS Raporu ({from:dd.MM.yyyy} - {to:dd.MM.yyyy})")
                    .FontSize(16)
                    .SemiBold();

                page.Content().Column(column =>
                {
                    column.Spacing(12);
                    column.Item().Text($"Toplam Ciro: {summary.TotalRevenue:0.##} ₺");
                    column.Item().Text($"Nakit: {summary.CashTotal:0.##} ₺");
                    column.Item().Text($"Kart: {summary.CardTotal:0.##} ₺");

                    column.Item().Text("Satışlar").SemiBold();
                    column.Item().Table(table =>
                    {
                        table.ColumnsDefinition(columns =>
                        {
                            columns.RelativeColumn();
                            columns.ConstantColumn(50);
                            columns.ConstantColumn(60);
                            columns.ConstantColumn(70);
                        });
                        table.Header(header =>
                        {
                            header.Cell().Text("Tarih");
                            header.Cell().Text("Masa");
                            header.Cell().Text("Ödeme");
                            header.Cell().Text("Toplam");
                        });
                        foreach (var sale in sales)
                        {
                            table.Cell().Text(sale.CreatedAt.ToString("g"));
                            table.Cell().Text(sale.TableNo.ToString());
                            table.Cell().Text(sale.PaymentType);
                            table.Cell().Text($"{sale.Total:0.##} ₺");
                        }
                    });

                    column.Item().Text("Ürün Satış Özeti").SemiBold();
                    column.Item().Table(table =>
                    {
                        table.ColumnsDefinition(columns =>
                        {
                            columns.RelativeColumn();
                            columns.ConstantColumn(50);
                            columns.ConstantColumn(70);
                        });
                        table.Header(header =>
                        {
                            header.Cell().Text("Ürün");
                            header.Cell().Text("Adet");
                            header.Cell().Text("Tutar");
                        });
                        foreach (var item in products)
                        {
                            table.Cell().Text(item.ProductName);
                            table.Cell().Text(item.TotalQty.ToString());
                            table.Cell().Text($"{item.TotalAmount:0.##} ₺");
                        }
                    });
                });
            });
        }).GeneratePdf(dialog.FileName);

        ModalDialog.ShowInfo(FindForm()!, "PDF Oluşturuldu", "PDF raporu kaydedildi.");
    }
}
