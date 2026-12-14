''' <summary>Data user yang sedang login.</summary>
Public Class UserInfo
    Public Property Id As Integer
    Public Property Nama As String = ""
    Public Property Email As String = ""
    Public Property Username As String = ""
    Public Property Role As String = "KASIR"
End Class

Public Module AppSession

    Public Property CurrentUser As UserInfo

    Public ReadOnly Property IsLoggedIn As Boolean
        Get
            Return CurrentUser IsNot Nothing
        End Get
    End Property

    Public ReadOnly Property IsAdmin As Boolean
        Get
            Return CurrentUser IsNot Nothing AndAlso CurrentUser.Role = "ADMIN"
        End Get
    End Property

    Public Sub Clear()
        CurrentUser = Nothing
    End Sub

End Module
