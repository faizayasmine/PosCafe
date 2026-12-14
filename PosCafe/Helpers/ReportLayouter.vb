Imports System.Data
Imports System.Drawing
Imports System.Globalization

''' <summary>
''' Menyusun laporan tabel menjadi halaman-halaman (daftar ReportItem). Hasil yang sama dipakai untuk
''' pratinjau/cetak (GDI+) dan untuk file PDF, sehingga tampilannya konsisten.
''' </summary>
Public Class ReportLayouter

    Private Const TextSize As Single = 8.5F

    Private ReadOnly _def As ReportDefinition
    Private ReadOnly _g As Graphics
    Private ReadOnly _pages As New List(Of ReportPage)()
    Private ReadOnly _fonts As New Dictionary(Of String, Font)()
    Private ReadOnly _inv As CultureInfo = CultureInfo.InvariantCulture
    Private ReadOnly _idn As New CultureInfo("id-ID")
    Private ReadOnly _pageW As Single
    Private ReadOnly _pageH As Single
    Private ReadOnly _mx As Single = 36.0F
    Private ReadOnly _my As Single = 36.0F
    Private ReadOnly _brown As Color = Theme.Brown
    Private ReadOnly _grid As Color = Color.FromArgb(150, 150, 150)
    Private _contentW As Single
    Private _bottomLimit As Single
    Private _colW As Single()
    Private _page As ReportPage
    Private _y As Single

    Private Sub New(def As ReportDefinition, g As Graphics)
        _def = def
        _g = g
        _pageW = If(def.Landscape, 841.89F, 595.28F)
        _pageH = If(def.Landscape, 595.28F, 841.89F)
        _contentW = _pageW - 2.0F * _mx
        _bottomLimit = _pageH - _my - 22.0F
    End Sub

    Public Shared Function Build(def As ReportDefinition) As List(Of ReportPage)
        Using bmp As New Bitmap(1, 1)
            Using g As Graphics = Graphics.FromImage(bmp)
                g.PageUnit = GraphicsUnit.Point
                Dim lay As New ReportLayouter(def, g)
                Try
                    Return lay.Run()
                Finally
                    lay.DisposeFonts()
                End Try
            End Using
        End Using
    End Function

    Private Sub DisposeFonts()
        For Each f As Font In _fonts.Values
            f.Dispose()
        Next
        _fonts.Clear()
    End Sub

    Private Function Run() As List(Of ReportPage)
        ComputeColumns()
        NewPage()
        If _def.Data.Rows.Count = 0 Then
            AddText("Tidak ada data pada periode / kriteria ini.", _mx, _y + 8.0F, _contentW, TextSize + 1.0F, FontStyle.Italic, ReportAlign.Center, Color.Gray)
        End If
        For i As Integer = 0 To _def.Data.Rows.Count - 1
            AddRow(_def.Data.Rows(i), i)
        Next
        AddFooters()
        Return _pages
    End Function

    ' ---------------- helper font & ukuran ----------------

    Private Function GetFont(size As Single, style As FontStyle) As Font
        Dim key As String = size.ToString(_inv) & "|" & CInt(style).ToString()
        Dim f As Font = Nothing
        If Not _fonts.TryGetValue(key, f) Then
            f = New Font("Arial", size, style, GraphicsUnit.Point)
            _fonts(key) = f
        End If
        Return f
    End Function

    Private Function Measure(text As String, size As Single, style As FontStyle) As Single
        If text = "" Then Return 0.0F
        Return _g.MeasureString(text, GetFont(size, style), 100000, StringFormat.GenericTypographic).Width
    End Function

    Private Function LineH(size As Single, style As FontStyle) As Single
        Return GetFont(size, style).GetHeight(_g)
    End Function

    Private Sub AddText(text As String, x As Single, y As Single, w As Single, size As Single, style As FontStyle,
                        align As ReportAlign, clr As Color)
        If text = "" Then Return
        Dim tw As Single = Measure(text, size, style)
        Dim ax As Single = x
        If align = ReportAlign.Center Then ax = x + (w - tw) / 2.0F
        If align = ReportAlign.Right Then ax = x + w - tw
        Dim it As New ReportItem()
        it.Kind = ReportItemKind.Text
        it.X = ax
        it.Y = y
        it.W = tw
        it.Text = text
        it.Size = size
        it.Bold = (style And FontStyle.Bold) = FontStyle.Bold
        it.Italic = (style And FontStyle.Italic) = FontStyle.Italic
        it.TextColor = clr
        _page.Items.Add(it)
    End Sub

    Private Sub AddRect(x As Single, y As Single, w As Single, h As Single, fill As Color, line As Color)
        Dim it As New ReportItem()
        it.Kind = ReportItemKind.Rect
        it.X = x
        it.Y = y
        it.W = w
        it.H = h
        it.FillColor = fill
        it.LineColor = line
        _page.Items.Add(it)
    End Sub

    Private Sub AddLine(x1 As Single, y1 As Single, x2 As Single, y2 As Single, width As Single)
        Dim it As New ReportItem()
        it.Kind = ReportItemKind.Line
        it.X = x1
        it.Y = y1
        it.W = x2 - x1
        it.H = y2 - y1
        it.LineColor = Color.Black
        it.LineWidth = width
        _page.Items.Add(it)
    End Sub

    ' ---------------- kolom & baris ----------------

    Private Sub ComputeColumns()
        Dim total As Single = 0.0F
        For Each c As ReportColumn In _def.Columns
            total += c.Weight
        Next
        If total <= 0.0F Then total = 1.0F
        ReDim _colW(_def.Columns.Count - 1)
        For i As Integer = 0 To _def.Columns.Count - 1
            _colW(i) = _contentW * _def.Columns(i).Weight / total
        Next
    End Sub

    Private Function CellText(row As DataRow, col As ReportColumn, index As Integer) As String
        If col.DataName = "no" Then Return (index + 1).ToString(_inv)
        Dim v As Object = row(col.DataName)
        If v Is Nothing OrElse v Is DBNull.Value Then Return ""
        If col.IsMoney Then Return "Rp. " & Convert.ToDecimal(v).ToString("N0", _inv)
        If TypeOf v Is DateTime Then Return CDate(v).ToString("yyyy-MM-dd HH:mm", _inv)
        Return UiText.ColumnText(col.DataName, Convert.ToString(v, _inv))
    End Function

    Private Function WrapText(text As String, maxW As Single, size As Single, style As FontStyle) As List(Of String)
        Dim lines As New List(Of String)()
        If text = "" Then
            lines.Add("")
            Return lines
        End If

        Dim pieces As New List(Of String)()
        For Each word As String In text.Split(New Char() {" "c}, StringSplitOptions.RemoveEmptyEntries)
            If Measure(word, size, style) <= maxW Then
                pieces.Add(word)
            Else
                Dim chunk As String = ""
                For Each ch As Char In word
                    If Measure(chunk & ch, size, style) > maxW AndAlso chunk <> "" Then
                        pieces.Add(chunk)
                        chunk = ch.ToString()
                    Else
                        chunk &= ch
                    End If
                Next
                If chunk <> "" Then pieces.Add(chunk)
            End If
        Next

        Dim cur As String = ""
        For Each w As String In pieces
            Dim trial As String = If(cur = "", w, cur & " " & w)
            If cur = "" OrElse Measure(trial, size, style) <= maxW Then
                cur = trial
            Else
                lines.Add(cur)
                cur = w
            End If
        Next
        If cur <> "" Then lines.Add(cur)
        If lines.Count = 0 Then lines.Add("")
        Return lines
    End Function

    Private Sub NewPage()
        _page = New ReportPage()
        _page.Width = _pageW
        _page.Height = _pageH
        _pages.Add(_page)
        _y = _my

        Dim org As String = AppSettings.GetValue("app_name", "POS Cafe") & " " & AppSettings.GetValue("cafe_name", "Cafe Sederhana")
        AddText(org, _mx, _y, _contentW, 14.0F, FontStyle.Bold, ReportAlign.Center, Color.Black)
        _y += LineH(14.0F, FontStyle.Bold) + 2.0F

        For Each ln As String In WrapText(AppSettings.GetValue("alamat", ""), _contentW, TextSize, FontStyle.Regular)
            AddText(ln, _mx, _y, _contentW, TextSize, FontStyle.Regular, ReportAlign.Center, Color.Black)
            _y += LineH(TextSize, FontStyle.Regular)
        Next
        Dim tel As String = AppSettings.GetValue("telepon", "")
        If tel <> "" Then
            AddText("Telp. " & tel, _mx, _y, _contentW, TextSize, FontStyle.Regular, ReportAlign.Center, Color.Black)
            _y += LineH(TextSize, FontStyle.Regular)
        End If

        _y += 4.0F
        AddLine(_mx, _y, _pageW - _mx, _y, 1.0F)
        _y += 8.0F

        AddText(_def.Title, _mx, _y, _contentW, 12.0F, FontStyle.Bold, ReportAlign.Center, Color.Black)
        _y += LineH(12.0F, FontStyle.Bold) + 2.0F
        If _def.Period <> "" Then
            AddText(_def.Period, _mx, _y, _contentW, 9.0F, FontStyle.Italic, ReportAlign.Center, Color.Black)
            _y += LineH(9.0F, FontStyle.Italic)
        End If
        _y += 8.0F

        AddTableHeader()
    End Sub

    Private Sub AddTableHeader()
        Dim h As Single = LineH(9.0F, FontStyle.Bold) + 8.0F
        AddRect(_mx, _y, _contentW, h, _brown, Color.Empty)
        Dim x As Single = _mx
        For i As Integer = 0 To _def.Columns.Count - 1
            AddText(_def.Columns(i).Header, x + 2.0F, _y + 4.0F, _colW(i) - 4.0F, 9.0F, FontStyle.Bold, ReportAlign.Center, Color.White)
            x += _colW(i)
        Next
        _y += h
    End Sub

    Private Sub AddRow(row As DataRow, index As Integer)
        Dim lh As Single = LineH(TextSize, FontStyle.Regular)
        Dim cells(_def.Columns.Count - 1) As List(Of String)
        Dim maxLines As Integer = 1
        For c As Integer = 0 To _def.Columns.Count - 1
            cells(c) = WrapText(CellText(row, _def.Columns(c), index), _colW(c) - 8.0F, TextSize, FontStyle.Regular)
            If cells(c).Count > maxLines Then maxLines = cells(c).Count
        Next
        Dim rowH As Single = maxLines * lh + 6.0F

        If _y + rowH > _bottomLimit Then NewPage()

        Dim x As Single = _mx
        For c As Integer = 0 To _def.Columns.Count - 1
            AddRect(x, _y, _colW(c), rowH, Color.Empty, _grid)
            For k As Integer = 0 To cells(c).Count - 1
                AddText(cells(c)(k), x + 4.0F, _y + 3.0F + k * lh, _colW(c) - 8.0F, TextSize, FontStyle.Regular, _def.Columns(c).Align, Color.Black)
            Next
            x += _colW(c)
        Next
        _y += rowH
    End Sub

    Private Sub AddFooters()
        Dim generated As String = "Dicetak pada " & DateTime.Now.ToString("d MMMM yyyy", _idn)
        For i As Integer = 0 To _pages.Count - 1
            _page = _pages(i)
            Dim fy As Single = _pageH - _my - 10.0F
            AddText(_def.Title, _mx, fy, _contentW, 8.0F, FontStyle.Italic, ReportAlign.Left, Color.Black)
            AddText("Halaman " & (i + 1).ToString() & " dari " & _pages.Count.ToString(), _mx, fy, _contentW, 8.0F, FontStyle.Regular, ReportAlign.Center, Color.Black)
            AddText(generated, _mx, fy, _contentW, 8.0F, FontStyle.Italic, ReportAlign.Right, Color.Black)
        Next
    End Sub

End Class
