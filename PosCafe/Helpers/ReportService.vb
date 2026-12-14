Imports System.Diagnostics
Imports System.Drawing
Imports System.Drawing.Printing
Imports System.IO
Imports System.Windows.Forms

''' <summary>Pratinjau/cetak (GDI+) dan simpan PDF untuk laporan.</summary>
Public Module ReportService

    Private ReadOnly TextFormat As StringFormat = StringFormat.GenericTypographic

    ''' <summary>Gambar satu halaman laporan ke Graphics (satuan point).</summary>
    Public Sub DrawPage(g As Graphics, page As ReportPage)
        g.PageUnit = GraphicsUnit.Point
        g.SmoothingMode = Drawing2D.SmoothingMode.AntiAlias
        Dim fonts As New Dictionary(Of String, Font)()
        Try
            For Each it As ReportItem In page.Items
                Select Case it.Kind
                    Case ReportItemKind.Rect
                        If Not it.FillColor.IsEmpty Then
                            Using br As New SolidBrush(it.FillColor)
                                g.FillRectangle(br, it.X, it.Y, it.W, it.H)
                            End Using
                        End If
                        If Not it.LineColor.IsEmpty Then
                            Using pen As New Pen(it.LineColor, it.LineWidth)
                                g.DrawRectangle(pen, it.X, it.Y, it.W, it.H)
                            End Using
                        End If
                    Case ReportItemKind.Line
                        Using pen As New Pen(it.LineColor, it.LineWidth)
                            g.DrawLine(pen, it.X, it.Y, it.X + it.W, it.Y + it.H)
                        End Using
                    Case ReportItemKind.Text
                        Dim style As FontStyle = FontStyle.Regular
                        If it.Bold Then style = style Or FontStyle.Bold
                        If it.Italic Then style = style Or FontStyle.Italic
                        Dim key As String = it.Size.ToString(Globalization.CultureInfo.InvariantCulture) & "|" & CInt(style).ToString()
                        Dim f As Font = Nothing
                        If Not fonts.TryGetValue(key, f) Then
                            f = New Font("Arial", it.Size, style, GraphicsUnit.Point)
                            fonts(key) = f
                        End If
                        Using br As New SolidBrush(it.TextColor)
                            g.DrawString(it.Text, f, br, it.X, it.Y, TextFormat)
                        End Using
                End Select
            Next
        Finally
            For Each f As Font In fonts.Values
                f.Dispose()
            Next
        End Try
    End Sub

    Public Sub Preview(def As ReportDefinition, owner As IWin32Window)
        Try
            Dim pages As List(Of ReportPage) = ReportLayouter.Build(def)
            Using doc As New PrintDocument()
                doc.DocumentName = def.Title
                doc.DefaultPageSettings.PaperSize = New PaperSize("A4", 827, 1169)
                doc.DefaultPageSettings.Landscape = def.Landscape
                doc.DefaultPageSettings.Margins = New Margins(0, 0, 0, 0)

                Dim idx As Integer = 0
                AddHandler doc.BeginPrint, Sub(s As Object, e As PrintEventArgs) idx = 0
                AddHandler doc.PrintPage,
                    Sub(s As Object, e As PrintPageEventArgs)
                        DrawPage(e.Graphics, pages(idx))
                        idx += 1
                        e.HasMorePages = (idx < pages.Count)
                    End Sub

                Using dlg As New PrintPreviewDialog()
                    dlg.Document = doc
                    dlg.Text = "Pratinjau - " & def.Title
                    dlg.UseAntiAlias = True
                    dlg.Width = 1100
                    dlg.Height = 800
                    dlg.StartPosition = FormStartPosition.CenterParent
                    dlg.ShowDialog(owner)
                End Using
            End Using
        Catch ex As Exception
            UiHelper.ShowError("Tidak dapat membuka pratinjau." & vbCrLf &
                               "Pastikan ada printer terpasang (mis. Microsoft Print to PDF)." & vbCrLf & vbCrLf & ex.Message)
        End Try
    End Sub

    Public Sub SavePdf(def As ReportDefinition, owner As IWin32Window)
        Using dlg As New SaveFileDialog()
            dlg.Title = "Simpan Laporan PDF"
            dlg.Filter = "PDF (*.pdf)|*.pdf"
            dlg.FileName = def.FileBaseName & " " & DateTime.Now.ToString("yyyyMMdd") & ".pdf"
            dlg.InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments)
            dlg.OverwritePrompt = True
            If dlg.ShowDialog(owner) <> DialogResult.OK Then Return

            Try
                PdfWriter.Save(ReportLayouter.Build(def), dlg.FileName)
            Catch ex As Exception
                UiHelper.ShowError("Gagal menyimpan PDF (tutup dulu bila file sedang terbuka):" & vbCrLf & ex.Message)
                Return
            End Try

            Toast.Success(TryCast(owner, Control), "Laporan berhasil disimpan")
            Try
                Process.Start(New ProcessStartInfo(dlg.FileName) With {.UseShellExecute = True})
            Catch
            End Try
        End Using
    End Sub

End Module
