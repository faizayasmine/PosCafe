Imports System.Drawing
Imports System.Runtime.InteropServices
Imports System.Windows.Forms

Public Class FrmAbout
    Inherits Form

    Public Sub New()
        Text = "Tentang"
        AutoScaleDimensions = New SizeF(96.0F, 96.0F)
        AutoScaleMode = AutoScaleMode.Dpi
        FormBorderStyle = FormBorderStyle.FixedDialog
        MaximizeBox = False
        MinimizeBox = False
        ShowInTaskbar = False
        StartPosition = FormStartPosition.CenterParent
        ClientSize = New Size(460, 520)
        BackColor = Theme.Surface

        Dim mysqlVer As String = "-"
        Try
            mysqlVer = Db.Scalar(Of String)("SELECT VERSION()")
        Catch
            mysqlVer = "tidak terhubung"
        End Try

        Controls.Add(UiHelper.NewLabel(Icons.Cafe, 24, 20, 90, 80, Theme.IconFont(40), Theme.Gold, ContentAlignment.MiddleCenter))
        Controls.Add(UiHelper.NewLabel(AppSettings.GetValue("app_name", "POS Cafe"), 24, 104, 410, 30, Theme.UiFont(15, FontStyle.Bold), Theme.TextDark))
        Controls.Add(UiHelper.NewLabel(AppSettings.GetValue("cafe_name", "Cafe Sederhana"), 24, 134, 410, 28, Theme.UiFont(12, FontStyle.Bold), Theme.TextDark))
        Controls.Add(UiHelper.NewLabel("Aplikasi POS desktop yang memudahkan pengelolaan pesanan di cafe.", 24, 168, 410, 44, Theme.UiFont(9.5F), Theme.TextMuted, ContentAlignment.TopLeft))

        Dim gbSys As New GroupBox()
        gbSys.Text = "Informasi Sistem"
        gbSys.SetBounds(24, 222, 410, 120)
        gbSys.Controls.Add(UiHelper.NewLabel(
            "Versi Aplikasi: " & AppSettings.GetValue("app_version", "v1.0.0") & vbCrLf &
            ".NET: " & RuntimeInformation.FrameworkDescription & vbCrLf &
            "MySQL: " & mysqlVer & vbCrLf &
            "Sistem: " & RuntimeInformation.OSDescription,
            12, 22, 386, 92, Theme.UiFont(9.5F), Theme.TextDark, ContentAlignment.TopLeft))
        Controls.Add(gbSys)

        Dim gbLib As New GroupBox()
        gbLib.Text = "Pustaka yang Dipakai"
        gbLib.SetBounds(24, 352, 410, 100)
        gbLib.Controls.Add(UiHelper.NewLabel(
            Icons.Bullet & " MySqlConnector" & vbCrLf &
            Icons.Bullet & " BCrypt.Net-Next",
            12, 22, 386, 70, Theme.UiFont(9.5F), Theme.TextDark, ContentAlignment.TopLeft))
        Controls.Add(gbLib)

        Dim btnClose As New Button()
        btnClose.Text = "Tutup"
        btnClose.SetBounds(334, 468, 100, 36)
        UiHelper.StyleButton(btnClose, Theme.Brown, Color.White)
        btnClose.DialogResult = DialogResult.OK
        Controls.Add(btnClose)
        AcceptButton = btnClose
    End Sub

End Class
