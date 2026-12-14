''' <summary>Item ComboBox berpasangan (Value = id, Text = tampilan).</summary>
Public Class ComboItem

    Public ReadOnly Property Value As Integer
    Public ReadOnly Property Text As String

    Public Sub New(value As Integer, text As String)
        _Value = value
        _Text = text
    End Sub

    Public Overrides Function ToString() As String
        Return _Text
    End Function

End Class


''' <summary>Item ComboBox untuk kode database bertipe teks (Code = nilai di database, Text = tampilan untuk user).</summary>
Public Class CodeItem

    Public ReadOnly Property Code As String
    Public ReadOnly Property Text As String

    Public Sub New(code As String, text As String)
        _Code = code
        _Text = text
    End Sub

    Public Overrides Function ToString() As String
        Return _Text
    End Function

End Class
