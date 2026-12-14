Imports System.Drawing
Imports System.Windows.Forms

''' <summary>Halaman sementara untuk menu yang belum dibuat (diganti per tahap).</summary>
Public Class UcPlaceholder
    Inherits PageBase

    Public Sub New(title As String, breadcrumb As String, icon As String)
        MyBase.New(title, breadcrumb, icon)

        Dim card As New Panel()
        card.Dock = DockStyle.Top
        card.Height = 100
        card.BackColor = Theme.Surface
        UiHelper.CardBorder(card)
        card.Controls.Add(UiHelper.NewLabel("Halaman """ & title & """ dibuat di tahap berikutnya.", 24, 18, 800, 30, Theme.UiFont(11, FontStyle.Bold), Theme.TextDark))
        card.Controls.Add(UiHelper.NewLabel("Kerangka aplikasi, koneksi database, login, dan navigasi sudah aktif.", 24, 52, 800, 28, Theme.UiFont(10), Theme.TextMuted))
        Body.Controls.Add(card)
    End Sub

End Class
