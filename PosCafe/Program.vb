Imports System.Windows.Forms

Module Program

    <STAThread>
    Public Sub Main()
        Application.EnableVisualStyles()
        AppConfig.Load()

        ' Error tak terduga: dicatat ke logs\ dan ditampilkan ramah (aplikasi tidak langsung tertutup)
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException)
        AddHandler Application.ThreadException,
            Sub(s As Object, e As System.Threading.ThreadExceptionEventArgs) TanganiError(e.Exception)
        AddHandler AppDomain.CurrentDomain.UnhandledException,
            Sub(s As Object, e As UnhandledExceptionEventArgs) ErrorLog.Tulis(TryCast(e.ExceptionObject, Exception), "UnhandledException")
        ErrorLog.Bersihkan(Aturan.LogSimpanHari)

        Application.SetHighDpiMode(If(AppConfig.DpiMode = "unaware", HighDpiMode.DpiUnaware, HighDpiMode.PerMonitorV2))
        Application.SetCompatibleTextRenderingDefault(False)

        ' Alur: Login -> Form utama -> (logout) -> Login lagi, sampai user menutup aplikasi
        Do
            Dim loginOk As Boolean
            Using frm As New FrmLogin()
                loginOk = (frm.ShowDialog() = DialogResult.OK)
            End Using
            If Not loginOk Then Exit Do

            Dim mainForm As New FrmMain()
            Application.Run(mainForm)
            Dim logout As Boolean = mainForm.LoggedOut
            mainForm.Dispose()
            If Not logout Then Exit Do
        Loop
    End Sub

    Private Sub TanganiError(ex As Exception)
        Dim logPath As String = ErrorLog.Tulis(ex, "ThreadException")
        Try
            Dim info As String = If(logPath <> "", vbCrLf & vbCrLf & "Rincian disimpan di:" & vbCrLf & logPath, "")
            UiHelper.ShowError("Terjadi kesalahan yang tidak terduga:" & vbCrLf & ex.Message & info & vbCrLf & vbCrLf &
                               "Aplikasi tetap berjalan. Jika masalah berulang, tutup lalu buka kembali aplikasi.",
                               "Terjadi Kesalahan")
        Catch
        End Try
    End Sub

End Module
