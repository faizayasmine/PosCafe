Imports System.Data
Imports System.Windows.Forms

''' <summary>Pesanan yang sedang berjalan (COOKING / SERVED): update status, selesaikan meja, status meja, & detail.</summary>
Public Class PageDaftarPesanan
    Inherits OrderListPageBase

    Public Sub New()
        MyBase.New("Daftar Pesanan", "TRANSAKSI > Daftar Pesanan", Icons.DaftarPesanan)
    End Sub

    Protected Overrides ReadOnly Property StatusSql As String
        Get
            Return "('COOKING','SERVED')"
        End Get
    End Property

    Protected Overrides ReadOnly Property FilterWhereSql As String
        Get
            Return "o.status IN ('COOKING','SERVED') OR (o.order_type = 'DINE_IN' AND o.status = 'DONE' AND o.table_cleared = 0)"
        End Get
    End Property

    Protected Overrides Function GetToolbarButtons() As List(Of ToolbarButton)
        Dim list As New List(Of ToolbarButton)()
        list.Add(New ToolbarButton("status", "Ubah Status", True, 125, AddressOf UpdateStatus))
        list.Add(New ToolbarButton("finish", "Meja Selesai", False, 120, AddressOf FinishTableOrder))
        list.Add(New ToolbarButton("tables", "Status Meja", False, 115, AddressOf ShowTableStatus))
        list.Add(New ToolbarButton("detail", "Detail", False, 90, AddressOf ShowDetail))
        Return list
    End Function

    Private Sub UpdateStatus()
        Dim id As Integer = SelectedId()
        If id = 0 Then
            Toast.Info(Me, "Pilih pesanan terlebih dahulu")
            Return
        End If

        Dim current As String = Db.Scalar(Of String)("SELECT status FROM orders WHERE id = @id", Db.P("@id", id))
        If OrderStatusService.NextStatuses(current).Length = 0 Then
            Toast.Info(Me, "Pesanan ini sudah Selesai. Klik tombol 'Meja Selesai' untuk mengosongkan meja.")
            Return
        End If

        Using f As New FrmUpdateStatus(id)
            If f.ShowDialog(FindForm()) = DialogResult.OK Then
                Toast.Success(Me, f.ResultMessage)
                ReloadData(True)
            End If
        End Using
    End Sub

    Private Sub FinishTableOrder()
        Dim id As Integer = SelectedId()
        If id = 0 Then
            Toast.Info(Me, "Pilih pesanan terlebih dahulu")
            Return
        End If

        Dim dt As DataTable = Db.QueryTable(
            "SELECT o.order_number, o.order_type, o.status, COALESCE(m.nomor_meja, '-') AS meja " &
            "FROM orders o LEFT JOIN meja m ON m.id = o.meja_id WHERE o.id = @id", Db.P("@id", id))
        If dt.Rows.Count = 0 Then Return

        Dim r As DataRow = dt.Rows(0)
        Dim orderNo As String = r("order_number").ToString()
        Dim isDineIn As Boolean = (r("order_type").ToString() = "DINE_IN")
        Dim meja As String = r("meja").ToString()

        Dim msg As String = If(isDineIn AndAlso meja <> "-",
            "Selesaikan pesanan " & orderNo & " dan tandai " & meja & " kembali Tersedia?",
            "Tandai pesanan " & orderNo & " sebagai Selesai?")
        If Not UiHelper.Confirm(msg, "Meja Selesai") Then Return

        Try
            OrderStatusService.FinishOrderAndFreeTable(id)
            Toast.Success(Me, If(isDineIn AndAlso meja <> "-",
                "Pesanan selesai. " & meja & " kini kembali Tersedia.",
                "Pesanan " & orderNo & " berhasil diselesaikan."))
            ReloadData(True)
        Catch ex As Exception
            UiHelper.ShowError("Gagal menyelesaikan pesanan:" & vbCrLf & ex.Message)
        End Try
    End Sub

    Private Sub ShowTableStatus()
        Using f As New FrmPilihMeja(0, False)
            f.ShowDialog(FindForm())
            If f.TableUpdated Then ReloadData(True)
        End Using
    End Sub

End Class
