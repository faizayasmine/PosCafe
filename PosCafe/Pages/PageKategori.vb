Imports System.Data
Imports System.Windows.Forms

Public Class PageKategori
    Inherits MasterPageBase

    Public Sub New()
        MyBase.New("Kategori Menu", "MASTER > Kategori", Icons.Kategori)
    End Sub

    Protected Overrides ReadOnly Property TableName As String
        Get
            Return "categories"
        End Get
    End Property

    Protected Overrides ReadOnly Property ExportName As String
        Get
            Return "Kategori"
        End Get
    End Property

    Protected Overrides ReadOnly Property ShowActiveFilter As Boolean
        Get
            Return False
        End Get
    End Property

    Protected Overrides ReadOnly Property UseHardDelete As Boolean
        Get
            Return True
        End Get
    End Property

    Protected Overrides Sub SetupColumns()
        AddTextColumn("nama_kategori", "Nama Kategori", 35.0F)
        AddTextColumn("keterangan", "Keterangan", 60.0F)
    End Sub

    Protected Overrides Function Query(search As String, isActive As Boolean) As DataTable
        Return Db.QueryTable(
            "SELECT id, nama_kategori, keterangan FROM categories " &
            "WHERE (nama_kategori LIKE @s OR COALESCE(keterangan, '') LIKE @s) ORDER BY id",
            Db.P("@s", "%" & search & "%"))
    End Function

    Protected Overrides Function CanDelete(id As Integer) As String
        Dim n As Long = Db.Scalar(Of Long)("SELECT COUNT(*) FROM menus WHERE category_id = @id", Db.P("@id", id))
        If n > 0 Then Return "Kategori ini masih dipakai oleh " & n.ToString() & " menu." & vbCrLf & "Pindahkan atau hapus menu tersebut terlebih dahulu."
        Return Nothing
    End Function

    Protected Overrides Function ShowEditor(id As Integer) As Boolean
        Using f As New FrmCategoryEditor(id)
            Return f.ShowDialog(FindForm()) = DialogResult.OK
        End Using
    End Function

End Class
