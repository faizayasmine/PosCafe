Imports System.IO
Imports System.Text.Json
Imports MySqlConnector

''' <summary>Membaca pengaturan dari appsettings.json (di folder yang sama dengan .exe).</summary>
Public Module AppConfig

    Public Property DbServer As String = "localhost"
    Public Property DbPort As UInteger = 3306UI
    Public Property DbName As String = "db_pos_cafe"
    Public Property DbUser As String = "root"
    Public Property DbPassword As String = ""

    ''' <summary>"permonitor" (default, tajam di semua skala) atau "unaware" (Windows yang menskala; sedikit buram tapi tata letak persis seperti desain).</summary>
    Public Property DpiMode As String = "permonitor"

    ''' <summary>Folder penyimpanan gambar menu. Default: folder "images" di samping .exe.
    ''' Bisa diubah lewat appsettings.json: "ImagesPath": "D:\\PosCafe\\images"</summary>
    Public Property ImagesPath As String = Path.Combine(AppContext.BaseDirectory, "images")

    Public ReadOnly Property ConfigPath As String
        Get
            Return Path.Combine(AppContext.BaseDirectory, "appsettings.json")
        End Get
    End Property

    Public Sub Load()
        Try
            If Not File.Exists(ConfigPath) Then Return
            Using doc As JsonDocument = JsonDocument.Parse(File.ReadAllText(ConfigPath))
                Dim ip As JsonElement
                If doc.RootElement.TryGetProperty("ImagesPath", ip) AndAlso ip.ValueKind = JsonValueKind.String Then
                    Dim s As String = ip.GetString()
                    If Not String.IsNullOrWhiteSpace(s) Then ImagesPath = s
                End If

                Dim dm As JsonElement
                If doc.RootElement.TryGetProperty("DpiMode", dm) AndAlso dm.ValueKind = JsonValueKind.String Then
                    DpiMode = dm.GetString().Trim().ToLowerInvariant()
                End If

                Dim sec As JsonElement
                If Not doc.RootElement.TryGetProperty("Database", sec) Then Return
                DbServer = ReadString(sec, "Server", DbServer)
                DbName = ReadString(sec, "Name", DbName)
                DbUser = ReadString(sec, "User", DbUser)
                DbPassword = ReadString(sec, "Password", DbPassword)
                Dim p As JsonElement
                If sec.TryGetProperty("Port", p) AndAlso p.ValueKind = JsonValueKind.Number Then
                    DbPort = p.GetUInt32()
                End If
            End Using
        Catch
            ' Jika file rusak, pakai nilai default
        End Try
    End Sub

    Private Function ReadString(el As JsonElement, name As String, def As String) As String
        Dim v As JsonElement
        If el.TryGetProperty(name, v) AndAlso v.ValueKind = JsonValueKind.String Then
            Dim s As String = v.GetString()
            If s IsNot Nothing Then Return s
        End If
        Return def
    End Function

    Public Function ConnectionString() As String
        Dim b As New MySqlConnectionStringBuilder()
        b.Server = DbServer
        b.Port = DbPort
        b.Database = DbName
        b.UserID = DbUser
        b.Password = DbPassword
        b.CharacterSet = "utf8mb4"
        b.ConnectionTimeout = 5UI
        b.ConvertZeroDateTime = True
        b.SslMode = MySqlSslMode.None
        Return b.ConnectionString
    End Function

End Module
