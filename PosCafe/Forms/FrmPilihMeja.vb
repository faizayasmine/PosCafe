Imports System.Data
Imports System.Drawing
Imports System.Windows.Forms

''' <summary>
''' Pop-up visual pilih meja (di Order Menu) sekaligus pemantau status meja Tersedia / Terisi (di Transaksi).
''' Jika allowSelect = True: klik meja Tersedia untuk memilihnya.
''' Jika allowSelect = False: klik meja Terisi untuk langsung menyelesaikan pesanan dan mengosongkan meja.
''' </summary>
Public Class FrmPilihMeja
    Inherits Form

    Public Property SelectedMejaId As Integer
    Public Property SelectedMejaNomor As String = ""
    Public Property TableUpdated As Boolean = False

    Private ReadOnly _currentMejaId As Integer
    Private ReadOnly _allowSelect As Boolean
    Private ReadOnly lblSummary As Label
    Private ReadOnly flowTables As New FlowLayoutPanel()

    Public Sub New(Optional currentMejaId As Integer = 0, Optional allowSelect As Boolean = True)
        _currentMejaId = currentMejaId
        _allowSelect = allowSelect

        Text = If(allowSelect, "Pilih Meja", "Status Meja")
        AutoScaleDimensions = New SizeF(96.0F, 96.0F)
        AutoScaleMode = AutoScaleMode.Dpi
        FormBorderStyle = FormBorderStyle.FixedDialog
        MaximizeBox = False
        MinimizeBox = False
        ShowInTaskbar = False
        StartPosition = FormStartPosition.CenterParent
        BackColor = Theme.Surface
        Font = Theme.UiFont(9.5F)
        ClientSize = New Size(640, 520)

        ' --- header ---
        Dim pnlHead As New Panel()
        pnlHead.Dock = DockStyle.Top
        pnlHead.Height = 76
        pnlHead.BackColor = Theme.Surface

        Dim titleText As String = If(allowSelect, "Pilih Meja", "Status Ketersediaan Meja")
        pnlHead.Controls.Add(UiHelper.NewLabel(titleText, 24, 14, 380, 28, Theme.UiFont(13, FontStyle.Bold), Theme.TextDark))

        Dim subText As String = If(allowSelect,
            "Klik meja berstatus Tersedia untuk dipilih ke pesanan.",
            "Klik meja berstatus Terisi untuk menandai meja selesai (kosongkan meja).")
        pnlHead.Controls.Add(UiHelper.NewLabel(subText, 24, 44, 590, 22, Theme.UiFont(9), Theme.TextMuted))
        UiHelper.DrawEdge(pnlHead, False)

        ' --- bar ringkasan ---
        Dim pnlInfo As New Panel()
        pnlInfo.Dock = DockStyle.Top
        pnlInfo.Height = 38
        pnlInfo.BackColor = Theme.PanelTint
        lblSummary = UiHelper.NewLabel("Memuat data meja...", 24, 8, 590, 22, Theme.UiFont(9.5F, FontStyle.Bold), Theme.TextDark)
        pnlInfo.Controls.Add(lblSummary)
        UiHelper.DrawEdge(pnlInfo, False)

        ' --- footer ---
        Dim pnlFoot As New Panel()
        pnlFoot.Dock = DockStyle.Bottom
        pnlFoot.Height = 60
        pnlFoot.BackColor = Theme.Surface
        UiHelper.DrawEdge(pnlFoot, True)

        Dim btnClose As New Button()
        btnClose.SetBounds(510, 12, 106, 36)
        btnClose.Text = "Tutup"
        btnClose.FlatStyle = FlatStyle.Flat
        btnClose.FlatAppearance.BorderColor = Theme.BorderGray
        btnClose.BackColor = Theme.Surface
        btnClose.ForeColor = Theme.TextDark
        btnClose.Font = Theme.UiFont(9.5F)
        btnClose.Cursor = Cursors.Hand
        btnClose.DialogResult = DialogResult.Cancel
        pnlFoot.Controls.Add(btnClose)
        CancelButton = btnClose

        ' --- daftar kartu meja ---
        flowTables.Dock = DockStyle.Fill
        flowTables.AutoScroll = True
        flowTables.WrapContents = True
        flowTables.FlowDirection = FlowDirection.LeftToRight
        flowTables.Padding = New Padding(22, 14, 14, 14)
        flowTables.BackColor = Theme.PageBg
        UiHelper.EnableDoubleBuffer(flowTables)

        Controls.Add(flowTables)
        Controls.Add(pnlInfo)
        Controls.Add(pnlHead)
        Controls.Add(pnlFoot)
    End Sub

    Protected Overrides Sub OnLoad(e As EventArgs)
        MyBase.OnLoad(e)
        LoadTables()
    End Sub

    Private Sub LoadTables()
        flowTables.SuspendLayout()
        While flowTables.Controls.Count > 0
            Dim old As Control = flowTables.Controls(0)
            flowTables.Controls.RemoveAt(0)
            old.Dispose()
        End While

        Dim dt As DataTable
        Try
            dt = Db.QueryTable(
                "SELECT m.id, m.nomor_meja, " &
                "       o.id AS order_id, o.order_number, o.customer_name, o.status AS order_status " &
                "FROM meja m " &
                "LEFT JOIN orders o ON o.id = (" &
                "    SELECT o2.id FROM orders o2 " &
                "    WHERE o2.meja_id = m.id AND o2.order_type = 'DINE_IN' " &
                "      AND o2.status <> 'CANCEL' AND o2.table_cleared = 0 AND o2.is_active = 1 " &
                "    ORDER BY o2.id DESC LIMIT 1) " &
                "WHERE m.is_active = 1 " &
                "ORDER BY m.nomor_meja")
        Catch ex As Exception
            lblSummary.Text = "Gagal memuat data meja."
            UiHelper.ShowError("Gagal memuat data meja:" & vbCrLf & ex.Message)
            flowTables.ResumeLayout(True)
            Return
        End Try

        Dim availCount As Integer = 0
        Dim occCount As Integer = 0

        For Each r As DataRow In dt.Rows
            Dim id As Integer = Convert.ToInt32(r("id"))
            Dim nomor As String = r("nomor_meja").ToString()
            Dim isAvail As Boolean = IsDBNull(r("order_id"))
            If isAvail Then availCount += 1 Else occCount += 1

            Dim orderId As Integer = If(IsDBNull(r("order_id")), 0, Convert.ToInt32(r("order_id")))
            Dim orderNo As String = If(IsDBNull(r("order_number")), "", r("order_number").ToString())
            Dim cust As String = If(IsDBNull(r("customer_name")), "", r("customer_name").ToString())
            Dim orderSt As String = If(IsDBNull(r("order_status")), "", r("order_status").ToString())

            Dim card As Panel = BuildTableCard(id, nomor, isAvail, orderId, orderNo, cust, orderSt)
            flowTables.Controls.Add(card)
        Next

        lblSummary.Text = "Total Meja: " & dt.Rows.Count.ToString() &
                          "     |     Tersedia: " & availCount.ToString() &
                          "     |     Terisi: " & occCount.ToString()
        flowTables.ResumeLayout(True)
    End Sub

    Private Function BuildTableCard(id As Integer, nomor As String, isAvail As Boolean,
                                    orderId As Integer, orderNo As String, cust As String, orderSt As String) As Panel
        Dim isSelected As Boolean = _allowSelect AndAlso (id = _currentMejaId)
        Dim normalBg As Color
        If isSelected Then
            normalBg = Theme.SelectionGold
        ElseIf isAvail Then
            normalBg = Theme.Surface
        Else
            normalBg = Theme.ErrorTint
        End If
        Dim hoverBg As Color = If(isAvail, Theme.OkTint, Color.FromArgb(250, 218, 218))

        Dim card As New Panel()
        card.Size = New Size(136, 98)
        card.Margin = New Padding(0, 0, 12, 12)
        card.BackColor = normalBg
        Dim clickable As Boolean = (_allowSelect AndAlso isAvail) OrElse (Not _allowSelect AndAlso Not isAvail)
        card.Cursor = If(clickable, Cursors.Hand, Cursors.Default)

        Dim borderColor As Color = If(isSelected, Theme.Gold, If(isAvail, Theme.StatusGreen, Theme.StatusRed))
        AddHandler card.Paint,
            Sub(s As Object, e As PaintEventArgs)
                Using pen As New Pen(borderColor, If(isSelected, 2.0F, 1.0F))
                    e.Graphics.DrawRectangle(pen, 0, 0, card.Width - 1, card.Height - 1)
                End Using
            End Sub

        Dim lblNama As Label = UiHelper.NewLabel(nomor, 10, 10, 116, 24, Theme.UiFont(10.5F, FontStyle.Bold), Theme.TextDark, ContentAlignment.MiddleCenter)
        lblNama.AutoEllipsis = True
        card.Controls.Add(lblNama)

        Dim lblBadge As Label = UiHelper.NewLabel(
            If(isAvail, "Tersedia", "Terisi"), 24, 38, 88, 22,
            Theme.UiFont(8.5F, FontStyle.Bold), Color.White, ContentAlignment.MiddleCenter)
        lblBadge.BackColor = If(isAvail, Theme.StatusGreen, Theme.StatusRed)
        card.Controls.Add(lblBadge)

        Dim subInfo As String
        If isAvail Then
            subInfo = If(isSelected, "Terpilih", If(_allowSelect, "Klik untuk pilih", "Siap dipakai"))
        ElseIf cust <> "" Then
            subInfo = cust & If(orderSt <> "", " (" & UiText.Display(orderSt) & ")", "")
        Else
            subInfo = "Sedang terisi"
        End If
        Dim lblSub As Label = UiHelper.NewLabel(subInfo, 6, 66, 124, 24, Theme.UiFont(8), Theme.TextMuted, ContentAlignment.MiddleCenter)
        lblSub.AutoEllipsis = True
        card.Controls.Add(lblSub)

        Dim onClick As EventHandler =
            Sub(s As Object, e As EventArgs)
                If _allowSelect Then
                    If Not isAvail Then
                        Toast.Warning(Me, nomor & " sedang terisi. Pilih meja lain yang tersedia.")
                        Return
                    End If
                    SelectedMejaId = id
                    SelectedMejaNomor = nomor
                    DialogResult = DialogResult.OK
                Else
                    If isAvail Then Return
                    HandleFinishTable(id, nomor, orderId, orderNo, cust)
                End If
            End Sub

        For Each ctl As Control In New Control() {card, lblNama, lblBadge, lblSub}
            ctl.Cursor = card.Cursor
            AddHandler ctl.Click, onClick
            If clickable Then
                AddHandler ctl.MouseEnter, Sub(s As Object, e As EventArgs) card.BackColor = hoverBg
                AddHandler ctl.MouseLeave, Sub(s As Object, e As EventArgs)
                                               If Not card.ClientRectangle.Contains(card.PointToClient(Cursor.Position)) Then
                                                   card.BackColor = normalBg
                                               End If
                                           End Sub
            End If
        Next

        Return card
    End Function

    Private Sub HandleFinishTable(mejaId As Integer, nomor As String, orderId As Integer, orderNo As String, cust As String)
        If orderId > 0 Then
            Dim info As String = "Selesaikan pesanan " & orderNo &
                                 If(cust <> "", " (" & cust & ")", "") &
                                 " dan tandai " & nomor & " kembali Tersedia?"
            If Not UiHelper.Confirm(info, "Meja Selesai") Then Return
            Try
                OrderStatusService.FinishOrderAndFreeTable(orderId)
                TableUpdated = True
                Toast.Success(Me, nomor & " selesai dan kini kembali Tersedia")
                LoadTables()
            Catch ex As Exception
                UiHelper.ShowError("Gagal menyelesaikan meja:" & vbCrLf & ex.Message)
            End Try
        Else
            If Not UiHelper.Confirm("Kosongkan " & nomor & " agar kembali berstatus Tersedia?", "Meja Selesai") Then Return
            Try
                OrderStatusService.ClearTableByMejaId(mejaId)
                TableUpdated = True
                Toast.Success(Me, nomor & " kini kembali Tersedia")
                LoadTables()
            Catch ex As Exception
                UiHelper.ShowError("Gagal memperbarui status meja:" & vbCrLf & ex.Message)
            End Try
        End If
    End Sub

End Class
