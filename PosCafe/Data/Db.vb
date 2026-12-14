Imports System.Data
Imports System.Globalization
Imports MySqlConnector

''' <summary>Helper akses database MySQL. Semua query WAJIB pakai parameter (Db.P) agar aman dari SQL injection.</summary>
Public Module Db

    ''' <summary>Membuat parameter. Nilai Nothing otomatis menjadi NULL.</summary>
    Public Function P(name As String, value As Object) As MySqlParameter
        Return New MySqlParameter(name, If(value, DBNull.Value))
    End Function

    Public Function GetConnection() As MySqlConnection
        Return New MySqlConnection(AppConfig.ConnectionString())
    End Function

    ''' <summary>Mengembalikan Nothing bila koneksi berhasil, atau pesan error bila gagal.</summary>
    Public Function TestConnection() As String
        Try
            Using cn As MySqlConnection = GetConnection()
                cn.Open()
            End Using
            Return Nothing
        Catch ex As Exception
            Return ex.Message
        End Try
    End Function

    ''' <summary>SELECT -> DataTable.</summary>
    Public Function QueryTable(sql As String, ParamArray params() As MySqlParameter) As DataTable
        Dim dt As New DataTable()
        Using cn As MySqlConnection = GetConnection()
            Using cmd As New MySqlCommand(sql, cn)
                If params IsNot Nothing AndAlso params.Length > 0 Then cmd.Parameters.AddRange(params)
                cn.Open()
                Using rdr As MySqlDataReader = cmd.ExecuteReader()
                    dt.Load(rdr)
                End Using
            End Using
        End Using
        Return dt
    End Function

    ''' <summary>INSERT / UPDATE / DELETE -> jumlah baris terpengaruh.</summary>
    Public Function Execute(sql As String, ParamArray params() As MySqlParameter) As Integer
        Using cn As MySqlConnection = GetConnection()
            Using cmd As New MySqlCommand(sql, cn)
                If params IsNot Nothing AndAlso params.Length > 0 Then cmd.Parameters.AddRange(params)
                cn.Open()
                Return cmd.ExecuteNonQuery()
            End Using
        End Using
    End Function

    ''' <summary>Query satu nilai (COUNT, SUM, dll). NULL -> nilai default tipe T.</summary>
    Public Function Scalar(Of T)(sql As String, ParamArray params() As MySqlParameter) As T
        Using cn As MySqlConnection = GetConnection()
            Using cmd As New MySqlCommand(sql, cn)
                If params IsNot Nothing AndAlso params.Length > 0 Then cmd.Parameters.AddRange(params)
                cn.Open()
                Dim o As Object = cmd.ExecuteScalar()
                If o Is Nothing OrElse o Is DBNull.Value Then Return Nothing
                Return CType(Convert.ChangeType(o, GetType(T), CultureInfo.InvariantCulture), T)
            End Using
        End Using
    End Function

End Module
