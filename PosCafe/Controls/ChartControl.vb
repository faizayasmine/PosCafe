Imports System.Drawing
Imports System.Drawing.Drawing2D
Imports System.Globalization
Imports System.Windows.Forms

Public Enum ChartMode
    Line
    Bar
End Enum

''' <summary>Grafik sederhana (garis atau batang) tanpa library tambahan.</summary>
Public Class ChartControl
    Inherits Control

    Private _labels As New List(Of String)()
    Private _values As New List(Of Decimal)()
    Private _mode As ChartMode = ChartMode.Line
    Private ReadOnly _inv As CultureInfo = CultureInfo.InvariantCulture

    Public Sub New()
        SetStyle(ControlStyles.UserPaint Or ControlStyles.AllPaintingInWmPaint Or
                 ControlStyles.OptimizedDoubleBuffer Or ControlStyles.ResizeRedraw, True)
        BackColor = Theme.Surface
        Font = Theme.UiFont(8.5F)
    End Sub

    Public Property Mode As ChartMode
        Get
            Return _mode
        End Get
        Set(value As ChartMode)
            _mode = value
            Invalidate()
        End Set
    End Property

    Public Sub SetData(labels As IList(Of String), values As IList(Of Decimal))
        _labels = New List(Of String)(labels)
        _values = New List(Of Decimal)(values)
        Invalidate()
    End Sub

    Private Shared Function NiceMax(v As Decimal) As Decimal
        If v <= 0D Then Return 1D
        Dim d As Double = CDbl(v)
        Dim exp As Double = Math.Floor(Math.Log10(d))
        Dim f As Double = d / Math.Pow(10.0, exp)
        Dim nf As Double
        If f <= 1.0 Then
            nf = 1.0
        ElseIf f <= 2.0 Then
            nf = 2.0
        ElseIf f <= 5.0 Then
            nf = 5.0
        Else
            nf = 10.0
        End If
        Return CDec(nf * Math.Pow(10.0, exp))
    End Function

    Protected Overrides Sub OnPaint(e As PaintEventArgs)
        Dim g As Graphics = e.Graphics
        g.Clear(BackColor)
        g.SmoothingMode = SmoothingMode.AntiAlias

        Dim k As Single = DeviceDpi / 96.0F
        Dim padL As Integer = CInt(66 * k)
        Dim padR As Integer = CInt(16 * k)
        Dim padT As Integer = CInt(12 * k)
        Dim padB As Integer = CInt(30 * k)
        Dim plot As New Rectangle(padL, padT, Width - padL - padR, Height - padT - padB)
        If plot.Width < CInt(60 * k) OrElse plot.Height < CInt(40 * k) Then Return

        Dim n As Integer = _values.Count
        If n = 0 Then
            TextRenderer.DrawText(g, "Tidak ada data", Font, plot, Theme.TextMuted,
                                  TextFormatFlags.HorizontalCenter Or TextFormatFlags.VerticalCenter)
            Return
        End If

        Dim maxV As Decimal = 0D
        For Each v As Decimal In _values
            If v > maxV Then maxV = v
        Next
        Dim topV As Decimal = NiceMax(maxV)

        ' grid + label sumbu Y
        Using gridPen As New Pen(Theme.ChartGrid)
            gridPen.DashStyle = DashStyle.Dot
            For i As Integer = 0 To 5
                Dim y As Integer = plot.Bottom - CInt(plot.Height * i / 5.0)
                g.DrawLine(gridPen, plot.Left, y, plot.Right, y)
                Dim lbl As String = (topV * i / 5D).ToString("N0", _inv)
                TextRenderer.DrawText(g, lbl, Font, New Rectangle(0, y - 9, padL - 6, 18), Theme.TextMuted,
                                      TextFormatFlags.Right Or TextFormatFlags.VerticalCenter)
            Next
        End Using
        Using borderPen As New Pen(Theme.ChartBorder)
            g.DrawRectangle(borderPen, plot)
        End Using

        Dim slot As Single = plot.Width / CSng(n)

        If _mode = ChartMode.Bar Then
            Dim barW As Single = Math.Min(slot * 0.6F, 56.0F * k)
            For i As Integer = 0 To n - 1
                Dim h As Integer = CInt(CDbl(_values(i) / topV) * plot.Height)
                If h < 1 Then Continue For
                Dim x As Single = plot.Left + slot * i + (slot - barW) / 2.0F
                Dim r As New RectangleF(x, plot.Bottom - h, barW, h)
                Using br As New LinearGradientBrush(r, Theme.GoldBright, Theme.Gold, LinearGradientMode.Vertical)
                    g.FillRectangle(br, r)
                End Using
            Next
        Else
            Dim pts As New List(Of PointF)()
            For i As Integer = 0 To n - 1
                Dim x As Single = plot.Left + slot * (i + 0.5F)
                Dim y As Single = plot.Bottom - CSng(CDbl(_values(i) / topV) * plot.Height)
                pts.Add(New PointF(x, y))
            Next
            Using pen As New Pen(Theme.Gold, 2.0F)
                If pts.Count > 1 Then g.DrawLines(pen, pts.ToArray())
            End Using
            Using br As New SolidBrush(Theme.Gold)
                For Each p As PointF In pts
                    g.FillRectangle(br, p.X - 3.0F, p.Y - 3.0F, 6.0F, 6.0F)
                Next
            End Using
        End If

        ' label sumbu X (jarang-jarang bila banyak data)
        Dim maxLabels As Integer = Math.Max(1, plot.Width \ 62)
        Dim stepN As Integer = Math.Max(1, CInt(Math.Ceiling(n / CDbl(maxLabels))))
        For i As Integer = 0 To n - 1 Step stepN
            Dim cx As Integer = CInt(plot.Left + slot * (i + 0.5F))
            TextRenderer.DrawText(g, _labels(i), Font, New Rectangle(cx - 34, plot.Bottom + 4, 68, 20), Theme.TextMuted,
                                  TextFormatFlags.HorizontalCenter Or TextFormatFlags.Top)
        Next
    End Sub

End Class
