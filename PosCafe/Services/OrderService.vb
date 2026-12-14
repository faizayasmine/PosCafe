Imports MySqlConnector

Public Class CartItem
    Public Property MenuId As Integer
    Public Property Name As String = ""
    Public Property Category As String = ""
    Public Property Price As Decimal
    Public Property Qty As Integer = 1
    Public Property Note As String = ""

    Public ReadOnly Property LineTotal As Decimal
        Get
            Return Price * Qty
        End Get
    End Property
End Class

Public Class TaxOption
    Public Property Id As Integer
    Public Property Name As String = ""
    Public Property Rate As Decimal
    Public Overrides Function ToString() As String
        Return Name
    End Function
End Class

Public Class DiscountOption
    Public Property Id As Integer
    Public Property Name As String = ""
    Public Property Type As String = "PERCENT"
    Public Property Value As Decimal
    Public Overrides Function ToString() As String
        Return Name
    End Function
End Class

Public Class OrderTotals
    Public Property Subtotal As Decimal
    Public Property TaxAmount As Decimal
    Public Property DiscountAmount As Decimal

    Public ReadOnly Property Total As Decimal
        Get
            Return Subtotal + TaxAmount - DiscountAmount
        End Get
    End Property
End Class

Public Class NewOrder
    Public Property CustomerName As String = ""
    Public Property OrderType As String = "DINE_IN"
    Public Property MejaId As Integer
    Public Property TaxId As Integer
    Public Property DiscountId As Integer
    Public Property Items As New List(Of CartItem)()
    Public Property Totals As New OrderTotals()
    Public Property PayMethod As String = "CASH"
    Public Property Paid As Decimal
End Class

