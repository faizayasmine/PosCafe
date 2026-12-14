Imports System.Drawing
Imports System.Drawing.Drawing2D
Imports System.IO
Imports System.Text

''' <summary>
''' Penyimpanan gambar menu. Di database hanya disimpan path relatif (mis. "menu/espresso_2026....jpg"),
''' file aslinya ada di folder ImagesPath (appsettings.json) - default: folder "images" di samping .exe.
''' </summary>
Public Module ImageStore

    Private ReadOnly _cache As New Dictionary(Of String, Image)()

    Public Function FullPath(relative As String) As String
        Return Path.Combine(AppConfig.ImagesPath, relative.Replace("/"c, Path.DirectorySeparatorChar))
    End Function

    ''' <summary>Baca gambar dari file tanpa mengunci file tersebut.</summary>
    Public Function LoadFile(fullFilePath As String) As Image
        Try
            If String.IsNullOrWhiteSpace(fullFilePath) OrElse Not File.Exists(fullFilePath) Then Return Nothing
            Using ms As New MemoryStream(File.ReadAllBytes(fullFilePath))
                Using img As Image = Image.FromStream(ms)
                    Return New Bitmap(img)
                End Using
            End Using
        Catch
            Return Nothing
        End Try
    End Function

    Public Function LoadImage(relative As String) As Image
        If String.IsNullOrWhiteSpace(relative) Then Return Nothing
        Return LoadFile(FullPath(relative))
    End Function

    ''' <summary>Salin gambar pilihan user ke folder gambar aplikasi, kembalikan path relatif untuk disimpan di DB.</summary>
    Public Function SaveImage(sourceFile As String, baseName As String) As String
        Dim ext As String = Path.GetExtension(sourceFile).ToLowerInvariant()
        Dim fileName As String = Slugify(baseName) & "_" & DateTime.Now.ToString("yyyyMMddHHmmss") & ext
        Dim dir As String = Path.Combine(AppConfig.ImagesPath, "menu")
        Directory.CreateDirectory(dir)
        File.Copy(sourceFile, Path.Combine(dir, fileName), True)
        Return "menu/" & fileName
    End Function

    Private Function Slugify(s As String) As String
        Dim sb As New StringBuilder()
        For Each ch As Char In s.ToLowerInvariant()
            If Char.IsLetterOrDigit(ch) AndAlso AscW(ch) < 128 Then
                sb.Append(ch)
            Else
                sb.Append("-"c)
            End If
        Next
        Dim r As String = sb.ToString().Trim("-"c)
        If r = "" Then r = "menu"
        Return r
    End Function

    ''' <summary>Thumbnail (di-cache). Bila gambar tidak ada, dipakai placeholder.</summary>
    Public Function Thumbnail(relative As String, w As Integer, h As Integer) As Image
        Dim key As String = relative & "|" & w.ToString() & "x" & h.ToString()
        Dim cached As Image = Nothing
        If _cache.TryGetValue(key, cached) Then Return cached

        Dim src As Image = LoadImage(relative)
        Dim result As Image
        If src Is Nothing Then
            result = Placeholder(w, h)
        Else
            result = FitImage(src, w, h)
            src.Dispose()
        End If
        _cache(key) = result
        Return result
    End Function

    ''' <summary>Skala "cover": memenuhi area w x h, kelebihan dipotong di tengah.</summary>
    Public Function FitImage(src As Image, w As Integer, h As Integer) As Image
        Dim bmp As New Bitmap(w, h)
        Using g As Graphics = Graphics.FromImage(bmp)
            g.Clear(Color.White)
            g.InterpolationMode = InterpolationMode.HighQualityBicubic
            Dim scale As Double = Math.Max(w / CDbl(src.Width), h / CDbl(src.Height))
            Dim nw As Integer = CInt(src.Width * scale)
            Dim nh As Integer = CInt(src.Height * scale)
            g.DrawImage(src, (w - nw) \ 2, (h - nh) \ 2, nw, nh)
        End Using
        Return bmp
    End Function

    Public Function Placeholder(w As Integer, h As Integer) As Image
        Dim bmp As New Bitmap(w, h)
        Using g As Graphics = Graphics.FromImage(bmp)
            g.Clear(Theme.PlaceholderBg)
            Using f As New Font("Segoe UI Symbol", CSng(Math.Max(8, h \ 4)), FontStyle.Regular, GraphicsUnit.Point)
                Using br As New SolidBrush(Theme.GoldLight)
                    Using sf As New StringFormat()
                        sf.Alignment = StringAlignment.Center
                        sf.LineAlignment = StringAlignment.Center
                        g.DrawString(Icons.Menu, f, br, New RectangleF(0, 0, w, h), sf)
                    End Using
                End Using
            End Using
        End Using
        Return bmp
    End Function

End Module
