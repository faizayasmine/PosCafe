Imports System.Data
Imports System.Drawing
Imports System.Windows.Forms

''' <summary>Pergantian password milik user yang sedang login.</summary>
Public Class PageGantiPassword
    Inherits PageBase

    Private ReadOnly txtUser As New TextBox()
    Private ReadOnly txtOld As New TextBox()
    Private ReadOnly txtNew As New TextBox()
    Private ReadOnly txtConfirm As New TextBox()
    Private ReadOnly chkShow As New CheckBox()

    Public Sub New()
        MyBase.New("Ganti Password",
                   If(AppSession.IsAdmin, "LAINNYA > Manajemen User > Ganti Password", "LAINNYA > Ganti Password"),
                   Icons.Password)

        Dim card As New Panel()
        card.SetBounds(0, 0, 640, 380)
        card.BackColor = Theme.Surface
        UiHelper.CardBorder(card)

        AddField(card, "Username", txtUser, 28)
        AddField(card, "Password Lama", txtOld, 84)
        AddField(card, "Password Baru", txtNew, 140)
        AddField(card, "Konfirmasi Password Baru", txtConfirm, 196)

        txtUser.ReadOnly = True
        txtUser.BackColor = Theme.FieldReadOnly
        If AppSession.IsLoggedIn Then txtUser.Text = AppSession.CurrentUser.Username
        txtOld.PlaceholderText = "Masukkan password lama"
        txtNew.PlaceholderText = "Minimal " & Aturan.PasswordMinimal.ToString() & " karakter"
        txtConfirm.PlaceholderText = "Ulangi password baru"
        For Each t As TextBox In New TextBox() {txtOld, txtNew, txtConfirm}
            t.UseSystemPasswordChar = True
        Next

        chkShow.SetBounds(250, 242, 220, 24)
        chkShow.Text = "Tampilkan password"
        chkShow.Font = Theme.UiFont(9)
        chkShow.ForeColor = Theme.TextMuted
        AddHandler chkShow.CheckedChanged,
            Sub(s As Object, e As EventArgs)
                For Each t As TextBox In New TextBox() {txtOld, txtNew, txtConfirm}
                    t.UseSystemPasswordChar = Not chkShow.Checked
                Next
            End Sub
        card.Controls.Add(chkShow)

        Dim btnSave As New Button()
        btnSave.SetBounds(250, 290, 110, 40)
        btnSave.Text = "Simpan"
        UiHelper.StyleButton(btnSave, Theme.Brown, Color.White)
        UiHelper.MakeRounded(btnSave, 5)
        AddHandler btnSave.Click, Sub(s As Object, e As EventArgs) DoSave()

        Dim btnCancel As New Button()
        btnCancel.SetBounds(370, 290, 110, 40)
        btnCancel.Text = "Batal"
        btnCancel.FlatStyle = FlatStyle.Flat
        btnCancel.FlatAppearance.BorderColor = Theme.BorderGray
        btnCancel.BackColor = Theme.Surface
        btnCancel.ForeColor = Theme.TextDark
        btnCancel.Font = Theme.UiFont(10)
        btnCancel.Cursor = Cursors.Hand
        AddHandler btnCancel.Click, Sub(s As Object, e As EventArgs) ClearFields()

        card.Controls.Add(btnSave)
        card.Controls.Add(btnCancel)
        Body.Controls.Add(card)
    End Sub

    Private Sub AddField(card As Panel, labelText As String, tb As TextBox, y As Integer)
        card.Controls.Add(UiHelper.NewLabel(labelText, 24, y, 220, 30, Theme.UiFont(9.5F), Theme.TextDark))
        tb.Font = Theme.UiFont(10)
        tb.BorderStyle = BorderStyle.FixedSingle
        tb.SetBounds(250, y, 360, 30)
        card.Controls.Add(tb)
    End Sub

    Private Sub ClearFields()
        txtOld.Clear()
        txtNew.Clear()
        txtConfirm.Clear()
        chkShow.Checked = False
    End Sub

    Private Sub DoSave()
        Dim oldPwd As String = txtOld.Text
        Dim newPwd As String = txtNew.Text
        Dim confirmPwd As String = txtConfirm.Text

        If oldPwd = "" OrElse newPwd = "" OrElse confirmPwd = "" Then
            Toast.Warning(Me, "Semua kolom password wajib diisi")
            Return
        End If
        If newPwd.Length < Aturan.PasswordMinimal Then
            Toast.Warning(Me, "Password baru minimal " & Aturan.PasswordMinimal.ToString() & " karakter")
            Return
        End If
        If newPwd <> confirmPwd Then
            Toast.Warning(Me, "Konfirmasi password tidak sama")
            Return
        End If
        If Not AppSession.IsLoggedIn Then Return

        Try
            Dim dt As DataTable = Db.QueryTable("SELECT password FROM users WHERE id = @id", Db.P("@id", AppSession.CurrentUser.Id))
            If dt.Rows.Count = 0 Then
                Toast.Danger(Me, "User tidak ditemukan")
                Return
            End If
            If Not BCrypt.Net.BCrypt.Verify(oldPwd, dt.Rows(0)("password").ToString()) Then
                Toast.Danger(Me, "Password lama salah")
                txtOld.Focus()
                Return
            End If
            If oldPwd = newPwd Then
                Toast.Warning(Me, "Password baru tidak boleh sama dengan password lama")
                Return
            End If

            Db.Execute("UPDATE users SET password = @p WHERE id = @id",
                       Db.P("@p", BCrypt.Net.BCrypt.HashPassword(newPwd, 10)), Db.P("@id", AppSession.CurrentUser.Id))
            AuditLog.Catat("GANTI_PASSWORD", "")
            ClearFields()
            Toast.Success(Me, "Password berhasil diubah")
        Catch ex As Exception
            UiHelper.ShowError(ex.Message, "Gagal mengubah password")
        End Try
    End Sub

End Class
