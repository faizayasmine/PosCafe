Imports System.Data
Imports System.Windows.Forms

Public Class PageLaporanUser
    Inherits ReportPageBase

    Public Sub New()
        MyBase.New("Laporan Data User", "LAPORAN > Laporan User", Icons.LaporanUser)
    End Sub

    Protected Overrides ReadOnly Property ReportTitle As String
        Get
            Return "Laporan Data User"
        End Get
    End Property

    Protected Overrides Sub SetupColumns()
        AddTextColumn("nama", "Nama", 25.0F)
        AddTextColumn("email", "Email", 33.0F)
        AddTextColumn("username", "Username", 22.0F)
        AddTextColumn("role", "Role", 14.0F)
    End Sub

    Protected Overrides Function Query(search As String, isActive As Boolean) As DataTable
        Return Db.QueryTable(
            "SELECT id, nama, email, username, role FROM users " &
            "WHERE is_active = 1 AND (nama LIKE @s OR email LIKE @s OR username LIKE @s) ORDER BY id",
            Db.P("@s", "%" & search & "%"))
    End Function

End Class
