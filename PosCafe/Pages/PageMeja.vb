Imports System.Data
Imports System.Windows.Forms

Public Class PageMeja
    Inherits MasterPageBase

    Public Sub New()
        MyBase.New("Data Meja", "MASTER > Meja", Icons.Meja)
    End Sub

    Protected Overrides ReadOnly Property TableName As String
        Get
            Return "meja"
        End Get
    End Property

    Protected Overrides ReadOnly Property ExportName As String
        Get
            Return "Meja"
        End Get
    End Property

    Protected Overrides Sub SetupColumns()
        AddTextColumn("nomor_meja", "Nomor Meja", 90.0F)
    End Sub

    Protected Overrides Function Query(search As String, isActive As Boolean) As DataTable
        Return Db.QueryTable(
            "SELECT id, nomor_meja FROM meja WHERE is_active = @a AND nomor_meja LIKE @s ORDER BY nomor_meja",
            Db.P("@a", If(isActive, 1, 0)), Db.P("@s", "%" & search & "%"))
    End Function

    Protected Overrides Function CanDelete(id As Integer) As String
        Dim used As Long = Db.Scalar(Of Long)(
            "SELECT COUNT(*) FROM orders " &
            "WHERE meja_id = @id AND order_type = 'DINE_IN' AND status <> 'CANCEL' AND table_cleared = 0 AND is_active = 1",
            Db.P("@id", id))
        If used > 0 Then Return "Meja sedang terisi dan tidak dapat dihapus. Selesaikan meja terlebih dahulu di menu Transaksi."
        Return Nothing
    End Function

    Protected Overrides Function ShowEditor(id As Integer) As Boolean
        Using f As New FrmMejaEditor(id)
            Return f.ShowDialog(FindForm()) = DialogResult.OK
        End Using
    End Function

End Class
