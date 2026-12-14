Imports System.Windows.Forms

''' <summary>Riwayat semua pesanan: detail, preview/cetak struk, dan hapus (soft delete).</summary>
Public Class PageHistory
    Inherits OrderListPageBase

    Public Sub New()
        MyBase.New("Daftar Riwayat Pesanan", "TRANSAKSI > Daftar Riwayat Pesanan", Icons.History)
    End Sub

    Protected Overrides ReadOnly Property StatusSql As String
        Get
            Return ""
        End Get
    End Property

    Protected Overrides Function GetToolbarButtons() As List(Of ToolbarButton)
        Dim list As New List(Of ToolbarButton)()
        list.Add(New ToolbarButton("detail", "Detail", False, 100, AddressOf ShowDetail))
        list.Add(New ToolbarButton("preview", "Pratinjau", True, 100, AddressOf PreviewReceipt))
        list.Add(New ToolbarButton("delete", "Hapus", False, 100, AddressOf DoDelete))
        Return list
    End Function

    Private Sub PreviewReceipt()
        Dim id As Integer = SelectedId()
        If id = 0 Then
            Toast.Info(Me, "Pilih pesanan terlebih dahulu")
            Return
        End If
        ReceiptPrinter.Preview(id, FindForm())
    End Sub

    Protected Overrides Function CanDelete(id As Integer) As String
        Dim dt As System.Data.DataTable = Db.QueryTable("SELECT status, order_type, table_cleared FROM orders WHERE id = @id", Db.P("@id", id))
        If dt.Rows.Count = 0 Then Return Nothing
        Dim st As String = dt.Rows(0)("status").ToString()
        Dim isDineIn As Boolean = (dt.Rows(0)("order_type").ToString() = "DINE_IN")
        Dim cleared As Integer = Convert.ToInt32(dt.Rows(0)("table_cleared"))
        If st = "COOKING" OrElse st = "SERVED" Then
            Return "Pesanan masih berjalan (" & UiText.Display(st) & ")." & vbCrLf & "Selesaikan atau batalkan terlebih dahulu di menu Daftar Pesanan."
        End If
        If isDineIn AndAlso st = "DONE" AndAlso cleared = 0 Then
            Return "Meja untuk pesanan ini masih berstatus Terisi." & vbCrLf & "Klik 'Meja Selesai' terlebih dahulu di menu Daftar Pesanan."
        End If
        Return Nothing
    End Function

End Class
