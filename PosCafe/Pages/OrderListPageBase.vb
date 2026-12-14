Imports System.Data
Imports System.Drawing
Imports System.Windows.Forms

''' <summary>Dasar untuk daftar pesanan (Daftar Pesanan aktif & History): kolom, query, badge status, detail.</summary>
Public MustInherit Class OrderListPageBase
    Inherits MasterPageBase

    ''' <summary>Filter status SQL, mis. "('COOKING','SERVED')". Kosong = semua status.</summary>
    Protected MustOverride ReadOnly Property StatusSql As String

    ''' <summary>Filter WHERE tambahan (opsional). Jika kosong, memakai StatusSql.</summary>
    Protected Overridable ReadOnly Property FilterWhereSql As String
        Get
            If StatusSql <> "" Then Return "o.status IN " & StatusSql
            Return ""
        End Get
    End Property

    Protected Sub New(title As String, breadcrumb As String, icon As String)
        MyBase.New(title, breadcrumb, icon)
    End Sub

    Protected Overrides ReadOnly Property TableName As String
        Get
            Return "orders"
        End Get
    End Property

    Protected Overrides ReadOnly Property ExportName As String
        Get
            Return "Pesanan"
        End Get
    End Property

    Protected Overrides Sub SetupColumns()
        AddTextColumn("order_number", "Nomor Pesanan", 14.0F, DataGridViewContentAlignment.MiddleLeft, 125)
        AddTextColumn("tanggal", "Tanggal", 12.0F, DataGridViewContentAlignment.MiddleLeft, 110)
        AddTextColumn("order_type", "Jenis", 8.0F, DataGridViewContentAlignment.MiddleLeft, 75)
        AddTextColumn("meja", "Meja", 7.0F, DataGridViewContentAlignment.MiddleLeft, 60)
        AddTextColumn("status_meja", "Status Meja", 8.0F, DataGridViewContentAlignment.MiddleCenter, 80)
        AddTextColumn("customer_name", "Pelanggan", 10.0F, DataGridViewContentAlignment.MiddleLeft, 85)
        AddTextColumn("karyawan", "Karyawan", 9.0F, DataGridViewContentAlignment.MiddleLeft, 80)
        AddTextColumn("status", "Status", 9.0F, DataGridViewContentAlignment.MiddleCenter, 85)
        AddTextColumn("subtotal", "Subtotal", 7.0F, DataGridViewContentAlignment.MiddleRight, 65, "N0")
        AddTextColumn("tax_amount", "Pajak", 6.0F, DataGridViewContentAlignment.MiddleRight, 55, "N0")
        AddTextColumn("discount_amount", "Diskon", 6.0F, DataGridViewContentAlignment.MiddleRight, 60, "N0")
        AddTextColumn("total", "Total", 8.0F, DataGridViewContentAlignment.MiddleRight, 70, "N0")
        BadgeColumns.Add("status")
        BadgeColumns.Add("status_meja")
    End Sub

    Protected Overrides Function BadgeColor(text As String) As Color
        Select Case text.ToUpperInvariant()
            Case "TERISI" : Return Theme.StatusRed
            Case "SELESAI" : Return Theme.StatusGreen
        End Select
        Return OrderStatusService.StatusColor(text)
    End Function

    Protected Overrides Function Query(search As String, isActive As Boolean) As DataTable
        Dim sql As String =
            "SELECT o.id, o.order_number, DATE_FORMAT(o.order_date, '%Y-%m-%d %H:%i') AS tanggal, o.order_type, " &
            "COALESCE(m.nomor_meja, '-') AS meja, " &
            "CASE WHEN o.order_type <> 'DINE_IN' OR o.status = 'CANCEL' THEN '' " &
            "     WHEN o.table_cleared = 1 THEN 'Selesai' ELSE 'Terisi' END AS status_meja, " &
            "o.customer_name, u.nama AS karyawan, o.status, " &
            "o.subtotal, o.tax_amount, o.discount_amount, o.total " &
            "FROM orders o LEFT JOIN meja m ON m.id = o.meja_id JOIN users u ON u.id = o.user_id " &
            "WHERE o.is_active = @a "
        Dim cond As String = FilterWhereSql
        If cond <> "" Then sql &= "AND (" & cond & ") "
        sql &= "AND (o.order_number LIKE @s OR o.customer_name LIKE @s OR u.nama LIKE @s OR m.nomor_meja LIKE @s OR o.status LIKE @s) " &
               "ORDER BY o.order_date DESC, o.id DESC"
        Return Db.QueryTable(sql, Db.P("@a", If(isActive, 1, 0)), Db.P("@s", "%" & search & "%"))
    End Function

    Protected Sub ShowDetail()
        Dim id As Integer = SelectedId()
        If id = 0 Then
            Toast.Info(Me, "Pilih pesanan terlebih dahulu")
            Return
        End If
        Using f As New FrmOrderDetail(id)
            f.ShowDialog(FindForm())
        End Using
    End Sub

    Protected Overrides Sub OnRowActivated()
        ShowDetail()
    End Sub

End Class
