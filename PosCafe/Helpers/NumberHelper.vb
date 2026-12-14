Imports System.Globalization

Public Module NumberHelper

    ''' <summary>Parse angka desimal; koma atau titik dianggap pemisah desimal (untuk persen, mis. 7,5).</summary>
    Public Function TryParseDecimal(text As String, ByRef result As Decimal) As Boolean
        Dim t As String = If(text, "").Trim().Replace(",", ".")
        Return Decimal.TryParse(t, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, result)
    End Function

    ''' <summary>Ambil hanya digit dari teks (untuk nominal rupiah, mis. "10.000" -> 10000).</summary>
    Public Function TryParseDigits(text As String, ByRef result As Decimal) As Boolean
        Dim digits As String = New String(If(text, "").Where(Function(ch) Char.IsDigit(ch)).ToArray())
        If digits = "" Then Return False
        Return Decimal.TryParse(digits, NumberStyles.None, CultureInfo.InvariantCulture, result)
    End Function

End Module
