Imports System.Drawing
Imports MySqlConnector

''' <summary>Alur status pesanan: COOKING -> SERVED -> DONE (atau CANCEL dari COOKING/SERVED).
''' Saat DONE/CANCEL, meja otomatis kembali AVAILABLE.</summary>
Public Module OrderStatusService

    Public Function NextStatuses(current As String) As String()
        Select Case current
            Case "COOKING" : Return New String() {"SERVED", "DONE", "CANCEL"}
            Case "SERVED" : Return New String() {"DONE", "CANCEL"}
        End Select
        Return New String() {}
    End Function

    ''' <summary>Tandai pesanan selesai (DONE) dan kosongkan meja terkait (table_cleared = 1).</summary>
    Public Sub FinishOrderAndFreeTable(orderId As Integer)
        UpdateStatus(orderId, "DONE")
    End Sub

    ''' <summary>Kosongkan meja berdasarkan meja_id (menandai semua order aktif di meja tersebut selesai &amp; table_cleared = 1).</summary>
    Public Sub ClearTableByMejaId(mejaId As Integer)
        Using cn As MySqlConnection = Db.GetConnection()
            cn.Open()
            Using cmd As New MySqlCommand(
                "UPDATE orders SET status = CASE WHEN status IN ('COOKING','SERVED') THEN 'DONE' ELSE status END, " &
                "table_cleared = 1 WHERE meja_id = @m AND order_type = 'DINE_IN' AND status <> 'CANCEL' AND table_cleared = 0", cn)
                cmd.Parameters.AddWithValue("@m", mejaId)
                cmd.ExecuteNonQuery()
            End Using
        End Using
        AuditLog.Catat("MEJA_SELESAI", "Meja id " & mejaId.ToString())
    End Sub

    Public Function StatusColor(status As String) As Color
        Select Case status.ToUpperInvariant()
            Case "COOKING" : Return Theme.StatusBlue
            Case "SERVED" : Return Theme.StatusOrange
            Case "DONE" : Return Theme.StatusGreen
            Case "CANCEL" : Return Theme.StatusRed
        End Select
        Return Theme.Gold
    End Function

    ''' <summary>Ubah status pesanan dalam satu transaksi. InvalidOperationException = pesan bisnis untuk user.</summary>
    Public Sub UpdateStatus(orderId As Integer, newStatus As String)
        Using cn As MySqlConnection = Db.GetConnection()
            cn.Open()
            Using tx As MySqlTransaction = cn.BeginTransaction()
                Try
                    Dim current As String = ""
                    Dim tableCleared As Integer = 1
                    Using cmd As New MySqlCommand("SELECT status, table_cleared FROM orders WHERE id = @id FOR UPDATE", cn, tx)
                        cmd.Parameters.AddWithValue("@id", orderId)
                        Using rd As MySqlDataReader = cmd.ExecuteReader()
                            If Not rd.Read() Then Throw New InvalidOperationException("Pesanan tidak ditemukan.")
                            current = rd.GetString(0)
                            If Not rd.IsDBNull(1) Then tableCleared = Convert.ToInt32(rd.GetValue(1))
                        End Using
                    End Using

                    Dim clearingDoneTable As Boolean = (current = "DONE" AndAlso newStatus = "DONE" AndAlso tableCleared = 0)
                    If Not clearingDoneTable AndAlso Array.IndexOf(NextStatuses(current), newStatus) < 0 Then
                        Throw New InvalidOperationException("Status " & current & " tidak dapat diubah menjadi " & newStatus & ".")
                    End If

                    Dim setCleared As Boolean = (newStatus = "DONE" OrElse newStatus = "CANCEL")
                    Using cmd As New MySqlCommand(
                        If(setCleared,
                           "UPDATE orders SET status = @s, table_cleared = 1 WHERE id = @id",
                           "UPDATE orders SET status = @s WHERE id = @id"), cn, tx)
                        cmd.Parameters.AddWithValue("@s", newStatus)
                        cmd.Parameters.AddWithValue("@id", orderId)
                        cmd.ExecuteNonQuery()
                    End Using

                    If newStatus = "CANCEL" Then
                        Using cmd As New MySqlCommand(
                            "UPDATE menus m JOIN order_items oi ON oi.menu_id = m.id " &
                            "SET m.stok = m.stok + oi.qty WHERE oi.order_id = @id", cn, tx)
                            cmd.Parameters.AddWithValue("@id", orderId)
                            cmd.ExecuteNonQuery()
                        End Using
                    End If

                    tx.Commit()
                    Dim aksi As String = If(clearingDoneTable, "MEJA_SELESAI", If(newStatus = "CANCEL", "BATAL_PESANAN", "STATUS_PESANAN"))
                    AuditLog.Catat(aksi, "Order id " & orderId.ToString() & ": " & current & " -> " & newStatus)
                Catch
                    Try
                        tx.Rollback()
                    Catch
                    End Try
                    Throw
                End Try
            End Using
        End Using
    End Sub

End Module
