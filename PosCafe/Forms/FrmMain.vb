Imports System.Drawing
Imports System.Windows.Forms

Public Class FrmMain
    Inherits Form

    ''' <summary>True bila form ditutup karena logout (Program.vb lalu menampilkan login lagi).</summary>
    Public Property LoggedOut As Boolean = False

    Private ReadOnly pnlSidebar As New Panel()
    Private ReadOnly pnlBrand As New Panel()
    Private ReadOnly flowMenu As New FlowLayoutPanel()
    Private ReadOnly pnlTop As New Panel()
    Private ReadOnly btnToggle As New Button()
    Private ReadOnly lblUser As New Label()
    Private ReadOnly pnlContent As New Panel()
    Private ReadOnly pnlFooter As New Panel()
    Private ReadOnly lblFooterLeft As New Label()
    Private ReadOnly lblFooterRight As New Label()
    Private ReadOnly _clock As New System.Windows.Forms.Timer()
    Private ReadOnly _items As New List(Of SideMenuItem)()
    Private ReadOnly _groups As New Dictionary(Of String, List(Of SideMenuItem))()
    Private ReadOnly _sections As New List(Of Label)()
    Private ReadOnly _tip As New ToolTip()
    Private lblBrandIcon As Label
    Private lblBrandName As Label
    Private lblBrandCafe As Label
    Private _compact As Boolean
    Private _autoCompact As Boolean
    Private _built As Boolean

    Public Sub New()
        Text = "POS Cafe"
        AutoScaleDimensions = New SizeF(96.0F, 96.0F)
        AutoScaleMode = AutoScaleMode.Dpi
        ClientSize = New Size(1280, 760)
        MinimumSize = New Size(900, 560)
        StartPosition = FormStartPosition.CenterScreen
        BackColor = Theme.PageBg
        Font = Theme.UiFont(9.5F)

        Try
            AppSettings.Load()
        Catch
            ' pengaturan opsional; pakai nilai default bila tabel tidak terbaca
        End Try

        BuildSidebar()
        BuildTopBar()
        BuildFooter()
        pnlContent.Dock = DockStyle.Fill
        pnlContent.BackColor = Theme.PageBg
        UiHelper.EnableDoubleBuffer(pnlContent)

        ' Urutan Add menentukan urutan docking: yang ditambah paling akhir (sidebar) di-dock lebih dulu,
        ' kontrol Fill (content) paling akhir mengisi sisa ruang.
        Controls.Add(pnlContent)
        Controls.Add(pnlTop)
        Controls.Add(pnlFooter)
        Controls.Add(pnlSidebar)

        BuildMenu()

        AddHandler _clock.Tick, Sub(s As Object, e As EventArgs) UpdateFooter()
        _clock.Interval = 1000
        _clock.Start()
    End Sub

    Protected Overrides Sub OnFormClosed(e As FormClosedEventArgs)
        _clock.Stop()
        _clock.Dispose()
        _tip.Dispose()
        MyBase.OnFormClosed(e)
    End Sub

    ' ====================== Layout ======================

    Private Sub BuildSidebar()
        pnlSidebar.Dock = DockStyle.Left
        pnlSidebar.Width = 270
        pnlSidebar.BackColor = Theme.Brown

        pnlBrand.Dock = DockStyle.Top
        pnlBrand.Height = 84
        pnlBrand.BackColor = Theme.Brown
        lblBrandIcon = UiHelper.NewLabel(Icons.Cafe, 18, 20, 44, 44, Theme.IconFont(22), Theme.Gold, ContentAlignment.MiddleCenter)
        pnlBrand.Controls.Add(lblBrandIcon)
        lblBrandName = UiHelper.NewLabel(AppSettings.GetValue("app_name", "POS Cafe"), 68, 18, 190, 28, Theme.UiFont(13, FontStyle.Bold), Color.White)
        pnlBrand.Controls.Add(lblBrandName)
        lblBrandCafe = UiHelper.NewLabel(AppSettings.GetValue("cafe_name", "Cafe Sederhana"), 68, 44, 190, 22, Theme.UiFont(9.5F), Theme.SidebarMuted)
        pnlBrand.Controls.Add(lblBrandCafe)

        flowMenu.Dock = DockStyle.Fill
        flowMenu.FlowDirection = FlowDirection.TopDown
        flowMenu.WrapContents = False
        flowMenu.AutoScroll = True
        UiHelper.EnableDoubleBuffer(flowMenu)
        flowMenu.BackColor = Theme.Brown
        flowMenu.Padding = New Padding(0, 4, 0, 4)

        pnlSidebar.Controls.Add(flowMenu)
        pnlSidebar.Controls.Add(pnlBrand)
    End Sub

    Private Sub BuildTopBar()
        pnlTop.Dock = DockStyle.Top
        pnlTop.Height = 48
        pnlTop.BackColor = Theme.Surface

        btnToggle.Dock = DockStyle.Left
        btnToggle.Width = 52
        btnToggle.Text = Icons.Hamburger
        btnToggle.FlatStyle = FlatStyle.Flat
        btnToggle.FlatAppearance.BorderSize = 0
        btnToggle.BackColor = Theme.Surface
        btnToggle.ForeColor = Theme.TextMuted
        btnToggle.Font = Theme.UiFont(14)
        btnToggle.Cursor = Cursors.Hand
        AddHandler btnToggle.Click, Sub(s As Object, e As EventArgs) ToggleCompact()

        lblUser.Dock = DockStyle.Right
        lblUser.Width = 380
        lblUser.AutoSize = False
        lblUser.TextAlign = ContentAlignment.MiddleRight
        lblUser.Padding = New Padding(0, 0, 18, 0)
        lblUser.ForeColor = Theme.TextMuted
        lblUser.Font = Theme.UiFont(9.5F)
        If AppSession.IsLoggedIn Then
            lblUser.Text = AppSession.CurrentUser.Nama & "  |  " & AppSession.CurrentUser.Role
        End If

        pnlTop.Controls.Add(lblUser)
        pnlTop.Controls.Add(btnToggle)
        UiHelper.DrawEdge(pnlTop, False)
    End Sub

    Private Sub BuildFooter()
        pnlFooter.Dock = DockStyle.Bottom
        pnlFooter.Height = 30
        pnlFooter.BackColor = Theme.Surface

        lblFooterLeft.Dock = DockStyle.Left
        lblFooterLeft.Width = 520
        lblFooterLeft.AutoSize = False
        lblFooterLeft.TextAlign = ContentAlignment.MiddleLeft
        lblFooterLeft.Padding = New Padding(16, 0, 0, 0)
        lblFooterLeft.ForeColor = Theme.TextMuted
        lblFooterLeft.Font = Theme.UiFont(8.5F)
        lblFooterLeft.Text = AppSettings.GetValue("app_name", "POS Cafe") & " " &
                             AppSettings.GetValue("cafe_name", "Cafe Sederhana") & " " &
                             AppSettings.GetValue("app_version", "v1.0.0")

        lblFooterRight.Dock = DockStyle.Fill
        lblFooterRight.AutoSize = False
        lblFooterRight.TextAlign = ContentAlignment.MiddleRight
        lblFooterRight.Padding = New Padding(0, 0, 16, 0)
        lblFooterRight.ForeColor = Theme.TextMuted
        lblFooterRight.Font = Theme.UiFont(8.5F)

        pnlFooter.Controls.Add(lblFooterRight)
        pnlFooter.Controls.Add(lblFooterLeft)
        UiHelper.DrawEdge(pnlFooter, True)
        UpdateFooter()
    End Sub

    Private Sub UpdateFooter()
        lblFooterRight.Text = "Berjalan di: .NET " & Environment.Version.ToString() & "     " &
                              DateTime.Now.ToString("dd-MM-yyyy HH:mm:ss")
    End Sub

    ' ====================== Menu sidebar ======================

    Private Sub BuildMenu()
        AddSection("UTAMA")
        AddItem("dashboard", Icons.Dashboard, "Dashboard")

        If AppSession.IsAdmin Then
            AddSection("MASTER")
            AddItem("kategori", Icons.Kategori, "Kategori Menu")
            AddItem("menu", Icons.Menu, "Menu")
            AddItem("meja", Icons.Meja, "Meja")
        End If

        AddSection("TRANSAKSI")
        AddItem("order", Icons.Order, "Order")
        AddItem("daftarpesanan", Icons.DaftarPesanan, "Daftar Pesanan")
        AddItem("history", Icons.History, "Riwayat")

        If AppSession.IsAdmin Then
            AddSection("LAPORAN")
            AddItem("lap-penjualan", Icons.LaporanPenjualan, "Laporan Penjualan")
            AddItem("lap-menu", Icons.LaporanMenu, "Laporan Menu")
            AddItem("lap-user", Icons.LaporanUser, "Laporan User")
        End If

        AddSection("LAINNYA")
        If AppSession.IsAdmin Then
            AddGroup("grp-user", Icons.ManagementUser, "Manajemen User")
            AddChild("grp-user", "user", "Data User")
            AddChild("grp-user", "password", "Ganti Password")
        Else
            AddItem("password", Icons.Password, "Ganti Password")
        End If
        AddItem("about", Icons.About, "Tentang")
        If AppSession.IsAdmin Then
            AddGroup("grp-settings", Icons.Settings, "Pengaturan")
            AddChild("grp-settings", "tax", "Pajak")
            AddChild("grp-settings", "discount", "Diskon")
        End If
        AddItem("logout", Icons.Logout, "Keluar")
    End Sub

    Private Sub AddSection(text As String)
        Dim lb As New Label()
        lb.AutoSize = False
        lb.Size = New Size(236, 30)
        lb.Margin = New Padding(10, 6, 0, 0)
        lb.Padding = New Padding(14, 0, 0, 4)
        lb.TextAlign = ContentAlignment.BottomLeft
        lb.ForeColor = Theme.SidebarMuted
        lb.Font = Theme.UiFont(8.5F, FontStyle.Bold)
        lb.Text = text
        _sections.Add(lb)
        flowMenu.Controls.Add(lb)
    End Sub

    Private Function AddItem(key As String, icon As String, text As String) As SideMenuItem
        Dim it As New SideMenuItem(key, icon, text)
        AddHandler it.Click, AddressOf MenuClicked
        flowMenu.Controls.Add(it)
        _items.Add(it)
        Return it
    End Function

    Private Sub AddGroup(key As String, icon As String, text As String)
        Dim it As New SideMenuItem(key, icon, text, False, True)
        AddHandler it.Click, AddressOf MenuClicked
        flowMenu.Controls.Add(it)
        _items.Add(it)
        _groups(key) = New List(Of SideMenuItem)()
    End Sub

    Private Sub AddChild(groupKey As String, key As String, text As String)
        Dim it As New SideMenuItem(key, "", text, True, False)
        it.Visible = False
        AddHandler it.Click, AddressOf MenuClicked
        flowMenu.Controls.Add(it)
        _items.Add(it)
        _groups(groupKey).Add(it)
    End Sub

    Private Sub MenuClicked(sender As Object, e As EventArgs)
        Dim it As SideMenuItem = TryCast(sender, SideMenuItem)
        If it Is Nothing Then Return

        If it.IsGroup Then
            If _compact Then
                _autoCompact = False
                SetCompact(False)
            End If
            ToggleGroup(it)
        ElseIf it.Key = "logout" Then
            DoLogout()
        ElseIf it.Key = "about" Then
            Using f As New FrmAbout()
                f.ShowDialog(Me)
            End Using
        Else
            Navigate(it.Key)
        End If
    End Sub

    Private Sub ToggleGroup(group As SideMenuItem)
        Dim kids As List(Of SideMenuItem) = _groups(group.Key)
        Dim show As Boolean = Not kids(0).Visible
        For Each k As SideMenuItem In kids
            k.Visible = show
        Next
        group.Expanded = show
    End Sub

    Private Sub DoLogout()
        If UiHelper.Confirm("Yakin ingin keluar dari akun?", "Keluar") Then
            AuditLog.Catat("LOGOUT", "")
            AppSession.Clear()
            LoggedOut = True
            Close()
        End If
    End Sub

    ' ====================== Sidebar ringkas (mode ikon) ======================

    Private Sub ToggleCompact()
        _autoCompact = False
        SetCompact(Not _compact)
    End Sub

    Private Sub SetCompact(compact As Boolean)
        If _compact = compact Then Return
        _compact = compact

        flowMenu.SuspendLayout()
        pnlSidebar.Width = LogicalToDeviceUnits(If(compact, 64, 270))
        lblBrandName.Visible = Not compact
        lblBrandCafe.Visible = Not compact
        lblBrandIcon.Left = If(compact, (pnlSidebar.Width - lblBrandIcon.Width) \ 2, LogicalToDeviceUnits(18))
        For Each lb As Label In _sections
            lb.Visible = Not compact
        Next
        For Each it As SideMenuItem In _items
            If it.IsChild Then
                If compact Then it.Visible = False
            Else
                If it.IsGroup AndAlso compact Then it.Expanded = False
                it.SetCompact(compact, _tip)
            End If
        Next
        flowMenu.ResumeLayout(True)
    End Sub

    ''' <summary>Layar sempit: sidebar otomatis mengecil jadi ikon; melebar lagi bila jendela dilebarkan (kecuali user mengaturnya sendiri).</summary>
    Private Sub CheckAutoCompact()
        If Not _built Then Return
        Dim narrow As Boolean = ClientSize.Width < LogicalToDeviceUnits(1120)
        If narrow AndAlso Not _compact Then
            _autoCompact = True
            SetCompact(True)
        ElseIf Not narrow AndAlso _compact AndAlso _autoCompact AndAlso ClientSize.Width >= LogicalToDeviceUnits(1180) Then
            _autoCompact = False
            SetCompact(False)
        End If
    End Sub

    Protected Overrides Sub OnResize(e As EventArgs)
        MyBase.OnResize(e)
        CheckAutoCompact()
    End Sub

    Protected Overrides Sub OnShown(e As EventArgs)
        MyBase.OnShown(e)

        ' jangan lebih besar dari area kerja layar (mis. laptop 1366x768 dengan skala 125%)
        Dim wa As Rectangle = Screen.FromControl(Me).WorkingArea
        If Width > wa.Width OrElse Height > wa.Height Then
            Size = New Size(Math.Min(Width, wa.Width), Math.Min(Height, wa.Height))
            Location = New Point(wa.Left + (wa.Width - Width) \ 2, wa.Top + (wa.Height - Height) \ 2)
        End If

        ' halaman pertama dibuat setelah form selesai diskala, agar ukurannya konsisten dengan halaman lain
        If pnlContent.Controls.Count = 0 Then Navigate("dashboard")
        _built = True
        CheckAutoCompact()
    End Sub

    ' ====================== Navigasi halaman ======================

    Private Sub Navigate(key As String)
        Dim page As Control = CreatePage(key)
        If page Is Nothing Then Return

        ' halaman dibuat dengan koordinat desain 96 DPI -> skala ke DPI layar saat ini
        Dim scale As Single = DeviceDpi / 96.0F
        Dim pb As PageBase = TryCast(page, PageBase)
        If pb IsNot Nothing Then pb.UiScale = scale
        UiHelper.ScaleToDpi(page, scale, False)

        For Each it As SideMenuItem In _items
            it.Active = (it.Key = key)
        Next

        UiHelper.SetRedraw(pnlContent, False)
        pnlContent.SuspendLayout()
        While pnlContent.Controls.Count > 0
            Dim old As Control = pnlContent.Controls(0)
            pnlContent.Controls.RemoveAt(0)
            old.Dispose()
        End While
        page.Dock = DockStyle.Fill
        pnlContent.Controls.Add(page)
        pnlContent.ResumeLayout(True)
        UiHelper.SetRedraw(pnlContent, True)
        pnlContent.Invalidate(True)
    End Sub

    ''' <summary>Daftar halaman. Tiap tahap berikutnya mengganti UcPlaceholder dengan halaman asli.</summary>
    Private Function CreatePage(key As String) As Control
        Select Case key
            Case "dashboard" : Return New UcDashboard()
            Case "kategori" : Return New PageKategori()
            Case "menu" : Return New PageMenu()
            Case "meja" : Return New PageMeja()
            Case "order" : Return New PageOrder()
            Case "daftarpesanan" : Return New PageDaftarPesanan()
            Case "history" : Return New PageHistory()
            Case "lap-penjualan" : Return New PageLaporanPenjualan()
            Case "lap-menu" : Return New PageLaporanMenu()
            Case "lap-user" : Return New PageLaporanUser()
            Case "user" : Return New PageUser()
            Case "password" : Return New PageGantiPassword()
            Case "tax" : Return New PageTax()
            Case "discount" : Return New PageDiscount()
        End Select
        Return Nothing
    End Function

End Class
