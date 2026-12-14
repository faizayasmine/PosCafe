Imports System.Data
Imports System.Text.RegularExpressions
Imports System.Windows.Forms

Public Class FrmUserEditor
    Inherits FrmDialogBase

    Private ReadOnly _id As Integer
    Private ReadOnly _origRole As String = ""
    Private ReadOnly txtNama As New TextBox()
    Private ReadOnly txtEmail As New TextBox()
    Private ReadOnly txtUsername As New TextBox()
    Private ReadOnly txtPass As New TextBox()
    Private ReadOnly chkShow As New CheckBox()
    Private ReadOnly cmbRole As New ComboBox()

    Public Sub New(id As Integer)
        MyBase.New(If(id = 0, "Tambah User", "Perbarui User"), 460, If(id = 0, "Simpan", "Perbarui"))
        _id = id

        txtNama.PlaceholderText = "Masukkan nama"
        txtNama.MaxLength = 100
        txtEmail.PlaceholderText = "Masukkan email"
        txtEmail.MaxLength = 100
        txtUsername.PlaceholderText = "Masukkan username"
        txtUsername.MaxLength = Aturan.UsernameMax
        txtPass.UseSystemPasswordChar = True
        txtPass.PlaceholderText = If(id = 0, "Minimal " & Aturan.PasswordMinimal.ToString() & " karakter", "Kosongkan jika tidak diubah")
        chkShow.Text = "Tampilkan password"
        chkShow.ForeColor = Theme.TextMuted
        chkShow.Font = Theme.UiFont(9)
        AddHandler chkShow.CheckedChanged, Sub(s As Object, e As EventArgs) txtPass.UseSystemPasswordChar = Not chkShow.Checked
        cmbRole.DropDownStyle = ComboBoxStyle.DropDownList
        cmbRole.Items.Add("ADMIN")
        cmbRole.Items.Add("KASIR")
        cmbRole.SelectedIndex = 1

        AddRow("Nama", txtNama)
        AddRow("Email", txtEmail)
        AddRow("Username", txtUsername)
        AddRow("Password", txtPass)
        AddRow("", chkShow, 24)
        AddRow("Role", cmbRole)
        FinishLayout()

        If id <> 0 Then
            Dim dt As DataTable = Db.QueryTable("SELECT nama, email, username, role FROM users WHERE id = @id", Db.P("@id", id))
            If dt.Rows.Count > 0 Then
                txtNama.Text = dt.Rows(0)("nama").ToString()
                txtEmail.Text = dt.Rows(0)("email").ToString()
                txtUsername.Text = dt.Rows(0)("username").ToString()
                _origRole = dt.Rows(0)("role").ToString()
                cmbRole.SelectedItem = _origRole
            End If
        End If
    End Sub

    Protected Overrides Function OnSave() As Boolean
        Dim nama As String = txtNama.Text.Trim()
        Dim email As String = txtEmail.Text.Trim()
        Dim uname As String = txtUsername.Text.Trim().ToLowerInvariant()
        Dim pwd As String = txtPass.Text
        Dim role As String = cmbRole.SelectedItem.ToString()

        If nama = "" Then
            Toast.Warning(Me, "Nama wajib diisi.")
            txtNama.Focus()
            Return False
        End If
        If Not Regex.IsMatch(email, "^[^@\s]+@[^@\s]+\.[^@\s]+$") Then
            Toast.Warning(Me, "Format email tidak valid.")
            txtEmail.Focus()
            Return False
        End If
        If Not Regex.IsMatch(uname, "^[a-z0-9._-]{" & Aturan.UsernameMin.ToString() & "," & Aturan.UsernameMax.ToString() & "}$") Then
            Toast.Warning(Me, "Username " & Aturan.UsernameMin.ToString() & "-" & Aturan.UsernameMax.ToString() & " karakter: huruf kecil, angka, titik, strip, atau underscore (tanpa spasi).")
            txtUsername.Focus()
            Return False
        End If
        If (_id = 0 OrElse pwd <> "") AndAlso pwd.Length < Aturan.PasswordMinimal Then
            Toast.Warning(Me, "Password minimal " & Aturan.PasswordMinimal.ToString() & " karakter.")
            txtPass.Focus()
            Return False
        End If

        ' jangan sampai sistem kehilangan admin terakhir
        If _id <> 0 AndAlso _origRole = "ADMIN" AndAlso role <> "ADMIN" Then
            Dim others As Long = Db.Scalar(Of Long)("SELECT COUNT(*) FROM users WHERE role = 'ADMIN' AND is_active = 1 AND id <> @id", Db.P("@id", _id))
            If others = 0 Then
                Toast.Warning(Me, "Minimal harus ada satu admin aktif. Role admin terakhir tidak dapat diubah.")
                Return False
            End If
        End If

        If _id = 0 Then
            Db.Execute("INSERT INTO users (nama, email, username, password, role) VALUES (@n, @e, @u, @p, @r)",
                       Db.P("@n", nama), Db.P("@e", email), Db.P("@u", uname),
                       Db.P("@p", BCrypt.Net.BCrypt.HashPassword(pwd, 10)), Db.P("@r", role))
        ElseIf pwd = "" Then
            Db.Execute("UPDATE users SET nama = @n, email = @e, username = @u, role = @r WHERE id = @id",
                       Db.P("@n", nama), Db.P("@e", email), Db.P("@u", uname), Db.P("@r", role), Db.P("@id", _id))
        Else
            Db.Execute("UPDATE users SET nama = @n, email = @e, username = @u, role = @r, password = @p WHERE id = @id",
                       Db.P("@n", nama), Db.P("@e", email), Db.P("@u", uname), Db.P("@r", role),
                       Db.P("@p", BCrypt.Net.BCrypt.HashPassword(pwd, 10)), Db.P("@id", _id))
        End If

        If AppSession.CurrentUser IsNot Nothing AndAlso AppSession.CurrentUser.Id = _id Then
            AppSession.CurrentUser.Nama = nama
        End If
        Return True
    End Function

End Class
