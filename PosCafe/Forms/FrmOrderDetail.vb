Imports System.Data
Imports System.Drawing
Imports System.Globalization
Imports System.Windows.Forms

''' <summary>Detail satu pesanan (read-only): info, daftar item, total, dan pembayaran.</summary>
Public Class FrmOrderDetail
    Inherits Form

    Public Sub New(orderId As Integer)
        Text = "Detail Pesanan"
        AutoScaleDimensions = New SizeF(96.0F, 96.0F)
        AutoScaleMode = AutoScaleMode.Dpi
        FormBorderStyle = FormBorderStyle.FixedDialog
        MaximizeBox = False
        MinimizeBox = False
        ShowInTaskbar = False
        StartPosition = FormStartPosition.CenterParent
        ClientSize = New Size(780, 670)
        BackColor = Theme.Surface
        Font = Theme.UiFont(9.5F)

        Controls.Add(UiHelper.NewLabel("Detail Pesanan", 30, 18, 400, 34, Theme.UiFont(13), Theme.TextDark))

        Dim btnClose As New Button()
        btnClose.SetBounds(30, 612, 110, 38)
        btnClose.Text = "Tutup"
        UiHelper.StyleButton(btnClose, Theme.Brown, Color.White)
        UiHelper.MakeRounded(btnClose, 5)
        btnClose.DialogResult = DialogResult.OK
        Controls.Add(btnClose)
        AcceptButton = btnClose
        CancelButton = btnClose

        Dim head As DataTable = Db.QueryTable(
            "SELECT o.order_number, o.order_date, o.order_type, COALESCE(m.nomor_meja, '-') AS meja, o.customer_name, " &
            "u.nama AS karyawan, o.status, o.subtotal, o.tax_amount, o.discount_amount, o.total, " &
            "t.nama_tax, d.nama_discount, p.method, p.bayar, p.kembalian " &
            "FROM orders o LEFT JOIN meja m ON m.id = o.meja_id JOIN users u ON u.id = o.user_id " &
            "LEFT JOIN taxes t ON t.id = o.tax_id LEFT JOIN discounts d ON d.id = o.discount_id " &
            "LEFT JOIN payments p ON p.order_id = o.id WHERE o.id = @id", Db.P("@id", orderId))

        If head.Rows.Count = 0 Then
            Controls.Add(UiHelper.NewLabel("Data pesanan tidak ditemukan.", 30, 70, 400, 28, Theme.UiFont(10), Theme.ErrorRed))
            Return
        End If
        Dim r As DataRow = head.Rows(0)
        Dim status As String = r("status").ToString()

        ' --- info ---
        AddInfo("Nomor Pesanan", r("order_number").ToString(), 30, 70, Theme.TextDark)
        AddInfo("Tanggal", Convert.ToDateTime(r("order_date")).ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture), 30, 100, Theme.TextDark)
        AddInfo("Jenis Pesanan", UiText.Display(r("order_type").ToString()), 30, 130, Theme.TextDark)
        AddInfo("Meja", r("meja").ToString(), 30, 160, Theme.TextDark)
        AddInfo("Pelanggan", r("customer_name").ToString(), 410, 70, Theme.TextDark)
        AddInfo("Karyawan", r("karyawan").ToString(), 410, 100, Theme.TextDark)
        AddInfo("Status", UiText.Display(status), 410, 130, OrderStatusService.StatusColor(status))
        AddInfo("Pembayaran", If(IsDBNull(r("method")), "-", UiText.Display(r("method").ToString())), 410, 160, Theme.TextDark)

        ' --- item ---
        Dim items As DataTable = Db.QueryTable(
            "SELECT mn.nama_menu, oi.qty, oi.harga, oi.subtotal, oi.note FROM order_items oi " &
            "JOIN menus mn ON mn.id = oi.menu_id WHERE oi.order_id = @id ORDER BY oi.id", Db.P("@id", orderId))
        items.Columns.Add("no", GetType(Integer))
        For i As Integer = 0 To items.Rows.Count - 1
            items.Rows(i)("no") = i + 1
        Next

        Dim grid As New DataGridView()
        grid.SetBounds(30, 205, 720, 245)
        grid.AutoGenerateColumns = False
        grid.AllowUserToAddRows = False
        grid.AllowUserToDeleteRows = False
        grid.AllowUserToResizeRows = False
        grid.ReadOnly = True
        grid.RowHeadersVisible = False
        grid.MultiSelect = False
        grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect
        grid.BackgroundColor = Theme.Surface
        grid.BorderStyle = BorderStyle.FixedSingle
        grid.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal
        grid.GridColor = Theme.GridLine
        grid.EnableHeadersVisualStyles = False
        grid.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None
        grid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing
        grid.ColumnHeadersHeight = 34
        grid.ColumnHeadersDefaultCellStyle.BackColor = Theme.Surface
        grid.ColumnHeadersDefaultCellStyle.SelectionBackColor = Theme.Surface
        grid.ColumnHeadersDefaultCellStyle.Font = Theme.UiFont(9.5F, FontStyle.Bold)
        grid.DefaultCellStyle.SelectionBackColor = Theme.SelectionGold
        grid.DefaultCellStyle.SelectionForeColor = Theme.TextDark
        grid.RowTemplate.Height = 28
        grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
        AddCol(grid, "no", "No", 6.0F, DataGridViewContentAlignment.MiddleCenter, "")
        AddCol(grid, "nama_menu", "Menu", 34.0F, DataGridViewContentAlignment.MiddleLeft, "")
        AddCol(grid, "qty", "Qty", 8.0F, DataGridViewContentAlignment.MiddleCenter, "")
        AddCol(grid, "harga", "Harga", 16.0F, DataGridViewContentAlignment.MiddleRight, "N0")
        AddCol(grid, "subtotal", "Subtotal", 16.0F, DataGridViewContentAlignment.MiddleRight, "N0")
        AddCol(grid, "note", "Catatan", 20.0F, DataGridViewContentAlignment.MiddleLeft, "")
        grid.DataSource = items
        grid.ClearSelection()
        Controls.Add(grid)

        ' --- total ---
        Dim taxLabel As String = "Pajak"
        If Not IsDBNull(r("nama_tax")) Then taxLabel = "Pajak (" & r("nama_tax").ToString() & ")"
        Dim discLabel As String = "Diskon"
        If Not IsDBNull(r("nama_discount")) Then discLabel = "Diskon (" & r("nama_discount").ToString() & ")"

        Dim y As Integer = 466
        AddTotal("Subtotal", UiHelper.Rupiah(Convert.ToDecimal(r("subtotal"))), y, False) : y += 26
        AddTotal(taxLabel, UiHelper.Rupiah(Convert.ToDecimal(r("tax_amount"))), y, False) : y += 26
        AddTotal(discLabel, "-" & UiHelper.Rupiah(Convert.ToDecimal(r("discount_amount"))), y, False) : y += 28
        AddTotal("Total", UiHelper.Rupiah(Convert.ToDecimal(r("total"))), y, True) : y += 32
        If Not IsDBNull(r("bayar")) Then
            AddTotal("Bayar", UiHelper.Rupiah(Convert.ToDecimal(r("bayar"))), y, False) : y += 26
            AddTotal("Kembali", UiHelper.Rupiah(Convert.ToDecimal(r("kembalian"))), y, False)
        End If
    End Sub

    Private Sub AddInfo(caption As String, value As String, x As Integer, y As Integer, valueColor As Color)
        Controls.Add(UiHelper.NewLabel(caption, x, y, 110, 26, Theme.UiFont(9.5F), Theme.TextMuted))
        Controls.Add(UiHelper.NewLabel(value, x + 112, y, 240, 26, Theme.UiFont(10, FontStyle.Bold), valueColor))
    End Sub

    Private Sub AddTotal(caption As String, value As String, y As Integer, strong As Boolean)
        Dim f As Font = Theme.UiFont(If(strong, 11.5F, 10), If(strong, FontStyle.Bold, FontStyle.Regular))
        Controls.Add(UiHelper.NewLabel(caption, 380, y, 210, 26, f, Theme.TextDark))
        Controls.Add(UiHelper.NewLabel(value, 590, y, 160, 26, f, Theme.TextDark, ContentAlignment.MiddleRight))
    End Sub

    Private Shared Sub AddCol(grid As DataGridView, dataName As String, header As String, weight As Single,
                              align As DataGridViewContentAlignment, format As String)
        Dim c As New DataGridViewTextBoxColumn()
        c.DataPropertyName = dataName
        c.Name = dataName
        c.HeaderText = header
        c.FillWeight = weight
        c.SortMode = DataGridViewColumnSortMode.NotSortable
        c.DefaultCellStyle.Alignment = align
        c.HeaderCell.Style.Alignment = align
        If format <> "" Then
            c.DefaultCellStyle.Format = format
            c.DefaultCellStyle.FormatProvider = New CultureInfo("id-ID")
        End If
        grid.Columns.Add(c)
    End Sub

End Class
