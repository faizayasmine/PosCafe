Imports System.Windows.Forms

Public Class FrmDateRange
    Inherits FrmDialogBase

    Private ReadOnly dtpFrom As New DateTimePicker()
    Private ReadOnly dtpTo As New DateTimePicker()

    Public Property FromDate As Date
    Public Property ToDate As Date

    Public Sub New(fromDate As Date, toDate As Date)
        MyBase.New("Pilih Rentang Tanggal", 420, "Terapkan")
        For Each dtp As DateTimePicker In New DateTimePicker() {dtpFrom, dtpTo}
            dtp.Format = DateTimePickerFormat.Custom
            dtp.CustomFormat = "dd/MM/yyyy"
        Next
        dtpFrom.Value = fromDate
        dtpTo.Value = toDate
        AddRow("Dari Tanggal", dtpFrom)
        AddRow("Sampai Tanggal", dtpTo)
        FinishLayout()
    End Sub

    Protected Overrides Function OnSave() As Boolean
        If dtpFrom.Value.Date > dtpTo.Value.Date Then
            Toast.Warning(Me, "Tanggal awal tidak boleh melebihi tanggal akhir.")
            Return False
        End If
        Me.FromDate = dtpFrom.Value.Date
        Me.ToDate = dtpTo.Value.Date
        Return True
    End Function

End Class
