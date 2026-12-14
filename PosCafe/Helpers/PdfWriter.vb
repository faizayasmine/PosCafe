Imports System.Drawing
Imports System.Globalization
Imports System.IO
Imports System.Text

''' <summary>Penulis PDF minimal (font standar Helvetica) dari daftar ReportPage. Tanpa library tambahan.</summary>
Public Module PdfWriter

    Private ReadOnly Inv As CultureInfo = CultureInfo.InvariantCulture

    Private Class Buf
        Public ReadOnly Ms As New MemoryStream()
        Public ReadOnly Offsets As New Dictionary(Of Integer, Long)()

        Public Sub Raw(s As String)
            Dim b As Byte() = Encoding.Latin1.GetBytes(s)
            Ms.Write(b, 0, b.Length)
        End Sub

        Public Sub BeginObj(n As Integer)
            Offsets(n) = Ms.Position
            Raw(n.ToString(Inv) & " 0 obj" & vbLf)
        End Sub

        Public Sub EndObj()
            Raw("endobj" & vbLf)
        End Sub
    End Class

    Public Sub Save(pages As List(Of ReportPage), path As String)
        Dim b As New Buf()
        Dim pageCount As Integer = pages.Count
        ' objek: 1 Catalog, 2 Pages, 3-5 font, lalu per halaman: (6 + 2i) Page, (7 + 2i) Content
        b.Raw("%PDF-1.4" & vbLf)

        b.BeginObj(1)
        b.Raw("<< /Type /Catalog /Pages 2 0 R >>" & vbLf)
        b.EndObj()

        Dim kids As New StringBuilder()
        For i As Integer = 0 To pageCount - 1
            kids.Append((6 + i * 2).ToString(Inv)).Append(" 0 R ")
        Next
        b.BeginObj(2)
        b.Raw("<< /Type /Pages /Kids [" & kids.ToString() & "] /Count " & pageCount.ToString(Inv) & " >>" & vbLf)
        b.EndObj()

        Dim fontNames As String() = New String() {"Helvetica", "Helvetica-Bold", "Helvetica-Oblique"}
        For i As Integer = 0 To 2
            b.BeginObj(3 + i)
            b.Raw("<< /Type /Font /Subtype /Type1 /BaseFont /" & fontNames(i) & " /Encoding /WinAnsiEncoding >>" & vbLf)
            b.EndObj()
        Next

        For i As Integer = 0 To pageCount - 1
            Dim page As ReportPage = pages(i)
            Dim content As String = PageContent(page)
            Dim contentBytes As Integer = Encoding.Latin1.GetByteCount(content)

            b.BeginObj(6 + i * 2)
            b.Raw("<< /Type /Page /Parent 2 0 R /MediaBox [0 0 " & N(page.Width) & " " & N(page.Height) & "] " &
                  "/Resources << /Font << /F1 3 0 R /F2 4 0 R /F3 5 0 R >> >> /Contents " & (7 + i * 2).ToString(Inv) & " 0 R >>" & vbLf)
            b.EndObj()

            b.BeginObj(7 + i * 2)
            b.Raw("<< /Length " & contentBytes.ToString(Inv) & " >>" & vbLf & "stream" & vbLf)
            b.Raw(content)
            b.Raw(vbLf & "endstream" & vbLf)
            b.EndObj()
        Next

        Dim objCount As Integer = 5 + pageCount * 2
        Dim xrefPos As Long = b.Ms.Position
        b.Raw("xref" & vbLf & "0 " & (objCount + 1).ToString(Inv) & vbLf)
        b.Raw("0000000000 65535 f " & vbLf)
        For id As Integer = 1 To objCount
            b.Raw(b.Offsets(id).ToString("0000000000", Inv) & " 00000 pageCount " & vbLf)
        Next
        b.Raw("trailer" & vbLf & "<< /Size " & (objCount + 1).ToString(Inv) & " /Root 1 0 R >>" & vbLf)
        b.Raw("startxref" & vbLf & xrefPos.ToString(Inv) & vbLf & "%%EOF" & vbLf)

        File.WriteAllBytes(path, b.Ms.ToArray())
    End Sub

    Private Function N(v As Single) As String
        Return v.ToString("0.###", Inv)
    End Function

    Private Function Rgb(c As Color) As String
        Return N(c.R / 255.0F) & " " & N(c.G / 255.0F) & " " & N(c.B / 255.0F)
    End Function

    Private Function Esc(text As String) As String
        Dim sb As New StringBuilder()
        For Each ch As Char In text
            If AscW(ch) > 255 Then
                sb.Append("?"c)
            ElseIf ch = "\"c OrElse ch = "("c OrElse ch = ")"c Then
                sb.Append("\"c).Append(ch)
            Else
                sb.Append(ch)
            End If
        Next
        Return sb.ToString()
    End Function

    Private Function PageContent(page As ReportPage) As String
        Dim sb As New StringBuilder()
        For Each it As ReportItem In page.Items
            Select Case it.Kind
                Case ReportItemKind.Rect
                    If Not it.FillColor.IsEmpty Then
                        sb.Append(Rgb(it.FillColor)).Append(" rg ")
                        sb.Append(N(it.X)).Append(" ").Append(N(page.Height - it.Y - it.H)).Append(" ")
                        sb.Append(N(it.W)).Append(" ").Append(N(it.H)).Append(" re f").Append(vbLf)
                    End If
                    If Not it.LineColor.IsEmpty Then
                        sb.Append(Rgb(it.LineColor)).Append(" RG ").Append(N(it.LineWidth)).Append(" w ")
                        sb.Append(N(it.X)).Append(" ").Append(N(page.Height - it.Y - it.H)).Append(" ")
                        sb.Append(N(it.W)).Append(" ").Append(N(it.H)).Append(" re S").Append(vbLf)
                    End If
                Case ReportItemKind.Line
                    sb.Append(Rgb(it.LineColor)).Append(" RG ").Append(N(it.LineWidth)).Append(" w ")
                    sb.Append(N(it.X)).Append(" ").Append(N(page.Height - it.Y)).Append(" m ")
                    sb.Append(N(it.X + it.W)).Append(" ").Append(N(page.Height - (it.Y + it.H))).Append(" l S").Append(vbLf)
                Case ReportItemKind.Text
                    Dim font As String = "/F1"
                    If it.Bold Then
                        font = "/F2"
                    ElseIf it.Italic Then
                        font = "/F3"
                    End If
                    Dim baseline As Single = page.Height - (it.Y + it.Size * 0.905F)
                    sb.Append("BT ").Append(font).Append(" ").Append(N(it.Size)).Append(" Tf ")
                    sb.Append(Rgb(it.TextColor)).Append(" rg ")
                    sb.Append(N(it.X)).Append(" ").Append(N(baseline)).Append(" Td (")
                    sb.Append(Esc(it.Text)).Append(") Tj ET").Append(vbLf)
            End Select
        Next
        Return sb.ToString()
    End Function

End Module
