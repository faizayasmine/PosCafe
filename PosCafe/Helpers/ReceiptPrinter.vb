Imports System.Data
Imports System.Drawing
Imports System.Drawing.Printing
Imports System.Globalization
Imports System.Windows.Forms

Public Class ReceiptLine
    Public Property Text As String
    Public Property Bold As Boolean
    Public Sub New(text As String, Optional bold As Boolean = False)
        Me.Text = text
        Me.Bold = bold
    End Sub
End Class

''' <summary>Struk pesanan (lebar kertas 80 mm). Pratinjau memakai PrintPreviewDialog; dari sana bisa langsung dicetak.</summary>
Public Module ReceiptPrinter

    Private Const W As Integer = Aturan.LebarStrukKarakter
    Private ReadOnly Inv As CultureInfo = CultureInfo.InvariantCulture

    Public Sub Preview(orderId As Integer, owner As IWin32Window)
        Try
            Dim lines As List(Of ReceiptLine) = BuildLines(orderId)
            If lines Is Nothing Then
                UiHelper.ShowInfo("Data pesanan tidak ditemukan.")
                Return
            End If

            Using doc As New PrintDocument()
                doc.DocumentName = "Struk"
                doc.DefaultPageSettings.PaperSize = New PaperSize("Struk80", 315, lines.Count * 15 + 60)
                doc.DefaultPageSettings.Margins = New Margins(10, 10, 10, 10)

                AddHandler doc.PrintPage,
                    Sub(s As Object, e As PrintPageEventArgs)
                        Dim y As Single = 10
                        Using normal As New Font("Consolas", 8.5F, FontStyle.Regular, GraphicsUnit.Point)
                            Using bold As New Font("Consolas", 8.5F, FontStyle.Bold, GraphicsUnit.Point)
                                For Each ln As ReceiptLine In lines
                                    Dim f As Font = If(ln.Bold, bold, normal)
                                    e.Graphics.DrawString(ln.Text, f, Brushes.Black, 10.0F, y)
                                    y += f.GetHeight(e.Graphics)
                                Next
                            End Using
                        End Using
                        e.HasMorePages = False
                    End Sub

                Using dlg As New PrintPreviewDialog()
                    dlg.Document = doc
                    dlg.Text = "Pratinjau Struk"
                    dlg.UseAntiAlias = True
                    dlg.Width = 560
                    dlg.Height = 780
                    dlg.StartPosition = FormStartPosition.CenterParent
                    dlg.ShowDialog(owner)
                End Using
            End Using
        Catch ex As Exception
            UiHelper.ShowError("Tidak dapat membuka pratinjau struk." & vbCrLf &
                               "Pastikan ada printer terpasang (mis. Microsoft Print to PDF)." & vbCrLf & vbCrLf & ex.Message)
        End Try
    End Sub

    Private Function BuildLines(orderId As Integer) As List(Of ReceiptLine)
        Dim h As DataTable = Db.QueryTable(
            "SELECT o.order_number, o.order_date, o.order_type, COALESCE(m.nomor_meja, '-') AS meja, u.nama AS karyawan, " &
            "o.subtotal, o.tax_amount, o.discount_amount, o.total, p.method, p.bayar, p.kembalian " &
            "FROM orders o LEFT JOIN meja m ON m.id = o.meja_id JOIN users u ON u.id = o.user_id " &
            "LEFT JOIN payments p ON p.order_id = o.id WHERE o.id = @id", Db.P("@id", orderId))
        If h.Rows.Count = 0 Then Return Nothing
        Dim r As DataRow = h.Rows(0)

        Dim items As DataTable = Db.QueryTable(
            "SELECT mn.nama_menu, oi.qty, oi.harga, oi.subtotal FROM order_items oi " &
            "JOIN menus mn ON mn.id = oi.menu_id WHERE oi.order_id = @id ORDER BY oi.id", Db.P("@id", orderId))

        Dim lines As New List(Of ReceiptLine)()
        Dim dt As DateTime = Convert.ToDateTime(r("order_date"))

        lines.Add(New ReceiptLine(Center(AppSettings.GetValue("app_name", "POS Cafe")), True))
        For Each baris As String In Wrap(AppSettings.GetValue("alamat", ""), W)
            lines.Add(New ReceiptLine(Center(baris)))
        Next
        Dim tel As String = AppSettings.GetValue("telepon", "")
        If tel <> "" Then lines.Add(New ReceiptLine(Center("Telp. " & tel)))
        lines.Add(New ReceiptLine(Sep()))
        lines.Add(New ReceiptLine(LeftRight(dt.ToString("yyyy-MM-dd", Inv), r("karyawan").ToString())))
        lines.Add(New ReceiptLine(LeftRight(dt.ToString("HH:mm:ss", Inv), UiText.Display(r("order_type").ToString()))))
        lines.Add(New ReceiptLine(""))
        lines.Add(New ReceiptLine(LeftRight(r("order_number").ToString(), r("meja").ToString())))
        lines.Add(New ReceiptLine(Sep()))

        Dim totalQty As Integer = 0
        For Each it As DataRow In items.Rows
            Dim qty As Integer = Convert.ToInt32(it("qty"))
            totalQty += qty
            For Each baris As String In Wrap(it("nama_menu").ToString(), W)
                lines.Add(New ReceiptLine(baris))
            Next
            lines.Add(New ReceiptLine(LeftRight(qty.ToString() & " x " & Rp(it("harga")), Rp(it("subtotal")))))
        Next
        lines.Add(New ReceiptLine(Sep()))
        lines.Add(New ReceiptLine("Total Qty : " & totalQty.ToString()))
        lines.Add(New ReceiptLine(""))

        Dim method As String = If(IsDBNull(r("method")), "-", UiText.Display(r("method").ToString()))
        lines.Add(New ReceiptLine(LeftRight("Metode Pembayaran", method)))
        lines.Add(New ReceiptLine(""))
        lines.Add(New ReceiptLine(LeftRight("Subtotal", Rp(r("subtotal")))))
        lines.Add(New ReceiptLine(LeftRight("Pajak", Rp(r("tax_amount")))))
        lines.Add(New ReceiptLine(LeftRight("Diskon", Rp(r("discount_amount")))))
        lines.Add(New ReceiptLine(LeftRight("Total", Rp(r("total"))), True))
        If Not IsDBNull(r("bayar")) Then
            lines.Add(New ReceiptLine(LeftRight("Bayar", Rp(r("bayar")))))
            lines.Add(New ReceiptLine(LeftRight("Kembali", Rp(r("kembalian")))))
        End If
        lines.Add(New ReceiptLine(Sep()))

        For Each key As String In New String() {"footer_struk_1", "footer_struk_2", "footer_struk_3"}
            Dim t As String = AppSettings.GetValue(key, "")
            If t <> "" Then lines.Add(New ReceiptLine(Center(t)))
        Next
        Return lines
    End Function

    Private Function Rp(v As Object) As String
        Return "Rp. " & Convert.ToDecimal(v).ToString("N0", Inv)
    End Function

    Private Function Sep() As String
        Return New String("-"c, W)
    End Function

    Private Function Center(text As String) As String
        If text.Length >= W Then Return text
        Return New String(" "c, (W - text.Length) \ 2) & text
    End Function

    Private Function LeftRight(left As String, right As String) As String
        Dim room As Integer = W - right.Length - 1
        If room < 1 Then room = 1
        If left.Length > room Then left = left.Substring(0, room)
        Return left.PadRight(W - right.Length) & right
    End Function

    Private Function Wrap(text As String, width As Integer) As List(Of String)
        Dim result As New List(Of String)()
        Dim cur As String = ""
        For Each word As String In text.Split(New Char() {" "c}, StringSplitOptions.RemoveEmptyEntries)
            If cur = "" Then
                cur = word
            ElseIf cur.Length + 1 + word.Length <= width Then
                cur &= " " & word
            Else
                result.Add(cur)
                cur = word
            End If
        Next
        If cur <> "" Then result.Add(cur)
        Return result
    End Function

End Module
