Imports System.Drawing
Imports System.Threading.Tasks
Imports System.Windows.Forms

Public Class FrmLogin
    Inherits Form

    Private ReadOnly pnlCard As New Panel()
    Private ReadOnly txtUser As New TextBox()
    Private ReadOnly txtPass As New TextBox()
    Private ReadOnly chkShow As New CheckBox()
    Private ReadOnly lblError As Label
    Private ReadOnly btnLogin As New Button()
    Private ReadOnly lblDb As Label
    Private _dbError As String = ""

    Public Sub New()
        Text = "POS Cafe - Masuk"
        AutoScaleDimensions = New SizeF(96.0F, 96.0F)
        AutoScaleMode = AutoScaleMode.Dpi
        FormBorderStyle = FormBorderStyle.FixedSingle
        MaximizeBox = False
        StartPosition = FormStartPosition.CenterScreen
        ClientSize = New Size(940, 560)
        BackColor = Theme.Brown

        ' ---------- Kartu login (kiri) ----------
        pnlCard.SetBounds(90, 60, 350, 440)
        pnlCard.BackColor = Theme.Surface

        pnlCard.Controls.Add(UiHelper.NewLabel("Masuk", 0, 28, 350, 38, Theme.UiFont(20, FontStyle.Bold), Theme.TextDark, ContentAlignment.MiddleCenter))
        pnlCard.Controls.Add(UiHelper.NewLabel("Silakan masuk untuk mengakses dashboard", 0, 70, 350, 22, Theme.UiFont(9), Theme.TextMuted, ContentAlignment.MiddleCenter))

        pnlCard.Controls.Add(UiHelper.NewLabel("Username", 35, 112, 280, 22, Theme.UiFont(9.5F)))
        txtUser.SetBounds(35, 136, 280, 30)
        txtUser.Font = Theme.UiFont(10.5F)
        txtUser.BorderStyle = BorderStyle.FixedSingle
        txtUser.PlaceholderText = "Masukkan username"
        pnlCard.Controls.Add(txtUser)

        pnlCard.Controls.Add(UiHelper.NewLabel("Password", 35, 182, 280, 22, Theme.UiFont(9.5F)))
        txtPass.SetBounds(35, 206, 280, 30)
        txtPass.Font = Theme.UiFont(10.5F)
        txtPass.BorderStyle = BorderStyle.FixedSingle
        txtPass.UseSystemPasswordChar = True
        txtPass.PlaceholderText = "Masukkan password"
        pnlCard.Controls.Add(txtPass)

        chkShow.SetBounds(35, 246, 200, 24)
        chkShow.Text = "Tampilkan password"
        chkShow.Font = Theme.UiFont(9)
        chkShow.ForeColor = Theme.TextMuted
        pnlCard.Controls.Add(chkShow)

        lblError = UiHelper.NewLabel("", 35, 276, 280, 36, Theme.UiFont(9), Theme.ErrorRed, ContentAlignment.TopLeft)
        pnlCard.Controls.Add(lblError)

        btnLogin.SetBounds(35, 320, 280, 42)
        btnLogin.Text = "Masuk"
        UiHelper.StyleButton(btnLogin, Theme.Brown, Color.White)
        UiHelper.MakeRounded(btnLogin, 6)
        pnlCard.Controls.Add(btnLogin)

        pnlCard.Controls.Add(UiHelper.NewLabel("Belum punya akun? Hubungi admin.", 0, 390, 350, 24, Theme.UiFont(9), Theme.TextMuted, ContentAlignment.MiddleCenter))
        UiHelper.MakeRounded(pnlCard, 10)
        Controls.Add(pnlCard)

        ' ---------- Branding (kanan) ----------
        Controls.Add(UiHelper.NewLabel(Icons.Cafe, 500, 140, 400, 110, Theme.IconFont(54), Theme.Gold, ContentAlignment.MiddleCenter))
        Controls.Add(UiHelper.NewLabel("POS Cafe", 500, 256, 400, 50, Theme.UiFont(26, FontStyle.Bold), Color.White, ContentAlignment.MiddleCenter))
        Controls.Add(UiHelper.NewLabel("Aplikasi sistem kasir untuk cafe", 500, 308, 400, 28, Theme.UiFont(11), Theme.SidebarText, ContentAlignment.MiddleCenter))

        ' ---------- Status database ----------
        lblDb = UiHelper.NewLabel("Memeriksa koneksi database...", 90, 514, 600, 24, Theme.UiFont(9), Theme.SidebarMuted)
        lblDb.Cursor = Cursors.Hand
        Controls.Add(lblDb)

        AddHandler btnLogin.Click, Sub(s As Object, e As EventArgs) DoLogin()
        AddHandler chkShow.CheckedChanged, Sub(s As Object, e As EventArgs) txtPass.UseSystemPasswordChar = Not chkShow.Checked
        AddHandler lblDb.Click, Sub(s As Object, e As EventArgs) OnDbLabelClick()
        AcceptButton = btnLogin
    End Sub

    Private Async Sub FrmLogin_Shown(sender As Object, e As EventArgs) Handles Me.Shown
        txtUser.Focus()
        Await CheckDatabase()
    End Sub

    Private Async Function CheckDatabase() As Task
        lblDb.ForeColor = Theme.SidebarMuted
        lblDb.Text = "Memeriksa koneksi database..."
        Dim err As String = Await Task.Run(Function() Db.TestConnection())
        If String.IsNullOrEmpty(err) Then
            _dbError = ""
            lblDb.ForeColor = Theme.OkOnDark
            lblDb.Text = "● Database terhubung (" & AppConfig.DbName & ")"
        Else
            _dbError = err
            lblDb.ForeColor = Theme.ErrorOnDark
            lblDb.Text = "● Database tidak terhubung - klik untuk detail / cek ulang"
        End If
    End Function

    Private Async Sub OnDbLabelClick()
        If Not String.IsNullOrEmpty(_dbError) Then
            UiHelper.ShowError(
                "Gagal terhubung ke MySQL:" & vbCrLf & _dbError & vbCrLf & vbCrLf &
                "Periksa:" & vbCrLf &
                "1. MySQL di XAMPP sudah Start" & vbCrLf &
                "2. File SQL sudah diimpor (database " & AppConfig.DbName & ")" & vbCrLf &
                "3. Pengaturan di: " & AppConfig.ConfigPath,
                "Koneksi Database")
        End If
        Await CheckDatabase()
    End Sub

    Private Sub DoLogin()
        lblError.Text = ""
        Dim u As String = txtUser.Text.Trim()
        Dim p As String = txtPass.Text
        If u = "" OrElse p = "" Then
            lblError.Text = "Username dan password wajib diisi."
            Return
        End If

        btnLogin.Enabled = False
        Cursor = Cursors.WaitCursor
        Try
            Dim msg As String = ""
            If AuthService.Login(u, p, msg) Then
                DialogResult = DialogResult.OK
            Else
                lblError.Text = msg
                txtPass.SelectAll()
                txtPass.Focus()
            End If
        Catch ex As Exception
            lblError.Text = "Gagal terhubung ke database. Pastikan MySQL XAMPP aktif."
            UiHelper.ShowError(ex.Message, "Kesalahan Database")
        Finally
            btnLogin.Enabled = True
            Cursor = Cursors.Default
        End Try
    End Sub

End Class
