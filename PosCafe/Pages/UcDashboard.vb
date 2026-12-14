Imports System.Data
Imports System.Drawing
Imports System.Globalization
Imports System.Windows.Forms

''' <summary>Dashboard: 4 kartu ringkasan, grafik pendapatan (garis + batang), dan 10 menu terlaris.</summary>
Public Class UcDashboard
    Inherits PageBase

    Private ReadOnly lblSales As Label
    Private ReadOnly lblOrders As Label
    Private ReadOnly lblTables As Label
    Private ReadOnly lblMenus As Label
    Private ReadOnly chartLine As New ChartControl()
    Private ReadOnly chartBar As New ChartControl()
    Private ReadOnly rbWeek As New RadioButton()
    Private ReadOnly rbMonth As New RadioButton()
    Private ReadOnly rbYear As New RadioButton()
    Private ReadOnly pnlTop As New Panel()
    Private ReadOnly _idn As New CultureInfo("id-ID")
    Private _loaded As Boolean

    Public Sub New()
        MyBase.New("Dashboard", "UTAMA > Dashboard", Icons.Dashboard)

        ' ---------- area bawah: pendapatan (kiri) + menu terlaris (kanan) ----------
        Dim main As New Panel()
        main.Dock = DockStyle.Fill
        main.Padding = New Padding(0, 12, 0, 0)

        Dim pnlRight As New Panel()
        pnlRight.Dock = DockStyle.Right
        pnlRight.Width = 340
        pnlRight.BackColor = Theme.Surface
        UiHelper.CardBorder(pnlRight)

        Dim gap As New Panel()
        gap.Dock = DockStyle.Right
        gap.Width = 12

        Dim pnlLeft As New Panel()
        pnlLeft.Dock = DockStyle.Fill
        pnlLeft.BackColor = Theme.Surface
        UiHelper.CardBorder(pnlLeft)

        ' header kiri
        Dim head As New Panel()
        head.Dock = DockStyle.Top
        head.Height = 52
        head.BackColor = Theme.Surface
        head.Controls.Add(UiHelper.NewLabel(Icons.LaporanPenjualan, 14, 10, 32, 32, Theme.IconFont(14), Theme.Gold, ContentAlignment.MiddleCenter))
        head.Controls.Add(UiHelper.NewLabel("Pendapatan", 50, 10, 200, 32, Theme.UiFont(13, FontStyle.Bold), Theme.TextDark))
        Dim radios As New Panel()
        radios.Dock = DockStyle.Right
        radios.Width = 270
        radios.BackColor = Theme.Surface
        ConfigRadio(rbWeek, "7 Hari", 0, 80)
        ConfigRadio(rbMonth, "1 Bulan", 84, 90)
        ConfigRadio(rbYear, "1 Tahun", 178, 90)
        rbWeek.Checked = True
        radios.Controls.Add(rbWeek)
        radios.Controls.Add(rbMonth)
        radios.Controls.Add(rbYear)
        head.Controls.Add(radios)

        ' dua grafik (tabel 2 baris)
        Dim split As New TableLayoutPanel()
        split.Dock = DockStyle.Fill
        split.ColumnCount = 1
        split.RowCount = 2
        split.RowStyles.Add(New RowStyle(SizeType.Percent, 50.0F))
        split.RowStyles.Add(New RowStyle(SizeType.Percent, 50.0F))
        split.Padding = New Padding(8, 0, 8, 8)
        chartLine.Dock = DockStyle.Fill
        chartLine.Mode = ChartMode.Line
        chartBar.Dock = DockStyle.Fill
        chartBar.Mode = ChartMode.Bar
        split.Controls.Add(chartLine, 0, 0)
        split.Controls.Add(chartBar, 0, 1)

        pnlLeft.Controls.Add(split)
        pnlLeft.Controls.Add(head)

        ' kanan: menu terlaris
        pnlTop.Dock = DockStyle.Fill
        pnlTop.AutoScroll = True
        pnlTop.BackColor = Theme.Surface
        Dim headR As New Panel()
        headR.Dock = DockStyle.Top
        headR.Height = 52
        headR.BackColor = Theme.Surface
        headR.Controls.Add(UiHelper.NewLabel(Icons.Menu, 14, 10, 32, 32, Theme.IconFont(14), Theme.Gold, ContentAlignment.MiddleCenter))
        headR.Controls.Add(UiHelper.NewLabel("10 Menu Terlaris", 50, 10, 250, 32, Theme.UiFont(13, FontStyle.Bold), Theme.TextDark))
        pnlRight.Controls.Add(pnlTop)
        pnlRight.Controls.Add(headR)

        main.Controls.Add(pnlLeft)
        main.Controls.Add(gap)
        main.Controls.Add(pnlRight)
        Body.Controls.Add(main)

        ' ---------- kartu ringkasan ----------
        Dim grid As New TableLayoutPanel()
        grid.Dock = DockStyle.Top
        grid.Height = 104
        grid.ColumnCount = 4
        grid.RowCount = 1
        grid.BackColor = Color.Transparent
        For i As Integer = 0 To 3
            grid.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 25.0F))
        Next
        grid.RowStyles.Add(New RowStyle(SizeType.Percent, 100.0F))
        lblSales = AddCard(grid, 0, "Total Penjualan", Theme.AccentGreen)
        lblOrders = AddCard(grid, 1, "Total Pesanan", Theme.InfoBlue)
        lblTables = AddCard(grid, 2, "Meja Aktif", Theme.Gold)
        lblMenus = AddCard(grid, 3, "Total Item Menu", Theme.AccentPurple)
        Body.Controls.Add(grid)
    End Sub

    Private Sub ConfigRadio(rb As RadioButton, text As String, x As Integer, w As Integer)
        rb.SetBounds(x, 14, w, 26)
        rb.Text = text
        rb.Font = Theme.UiFont(9.5F)
        rb.ForeColor = Theme.TextDark
        rb.Cursor = Cursors.Hand
    End Sub

    Private Function AddCard(grid As TableLayoutPanel, col As Integer, title As String, accent As Color) As Label
        Dim card As New Panel()
        card.Dock = DockStyle.Fill
        card.BackColor = Theme.Surface
        card.Margin = New Padding(0, 0, 12, 0)
        UiHelper.CardBorder(card)
        card.Controls.Add(UiHelper.NewLabel(title, 16, 14, 260, 24, Theme.UiFont(10), Theme.TextMuted))
        Dim value As Label = UiHelper.NewLabel("-", 16, 44, 260, 44, Theme.UiFont(20, FontStyle.Bold), accent)
        card.Controls.Add(value)
        grid.Controls.Add(card, col, 0)
        Return value
    End Function

    Protected Overrides Sub OnLoad(e As EventArgs)
        MyBase.OnLoad(e)
        If _loaded Then Return
        _loaded = True
        AddHandler rbWeek.CheckedChanged, Sub(s As Object, ev As EventArgs) If rbWeek.Checked Then LoadCharts()
        AddHandler rbMonth.CheckedChanged, Sub(s As Object, ev As EventArgs) If rbMonth.Checked Then LoadCharts()
        AddHandler rbYear.CheckedChanged, Sub(s As Object, ev As EventArgs) If rbYear.Checked Then LoadCharts()
        LoadSummary()
        LoadCharts()
        LoadTopMenus()
    End Sub

    ' ---------------- data ----------------

    Private Sub LoadSummary()
        Try
            Dim sales As Decimal = Db.Scalar(Of Decimal)(
                "SELECT COALESCE(SUM(total),0) FROM orders WHERE DATE(order_date)=CURDATE() AND status<>'CANCEL' AND is_active=1")
            Dim orders As Long = Db.Scalar(Of Long)(
                "SELECT COUNT(*) FROM orders WHERE DATE(order_date)=CURDATE() AND status<>'CANCEL' AND is_active=1")
            Dim occupied As Long = Db.Scalar(Of Long)(
                "SELECT COUNT(DISTINCT o.meja_id) FROM orders o " &
                "JOIN meja m ON m.id = o.meja_id " &
                "WHERE m.is_active = 1 AND o.is_active = 1 AND o.order_type = 'DINE_IN' " &
                "AND o.status <> 'CANCEL' AND o.table_cleared = 0")
            Dim totalMeja As Long = Db.Scalar(Of Long)("SELECT COUNT(*) FROM meja WHERE is_active=1")
            Dim menus As Long = Db.Scalar(Of Long)("SELECT COUNT(*) FROM menus WHERE is_active=1")

            lblSales.Text = UiHelper.Rupiah(sales)
            lblOrders.Text = orders.ToString()
            lblTables.Text = occupied.ToString() & "/" & totalMeja.ToString()
            lblMenus.Text = menus.ToString()
        Catch ex As Exception
            Body.Controls.Add(UiHelper.NewLabel("Gagal memuat data: " & ex.Message, 0, 0, 900, 30, Theme.UiFont(10), Theme.ErrorRed))
        End Try
    End Sub

    Private Sub LoadCharts()
        Try
            Dim labels As New List(Of String)()
            Dim values As New List(Of Decimal)()

            If rbYear.Checked Then
                Dim start As New Date(Date.Today.Year, Date.Today.Month, 1)
                start = start.AddMonths(-11)
                Dim dt As DataTable = Db.QueryTable(
                    "SELECT DATE_FORMAT(order_date, '%Y-%m') AS k, SUM(total) AS t FROM orders " &
                    "WHERE status <> 'CANCEL' AND is_active = 1 AND order_date >= @s GROUP BY k", Db.P("@s", start))
                Dim map As New Dictionary(Of String, Decimal)()
                For Each r As DataRow In dt.Rows
                    map(r("k").ToString()) = Convert.ToDecimal(r("t"))
                Next
                For i As Integer = 0 To 11
                    Dim m As Date = start.AddMonths(i)
                    Dim key As String = m.ToString("yyyy-MM", CultureInfo.InvariantCulture)
                    labels.Add(m.ToString("MMM yy", _idn))
                    values.Add(If(map.ContainsKey(key), map(key), 0D))
                Next
            Else
                Dim days As Integer = If(rbWeek.Checked, 7, 30)
                Dim start As Date = Date.Today.AddDays(-(days - 1))
                Dim dt As DataTable = Db.QueryTable(
                    "SELECT DATE(order_date) AS d, SUM(total) AS t FROM orders " &
                    "WHERE status <> 'CANCEL' AND is_active = 1 AND DATE(order_date) >= @s GROUP BY DATE(order_date)", Db.P("@s", start))
                Dim map As New Dictionary(Of Date, Decimal)()
                For Each r As DataRow In dt.Rows
                    map(Convert.ToDateTime(r("d")).Date) = Convert.ToDecimal(r("t"))
                Next
                For i As Integer = 0 To days - 1
                    Dim d As Date = start.AddDays(i)
                    labels.Add(d.ToString("d MMM", _idn))
                    values.Add(If(map.ContainsKey(d), map(d), 0D))
                Next
            End If

            chartLine.SetData(labels, values)
            chartBar.SetData(labels, values)
        Catch ex As Exception
            chartLine.SetData(New List(Of String)(), New List(Of Decimal)())
            chartBar.SetData(New List(Of String)(), New List(Of Decimal)())
        End Try
    End Sub

    Private Sub AddTop(c As Control)
        UiHelper.ScaleToDpi(c, UiScale, True)
        pnlTop.Controls.Add(c)
    End Sub

    Private Sub LoadTopMenus()
        pnlTop.SuspendLayout()
        While pnlTop.Controls.Count > 0
            Dim old As Control = pnlTop.Controls(0)
            pnlTop.Controls.RemoveAt(0)
            old.Dispose()
        End While
        Try
            Dim dt As DataTable = Db.QueryTable(
                "SELECT mn.nama_menu, mn.gambar, SUM(oi.qty) AS terjual " &
                "FROM order_items oi JOIN orders o ON o.id = oi.order_id JOIN menus mn ON mn.id = oi.menu_id " &
                "WHERE o.status <> 'CANCEL' AND o.is_active = 1 " &
                "GROUP BY mn.id, mn.nama_menu, mn.gambar ORDER BY terjual DESC, mn.nama_menu LIMIT 10")
            If dt.Rows.Count = 0 Then
                AddTop(UiHelper.NewLabel("Belum ada penjualan.", 14, 10, 300, 28, Theme.UiFont(10), Theme.TextMuted))
            End If
            Dim y As Integer = 0
            For Each r As DataRow In dt.Rows
                Dim rel As String = ""
                If Not IsDBNull(r("gambar")) Then rel = r("gambar").ToString()
                Dim pic As New PictureBox()
                pic.SetBounds(14, y + 6, 40, 40)
                pic.SizeMode = PictureBoxSizeMode.Zoom
                pic.Image = ImageStore.Thumbnail(rel, 40, 40)
                AddTop(pic)
                AddTop(UiHelper.NewLabel(r("nama_menu").ToString(), 64, y + 6, 170, 40, Theme.UiFont(10), Theme.TextDark))
                AddTop(UiHelper.NewLabel(Convert.ToInt64(r("terjual")).ToString() & " Terjual", 230, y + 6, 90, 40, Theme.UiFont(9), Theme.TextMuted, ContentAlignment.MiddleRight))
                y += 52
            Next
        Catch ex As Exception
            AddTop(UiHelper.NewLabel("Gagal memuat: " & ex.Message, 14, 10, 300, 40, Theme.UiFont(9), Theme.ErrorRed, ContentAlignment.TopLeft))
        End Try
        pnlTop.ResumeLayout(True)
    End Sub

End Class
