Imports System.Drawing
Imports System.Windows.Forms

''' <summary>Pemakaian: Toast.Success(Me, "Data berhasil disimpan")</summary>
Public Module Toast

    Private _current As ToastForm

    Public Sub Success(owner As Control, message As String)
        Display(owner, "Berhasil", message, ChrW(&H2713).ToString(), Theme.OkGreen, Theme.OkTint)
    End Sub

    Public Sub Info(owner As Control, message As String)
        Display(owner, "Info", message, ChrW(&H2139).ToString(), Theme.InfoBlue, Theme.InfoTint)
    End Sub

    Public Sub Warning(owner As Control, message As String)
        Display(owner, "Peringatan", message, ChrW(&H26A0).ToString(), Theme.WarnAmber, Theme.WarnTint)
    End Sub

    Public Sub Danger(owner As Control, message As String)
        Display(owner, "Gagal", message, ChrW(&H2715).ToString(), Theme.ErrorRed, Theme.ErrorTint)
    End Sub

    Private Sub Display(owner As Control, title As String, message As String, glyph As String, accent As Color, tint As Color)
        If owner Is Nothing Then Return
        Dim host As Form = owner.FindForm()
        If host Is Nothing Then Return
        If _current IsNot Nothing AndAlso Not _current.IsDisposed Then _current.Close()
        Dim t As New ToastForm(title, message, glyph, accent, tint, host.DeviceDpi / 96.0F)
        _current = t
        t.Location = New Point(host.Left + (host.Width - t.Width) \ 2, host.Top + CInt(70 * host.DeviceDpi / 96.0F))
        t.Show(host)
    End Sub

End Module
