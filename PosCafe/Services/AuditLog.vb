''' <summary>
''' Mencatat tindakan penting (login, pembayaran, hapus data, dst.) ke tabel audit_log.
''' Gagal mencatat TIDAK pernah mengganggu proses utama.
''' </summary>
Public Module AuditLog

    ''' <summary>Catat satu tindakan oleh user yang sedang login. username diisi hanya bila belum ada sesi (mis. login gagal).</summary>
    Public Sub Catat(aksi As String, Optional keterangan As String = "", Optional username As String = Nothing)
        If Not DbSchema.LogTersedia Then Return
        Try
            Dim uid As Object = DBNull.Value
            Dim uname As String = If(username, "")
            If AppSession.CurrentUser IsNot Nothing Then
                uid = AppSession.CurrentUser.Id
                If username Is Nothing Then uname = AppSession.CurrentUser.Username
            End If

            Dim ket As String = If(keterangan, "")
            If ket.Length > 250 Then ket = ket.Substring(0, 250)

            Db.Execute(
                "INSERT INTO audit_log (waktu, user_id, username, aksi, keterangan) VALUES (@w, @u, @n, @a, @k)",
                Db.P("@w", Date.Now), Db.P("@u", uid), Db.P("@n", uname), Db.P("@a", aksi), Db.P("@k", ket))
        Catch
            ' catatan audit bersifat tambahan; abaikan bila gagal
        End Try
    End Sub

End Module
