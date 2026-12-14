Imports System.Data
Imports System.Drawing
Imports System.Windows.Forms

Public Class PageUser
    Inherits MasterPageBase

    Public Sub New()
        MyBase.New("Data User", "LAINNYA > Manajemen User > User", Icons.ManagementUser)
    End Sub

    Protected Overrides ReadOnly Property TableName As String
        Get
            Return "users"
        End Get
    End Property

    Protected Overrides ReadOnly Property ExportName As String
        Get
            Return "User"
        End Get
    End Property

    Protected Overrides Sub SetupColumns()
        AddTextColumn("nama", "Nama", 25.0F)
        AddTextColumn("email", "Email", 30.0F)
        AddTextColumn("username", "Username", 20.0F)
        AddTextColumn("role", "Role", 14.0F, DataGridViewContentAlignment.MiddleCenter)
        BadgeColumns.Add("role")
    End Sub

    Protected Overrides Function BadgeColor(text As String) As Color
        If text.ToUpperInvariant() = "ADMIN" Then Return Theme.Gold
        Return Theme.BadgeBrown
    End Function

    Protected Overrides Function Query(search As String, isActive As Boolean) As DataTable
        Return Db.QueryTable(
            "SELECT id, nama, email, username, role FROM users " &
            "WHERE is_active = @a AND (nama LIKE @s OR email LIKE @s OR username LIKE @s) ORDER BY id",
            Db.P("@a", If(isActive, 1, 0)), Db.P("@s", "%" & search & "%"))
    End Function

    Protected Overrides Function CanDelete(id As Integer) As String
        If AppSession.CurrentUser IsNot Nothing AndAlso AppSession.CurrentUser.Id = id Then
            Return "Akun yang sedang dipakai login tidak dapat dihapus."
        End If
        Dim role As String = Db.Scalar(Of String)("SELECT role FROM users WHERE id = @id", Db.P("@id", id))
        If role = "ADMIN" Then
            Dim others As Long = Db.Scalar(Of Long)("SELECT COUNT(*) FROM users WHERE role = 'ADMIN' AND is_active = 1 AND id <> @id", Db.P("@id", id))
            If others = 0 Then Return "Minimal harus ada satu admin aktif."
        End If
        Return Nothing
    End Function

    Protected Overrides Function ShowEditor(id As Integer) As Boolean
        Using f As New FrmUserEditor(id)
            Return f.ShowDialog(FindForm()) = DialogResult.OK
        End Using
    End Function

End Class
