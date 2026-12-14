''' <summary>
''' Membuat tabel tambahan yang dibutuhkan fitur baru secara otomatis (sekali per sesi aplikasi),
''' sehingga database lama tidak perlu diimpor ulang. Tidak mengubah data yang sudah ada.
''' </summary>
Public Module DbSchema

    ''' <summary>True bila tabel audit_log siap dipakai.</summary>
    Public Property LogTersedia As Boolean = False

    Private _selesai As Boolean = False

    Public Sub Ensure()
        If _selesai Then Return
        Try
            Db.Execute(
                "CREATE TABLE IF NOT EXISTS audit_log (" &
                "id BIGINT UNSIGNED NOT NULL AUTO_INCREMENT PRIMARY KEY, " &
                "waktu DATETIME NOT NULL, " &
                "user_id INT UNSIGNED NULL, " &
                "username VARCHAR(50) NOT NULL DEFAULT '', " &
                "aksi VARCHAR(40) NOT NULL, " &
                "keterangan VARCHAR(255) NOT NULL DEFAULT '', " &
                "KEY idx_audit_waktu (waktu), " &
                "KEY idx_audit_aksi (aksi)" &
                ") ENGINE=InnoDB DEFAULT CHARSET=utf8mb4")
            LogTersedia = True
        Catch
            ' mis. database belum bisa dihubungi / akun tidak boleh CREATE: aplikasi tetap jalan tanpa audit log
            LogTersedia = False
        End Try

        ' Migrasi ringan agar database lama tetap kompatibel tanpa harus impor ulang:
        ' 1. Tambah kolom stok pada menus (isi awal berdasarkan status lama bila ada)
        ' 2. Kolom suhu boleh NULL dan dikosongkan untuk tipe FOOD (suhu khusus minuman)
        Try
            Dim hasStok As Long = Db.Scalar(Of Long)(
                "SELECT COUNT(*) FROM INFORMATION_SCHEMA.COLUMNS " &
                "WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = 'menus' AND COLUMN_NAME = 'stok'")
            If hasStok = 0 Then
                Db.Execute("ALTER TABLE menus ADD COLUMN stok INT NOT NULL DEFAULT 20 AFTER harga")
                Dim hasStatus As Long = Db.Scalar(Of Long)(
                    "SELECT COUNT(*) FROM INFORMATION_SCHEMA.COLUMNS " &
                    "WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = 'menus' AND COLUMN_NAME = 'status'")
                If hasStatus > 0 Then
                    Db.Execute("UPDATE menus SET stok = CASE WHEN status = 'UNAVAILABLE' THEN 0 ELSE 20 END")
                End If
            End If
        Catch
        End Try

        Try
            Dim suhuNullable As String = Db.Scalar(Of String)(
                "SELECT IS_NULLABLE FROM INFORMATION_SCHEMA.COLUMNS " &
                "WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = 'menus' AND COLUMN_NAME = 'suhu'")
            If String.Equals(suhuNullable, "NO", StringComparison.OrdinalIgnoreCase) Then
                Db.Execute("ALTER TABLE menus MODIFY COLUMN suhu ENUM('HOT','COLD') NULL DEFAULT NULL")
                Db.Execute("UPDATE menus SET suhu = NULL WHERE tipe = 'FOOD'")
            End If
        Catch
        End Try

        Try
            Dim hasCleared As Long = Db.Scalar(Of Long)(
                "SELECT COUNT(*) FROM INFORMATION_SCHEMA.COLUMNS " &
                "WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = 'orders' AND COLUMN_NAME = 'table_cleared'")
            If hasCleared = 0 Then
                Db.Execute("ALTER TABLE orders ADD COLUMN table_cleared TINYINT(1) NOT NULL DEFAULT 1 AFTER is_active")
                Db.Execute("UPDATE orders SET table_cleared = 0 WHERE order_type = 'DINE_IN' AND status IN ('COOKING','SERVED') AND is_active = 1")
            End If
        Catch
        End Try

        _selesai = True
    End Sub

End Module