''' <summary>Hitung total & simpan pesanan + pembayaran dalam satu transaksi database.</summary>
Public Module OrderService

    ''' <summary>Rumus (sama dengan referensi): pajak = % dari subtotal; diskon = % dari subtotal atau nominal tetap;
    ''' total = subtotal + pajak - diskon.</summary>
    Public Function Calculate(items As IEnumerable(Of CartItem), tax As TaxOption, disc As DiscountOption) As OrderTotals
        Dim t As New OrderTotals()
        Dim subtotal As Decimal = 0D
        For Each it As CartItem In items
            subtotal += it.LineTotal
        Next
        t.Subtotal = subtotal

        If tax IsNot Nothing AndAlso tax.Id <> 0 Then
            t.TaxAmount = Math.Round(subtotal * tax.Rate / 100D, 0, MidpointRounding.AwayFromZero)
        End If

        If disc IsNot Nothing AndAlso disc.Id <> 0 Then
            If disc.Type = "PERCENT" Then
                t.DiscountAmount = Math.Round(subtotal * disc.Value / 100D, 0, MidpointRounding.AwayFromZero)
            Else
                t.DiscountAmount = Math.Min(disc.Value, subtotal)
            End If
        End If
        Return t
    End Function

    ''' <summary>Nomor order berikutnya (format ORD-yyyyMMdd-NNN), hanya untuk ditampilkan.</summary>
    Public Function PeekOrderNumber() As String
        Using cn As MySqlConnection = Db.GetConnection()
            cn.Open()
            Return NextOrderNumber(cn, Nothing)
        End Using
    End Function

    Private Function NextOrderNumber(cn As MySqlConnection, tx As MySqlTransaction) As String
        Dim prefix As String = "ORD-" & DateTime.Now.ToString("yyyyMMdd") & "-"
        Using cmd As New MySqlCommand(
            "SELECT COALESCE(MAX(CAST(SUBSTRING(order_number, @len) AS UNSIGNED)), 0) + 1 FROM orders WHERE order_number LIKE @p", cn, tx)
            cmd.Parameters.AddWithValue("@len", prefix.Length + 1)
            cmd.Parameters.AddWithValue("@p", prefix & "%")
            Dim n As Integer = Convert.ToInt32(cmd.ExecuteScalar())
            Return prefix & n.ToString("000")
        End Using
    End Function

    Private Function Exec(cn As MySqlConnection, tx As MySqlTransaction, sql As String, ParamArray params() As MySqlParameter) As Integer
        Using cmd As New MySqlCommand(sql, cn, tx)
            cmd.Parameters.AddRange(params)
            Return cmd.ExecuteNonQuery()
        End Using
    End Function

    ''' <summary>Simpan order (status COOKING) + item + pembayaran + tandai meja OCCUPIED. Mengembalikan nomor order.
    ''' InvalidOperationException = kesalahan bisnis (pesan siap ditampilkan ke user).</summary>
    Public Function SaveOrder(o As NewOrder) As String
        If o.Items.Count = 0 Then Throw New InvalidOperationException("Keranjang masih kosong.")
        If o.OrderType = "DINE_IN" AndAlso o.MejaId <= 0 Then Throw New InvalidOperationException("Pilih meja untuk pesanan makan di tempat.")
        If o.Paid < o.Totals.Total Then Throw New InvalidOperationException("Uang pembayaran kurang.")
        If AppSession.CurrentUser Is Nothing Then Throw New InvalidOperationException("Sesi login berakhir. Silakan masuk kembali.")

        Using cn As MySqlConnection = Db.GetConnection()
            cn.Open()
            Using tx As MySqlTransaction = cn.BeginTransaction()
                Try
                    Dim orderNo As String = NextOrderNumber(cn, tx)
                    Dim seq As String = orderNo.Substring(orderNo.LastIndexOf("-"c) + 1)
                    Dim cust As String = o.CustomerName.Trim()
                    If cust = "" Then cust = "Pelanggan " & Integer.Parse(seq).ToString()

                    Dim mejaVal As Object = Nothing
                    If o.OrderType = "DINE_IN" AndAlso o.MejaId > 0 Then mejaVal = o.MejaId
                    Dim tableCleared As Integer = If(mejaVal IsNot Nothing, 0, 1)
                    Dim taxVal As Object = Nothing
                    If o.TaxId > 0 Then taxVal = o.TaxId
                    Dim discVal As Object = Nothing
                    If o.DiscountId > 0 Then discVal = o.DiscountId

                    ' Validasi & kunci meja sebelum membuat order dine-in
                    If mejaVal IsNot Nothing Then
                        Using chkMeja As New MySqlCommand("SELECT COUNT(*) FROM meja WHERE id = @m AND is_active = 1 FOR UPDATE", cn, tx)
                            chkMeja.Parameters.AddWithValue("@m", o.MejaId)
                            If Convert.ToInt64(chkMeja.ExecuteScalar()) = 0 Then
                                Throw New InvalidOperationException("Meja tidak ditemukan atau sudah tidak aktif.")
                            End If
                        End Using
                        Using chkOcc As New MySqlCommand(
                            "SELECT COUNT(*) FROM orders WHERE meja_id = @m AND order_type = 'DINE_IN' " &
                            "AND status <> 'CANCEL' AND table_cleared = 0 AND is_active = 1 FOR UPDATE", cn, tx)
                            chkOcc.Parameters.AddWithValue("@m", o.MejaId)
                            If Convert.ToInt64(chkOcc.ExecuteScalar()) > 0 Then
                                Throw New InvalidOperationException("Meja tersebut sudah terisi. Pilih meja lain.")
                            End If
                        End Using
                    End If

                    Dim orderId As Long
                    Using cmd As New MySqlCommand(
                        "INSERT INTO orders (order_number, order_date, order_type, meja_id, customer_name, user_id, status, " &
                        "tax_id, discount_id, subtotal, tax_amount, discount_amount, total, table_cleared) " &
                        "VALUES (@no, NOW(), @type, @meja, @cust, @user, 'COOKING', @tax, @disc, @sub, @taxamt, @discamt, @total, @cleared)", cn, tx)
                        cmd.Parameters.AddRange(New MySqlParameter() {
                            Db.P("@no", orderNo), Db.P("@type", o.OrderType), Db.P("@meja", mejaVal), Db.P("@cust", cust),
                            Db.P("@user", AppSession.CurrentUser.Id), Db.P("@tax", taxVal), Db.P("@disc", discVal),
                            Db.P("@sub", o.Totals.Subtotal), Db.P("@taxamt", o.Totals.TaxAmount),
                            Db.P("@discamt", o.Totals.DiscountAmount), Db.P("@total", o.Totals.Total),
                            Db.P("@cleared", tableCleared)})
                        cmd.ExecuteNonQuery()
                        orderId = cmd.LastInsertedId
                    End Using

                    For Each it As CartItem In o.Items
                        Dim updated As Integer = Exec(cn, tx,
                            "UPDATE menus SET stok = stok - @q WHERE id = @m AND stok >= @q",
                            Db.P("@q", it.Qty), Db.P("@m", it.MenuId))
                        If updated = 0 Then Throw New InvalidOperationException("Stok menu """ & it.Name & """ tidak mencukupi.")

                        Dim note As Object = Nothing
                        If it.Note IsNot Nothing AndAlso it.Note.Trim() <> "" Then note = it.Note.Trim()
                        Exec(cn, tx,
                             "INSERT INTO order_items (order_id, menu_id, qty, harga, subtotal, note) VALUES (@o, @m, @q, @h, @s, @n)",
                             Db.P("@o", orderId), Db.P("@m", it.MenuId), Db.P("@q", it.Qty),
                             Db.P("@h", it.Price), Db.P("@s", it.LineTotal), Db.P("@n", note))
                    Next

                    Exec(cn, tx,
                         "INSERT INTO payments (order_id, method, total, bayar, kembalian) VALUES (@o, @m, @t, @b, @k)",
                         Db.P("@o", orderId), Db.P("@m", o.PayMethod), Db.P("@t", o.Totals.Total),
                         Db.P("@b", o.Paid), Db.P("@k", o.Paid - o.Totals.Total))

                    tx.Commit()
                    AuditLog.Catat("ORDER_BARU", "No. " & orderNo & ", total " & UiHelper.Rupiah(o.Totals.Total) & ", " & o.PayMethod & ", " & o.OrderType)
                    Return orderNo
                Catch
                    Try
                        tx.Rollback()
                    Catch
                    End Try
                    Throw
                End Try
            End Using
        End Using
    End Function

End Module
