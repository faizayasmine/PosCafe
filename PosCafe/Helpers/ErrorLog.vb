Imports System.IO
Imports System.Text

''' <summary>
''' Mencatat error tak terduga ke file teks logs\error-yyyyMMdd.log (di samping .exe).
''' Tidak pernah melempar error sendiri.
''' </summary>
Public Module ErrorLog

    Public ReadOnly Property Folder As String
        Get
            Return Path.Combine(AppContext.BaseDirectory, "logs")
        End Get
    End Property

    ''' <summary>Tulis error ke file log. Mengembalikan path file log (kosong bila gagal menulis).</summary>
    Public Function Tulis(ex As Exception, Optional konteks As String = "") As String
        Dim logPath As String = ""
        Try
            Directory.CreateDirectory(Folder)
            logPath = Path.Combine(Folder, "error-" & Date.Now.ToString("yyyyMMdd") & ".log")
            Dim sb As New StringBuilder()
            sb.AppendLine("[" & Date.Now.ToString("yyyy-MM-dd HH:mm:ss") & "] " & konteks)
            If AppSession.CurrentUser IsNot Nothing Then sb.AppendLine("User: " & AppSession.CurrentUser.Username)
            If ex IsNot Nothing Then sb.AppendLine(ex.ToString())
            sb.AppendLine(New String("-"c, 70))
            File.AppendAllText(logPath, sb.ToString(), Encoding.UTF8)
        Catch
            logPath = ""
        End Try
        Return logPath
    End Function

    ''' <summary>Hapus file log yang lebih lama dari sekian hari.</summary>
    Public Sub Bersihkan(hari As Integer)
        Try
            If Not Directory.Exists(Folder) Then Return
            For Each f As String In Directory.GetFiles(Folder, "error-*.log")
                If File.GetLastWriteTime(f) < Date.Now.AddDays(-hari) Then File.Delete(f)
            Next
        Catch
            ' pembersihan log tidak boleh mengganggu aplikasi
        End Try
    End Sub

End Module
