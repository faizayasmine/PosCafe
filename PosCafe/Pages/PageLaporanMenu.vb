Imports System.Data
Imports System.Windows.Forms

Public Class PageLaporanMenu
    Inherits ReportPageBase

    Public Sub New()
        MyBase.New("Laporan Data Menu", "LAPORAN > Laporan Menu", Icons.LaporanMenu)
    End Sub

    Protected Overrides ReadOnly Property ReportTitle As String
        Get
            Return "Laporan Data Menu"
        End Get
    End Property

    Protected Overrides Sub SetupColumns()
        AddTextColumn("nama_kategori", "Kategori", 16.0F)
        AddTextColumn("nama_menu", "Nama Menu", 28.0F)
        AddTextColumn("tipe", "Tipe", 10.0F)
        AddTextColumn("suhu", "Suhu", 9.0F)
        AddTextColumn("harga", "Harga", 14.0F, DataGridViewContentAlignment.MiddleRight, 70, "N0")
        AddTextColumn("terjual", "Terjual", 10.0F, DataGridViewContentAlignment.MiddleCenter, 60)
    End Sub

    Protected Overrides Function Query(search As String, isActive As Boolean) As DataTable
        Return Db.QueryTable(
            "SELECT mn.id, c.nama_kategori, mn.nama_menu, mn.tipe, COALESCE(mn.suhu, '-') AS suhu, mn.harga, " &
            "       CAST(COALESCE(t.terjual, 0) AS UNSIGNED) AS terjual " &
            "FROM menus mn JOIN categories c ON c.id = mn.category_id " &
            "LEFT JOIN (SELECT oi.menu_id, SUM(oi.qty) AS terjual " &
            "           FROM order_items oi JOIN orders o ON o.id = oi.order_id " &
            "           WHERE o.status <> 'CANCEL' AND o.is_active = 1 GROUP BY oi.menu_id) t ON t.menu_id = mn.id " &
            "WHERE mn.is_active = 1 AND (mn.nama_menu LIKE @s OR c.nama_kategori LIKE @s OR mn.tipe LIKE @s) " &
            "ORDER BY mn.id",
            Db.P("@s", "%" & search & "%"))
    End Function

End Class
