Imports System.Data
Imports System.Diagnostics
Imports System.Drawing
Imports System.Drawing.Drawing2D
Imports System.Globalization
Imports System.Windows.Forms

''' <summary>
''' Kerangka halaman master/daftar (dipakai ulang): toolbar Add/Update/Delete/Export, pencarian,
''' filter Aktif/Non Aktif, tabel, dan paging. Halaman turunan cukup mengisi kolom, query, dan editor.
''' Delete = soft delete (is_active = 0); pada filter "Non Aktif" tombol berubah jadi Restore.
''' </summary>
Public MustInherit Class MasterPageBase
    Inherits PageBase

    Private Const PageSize As Integer = Aturan.BarisPerHalaman

    Protected ReadOnly grid As New DataGridView()
    Protected ReadOnly BadgeColumns As New HashSet(Of String)()

    Private btnDelete As Button
    Private _bar As Panel
    Private _rightPanel As Panel
    Private ReadOnly txtSearch As New TextBox()
    Private ReadOnly cmbFilter As New ComboBox()
    Private ReadOnly lblInfo As New Label()
    Private ReadOnly lblPage As New Label()
    Private ReadOnly btnFirst As New Button()
    Private ReadOnly btnPrev As New Button()
    Private ReadOnly btnNext As New Button()
    Private ReadOnly btnLast As New Button()
    Private ReadOnly _searchTimer As New System.Windows.Forms.Timer()
    Private ReadOnly _badgeFont As Font = Theme.UiFont(8, FontStyle.Bold)
    Private _all As New DataTable()
    Private _page As Integer = 1
    Private _loaded As Boolean
    Private ReadOnly _actions As New Dictionary(Of String, Action)()

    ' ---------------- yang WAJIB diisi halaman turunan ----------------
    Protected MustOverride ReadOnly Property TableName As String
    Protected MustOverride ReadOnly Property ExportName As String
    Protected MustOverride Sub SetupColumns()
    Protected MustOverride Function Query(search As String, isActive As Boolean) As DataTable
    ''' <summary>id = 0 untuk tambah. Kembalikan True bila data tersimpan.</summary>
    Protected Overridable Function ShowEditor(id As Integer) As Boolean
        Return False
    End Function

    ' ---------------- opsional ----------------
    Protected Overridable ReadOnly Property RowHeight As Integer
        Get
            Return 32
        End Get
    End Property

    ''' <summary>Kembalikan pesan alasan bila data tidak boleh dihapus, atau Nothing bila boleh.</summary>
    Protected Overridable Function CanDelete(id As Integer) As String
        Return Nothing
    End Function

    ''' <summary>Dipanggil sebelum tabel halaman di-bind (mis. untuk menambah kolom gambar).</summary>
    Protected Overridable Sub OnPageLoaded(pageTable As DataTable)
    End Sub

    Protected Overridable Function BadgeColor(text As String) As Color
        Select Case text.ToUpperInvariant()
            Case "AVAILABLE" : Return Theme.StatusGreen
            Case "OCCUPIED" : Return Theme.StatusRed
            Case "UNAVAILABLE" : Return Theme.StatusGray
            Case Else : Return Theme.Gold
        End Select
    End Function

    ''' <summary>False = sembunyikan filter Aktif/Non Aktif (dipakai halaman laporan / hard delete).</summary>
    Protected Overridable ReadOnly Property ShowActiveFilter As Boolean
        Get
            Return True
        End Get
    End Property

    ''' <summary>True = tombol Hapus langsung menghapus permanen (DELETE FROM) tanpa riwayat terhapus.</summary>
    Protected Overridable ReadOnly Property UseHardDelete As Boolean
        Get
            Return False
        End Get
    End Property

    ''' <summary>Seluruh data hasil query saat ini (semua halaman, sudah terfilter).</summary>
    Protected ReadOnly Property AllData As DataTable
        Get
            Return _all
        End Get
    End Property

    Protected Sub SetSearchText(text As String)
        txtSearch.Text = text
    End Sub

    ''' <summary>Kolom tabel saat ini dalam bentuk definisi kolom laporan (header, lebar relatif, rata, format uang).</summary>
    Protected Function GetReportColumns() As List(Of ReportColumn)
        Dim list As New List(Of ReportColumn)()
        For Each c As DataGridViewColumn In grid.Columns
            If TypeOf c Is DataGridViewImageColumn Then Continue For
            Dim al As ReportAlign = ReportAlign.Left
            Select Case c.DefaultCellStyle.Alignment
                Case DataGridViewContentAlignment.MiddleRight : al = ReportAlign.Right
                Case DataGridViewContentAlignment.MiddleCenter : al = ReportAlign.Center
            End Select
            list.Add(New ReportColumn(c.HeaderText, c.DataPropertyName, c.FillWeight, al, c.DefaultCellStyle.Format <> ""))
        Next
        Return list
    End Function

    ''' <summary>Tombol toolbar. Default: Add, Update, Delete, Export Excel. Halaman turunan boleh menggantinya.</summary>
    Protected Overridable Function GetToolbarButtons() As List(Of ToolbarButton)
        Dim list As New List(Of ToolbarButton)()
        list.Add(New ToolbarButton("add", "+  Tambah", True, 100, AddressOf DoAdd))
        list.Add(New ToolbarButton("update", "Perbarui", False, 110, AddressOf DoUpdate))
        list.Add(New ToolbarButton("delete", "Hapus", False, 100, AddressOf DoDelete))
        list.Add(New ToolbarButton("export", "Ekspor Excel", False, 120, AddressOf DoExport))
        Return list
    End Function

    ''' <summary>Dipanggil saat baris di-double-click. Default = Update.</summary>
    Protected Overridable Sub OnRowActivated()
        DoUpdate()
    End Sub

    Private Sub BuildToolbar()
        Dim x As Integer = 0
        For Each d As ToolbarButton In GetToolbarButtons()
            If d.Control IsNot Nothing Then
                d.Control.SetBounds(x, 0, d.Width, 36)
                _bar.Controls.Add(d.Control)
                x += d.Width + 8
                Continue For
            End If
            Dim b As New Button()
            ConfigButton(b, d.Text, x, d.Width, d.Primary)
            Dim act As Action = d.OnClick
            _actions(d.Key) = act
            AddHandler b.Click, Sub(s As Object, e As EventArgs) act()
            _bar.Controls.Add(b)
            If d.Key = "delete" Then btnDelete = b
            x += d.Width + 8
        Next
    End Sub

    ' ====================== konstruksi UI ======================

    Protected Sub New(title As String, breadcrumb As String, icon As String)
        MyBase.New(title, breadcrumb, icon)

        ' --- toolbar ---
        Dim bar As New Panel()
        bar.Dock = DockStyle.Top
        bar.Height = 52
        bar.BackColor = Theme.PageBg

        _bar = bar

        Dim right As New Panel()
        right.Dock = DockStyle.Right
        right.Width = 410
        right.BackColor = Theme.PageBg
        txtSearch.SetBounds(0, 4, 270, 28)
        txtSearch.Font = Theme.UiFont(10)
        txtSearch.BorderStyle = BorderStyle.FixedSingle
        txtSearch.PlaceholderText = "Cari...  (Ctrl+F)"
        cmbFilter.SetBounds(282, 4, 120, 28)
        cmbFilter.Font = Theme.UiFont(10)
        cmbFilter.DropDownStyle = ComboBoxStyle.DropDownList
        right.Controls.Add(txtSearch)
        right.Controls.Add(cmbFilter)
        bar.Controls.Add(right)
        _rightPanel = right

        ' --- kartu tabel + pager ---
        Dim card As New Panel()
        card.Dock = DockStyle.Fill
        card.BackColor = Theme.Surface
        card.Padding = New Padding(1)
        UiHelper.CardBorder(card)

        Dim pager As New Panel()
        pager.Dock = DockStyle.Bottom
        pager.Height = 44
        pager.BackColor = Theme.Surface

        lblInfo.Dock = DockStyle.Left
        lblInfo.Width = 260
        lblInfo.AutoSize = False
        lblInfo.TextAlign = ContentAlignment.MiddleLeft
        lblInfo.Padding = New Padding(14, 0, 0, 0)
        lblInfo.ForeColor = Theme.TextMuted
        lblInfo.Font = Theme.UiFont(9)

        Dim navPanel As New Panel()
        navPanel.Dock = DockStyle.Right
        navPanel.Width = 260
        navPanel.BackColor = Theme.Surface
        ConfigNav(btnFirst, ChrW(&HAB).ToString(), 14)
        ConfigNav(btnPrev, ChrW(&H2039).ToString(), 52)
        lblPage.SetBounds(90, 8, 70, 28)
        lblPage.TextAlign = ContentAlignment.MiddleCenter
        lblPage.Font = Theme.UiFont(9.5F)
        lblPage.ForeColor = Theme.TextDark
        ConfigNav(btnNext, ChrW(&H203A).ToString(), 164)
        ConfigNav(btnLast, ChrW(&HBB).ToString(), 202)
        navPanel.Controls.Add(btnFirst)
        navPanel.Controls.Add(btnPrev)
        navPanel.Controls.Add(lblPage)
        navPanel.Controls.Add(btnNext)
        navPanel.Controls.Add(btnLast)

        pager.Controls.Add(navPanel)
        pager.Controls.Add(lblInfo)

        grid.Dock = DockStyle.Fill
        card.Controls.Add(grid)
        card.Controls.Add(pager)

        Body.Controls.Add(card)
        Body.Controls.Add(bar)
    End Sub

    Private Sub ConfigButton(btn As Button, text As String, x As Integer, w As Integer, primary As Boolean)
        btn.SetBounds(x, 0, w, 36)
        btn.Text = text
        btn.FlatStyle = FlatStyle.Flat
        btn.Cursor = Cursors.Hand
        btn.Font = Theme.UiFont(9.5F)
        If primary Then
            UiHelper.StyleButton(btn, Theme.Brown, Color.White)
            btn.Font = Theme.UiFont(9.5F, FontStyle.Bold)
        Else
            btn.BackColor = Theme.Surface
            btn.ForeColor = Theme.TextDark
            btn.FlatAppearance.BorderColor = Theme.BorderGray
            btn.FlatAppearance.BorderSize = 1
        End If
    End Sub

    Private Sub ConfigNav(btn As Button, text As String, x As Integer)
        btn.SetBounds(x, 8, 34, 28)
        btn.Text = text
        btn.FlatStyle = FlatStyle.Flat
        btn.FlatAppearance.BorderSize = 0
        btn.BackColor = Theme.Surface
        btn.ForeColor = Theme.Gold
        btn.Font = Theme.UiFont(13, FontStyle.Bold)
        btn.Cursor = Cursors.Hand
    End Sub

    Private Sub ConfigureGrid()
        UiHelper.EnableDoubleBuffer(grid)
        grid.AllowUserToAddRows = False
        grid.AllowUserToDeleteRows = False
        grid.AllowUserToResizeRows = False
        grid.ReadOnly = True
        grid.MultiSelect = False
        grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect
        grid.RowHeadersVisible = False
        grid.AutoGenerateColumns = False
        grid.BackgroundColor = Theme.Surface
        grid.BorderStyle = BorderStyle.None
        grid.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal
        grid.GridColor = Theme.GridLine
        grid.Font = Theme.UiFont(9.5F)
        grid.EnableHeadersVisualStyles = False
        grid.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None
        grid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing
        grid.ColumnHeadersHeight = 40
        grid.ColumnHeadersDefaultCellStyle.BackColor = Theme.Surface
        grid.ColumnHeadersDefaultCellStyle.ForeColor = Theme.TextDark
        grid.ColumnHeadersDefaultCellStyle.SelectionBackColor = Theme.Surface
        grid.ColumnHeadersDefaultCellStyle.SelectionForeColor = Theme.TextDark
        grid.ColumnHeadersDefaultCellStyle.Font = Theme.UiFont(9.5F, FontStyle.Bold)
        grid.DefaultCellStyle.BackColor = Theme.Surface
        grid.DefaultCellStyle.ForeColor = Theme.TextDark
        grid.DefaultCellStyle.SelectionBackColor = Theme.SelectionGold
        grid.DefaultCellStyle.SelectionForeColor = Theme.TextDark
        grid.RowTemplate.Height = RowHeight
        grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
    End Sub

    ' ====================== helper kolom untuk halaman turunan ======================

    Protected Sub AddTextColumn(dataName As String, header As String,
                                Optional weight As Single = 100.0F,
                                Optional align As DataGridViewContentAlignment = DataGridViewContentAlignment.MiddleLeft,
                                Optional minWidth As Integer = 60,
                                Optional format As String = "")
        Dim c As New DataGridViewTextBoxColumn()
        c.DataPropertyName = dataName
        c.Name = dataName
        c.HeaderText = header
        c.FillWeight = weight
        c.MinimumWidth = minWidth
        c.SortMode = DataGridViewColumnSortMode.NotSortable
        c.DefaultCellStyle.Alignment = align
        c.HeaderCell.Style.Alignment = align
        If format <> "" Then
            c.DefaultCellStyle.Format = format
            c.DefaultCellStyle.FormatProvider = New CultureInfo("id-ID")
        End If
        grid.Columns.Add(c)
    End Sub

    Protected Sub AddImageColumn(dataName As String, header As String, width As Integer)
        Dim c As New DataGridViewImageColumn()
        c.DataPropertyName = dataName
        c.Name = dataName
        c.HeaderText = header
        c.ImageLayout = DataGridViewImageCellLayout.Zoom
        c.AutoSizeMode = DataGridViewAutoSizeColumnMode.None
        c.Width = width
        c.SortMode = DataGridViewColumnSortMode.NotSortable
        c.DefaultCellStyle.NullValue = Nothing
        c.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter
        c.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleCenter
        grid.Columns.Add(c)
    End Sub

    ' ====================== siklus hidup ======================

    Protected Overrides Sub OnLoad(e As EventArgs)
        MyBase.OnLoad(e)
        If _loaded Then Return
        _loaded = True
        BeginInvoke(New Action(Sub() grid.Focus()))

        ConfigureGrid()
        AddTextColumn("no", "No", 6.0F, DataGridViewContentAlignment.MiddleCenter, 50)
        SetupColumns()

        cmbFilter.Items.Add("Aktif")
        cmbFilter.Items.Add("Non Aktif")
        cmbFilter.SelectedIndex = 0

        BuildToolbar()
        If Not ShowActiveFilter Then
            cmbFilter.Visible = False
            _rightPanel.Width = 290
        End If
        _searchTimer.Interval = 350

        AddHandler grid.CellPainting, AddressOf Grid_CellPainting
        AddHandler grid.CellFormatting, AddressOf Grid_CellFormatting
        AddHandler grid.KeyDown, AddressOf Grid_KeyDown
        AddHandler grid.Paint, AddressOf Grid_PaintEmpty
        AddHandler grid.DataError, Sub(s As Object, ev As DataGridViewDataErrorEventArgs) ev.ThrowException = False
        AddHandler grid.CellDoubleClick, Sub(s As Object, ev As DataGridViewCellEventArgs) If ev.RowIndex >= 0 Then OnRowActivated()
        AddHandler btnFirst.Click, Sub(s As Object, ev As EventArgs) GoPage(1)
        AddHandler btnPrev.Click, Sub(s As Object, ev As EventArgs) GoPage(_page - 1)
        AddHandler btnNext.Click, Sub(s As Object, ev As EventArgs) GoPage(_page + 1)
        AddHandler btnLast.Click, Sub(s As Object, ev As EventArgs) GoPage(TotalPages())
        AddHandler txtSearch.TextChanged, Sub(s As Object, ev As EventArgs)
                                              _searchTimer.Stop()
                                              _searchTimer.Start()
                                          End Sub
        AddHandler _searchTimer.Tick, Sub(s As Object, ev As EventArgs)
                                          _searchTimer.Stop()
                                          ReloadData(False)
                                      End Sub
        AddHandler cmbFilter.SelectedIndexChanged, Sub(s As Object, ev As EventArgs)
                                                       If btnDelete IsNot Nothing Then btnDelete.Text = If(IsActiveView(), "Hapus", "Pulihkan")
                                                       ReloadData(False)
                                                   End Sub

        ReloadData(False)
    End Sub

    Protected Overrides Sub Dispose(disposing As Boolean)
        If disposing Then
            _searchTimer.Dispose()
        End If
        MyBase.Dispose(disposing)
    End Sub

    Protected Function IsActiveView() As Boolean
        Return cmbFilter.SelectedIndex <= 0
    End Function

    ' ====================== data & paging ======================

    Protected Sub ReloadData(keepPage As Boolean)
        Try
            _all = Query(txtSearch.Text.Trim(), IsActiveView())
        Catch ex As Exception
            _all = New DataTable()
            UiHelper.ShowError("Gagal memuat data:" & vbCrLf & ex.Message)
        End Try
        If Not keepPage Then _page = 1
        ShowPage()
    End Sub

    Private Function TotalPages() As Integer
        Return Math.Max(1, CInt(Math.Ceiling(_all.Rows.Count / CDbl(PageSize))))
    End Function

    Private Sub GoPage(p As Integer)
        _page = p
        ShowPage()
    End Sub

    Private Sub ShowPage()
        Dim total As Integer = _all.Rows.Count
        Dim pages As Integer = TotalPages()
        If _page > pages Then _page = pages
        If _page < 1 Then _page = 1

        Dim startIdx As Integer = (_page - 1) * PageSize
        Dim endIdx As Integer = Math.Min(startIdx + PageSize, total)

        Dim pageTable As DataTable = _all.Clone()
        pageTable.Columns.Add("no", GetType(Integer))
        For i As Integer = startIdx To endIdx - 1
            Dim nr As DataRow = pageTable.Rows.Add(_all.Rows(i).ItemArray)
            nr("no") = i + 1
        Next
        OnPageLoaded(pageTable)

        grid.DataSource = pageTable
        grid.ClearSelection()
        grid.CurrentCell = Nothing

        If total = 0 Then
            lblInfo.Text = "0 - 0 dari 0"
        Else
            lblInfo.Text = (startIdx + 1).ToString() & " - " & endIdx.ToString() & " dari " & total.ToString()
        End If
        lblPage.Text = _page.ToString() & " dari " & pages.ToString()
        btnFirst.Enabled = _page > 1
        btnPrev.Enabled = _page > 1
        btnNext.Enabled = _page < pages
        btnLast.Enabled = _page < pages
    End Sub

    ''' <summary>Id baris terpilih, atau 0 bila belum ada yang dipilih.</summary>
    Protected Function SelectedId() As Integer
        If grid.CurrentRow Is Nothing Then Return 0
        Dim drv As DataRowView = TryCast(grid.CurrentRow.DataBoundItem, DataRowView)
        If drv Is Nothing Then Return 0
        Return Convert.ToInt32(drv("id"))
    End Function

    ' ====================== aksi ======================

    Protected Sub DoAdd()
        If ShowEditor(0) Then
            AuditLog.Catat("TAMBAH", TableName)
            Toast.Success(Me, "Data berhasil ditambahkan")
            ReloadData(False)
        End If
    End Sub

    Protected Sub DoUpdate()
        Dim id As Integer = SelectedId()
        If id = 0 Then
            Toast.Info(Me, "Pilih data terlebih dahulu")
            Return
        End If
        If ShowEditor(id) Then
            AuditLog.Catat("UBAH", TableName & " #" & id.ToString())
            Toast.Success(Me, "Data berhasil diperbarui")
            ReloadData(True)
        End If
    End Sub

    Protected Sub DoDelete()
        Dim id As Integer = SelectedId()
        If id = 0 Then
            Toast.Info(Me, "Pilih data terlebih dahulu")
            Return
        End If

        Try
            If UseHardDelete Then
                Dim why As String = CanDelete(id)
                If why IsNot Nothing Then
                    UiHelper.ShowInfo(why, "Tidak dapat dihapus")
                    Return
                End If
                If Not UiHelper.Confirm("Yakin ingin menghapus data ini?", "Hapus Data") Then Return
                Db.Execute("DELETE FROM " & TableName & " WHERE id = @id", Db.P("@id", id))
                AuditLog.Catat("HAPUS", TableName & " #" & id.ToString())
                Toast.Success(Me, "Data berhasil dihapus")
            ElseIf IsActiveView() Then
                Dim why As String = CanDelete(id)
                If why IsNot Nothing Then
                    UiHelper.ShowInfo(why, "Tidak dapat dihapus")
                    Return
                End If
                If Not UiHelper.Confirm("Yakin ingin menghapus data ini?", "Hapus Data") Then Return
                Db.Execute("UPDATE " & TableName & " SET is_active = 0 WHERE id = @id", Db.P("@id", id))
                AuditLog.Catat("HAPUS", TableName & " #" & id.ToString())
                Toast.Success(Me, "Data berhasil dihapus")
            Else
                If Not UiHelper.Confirm("Aktifkan kembali data ini?", "Pulihkan Data") Then Return
                Db.Execute("UPDATE " & TableName & " SET is_active = 1 WHERE id = @id", Db.P("@id", id))
                AuditLog.Catat("PULIHKAN", TableName & " #" & id.ToString())
                Toast.Success(Me, "Data berhasil diaktifkan kembali")
            End If
            ReloadData(True)
        Catch ex As Exception
            UiHelper.ShowError(ex.Message, "Gagal")
        End Try
    End Sub

    Protected Sub DoExport()
        If _all.Rows.Count = 0 Then
            Toast.Warning(Me, "Tidak ada data untuk diekspor")
            Return
        End If

        Dim cols As New List(Of ExportColumn)()
        For Each c As DataGridViewColumn In grid.Columns
            If c.DataPropertyName = "no" OrElse TypeOf c Is DataGridViewImageColumn Then Continue For
            cols.Add(New ExportColumn(c.HeaderText, c.DataPropertyName, c.DefaultCellStyle.Format <> ""))
        Next

        Using dlg As New SaveFileDialog()
            dlg.Title = "Simpan File Excel"
            dlg.Filter = "File Excel (*.xlsx)|*.xlsx"
            dlg.FileName = ExportName & ".xlsx"
            dlg.InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments)
            dlg.OverwritePrompt = True
            If dlg.ShowDialog(FindForm()) <> DialogResult.OK Then Return

            Try
                ExcelExporter.Save(dlg.FileName, ExportName, _all, cols)
            Catch ex As Exception
                UiHelper.ShowError("Gagal menyimpan file (tutup dulu bila file sedang terbuka di Excel):" & vbCrLf & ex.Message)
                Return
            End Try
            Toast.Success(Me, "Data berhasil diekspor")
            Try
                Process.Start(New ProcessStartInfo(dlg.FileName) With {.UseShellExecute = True})
            Catch
                ' tidak masalah bila Excel tidak terpasang
            End Try
        End Using
    End Sub

    ' ====================== shortcut keyboard ======================

    Private Function RunAction(key As String) As Boolean
        Dim a As Action = Nothing
        If _actions.TryGetValue(key, a) AndAlso a IsNot Nothing Then
            a()
            Return True
        End If
        Return False
    End Function

    ''' <summary>Ctrl+F cari, Ctrl+N tambah, F5 muat ulang (aktif selama fokus ada di halaman ini).</summary>
    Protected Overrides Function ProcessCmdKey(ByRef msg As Message, keyData As Keys) As Boolean
        Select Case keyData
            Case Keys.Control Or Keys.F
                txtSearch.Focus()
                txtSearch.SelectAll()
                Return True
            Case Keys.Control Or Keys.N
                If RunAction("add") Then Return True
            Case Keys.F5
                ReloadData(True)
                Return True
        End Select
        Return MyBase.ProcessCmdKey(msg, keyData)
    End Function

    ''' <summary>Di tabel: Enter = buka/ubah baris terpilih, Delete = hapus.</summary>
    Private Sub Grid_KeyDown(sender As Object, e As KeyEventArgs)
        If e.KeyCode = Keys.Enter AndAlso grid.CurrentRow IsNot Nothing Then
            e.Handled = True
            e.SuppressKeyPress = True
            OnRowActivated()
        ElseIf e.KeyCode = Keys.Delete Then
            If RunAction("delete") Then e.Handled = True
        End If
    End Sub

    ' ====================== tampilan kode, data kosong, badge ======================

    ''' <summary>Kolom kode (status, tipe, suhu, metode) tampil dalam bahasa Indonesia; data di database tetap kode aslinya.</summary>
    Private Sub Grid_CellFormatting(sender As Object, e As DataGridViewCellFormattingEventArgs)
        If e.RowIndex < 0 OrElse e.ColumnIndex < 0 OrElse e.Value Is Nothing Then Return
        If Not UiText.IsCodeColumn(grid.Columns(e.ColumnIndex).DataPropertyName) Then Return
        e.Value = UiText.Display(Convert.ToString(e.Value))
        e.FormattingApplied = True
    End Sub

    Private Sub Grid_PaintEmpty(sender As Object, e As PaintEventArgs)
        If grid.RowCount > 0 Then Return
        Dim top As Integer = grid.ColumnHeadersHeight
        Dim area As New Rectangle(0, top, grid.ClientSize.Width, Math.Max(0, grid.ClientSize.Height - top))
        Dim q As String = txtSearch.Text.Trim()
        Dim msg As String = If(q <> "", "Tidak ada data yang cocok dengan """ & q & """", "Belum ada data")
        TextRenderer.DrawText(e.Graphics, msg, Theme.UiFont(10.5F), area, Theme.TextMuted,
                              TextFormatFlags.HorizontalCenter Or TextFormatFlags.VerticalCenter Or TextFormatFlags.EndEllipsis)
    End Sub

    ' ====================== badge status ======================

    Private Sub Grid_CellPainting(sender As Object, e As DataGridViewCellPaintingEventArgs)
        If e.RowIndex < 0 OrElse e.ColumnIndex < 0 Then Return
        If Not BadgeColumns.Contains(grid.Columns(e.ColumnIndex).DataPropertyName) Then Return

        e.Paint(e.CellBounds, DataGridViewPaintParts.Background Or DataGridViewPaintParts.Border)
        Dim txt As String = Convert.ToString(e.FormattedValue)
        If Not String.IsNullOrEmpty(txt) Then
            Dim k As Single = grid.DeviceDpi / 96.0F
            Dim sz As Size = TextRenderer.MeasureText(txt, _badgeFont)
            Dim w As Integer = sz.Width + CInt(18 * k)
            Dim h As Integer = CInt(22 * k)
            Dim r As New Rectangle(e.CellBounds.X + (e.CellBounds.Width - w) \ 2,
                                   e.CellBounds.Y + (e.CellBounds.Height - h) \ 2, w, h)
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias
            Using path As GraphicsPath = UiHelper.RoundedPath(r, CInt(5 * k))
                Using br As New SolidBrush(BadgeColor(Convert.ToString(e.Value)))
                    e.Graphics.FillPath(br, path)
                End Using
            End Using
            TextRenderer.DrawText(e.Graphics, txt, _badgeFont, r, Color.White,
                                  TextFormatFlags.HorizontalCenter Or TextFormatFlags.VerticalCenter)
        End If
        e.Handled = True
    End Sub

End Class


''' <summary>Definisi satu tombol di toolbar halaman daftar.</summary>
Public Class ToolbarButton
    Public Property Key As String
    Public Property Text As String
    Public Property Primary As Boolean
    Public Property Width As Integer
    Public Property OnClick As Action
    Public Property Control As Control

    ''' <summary>Elemen kustom di toolbar (mis. tombol pilih rentang tanggal).</summary>
    Public Sub New(key As String, ctl As Control, width As Integer)
        Me.Key = key
        Me.Control = ctl
        Me.Width = width
    End Sub

    Public Sub New(key As String, text As String, primary As Boolean, width As Integer, onClick As Action)
        Me.Key = key
        Me.Text = text
        Me.Primary = primary
        Me.Width = width
        Me.OnClick = onClick
    End Sub
End Class
