Imports System.Data
Imports System.Drawing
Imports System.Windows.Forms

Public Class PageMenu
    Inherits MasterPageBase

    Public Sub New()
        MyBase.New("Data Menu", "MASTER > Menu", Icons.Menu)
    End Sub

    Protected Overrides ReadOnly Property TableName As String
        Get
            Return "menus"
        End Get
    End Property

    Protected Overrides ReadOnly Property ExportName As String
        Get
            Return "Menu"
        End Get
    End Property

    Protected Overrides ReadOnly Property RowHeight As Integer
        Get
            Return 64
        End Get
    End Property

    Protected Overrides Sub SetupColumns()
        AddTextColumn("nama_kategori", "Kategori", 16.0F)
        AddTextColumn("nama_menu", "Nama Menu", 26.0F)
        AddTextColumn("tipe", "Tipe", 11.0F)
        AddTextColumn("suhu", "Suhu", 10.0F)
        AddTextColumn("harga", "Harga", 13.0F, DataGridViewContentAlignment.MiddleLeft, 70, "N0")
        AddTextColumn("stok", "Stok", 10.0F, DataGridViewContentAlignment.MiddleCenter, 60)
        AddImageColumn("img", "Gambar", 90)
    End Sub

    Protected Overrides Function Query(search As String, isActive As Boolean) As DataTable
        Return Db.QueryTable(
            "SELECT mn.id, c.nama_kategori, mn.nama_menu, mn.tipe, COALESCE(mn.suhu, '-') AS suhu, mn.harga, mn.stok, mn.gambar " &
            "FROM menus mn " &
            "JOIN categories c ON c.id = mn.category_id " &
            "WHERE mn.is_active = @a AND (mn.nama_menu LIKE @s OR c.nama_kategori LIKE @s OR mn.tipe LIKE @s) " &
            "ORDER BY mn.id",
            Db.P("@a", If(isActive, 1, 0)), Db.P("@s", "%" & search & "%"))
    End Function

    ''' <summary>Tambah kolom thumbnail hanya untuk baris yang tampil di halaman ini.</summary>
    Protected Overrides Sub OnPageLoaded(pageTable As DataTable)
        pageTable.Columns.Add("img", GetType(Image))
        For Each r As DataRow In pageTable.Rows
            Dim rel As String = ""
            If Not IsDBNull(r("gambar")) Then rel = r("gambar").ToString()
            r("img") = ImageStore.Thumbnail(rel, 56, 56)
        Next
    End Sub

    Protected Overrides Function ShowEditor(id As Integer) As Boolean
        Using f As New FrmMenuEditor(id)
            Return f.ShowDialog(FindForm()) = DialogResult.OK
        End Using
    End Function

End Class
