Imports System.Drawing
Imports System.Windows.Forms

''' <summary>Kerangka halaman konten: judul + breadcrumb di atas, area isi (Body) di bawah.</summary>
Public Class PageBase
    Inherits UserControl

    Private ReadOnly _body As New Panel()

    ''' <summary>Faktor skala DPI halaman ini (1.0 = 96 DPI). Diisi FrmMain; dipakai untuk kontrol yang dibuat dinamis.</summary>
    Public Property UiScale As Single = 1.0F

    Protected ReadOnly Property Body As Panel
        Get
            Return _body
        End Get
    End Property

    Public Sub New(title As String, breadcrumb As String, icon As String)
        AutoScaleMode = AutoScaleMode.None
        BackColor = Theme.PageBg

        Dim header As New Panel()
        header.Dock = DockStyle.Top
        header.Height = 60
        header.BackColor = Theme.PageBg

        Dim lblCrumb As New Label()
        lblCrumb.Dock = DockStyle.Right
        lblCrumb.Width = 460
        lblCrumb.AutoSize = False
        lblCrumb.TextAlign = ContentAlignment.MiddleRight
        lblCrumb.ForeColor = Theme.TextMuted
        lblCrumb.Font = Theme.UiFont(10)
        lblCrumb.Padding = New Padding(0, 0, 18, 0)
        lblCrumb.Text = breadcrumb

        header.Controls.Add(UiHelper.NewLabel(icon, 16, 14, 34, 32, Theme.IconFont(15), Theme.Gold, ContentAlignment.MiddleCenter))
        header.Controls.Add(UiHelper.NewLabel(title, 54, 14, 520, 32, Theme.UiFont(15, FontStyle.Bold), Theme.TextDark))
        header.Controls.Add(lblCrumb)
        UiHelper.DrawEdge(header, False)

        _body.Dock = DockStyle.Fill
        _body.Padding = New Padding(16, 14, 16, 16)
        _body.BackColor = Theme.PageBg

        Controls.Add(_body)
        Controls.Add(header)
    End Sub

End Class
