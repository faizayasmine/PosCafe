Imports System.Data

''' <summary>Pengaturan identitas cafe dari tabel app_settings (nama, alamat, footer struk, dll).</summary>
Public Module AppSettings

    Private ReadOnly _values As New Dictionary(Of String, String)(StringComparer.OrdinalIgnoreCase)

    Public Sub Load()
        _values.Clear()
        Dim dt As DataTable = Db.QueryTable("SELECT setting_key, setting_value FROM app_settings")
        For Each r As DataRow In dt.Rows
            _values(r("setting_key").ToString()) = r("setting_value").ToString()
        Next
    End Sub

    Public Function GetValue(key As String, Optional def As String = "") As String
        Dim v As String = Nothing
        If _values.TryGetValue(key, v) Then Return v
        Return def
    End Function

End Module
