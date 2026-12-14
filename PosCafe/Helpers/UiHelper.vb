Imports System.Drawing
Imports System.Drawing.Drawing2D
Imports System.Globalization
Imports System.Windows.Forms

Public Module UiHelper

    ''' <summary>Aktifkan double-buffering pada kontrol standar (Panel, FlowLayoutPanel, DataGridView) agar tidak berkedip.</summary>
    Public Sub EnableDoubleBuffer(ctl As Control)
        Try
            Dim p As System.Reflection.PropertyInfo = GetType(Control).GetProperty("DoubleBuffered",
                System.Reflection.BindingFlags.Instance Or System.Reflection.BindingFlags.NonPublic)
            If p IsNot Nothing Then p.SetValue(ctl, True, Nothing)
        Catch
            ' tidak kritis: tanpa double-buffer tampilan hanya bisa sedikit berkedip
        End Try
    End Sub

    ' ====================== penskalaan DPI untuk kontrol buatan kode ======================

    ''' <summary>
    ''' Skala kontrol yang dibuat lewat kode (koordinat piksel desain 96 DPI) ke DPI layar saat ini.
    ''' scaleSelf = True: ukuran/posisi kontrol itu sendiri ikut diskala (untuk kontrol dinamis);
    ''' False: hanya isinya (untuk halaman yang ukurannya diatur Dock).
    ''' </summary>
    Public Sub ScaleToDpi(ctl As Control, factor As Single, scaleSelf As Boolean)
        If ctl Is Nothing OrElse factor <= 1.01F Then Return
        ScaleTree(ctl, factor, scaleSelf)
    End Sub

    Private Function Sc(v As Integer, f As Single) As Integer
        Return CInt(Math.Round(v * f))
    End Function

    Private Function ScPad(p As Padding, f As Single) As Padding
        Return New Padding(Sc(p.Left, f), Sc(p.Top, f), Sc(p.Right, f), Sc(p.Bottom, f))
    End Function

    Private Sub ScaleTree(c As Control, f As Single, scaleSelf As Boolean)
        If scaleSelf Then
            Select Case c.Dock
                Case DockStyle.Fill
                    ' ukuran ditentukan layout induk
                Case DockStyle.Top, DockStyle.Bottom
                    c.Height = Sc(c.Height, f)
                Case DockStyle.Left, DockStyle.Right
                    c.Width = Sc(c.Width, f)
                Case Else
                    c.SetBounds(Sc(c.Left, f), Sc(c.Top, f), Sc(c.Width, f), Sc(c.Height, f))
            End Select
            c.Margin = ScPad(c.Margin, f)
        End If
        c.Padding = ScPad(c.Padding, f)
        If c.MinimumSize <> Size.Empty Then c.MinimumSize = New Size(Sc(c.MinimumSize.Width, f), Sc(c.MinimumSize.Height, f))

        Dim g As DataGridView = TryCast(c, DataGridView)
        If g IsNot Nothing Then ScaleGrid(g, f)

        For Each ch As Control In c.Controls
            ScaleTree(ch, f, True)
        Next
    End Sub

    Private Sub ScaleGrid(g As DataGridView, f As Single)
        g.ColumnHeadersHeight = Sc(g.ColumnHeadersHeight, f)
        g.RowTemplate.Height = Sc(g.RowTemplate.Height, f)
        For Each col As DataGridViewColumn In g.Columns
            col.MinimumWidth = Sc(col.MinimumWidth, f)
            If col.AutoSizeMode = DataGridViewAutoSizeColumnMode.None Then col.Width = Sc(col.Width, f)
        Next
        For Each r As DataGridViewRow In g.Rows
            r.Height = Sc(r.Height, f)
        Next
    End Sub

    Public Sub ShowInfo(message As String, Optional title As String = "Informasi")
        MessageBox.Show(message, title, MessageBoxButtons.OK, MessageBoxIcon.Information)
    End Sub

    Public Sub ShowError(message As String, Optional title As String = "Kesalahan")
        MessageBox.Show(message, title, MessageBoxButtons.OK, MessageBoxIcon.Error)
    End Sub

    Public Function Confirm(message As String, Optional title As String = "Konfirmasi") As Boolean
        Return MessageBox.Show(message, title, MessageBoxButtons.YesNo, MessageBoxIcon.Question) = DialogResult.Yes
    End Function

    ''' <summary>Format rupiah: Rp. 48.400</summary>
    Public Function Rupiah(value As Decimal) As String
        Return "Rp. " & value.ToString("N0", New CultureInfo("id-ID"))
    End Function

    Public Function NewLabel(text As String, x As Integer, y As Integer, w As Integer, h As Integer,
                             Optional fnt As Font = Nothing,
                             Optional clr As Color = Nothing,
                             Optional align As ContentAlignment = ContentAlignment.MiddleLeft) As Label
        Dim lb As New Label()
        lb.AutoSize = False
        lb.SetBounds(x, y, w, h)
        lb.Text = text
        lb.TextAlign = align
        lb.Font = If(fnt, Theme.UiFont(10))
        lb.ForeColor = If(clr.IsEmpty, Theme.TextDark, clr)
        lb.BackColor = Color.Transparent
        Return lb
    End Function

    Public Sub StyleButton(btn As Button, back As Color, fore As Color)
        btn.FlatStyle = FlatStyle.Flat
        btn.FlatAppearance.BorderSize = 0
        btn.BackColor = back
        btn.ForeColor = fore
        btn.Cursor = Cursors.Hand
        btn.Font = Theme.UiFont(10, FontStyle.Bold)
    End Sub

    Public Function RoundedPath(rect As Rectangle, radius As Integer) As GraphicsPath
        Dim d As Integer = radius * 2
        Dim path As New GraphicsPath()
        path.AddArc(rect.X, rect.Y, d, d, 180, 90)
        path.AddArc(rect.Right - d, rect.Y, d, d, 270, 90)
        path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90)
        path.AddArc(rect.X, rect.Bottom - d, d, d, 90, 90)
        path.CloseFigure()
        Return path
    End Function

    ''' <summary>Membuat sudut kontrol membulat (mengikuti perubahan ukuran).</summary>
    Public Sub MakeRounded(ctrl As Control, radius As Integer)
        AddHandler ctrl.SizeChanged, Sub(s As Object, e As EventArgs) ApplyRegion(ctrl, radius)
        ApplyRegion(ctrl, radius)
    End Sub

    Private Sub ApplyRegion(ctrl As Control, radius As Integer)
        If ctrl.Width <= 0 OrElse ctrl.Height <= 0 Then Return
        Using path As GraphicsPath = RoundedPath(New Rectangle(0, 0, ctrl.Width, ctrl.Height), radius)
            ctrl.Region = New Region(path)
        End Using
    End Sub

    ''' <summary>Garis tepi 1px untuk panel "kartu" putih.</summary>
    Public Sub CardBorder(ctrl As Control)
        ' isi yang di-Dock tidak boleh menutupi garis tepi -> sisakan 1px
        If ctrl.Padding = Padding.Empty Then ctrl.Padding = New Padding(1)
        AddHandler ctrl.Paint,
            Sub(s As Object, e As PaintEventArgs)
                Using pen As New Pen(Theme.BorderGray)
                    e.Graphics.DrawRectangle(pen, 0, 0, ctrl.Width - 1, ctrl.Height - 1)
                End Using
            End Sub
    End Sub

    ''' <summary>Garis pemisah di tepi atas atau bawah kontrol.</summary>
    Public Sub DrawEdge(ctrl As Control, atTop As Boolean)
        ' Dibuat sebagai panel 1px yang di-Dock dan dikirim ke belakang supaya mendapat tepi lebih dulu:
        ' anak kontrol yang di-Dock Left/Right tidak lagi menutupi sebagian garis.
        Dim line As New Panel()
        line.Height = 1
        line.Dock = If(atTop, DockStyle.Top, DockStyle.Bottom)
        line.BackColor = Theme.BorderGray
        ctrl.Controls.Add(line)
        line.SendToBack()
    End Sub

    Private Declare Auto Function SendMessage Lib "user32.dll" (hWnd As IntPtr, msg As Integer, wParam As Integer, lParam As Integer) As Integer

    ''' <summary>Matikan/hidupkan penggambaran ulang sementara (hindari kotak putih saat banyak kontrol diganti sekaligus).</summary>
    Public Sub SetRedraw(ctl As Control, enabled As Boolean)
        If ctl IsNot Nothing AndAlso ctl.IsHandleCreated Then
            SendMessage(ctl.Handle, &HB, If(enabled, 1, 0), 0)
        End If
    End Sub

End Module
