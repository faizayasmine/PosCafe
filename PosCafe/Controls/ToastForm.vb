Imports System.Drawing
Imports System.Windows.Forms

''' <summary>Notifikasi kecil (toast) di atas jendela utama, hilang otomatis.</summary>
Public Class ToastForm
    Inherits Form

    Private ReadOnly _timer As New System.Windows.Forms.Timer()
    Private ReadOnly _accent As Color

    Public Sub New(title As String, message As String, glyph As String, accent As Color, tint As Color, Optional scale As Single = 1.0F)
        _accent = accent
        FormBorderStyle = FormBorderStyle.None
        ShowInTaskbar = False
        StartPosition = FormStartPosition.Manual
        Dim msgFont As Font = Theme.UiFont(9.5F)
        Dim msgSize As Size = TextRenderer.MeasureText(message, msgFont, New Size(CInt(260 * scale), 0), TextFormatFlags.WordBreak)
        Dim msgH As Integer = Math.Max(24, CInt(Math.Ceiling(msgSize.Height / scale)) + 2)
        Size = New Size(330, Math.Max(66, 40 + msgH))
        BackColor = tint

        Dim lblGlyph As Label = UiHelper.NewLabel(glyph, 10, 10, 40, 46, Theme.SymbolFont(16, FontStyle.Bold), accent, ContentAlignment.MiddleCenter)
        Controls.Add(lblGlyph)
        Controls.Add(UiHelper.NewLabel(title, 56, 10, 260, 22, Theme.UiFont(10, FontStyle.Bold), accent))
        Controls.Add(UiHelper.NewLabel(message, 56, 32, 260, msgH, msgFont, Theme.TextDark))

        UiHelper.ScaleToDpi(Me, scale, True)
        _timer.Interval = Math.Min(7000, 2600 + message.Length * 30)
        AddHandler _timer.Tick, Sub(s As Object, e As EventArgs) Close()
        UiHelper.MakeRounded(Me, 6)
    End Sub

    Protected Overrides ReadOnly Property ShowWithoutActivation As Boolean
        Get
            Return True
        End Get
    End Property

    Protected Overrides Sub OnShown(e As EventArgs)
        MyBase.OnShown(e)
        _timer.Start()
    End Sub

    Protected Overrides Sub OnPaint(e As PaintEventArgs)
        MyBase.OnPaint(e)
        Using pen As New Pen(_accent)
            e.Graphics.DrawRectangle(pen, 0, 0, Width - 1, Height - 1)
        End Using
    End Sub

    Protected Overrides Sub OnFormClosed(e As FormClosedEventArgs)
        _timer.Stop()
        _timer.Dispose()
        MyBase.OnFormClosed(e)
    End Sub

End Class
