Imports System.Drawing
Imports System.Windows.Forms

''' <summary>Item menu sidebar (ikon + teks), mendukung state aktif, hover, grup (panah) dan sub-menu.</summary>
Public Class SideMenuItem
    Inherits Panel

    Public Property Key As String = ""
    Public Property IsGroup As Boolean
    Public Property IsChild As Boolean

    Private ReadOnly _icon As New Label()
    Private ReadOnly _text As New Label()
    Private ReadOnly _arrow As New Label()
    Private _active As Boolean
    Private _expanded As Boolean

    Public Sub New(key As String, icon As String, text As String,
                   Optional isChild As Boolean = False,
                   Optional isGroup As Boolean = False)
        Me.Key = key
        Me.IsChild = isChild
        Me.IsGroup = isGroup

        DoubleBuffered = True
        Height = 40
        Width = 236
        Margin = New Padding(10, 1, 0, 1)
        Cursor = Cursors.Hand
        BackColor = Theme.Brown

        _icon.AutoSize = False
        _icon.BackColor = Color.Transparent
        _icon.TextAlign = ContentAlignment.MiddleCenter
        _text.AutoSize = False
        _text.BackColor = Color.Transparent
        _text.TextAlign = ContentAlignment.MiddleLeft
        _arrow.AutoSize = False
        _arrow.BackColor = Color.Transparent
        _arrow.TextAlign = ContentAlignment.MiddleCenter
        _arrow.Font = Theme.UiFont(9)

        If isChild Then
            _icon.SetBounds(26, 0, 24, 40)
            _icon.Font = Theme.UiFont(10)
            _icon.Text = Icons.Bullet
            _text.SetBounds(54, 0, 170, 40)
            _text.Font = Theme.UiFont(9.5F)
        Else
            _icon.SetBounds(10, 0, 34, 40)
            _icon.Font = Theme.IconFont(12)
            _icon.Text = icon
            _text.SetBounds(48, 0, 150, 40)
            _text.Font = Theme.UiFont(10)
        End If
        _text.Text = text

        If isGroup Then
            _arrow.SetBounds(200, 0, 28, 40)
            _arrow.Text = Icons.ArrowDown
        End If

        Controls.Add(_icon)
        Controls.Add(_text)
        Controls.Add(_arrow)

        For Each c As Control In New Control() {Me, _icon, _text, _arrow}
            AddHandler c.MouseEnter, AddressOf OnItemEnter
            AddHandler c.MouseLeave, AddressOf OnItemLeave
            If c IsNot Me Then AddHandler c.Click, AddressOf OnChildClick
        Next

        ApplyColors()
        UiHelper.MakeRounded(Me, 8)
    End Sub

    ''' <summary>Mode ringkas: hanya ikon (teks tampil sebagai tooltip). Sub-menu disembunyikan oleh FrmMain.</summary>
    Public Sub SetCompact(compact As Boolean, tip As ToolTip)
        If IsChild Then Return
        If compact Then
            Margin = New Padding(LogicalToDeviceUnits(6), Margin.Top, 0, Margin.Bottom)
            Width = LogicalToDeviceUnits(52)
            _icon.SetBounds(0, 0, Width, Height)
            _text.Visible = False
            _arrow.Visible = False
            tip.SetToolTip(Me, _text.Text)
            tip.SetToolTip(_icon, _text.Text)
        Else
            Margin = New Padding(LogicalToDeviceUnits(10), Margin.Top, 0, Margin.Bottom)
            Width = LogicalToDeviceUnits(236)
            _icon.SetBounds(LogicalToDeviceUnits(10), 0, LogicalToDeviceUnits(34), Height)
            _text.Visible = True
            _arrow.Visible = IsGroup
            tip.SetToolTip(Me, "")
            tip.SetToolTip(_icon, "")
        End If
    End Sub

    Public Property Active As Boolean
        Get
            Return _active
        End Get
        Set(value As Boolean)
            _active = value
            ApplyColors()
        End Set
    End Property

    Public Property Expanded As Boolean
        Get
            Return _expanded
        End Get
        Set(value As Boolean)
            _expanded = value
            _arrow.Text = If(value, Icons.ArrowUp, Icons.ArrowDown)
        End Set
    End Property

    Private Sub ApplyColors()
        If _active Then
            BackColor = Theme.Gold
            _icon.ForeColor = Color.White
            _text.ForeColor = Color.White
        Else
            BackColor = Theme.Brown
            _icon.ForeColor = Theme.GoldLight
            _text.ForeColor = Theme.SidebarText
        End If
        _arrow.ForeColor = _text.ForeColor
    End Sub

    Private Sub OnItemEnter(sender As Object, e As EventArgs)
        If Not _active Then BackColor = Theme.BrownLight
    End Sub

    Private Sub OnItemLeave(sender As Object, e As EventArgs)
        If Not ClientRectangle.Contains(PointToClient(Cursor.Position)) Then ApplyColors()
    End Sub

    ' Label tidak meneruskan Click ke panel induk, jadi kita teruskan manual.
    Private Sub OnChildClick(sender As Object, e As EventArgs)
        OnClick(e)
    End Sub

End Class
