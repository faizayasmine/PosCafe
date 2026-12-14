Imports System.Data
Imports System.Drawing
Imports System.Windows.Forms

''' <summary>Kartu menu di halaman Order (gambar, nama, kategori, harga, tombol +).</summary>
Public Class MenuCard
    Inherits Panel

    Public ReadOnly Property MenuId As Integer
    Public ReadOnly Property MenuName As String
    Public ReadOnly Property CategoryId As Integer
    Public ReadOnly Property CategoryName As String
    Public ReadOnly Property Price As Decimal
    Public ReadOnly Property Stok As Integer
    Public ReadOnly Property IsAvailable As Boolean

    Private ReadOnly _normal As Color = Color.White
    Private ReadOnly _hover As Color = Theme.HoverCream

    Public Sub New(row As DataRow)
        _MenuId = Convert.ToInt32(row("id"))
        _MenuName = row("nama_menu").ToString()
        _CategoryId = Convert.ToInt32(row("category_id"))
        _CategoryName = row("nama_kategori").ToString()
        _Price = Convert.ToDecimal(row("harga"))
        _Stok = Convert.ToInt32(row("stok"))
        _IsAvailable = (_Stok > 0)

        DoubleBuffered = True
        Size = New Size(172, 196)
        Margin = New Padding(0, 0, 10, 10)
        BackColor = _normal
        Cursor = If(_IsAvailable, Cursors.Hand, Cursors.No)
        UiHelper.CardBorder(Me)

        Dim rel As String = ""
        If Not IsDBNull(row("gambar")) Then rel = row("gambar").ToString()
        Dim pic As New PictureBox()
        pic.SetBounds(8, 8, 156, 100)
        pic.SizeMode = PictureBoxSizeMode.Zoom
        pic.Image = ImageStore.Thumbnail(rel, 156, 100)
        Controls.Add(pic)

        Dim nameColor As Color = If(_IsAvailable, Theme.TextDark, Theme.TextMuted)
        Dim lblName As Label = UiHelper.NewLabel(_MenuName, 8, 112, 156, 22, Theme.UiFont(10, FontStyle.Bold), nameColor)
        lblName.AutoEllipsis = True
        Controls.Add(lblName)
        Dim lblSub As Label = UiHelper.NewLabel(_CategoryName & "  |  Stok: " & _Stok.ToString(), 8, 134, 156, 18, Theme.UiFont(8.5F), Theme.TextMuted)
        lblSub.AutoEllipsis = True
        Controls.Add(lblSub)

        Dim priceText As String = UiHelper.Rupiah(_Price)
        Dim lblPrice As Label = UiHelper.NewLabel(priceText, 8, 158, 110, 26, Theme.UiFont(10.5F, FontStyle.Bold), Theme.OkGreen)
        Controls.Add(lblPrice)

        Dim badge As Label
        If _IsAvailable Then
            badge = UiHelper.NewLabel("+", 128, 156, 34, 30, Theme.UiFont(14, FontStyle.Bold), Color.White, ContentAlignment.MiddleCenter)
            badge.BackColor = Theme.Gold
        Else
            badge = UiHelper.NewLabel("Habis", 108, 158, 56, 26, Theme.UiFont(9, FontStyle.Bold), Theme.ErrorRed, ContentAlignment.MiddleRight)
        End If
        Controls.Add(badge)

        ' kontrol anak tidak meneruskan Click/hover ke panel -> teruskan manual
        For Each c As Control In New Control() {Me, pic, lblName, lblSub, lblPrice, badge}
            AddHandler c.MouseEnter, AddressOf OnCardEnter
            AddHandler c.MouseLeave, AddressOf OnCardLeave
            If c IsNot Me Then AddHandler c.Click, AddressOf OnChildClick
        Next
        For Each c As Control In Controls
            c.Cursor = Cursor
        Next
    End Sub

    Private Sub OnCardEnter(sender As Object, e As EventArgs)
        If _IsAvailable Then BackColor = _hover
    End Sub

    Private Sub OnCardLeave(sender As Object, e As EventArgs)
        If Not ClientRectangle.Contains(PointToClient(Cursor.Position)) Then BackColor = _normal
    End Sub

    Private Sub OnChildClick(sender As Object, e As EventArgs)
        OnClick(e)
    End Sub

End Class
