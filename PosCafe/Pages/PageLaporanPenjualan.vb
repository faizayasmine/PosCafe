Imports System.Data
Imports System.Drawing
Imports System.Globalization
Imports System.Windows.Forms

Public Class PageLaporanPenjualan
    Inherits ReportPageBase

    Private ReadOnly _idn As New CultureInfo("id-ID")
    Private ReadOnly btnRange As New Button()
    Private _from As Date = Date.Today.AddDays(-29)
    Private _to As Date = Date.Today

    Public Sub New()
        MyBase.New("Laporan Data Penjualan", "LAPORAN > Laporan Penjualan", Icons.LaporanPenjualan)
        btnRange.FlatStyle = FlatStyle.Flat
        btnRange.FlatAppearance.BorderColor = Theme.BorderGray
        btnRange.BackColor = Theme.Surface
        btnRange.ForeColor = Theme.TextDark
        btnRange.Font = Theme.UiFont(9.5F)
        btnRange.Cursor = Cursors.Hand
        UpdateRangeText()
        AddHandler btnRange.Click, Sub(s As Object, e As EventArgs) ShowRangeMenu()
    End Sub

    Protected Overrides ReadOnly Property ReportTitle As String
        Get
            Return "Laporan Penjualan"
        End Get
    End Property

    Protected Overrides ReadOnly Property ReportPeriod As String
        Get
            Return "Periode " & _from.ToString("d MMMM yyyy", _idn) & " - " & _to.ToString("d MMMM yyyy", _idn)
        End Get
    End Property

    Protected Overrides ReadOnly Property IsLandscape As Boolean
        Get
            Return True
        End Get
    End Property

    Protected Overrides Function GetToolbarButtons() As List(Of ToolbarButton)
        Dim list As New List(Of ToolbarButton)()
        list.Add(New ToolbarButton("range", btnRange, 215))
        list.Add(New ToolbarButton("get", "Tampilkan Data", False, 125, AddressOf GetData))
        list.Add(New ToolbarButton("reset", "Atur Ulang", False, 95, AddressOf ResetFilters))
        list.AddRange(ReportToolbar())
        Return list
    End Function

    Protected Overrides Sub SetupColumns()
        AddTextColumn("order_number", "Nomor Pesanan", 14.0F, DataGridViewContentAlignment.MiddleLeft, 120)
        AddTextColumn("tanggal", "Tanggal", 9.0F, DataGridViewContentAlignment.MiddleLeft, 85)
        AddTextColumn("order_type", "Jenis Pesanan", 9.0F, DataGridViewContentAlignment.MiddleLeft, 85)
        AddTextColumn("customer_name", "Pelanggan", 10.0F, DataGridViewContentAlignment.MiddleLeft, 80)
        AddTextColumn("nama_menu", "Menu", 14.0F, DataGridViewContentAlignment.MiddleLeft, 100)
        AddTextColumn("terjual", "Terjual", 6.0F, DataGridViewContentAlignment.MiddleCenter, 55)
        AddTextColumn("harga", "Harga", 8.0F, DataGridViewContentAlignment.MiddleRight, 65, "N0")
        AddTextColumn("subtotal", "Subtotal", 8.0F, DataGridViewContentAlignment.MiddleRight, 70, "N0")
        AddTextColumn("tax", "Pajak", 6.0F, DataGridViewContentAlignment.MiddleRight, 55, "N0")
        AddTextColumn("discount", "Diskon", 7.0F, DataGridViewContentAlignment.MiddleRight, 65, "N0")
        AddTextColumn("total", "Total", 8.0F, DataGridViewContentAlignment.MiddleRight, 70, "N0")
    End Sub

    Protected Overrides Function Query(search As String, isActive As Boolean) As DataTable
        Return Db.QueryTable(
            "SELECT o.id, o.order_number, DATE_FORMAT(o.order_date, '%Y-%m-%d') AS tanggal, o.order_type, o.customer_name, " &
            "mn.nama_menu, oi.qty AS terjual, oi.harga, oi.subtotal, o.tax_amount AS tax, o.discount_amount AS discount, o.total " &
            "FROM orders o JOIN order_items oi ON oi.order_id = o.id JOIN menus mn ON mn.id = oi.menu_id " &
            "WHERE o.is_active = 1 AND o.status <> 'CANCEL' AND DATE(o.order_date) BETWEEN @d1 AND @d2 " &
            "AND (o.order_number LIKE @s OR o.customer_name LIKE @s OR mn.nama_menu LIKE @s OR o.order_type LIKE @s) " &
            "ORDER BY o.order_date, o.id, oi.id",
            Db.P("@d1", _from.Date), Db.P("@d2", _to.Date), Db.P("@s", "%" & search & "%"))
    End Function

    ' ---------------- rentang tanggal ----------------

    Private Sub UpdateRangeText()
        btnRange.Text = _from.ToString("dd/MM/yyyy") & " s/d " & _to.ToString("dd/MM/yyyy")
    End Sub

    Private Sub SetRange(a As Date, b As Date)
        _from = a.Date
        _to = b.Date
        UpdateRangeText()
    End Sub

    Private Sub GetData()
        ReloadData(False)
    End Sub

    Private Sub ResetFilters()
        SetRange(Date.Today.AddDays(-29), Date.Today)
        SetSearchText("")
        ReloadData(False)
    End Sub

    Private Sub ShowRangeMenu()
        Dim today As Date = Date.Today
        Dim firstThis As New Date(today.Year, today.Month, 1)
        Dim m As New ContextMenuStrip()
        m.Font = Theme.UiFont(9.5F)
        AddPreset(m, "Hari Ini", today, today)
        AddPreset(m, "Kemarin", today.AddDays(-1), today.AddDays(-1))
        AddPreset(m, "7 Hari Terakhir", today.AddDays(-6), today)
        AddPreset(m, "30 Hari Terakhir", today.AddDays(-29), today)
        AddPreset(m, "Bulan Ini", firstThis, firstThis.AddMonths(1).AddDays(-1))
        AddPreset(m, "Bulan Lalu", firstThis.AddMonths(-1), firstThis.AddDays(-1))
        AddPreset(m, "Tahun Lalu", New Date(today.Year - 1, 1, 1), New Date(today.Year - 1, 12, 31))
        m.Items.Add(New ToolStripSeparator())
        m.Items.Add("Pilih Tanggal...", Nothing, Sub(s As Object, e As EventArgs) PickCustom())
        m.Show(btnRange, New Point(0, btnRange.Height))
    End Sub

    Private Sub AddPreset(m As ContextMenuStrip, label As String, a As Date, b As Date)
        m.Items.Add(label, Nothing, Sub(s As Object, e As EventArgs) SetRange(a, b))
    End Sub

    Private Sub PickCustom()
        Using f As New FrmDateRange(_from, _to)
            If f.ShowDialog(FindForm()) = DialogResult.OK Then SetRange(f.FromDate, f.ToDate)
        End Using
    End Sub

End Class
