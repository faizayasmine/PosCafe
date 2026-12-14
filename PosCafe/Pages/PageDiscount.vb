Imports System.Data
Imports System.Windows.Forms

Public Class PageDiscount
    Inherits MasterPageBase

    Public Sub New()
        MyBase.New("Diskon", "PENGATURAN > Diskon", Icons.Settings)
    End Sub

    Protected Overrides ReadOnly Property TableName As String
        Get
            Return "discounts"
        End Get
    End Property

    Protected Overrides ReadOnly Property ExportName As String
        Get
            Return "Diskon"
        End Get
    End Property

    Protected Overrides Sub SetupColumns()
        AddTextColumn("nama_discount", "Nama Diskon", 45.0F)
        AddTextColumn("type", "Tipe", 25.0F)
        AddTextColumn("value_text", "Nilai", 25.0F)
    End Sub

    Protected Overrides Function Query(search As String, isActive As Boolean) As DataTable
        Return Db.QueryTable(
            "SELECT id, nama_discount, type, " &
            "CASE WHEN type = 'PERCENT' THEN TRIM(TRAILING '.' FROM TRIM(TRAILING '0' FROM CAST(value AS CHAR))) " &
            "     ELSE REPLACE(FORMAT(value, 0), ',', '.') END AS value_text " &
            "FROM discounts WHERE is_active = @a AND (nama_discount LIKE @s OR type LIKE @s) ORDER BY id",
            Db.P("@a", If(isActive, 1, 0)), Db.P("@s", "%" & search & "%"))
    End Function

    Protected Overrides Function ShowEditor(id As Integer) As Boolean
        Using f As New FrmDiscountEditor(id)
            Return f.ShowDialog(FindForm()) = DialogResult.OK
        End Using
    End Function

End Class
