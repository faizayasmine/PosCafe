Imports System.Data

Public Module AuthService

    ''' <summary>Verifikasi login (hash BCrypt). Error koneksi database dilempar ke pemanggil.</summary>
    Public Function Login(username As String, password As String, ByRef message As String) As Boolean
        DbSchema.Ensure()
        Dim dt As DataTable = Db.QueryTable(
            "SELECT id, nama, email, username, password, role FROM users WHERE username = @u AND is_active = 1 LIMIT 1",
            Db.P("@u", username))

        If dt.Rows.Count = 0 Then
            message = "Username tidak ditemukan atau akun nonaktif."
            AuditLog.Catat("LOGIN_GAGAL", "Username tidak dikenal atau akun nonaktif")
            Return False
        End If

        Dim row As DataRow = dt.Rows(0)
        Dim ok As Boolean
        Try
            ok = BCrypt.Net.BCrypt.Verify(password, row("password").ToString())
        Catch
            ok = False
        End Try

        If Not ok Then
            message = "Password salah."
            AuditLog.Catat("LOGIN_GAGAL", "Password salah", row("username").ToString())
            Return False
        End If

        AppSession.CurrentUser = New UserInfo() With {
            .Id = Convert.ToInt32(row("id")),
            .Nama = row("nama").ToString(),
            .Email = row("email").ToString(),
            .Username = row("username").ToString(),
            .Role = row("role").ToString()
        }
        message = ""
        AuditLog.Catat("LOGIN", "")
        Return True
    End Function

End Module
