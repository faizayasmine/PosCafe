Imports System.Data
Imports System.Windows.Forms

Public Class PageTax
    Inherits MasterPageBase

    Public Sub New()
        MyBase.New("Pajak", "PENGATURAN > Pajak", Icons.Settings)
    End Sub

    Protected Overrides ReadOnly Property TableName As String
        Get
            Return "taxes"
        End Get
    End Property

    Protected Overrides ReadOnly Property ExportName As String
        Get
            Return "Pajak"
        End Get
    End Property

    Protected Overrides Sub SetupColumns()
        AddTextColumn("nama_tax", "Nama Pajak", 60.0F)
        AddTextColumn("rate_text", "Tarif", 30.0F)
    End Sub

    Protected Overrides Function Query(search As String, isActive As Boolean) As DataTable
        Return Db.QueryTable(
            "SELECT id, nama_tax, " &
            "CONCAT(TRIM(TRAILING '.' FROM TRIM(TRAILING '0' FROM CAST(rate AS CHAR))), ' %') AS rate_text " &
            "FROM taxes WHERE is_active = @a AND nama_tax LIKE @s ORDER BY id",
            Db.P("@a", If(isActive, 1, 0)), Db.P("@s", "%" & search & "%"))
    End Function

    Protected Overrides Function ShowEditor(id As Integer) As Boolean
        Using f As New FrmTaxEditor(id)
            Return f.ShowDialog(FindForm()) = DialogResult.OK
        End Using
    End Function

End Class
