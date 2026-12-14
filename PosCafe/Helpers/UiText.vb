Imports System.Windows.Forms

''' <summary>
''' Teks tampilan untuk kode yang disimpan di database (AVAILABLE, DINE_IN, CASH, dst.).
''' Nilai di database TIDAK berubah; hanya yang dilihat user yang diterjemahkan.
''' Kode yang tidak dikenal ditampilkan apa adanya.
''' </summary>
Public Module UiText

    Private ReadOnly _map As New Dictionary(Of String, String)(StringComparer.OrdinalIgnoreCase) From {
        {"AVAILABLE", "Tersedia"}, {"UNAVAILABLE", "Tidak Tersedia"}, {"OCCUPIED", "Terisi"},
        {"COOKING", "Diproses"}, {"SERVED", "Disajikan"}, {"DONE", "Selesai"}, {"CANCEL", "Dibatalkan"},
        {"DINE_IN", "Di Tempat"}, {"TAKE_AWAY", "Bawa Pulang"},
        {"DRINK", "Minuman"}, {"FOOD", "Makanan"}, {"HOT", "Panas"}, {"COLD", "Dingin"},
        {"PERCENT", "Persen"}, {"FIXED", "Nominal"},
        {"CASH", "Tunai"}, {"QRIS", "QRIS"}, {"DEBIT", "Debit"}, {"TRANSFER", "Transfer"}
    }

    ' Hanya kolom ini yang diterjemahkan di tabel/ekspor/laporan, agar nama menu/pelanggan
    ' yang kebetulan sama dengan sebuah kode (mis. "Hot") tidak ikut berubah.
    Private ReadOnly _codeColumns As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase) From {
        "status", "order_type", "tipe", "type", "suhu", "method"
    }

    Public Function Display(code As String) As String
        If code Is Nothing Then Return ""
        Dim text As String = Nothing
        If _map.TryGetValue(code.Trim(), text) Then Return text
        Return code
    End Function

    Public Function IsCodeColumn(dataName As String) As Boolean
        Return dataName IsNot Nothing AndAlso _codeColumns.Contains(dataName)
    End Function

    ''' <summary>Terjemahkan nilai sel bila kolomnya kolom kode; selain itu kembalikan apa adanya.</summary>
    Public Function ColumnText(dataName As String, value As String) As String
        If IsCodeColumn(dataName) Then Return Display(value)
        Return value
    End Function

    ''' <summary>Item ComboBox: tampil terjemahan, nilai tetap kode database.</summary>
    Public Function Entry(code As String) As CodeItem
        Return New CodeItem(code, Display(code))
    End Function

    Public Sub SelectCode(cmb As ComboBox, code As String)
        For i As Integer = 0 To cmb.Items.Count - 1
            Dim it As CodeItem = TryCast(cmb.Items(i), CodeItem)
            If it IsNot Nothing AndAlso String.Equals(it.Code, code, StringComparison.OrdinalIgnoreCase) Then
                cmb.SelectedIndex = i
                Return
            End If
        Next
    End Sub

    ''' <summary>Kode database dari item terpilih ("" bila belum ada pilihan).</summary>
    Public Function CodeOf(cmb As ComboBox) As String
        Dim it As CodeItem = TryCast(cmb.SelectedItem, CodeItem)
        If it Is Nothing Then Return ""
        Return it.Code
    End Function

End Module
