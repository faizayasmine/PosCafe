Imports System.Data
Imports System.Drawing
Imports System.Windows.Forms

Public Class FrmUpdateStatus
    Inherits FrmDialogBase

    Public Property ResultMessage As String = "Status pesanan berhasil diperbarui"

    Private ReadOnly _orderId As Integer
    Private ReadOnly _meja As String = "-"
    Private ReadOnly _isDineIn As Boolean
    Private ReadOnly cmbStatus As New ComboBox()
    Private ReadOnly lblNote As New Label()

    Public Sub New(orderId As Integer)
        MyBase.New("Ubah Status Pesanan", 460, "Perbarui")
        _orderId = orderId

        Dim dt As DataTable = Db.QueryTable(
            "SELECT o.order_number, o.status, o.order_type, COALESCE(m.nomor_meja, '-') AS meja " &
            "FROM orders o LEFT JOIN meja m ON m.id = o.meja_id WHERE o.id = @id", Db.P("@id", orderId))
        Dim orderNo As String = "-"
        Dim current As String = ""
        If dt.Rows.Count > 0 Then
            orderNo = dt.Rows(0)("order_number").ToString()
            current = dt.Rows(0)("status").ToString()
            _isDineIn = (dt.Rows(0)("order_type").ToString() = "DINE_IN")
            _meja = dt.Rows(0)("meja").ToString()
        End If

        AddRow("No. Order", UiHelper.NewLabel(orderNo, 0, 0, 260, 28, Theme.UiFont(10, FontStyle.Bold), Theme.TextDark))
        AddRow("Meja", UiHelper.NewLabel(If(_isDineIn, _meja, "- (Bawa Pulang)"), 0, 0, 260, 28, Theme.UiFont(10, FontStyle.Bold), Theme.TextDark))
        Dim lblCur As Label = UiHelper.NewLabel(UiText.Display(current), 0, 0, 260, 28, Theme.UiFont(10, FontStyle.Bold), OrderStatusService.StatusColor(current))
        AddRow("Status Saat Ini", lblCur)

        cmbStatus.DropDownStyle = ComboBoxStyle.DropDownList
        For Each st As String In OrderStatusService.NextStatuses(current)
            cmbStatus.Items.Add(UiText.Entry(st))
        Next
        If cmbStatus.Items.Count > 0 Then cmbStatus.SelectedIndex = 0
        AddHandler cmbStatus.SelectedIndexChanged, Sub(s As Object, e As EventArgs) UpdateNote()
        AddRow("Status Baru", cmbStatus)

        lblNote.Font = Theme.UiFont(8.5F, FontStyle.Italic)
        lblNote.AutoSize = False
        lblNote.TextAlign = ContentAlignment.MiddleLeft
        AddRow("Keterangan", lblNote, 40)
        UpdateNote()
        FinishLayout()
    End Sub

    Private Sub UpdateNote()
        Dim st As String = UiText.CodeOf(cmbStatus)
        Select Case st
            Case "DONE"
                If _isDineIn AndAlso _meja <> "-" Then
                    lblNote.Text = "Meja (" & _meja & ") akan otomatis selesai dan kembali Tersedia."
                    lblNote.ForeColor = Theme.OkGreen
                Else
                    lblNote.Text = "Pesanan akan ditandai Selesai."
                    lblNote.ForeColor = Theme.OkGreen
                End If
            Case "CANCEL"
                If _isDineIn AndAlso _meja <> "-" Then
                    lblNote.Text = "Pesanan dibatalkan, stok dikembalikan, dan " & _meja & " kembali Tersedia."
                Else
                    lblNote.Text = "Pesanan dibatalkan dan stok menu akan dikembalikan."
                End If
                lblNote.ForeColor = Theme.ErrorRed
            Case "SERVED"
                If _isDineIn AndAlso _meja <> "-" Then
                    lblNote.Text = "Pesanan disajikan. " & _meja & " masih Terisi sampai status Selesai."
                Else
                    lblNote.Text = "Pesanan siap diserahkan ke pelanggan."
                End If
                lblNote.ForeColor = Theme.TextMuted
            Case Else
                lblNote.Text = ""
        End Select
    End Sub

    Protected Overrides Function OnSave() As Boolean
        If cmbStatus.SelectedItem Is Nothing Then
            Toast.Warning(Me, "Pesanan ini sudah tidak dapat diubah statusnya.")
            Return False
        End If
        Dim st As String = UiText.CodeOf(cmbStatus)
        If st = "CANCEL" AndAlso Not UiHelper.Confirm(
            If(_isDineIn AndAlso _meja <> "-",
               "Batalkan pesanan ini? Stok menu akan dikembalikan dan " & _meja & " akan dikosongkan.",
               "Batalkan pesanan ini? Stok menu akan dikembalikan."), "Batalkan Pesanan") Then Return False

        Try
            OrderStatusService.UpdateStatus(_orderId, st)
            If st = "DONE" AndAlso _isDineIn AndAlso _meja <> "-" Then
                ResultMessage = "Pesanan selesai. " & _meja & " kini kembali Tersedia."
            ElseIf st = "CANCEL" AndAlso _isDineIn AndAlso _meja <> "-" Then
                ResultMessage = "Pesanan dibatalkan. " & _meja & " kini kembali Tersedia."
            Else
                ResultMessage = "Status pesanan berhasil diperbarui."
            End If
        Catch ex As InvalidOperationException
            Toast.Warning(Me, ex.Message)
            Return False
        End Try
        Return True
    End Function

End Class
