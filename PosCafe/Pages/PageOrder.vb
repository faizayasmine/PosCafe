Imports System.Data
Imports System.Drawing
Imports System.Windows.Forms

''' <summary>Halaman Order (kasir): pilih menu per kategori, keranjang, meja, pajak, diskon, lalu bayar.</summary>
Public Class PageOrder
    Inherits PageBase

    ' --- kiri: daftar menu ---
    Private ReadOnly txtSearch As New TextBox()
    Private ReadOnly flowChips As New FlowLayoutPanel()
    Private ReadOnly flowCards As New FlowLayoutPanel()
    Private ReadOnly _cards As New List(Of MenuCard)()
    Private ReadOnly _chips As New List(Of Button)()
    Private _selectedCat As Integer = 0

    ' --- kanan: pesanan berjalan ---
    Private ReadOnly lblOrderNo As Label
    Private ReadOnly txtCustomer As New TextBox()
    Private ReadOnly cmbType As New ComboBox()
    Private ReadOnly btnTable As New Button()
    Private _selectedMejaId As Integer = 0
    Private _selectedMejaNomor As String = ""
    Private ReadOnly pnlItems As New Panel()
    Private ReadOnly lblSubtotal As Label
    Private ReadOnly lblCalc As Label
    Private ReadOnly lblTotal As Label
    Private ReadOnly cmbTax As New ComboBox()
    Private ReadOnly cmbDiscount As New ComboBox()
    Private ReadOnly btnPay As New Button()

    Private ReadOnly _cart As New List(Of CartItem)()
    Private _loaded As Boolean

    Public Sub New()
        MyBase.New("Order Menu", "TRANSAKSI > Order", Icons.Order)

        ' ====================== panel kanan ======================
        Dim pnlRight As New Panel()
        pnlRight.Dock = DockStyle.Right
        pnlRight.Width = 380
        pnlRight.BackColor = Theme.Surface
        UiHelper.CardBorder(pnlRight)

        ' --- bagian atas ---
        Dim pnlTop As New Panel()
        pnlTop.Dock = DockStyle.Top
        pnlTop.Height = 220
        pnlTop.BackColor = Theme.Surface
        pnlTop.Controls.Add(UiHelper.NewLabel("Order Saat Ini", 16, 12, 200, 30, Theme.UiFont(11, FontStyle.Bold), Theme.TextDark))

        Dim btnClear As New Button()
        btnClear.SetBounds(270, 12, 94, 30)
        btnClear.Text = "Hapus Semua"
        btnClear.FlatStyle = FlatStyle.Flat
        btnClear.FlatAppearance.BorderColor = Theme.BorderGray
        btnClear.BackColor = Theme.Surface
        btnClear.Font = Theme.UiFont(9)
        btnClear.Cursor = Cursors.Hand
        AddHandler btnClear.Click, Sub(s As Object, e As EventArgs) ClearCart(True)
        pnlTop.Controls.Add(btnClear)

        lblOrderNo = UiHelper.NewLabel("No. Order: -", 16, 48, 348, 22, Theme.UiFont(9.5F, FontStyle.Bold), Theme.TextDark)
        pnlTop.Controls.Add(lblOrderNo)

        pnlTop.Controls.Add(UiHelper.NewLabel("Pelanggan", 16, 74, 200, 20, Theme.UiFont(9), Theme.TextMuted))
        txtCustomer.SetBounds(16, 96, 348, 28)
        txtCustomer.Font = Theme.UiFont(10)
        txtCustomer.PlaceholderText = "Nama customer..."
        txtCustomer.MaxLength = 100
        pnlTop.Controls.Add(txtCustomer)

        pnlTop.Controls.Add(UiHelper.NewLabel("Tipe Order", 16, 140, 100, 28, Theme.UiFont(9.5F), Theme.TextDark))
        cmbType.SetBounds(120, 140, 244, 28)
        cmbType.Font = Theme.UiFont(10)
        cmbType.DropDownStyle = ComboBoxStyle.DropDownList
        cmbType.Items.Add(UiText.Entry("DINE_IN"))
        cmbType.Items.Add(UiText.Entry("TAKE_AWAY"))
        cmbType.SelectedIndex = 0
        pnlTop.Controls.Add(cmbType)

        pnlTop.Controls.Add(UiHelper.NewLabel("Meja", 16, 178, 100, 28, Theme.UiFont(9.5F), Theme.TextDark))
        btnTable.SetBounds(120, 178, 244, 28)
        btnTable.Font = Theme.UiFont(9.5F)
        btnTable.FlatStyle = FlatStyle.Flat
        btnTable.FlatAppearance.BorderColor = Theme.BorderGray
        btnTable.BackColor = Theme.Surface
        btnTable.ForeColor = Theme.TextDark
        btnTable.TextAlign = ContentAlignment.MiddleLeft
        btnTable.Padding = New Padding(8, 0, 8, 0)
        btnTable.Cursor = Cursors.Hand
        UpdateTableButtonText()
        pnlTop.Controls.Add(btnTable)

        ' --- bagian bawah ---
        Dim pnlBottom As New Panel()
        pnlBottom.Dock = DockStyle.Bottom
        pnlBottom.Height = 232
        pnlBottom.BackColor = Theme.PanelTint

        pnlBottom.Controls.Add(UiHelper.NewLabel("Subtotal", 16, 12, 120, 26, Theme.UiFont(9.5F), Theme.TextDark))
        lblSubtotal = UiHelper.NewLabel("Rp. 0", 160, 12, 204, 26, Theme.UiFont(10), Theme.TextDark, ContentAlignment.MiddleRight)
        pnlBottom.Controls.Add(lblSubtotal)

        pnlBottom.Controls.Add(UiHelper.NewLabel("Pajak", 16, 46, 100, 28, Theme.UiFont(9.5F), Theme.TextDark))
        cmbTax.SetBounds(120, 46, 244, 28)
        cmbTax.Font = Theme.UiFont(10)
        cmbTax.DropDownStyle = ComboBoxStyle.DropDownList
        pnlBottom.Controls.Add(cmbTax)

        pnlBottom.Controls.Add(UiHelper.NewLabel("Diskon", 16, 84, 100, 28, Theme.UiFont(9.5F), Theme.TextDark))
        cmbDiscount.SetBounds(120, 84, 244, 28)
        cmbDiscount.Font = Theme.UiFont(10)
        cmbDiscount.DropDownStyle = ComboBoxStyle.DropDownList
        pnlBottom.Controls.Add(cmbDiscount)

        lblCalc = UiHelper.NewLabel("", 16, 116, 348, 20, Theme.UiFont(8.5F), Theme.TextMuted, ContentAlignment.MiddleRight)
        pnlBottom.Controls.Add(lblCalc)

        pnlBottom.Controls.Add(UiHelper.NewLabel("Total", 16, 140, 100, 34, Theme.UiFont(11, FontStyle.Bold), Theme.TextDark))
        lblTotal = UiHelper.NewLabel("Rp. 0", 140, 140, 224, 34, Theme.UiFont(15, FontStyle.Bold), Theme.TextDark, ContentAlignment.MiddleRight)
        pnlBottom.Controls.Add(lblTotal)

        btnPay.SetBounds(16, 182, 348, 40)
        btnPay.Text = "Bayar  (F2)"
        UiHelper.StyleButton(btnPay, Theme.AccentGreen, Color.White)
        UiHelper.MakeRounded(btnPay, 5)
        pnlBottom.Controls.Add(btnPay)

        ' --- daftar item (tengah) ---
        pnlItems.Dock = DockStyle.Fill
        pnlItems.AutoScroll = True
        UiHelper.EnableDoubleBuffer(pnlItems)
        pnlItems.BackColor = Theme.Surface

        pnlRight.Controls.Add(pnlItems)
        pnlRight.Controls.Add(pnlTop)
        pnlRight.Controls.Add(pnlBottom)

        ' ====================== panel kiri ======================
        Dim pnlLeft As New Panel()
        pnlLeft.Dock = DockStyle.Fill
        pnlLeft.Padding = New Padding(0, 0, 12, 0)
        pnlLeft.BackColor = Theme.PageBg

        flowCards.Dock = DockStyle.Fill
        flowCards.AutoScroll = True
        UiHelper.EnableDoubleBuffer(flowCards)
        flowCards.WrapContents = True
        flowCards.FlowDirection = FlowDirection.LeftToRight
        flowCards.Padding = New Padding(0, 6, 0, 0)
        flowCards.BackColor = Theme.PageBg

        flowChips.Dock = DockStyle.Top
        flowChips.Height = 54
        flowChips.AutoScroll = True
        flowChips.WrapContents = False
        UiHelper.EnableDoubleBuffer(flowChips)
        flowChips.FlowDirection = FlowDirection.LeftToRight
        flowChips.Padding = New Padding(0, 2, 0, 0)
        flowChips.BackColor = Theme.PageBg

        Dim pnlSearch As New Panel()
        pnlSearch.Dock = DockStyle.Top
        pnlSearch.Height = 46
        pnlSearch.BackColor = Theme.PageBg
        txtSearch.SetBounds(0, 2, 340, 28)
        txtSearch.Font = Theme.UiFont(10.5F)
        txtSearch.BorderStyle = BorderStyle.FixedSingle
        txtSearch.PlaceholderText = "Cari menu...  (Ctrl+F)"
        pnlSearch.Controls.Add(txtSearch)

        pnlLeft.Controls.Add(flowCards)
        pnlLeft.Controls.Add(flowChips)
        pnlLeft.Controls.Add(pnlSearch)

        Body.Controls.Add(pnlLeft)
        Body.Controls.Add(pnlRight)
    End Sub

    Protected Overrides Sub OnLoad(e As EventArgs)
        MyBase.OnLoad(e)
        If _loaded Then Return
        _loaded = True
        BeginInvoke(New Action(Sub() txtSearch.Focus()))

        AddHandler txtSearch.TextChanged, Sub(s As Object, ev As EventArgs) ApplyFilter()
        AddHandler cmbType.SelectedIndexChanged, Sub(s As Object, ev As EventArgs) OnTypeChanged()
        AddHandler btnTable.Click, Sub(s As Object, ev As EventArgs) PickTable()
        AddHandler cmbTax.SelectedIndexChanged, Sub(s As Object, ev As EventArgs) UpdateTotals()
        AddHandler cmbDiscount.SelectedIndexChanged, Sub(s As Object, ev As EventArgs) UpdateTotals()
        AddHandler btnPay.Click, Sub(s As Object, ev As EventArgs) DoPay()
        AddHandler flowCards.MouseEnter, Sub(s As Object, ev As EventArgs) flowCards.Focus()
        AddHandler pnlItems.MouseEnter, Sub(s As Object, ev As EventArgs) pnlItems.Focus()

        Try
            LoadOptions()
            LoadMenus()
            RefreshOrderNumber()
        Catch ex As Exception
            UiHelper.ShowError("Gagal memuat data order:" & vbCrLf & ex.Message)
        End Try
        RenderCart()
    End Sub

    ' ====================== data ======================

    Private Sub LoadOptions()
        cmbTax.Items.Clear()
        cmbTax.Items.Add(New TaxOption With {.Id = 0, .Name = "Tanpa Pajak", .Rate = 0D})
        For Each r As DataRow In Db.QueryTable("SELECT id, nama_tax, rate FROM taxes WHERE is_active = 1 ORDER BY id").Rows
            cmbTax.Items.Add(New TaxOption With {.Id = Convert.ToInt32(r("id")), .Name = r("nama_tax").ToString(), .Rate = Convert.ToDecimal(r("rate"))})
        Next
        cmbTax.SelectedIndex = 0

        cmbDiscount.Items.Clear()
        cmbDiscount.Items.Add(New DiscountOption With {.Id = 0, .Name = "Tanpa Diskon", .Type = "PERCENT", .Value = 0D})
        For Each r As DataRow In Db.QueryTable("SELECT id, nama_discount, type, value FROM discounts WHERE is_active = 1 ORDER BY id").Rows
            cmbDiscount.Items.Add(New DiscountOption With {
                .Id = Convert.ToInt32(r("id")), .Name = r("nama_discount").ToString(),
                .Type = r("type").ToString(), .Value = Convert.ToDecimal(r("value"))})
        Next
        cmbDiscount.SelectedIndex = 0
    End Sub

    Private Sub LoadMenus()
        ' chip kategori
        flowChips.Controls.Clear()
        _chips.Clear()
        AddChip("Semua", 0)
        For Each r As DataRow In Db.QueryTable(
            "SELECT id, nama_kategori FROM categories " &
            "WHERE id IN (SELECT category_id FROM menus WHERE is_active = 1) ORDER BY id").Rows
            AddChip(r("nama_kategori").ToString(), Convert.ToInt32(r("id")))
        Next
        _selectedCat = 0
        StyleChips()

        ' kartu menu
        flowCards.SuspendLayout()
        For Each c As MenuCard In _cards
            flowCards.Controls.Remove(c)
            c.Dispose()
        Next
        _cards.Clear()
        Dim dt As DataTable = Db.QueryTable(
            "SELECT mn.id, mn.category_id, c.nama_kategori, mn.nama_menu, mn.harga, mn.stok, mn.gambar " &
            "FROM menus mn JOIN categories c ON c.id = mn.category_id " &
            "WHERE mn.is_active = 1 ORDER BY mn.id")
        For Each r As DataRow In dt.Rows
            Dim card As New MenuCard(r)
            UiHelper.ScaleToDpi(card, UiScale, True)
            AddHandler card.Click, Sub(s As Object, ev As EventArgs) AddToCart(card)
            AddHandler card.MouseEnter, Sub(s As Object, ev As EventArgs) flowCards.Focus()
            _cards.Add(card)
            flowCards.Controls.Add(card)
        Next
        flowCards.ResumeLayout(True)
        ApplyFilter()
    End Sub

    Private Sub PickTable()
        Using dlg As New FrmPilihMeja(_selectedMejaId, True)
            If dlg.ShowDialog(FindForm()) = DialogResult.OK Then
                _selectedMejaId = dlg.SelectedMejaId
                _selectedMejaNomor = dlg.SelectedMejaNomor
                UpdateTableButtonText()
            End If
        End Using
    End Sub

    Private Sub UpdateTableButtonText()
        If Not btnTable.Enabled Then
            btnTable.Text = "Tidak perlu meja (Bawa Pulang)"
            btnTable.ForeColor = Theme.TextMuted
        ElseIf _selectedMejaId > 0 Then
            btnTable.Text = _selectedMejaNomor & "  (Klik untuk ganti)"
            btnTable.ForeColor = Theme.TextDark
        Else
            btnTable.Text = "Pilih Meja..."
            btnTable.ForeColor = Theme.TextMuted
        End If
    End Sub

    Private Sub RefreshOrderNumber()
        Try
            lblOrderNo.Text = "No. Order: " & OrderService.PeekOrderNumber()
        Catch
            lblOrderNo.Text = "No. Order: -"
        End Try
    End Sub

    ' ====================== filter menu ======================

    Private Sub AddChip(text As String, catId As Integer)
        Dim b As New Button()
        b.Text = text
        b.Tag = catId
        b.FlatStyle = FlatStyle.Flat
        b.FlatAppearance.BorderSize = 1
        b.Font = Theme.UiFont(9.5F)
        b.Cursor = Cursors.Hand
        b.Height = CInt(32 * UiScale)
        b.Width = TextRenderer.MeasureText(text, b.Font).Width + CInt(30 * UiScale)
        b.Margin = New Padding(0, 0, CInt(8 * UiScale), 0)
        UiHelper.MakeRounded(b, CInt(15 * UiScale))
        AddHandler b.Click, Sub(s As Object, e As EventArgs) SelectCategory(catId)
        _chips.Add(b)
        flowChips.Controls.Add(b)
    End Sub

    Private Sub SelectCategory(catId As Integer)
        _selectedCat = catId
        StyleChips()
        ApplyFilter()
    End Sub

    Private Sub StyleChips()
        For Each b As Button In _chips
            If CInt(b.Tag) = _selectedCat Then
                b.BackColor = Theme.Gold
                b.ForeColor = Color.White
                b.FlatAppearance.BorderColor = Theme.Gold
            Else
                b.BackColor = Theme.Surface
                b.ForeColor = Theme.TextDark
                b.FlatAppearance.BorderColor = Theme.BorderGray
            End If
        Next
    End Sub

    Private Sub ApplyFilter()
        Dim q As String = txtSearch.Text.Trim().ToLowerInvariant()
        flowCards.SuspendLayout()
        For Each c As MenuCard In _cards
            Dim okCat As Boolean = (_selectedCat = 0 OrElse c.CategoryId = _selectedCat)
            Dim okText As Boolean = (q = "" OrElse c.MenuName.ToLowerInvariant().Contains(q) OrElse c.CategoryName.ToLowerInvariant().Contains(q))
            c.Visible = okCat AndAlso okText
        Next
        flowCards.ResumeLayout(True)
    End Sub

    ' ====================== keranjang ======================

    Private Sub AddToCart(card As MenuCard)
        If Not card.IsAvailable Then
            Toast.Warning(Me, "Stok menu sedang habis")
            Return
        End If
        Dim existing As CartItem = _cart.FirstOrDefault(Function(i) i.MenuId = card.MenuId)
        If existing IsNot Nothing Then
            If existing.Qty >= card.Stok Then
                Toast.Warning(Me, "Stok " & card.MenuName & " tersisa " & card.Stok.ToString())
                Return
            End If
            existing.Qty += 1
        Else
            _cart.Add(New CartItem With {.MenuId = card.MenuId, .Name = card.MenuName, .Category = card.CategoryName, .Price = card.Price, .Qty = 1})
        End If
        RenderCart()
    End Sub

    Private Sub ClearCart(askConfirm As Boolean)
        If askConfirm AndAlso _cart.Count > 0 Then
            If Not UiHelper.Confirm("Kosongkan semua item pesanan?", "Hapus Semua") Then Return
        End If
        _cart.Clear()
        RenderCart()
    End Sub

    ' Render ulang dijadwalkan lewat BeginInvoke agar tombol yang sedang diklik tidak di-dispose di tengah event-nya.
    Private Sub RequestRender()
        BeginInvoke(New MethodInvoker(AddressOf RenderCart))
    End Sub

    Private Sub RenderCart()
        pnlItems.SuspendLayout()
        While pnlItems.Controls.Count > 0
            Dim old As Control = pnlItems.Controls(0)
            pnlItems.Controls.RemoveAt(0)
            old.Dispose()
        End While

        If _cart.Count = 0 Then
            Dim empty As Label = UiHelper.NewLabel("Belum ada item." & vbCrLf & "Klik menu di sebelah kiri untuk menambah.", 0, 20, 340, 60, Theme.UiFont(9.5F), Theme.TextMuted, ContentAlignment.TopCenter)
            UiHelper.ScaleToDpi(empty, UiScale, True)
            pnlItems.Controls.Add(empty)
        Else
            Dim y As Integer = 0
            For Each it As CartItem In _cart
                Dim rowCtl As Panel = BuildRow(it, y)
                UiHelper.ScaleToDpi(rowCtl, UiScale, True)
                pnlItems.Controls.Add(rowCtl)
                y += 128
            Next
        End If
        pnlItems.ResumeLayout(True)
        UpdateTotals()
    End Sub

    Private Function BuildRow(it As CartItem, y As Integer) As Panel
        Dim row As New Panel()
        row.SetBounds(0, y, 340, 128)
        row.BackColor = Theme.Surface
        UiHelper.DrawEdge(row, False)

        row.Controls.Add(UiHelper.NewLabel(it.Name, 14, 8, 220, 22, Theme.UiFont(10, FontStyle.Bold), Theme.TextDark))
        row.Controls.Add(UiHelper.NewLabel(UiHelper.Rupiah(it.LineTotal), 230, 8, 100, 22, Theme.UiFont(10, FontStyle.Bold), Theme.TextDark, ContentAlignment.MiddleRight))
        row.Controls.Add(UiHelper.NewLabel(it.Category, 14, 30, 220, 18, Theme.UiFont(8.5F), Theme.OkGreen))

        Dim btnMinus As Button = QtyButton("-", 14)
        Dim lblQty As Label = UiHelper.NewLabel(it.Qty.ToString(), 44, 54, 36, 28, Theme.UiFont(10, FontStyle.Bold), Theme.TextDark, ContentAlignment.MiddleCenter)
        Dim btnPlus As Button = QtyButton("+", 84)
        AddHandler btnMinus.Click,
            Sub(s As Object, e As EventArgs)
                If it.Qty > 1 Then it.Qty -= 1
                RequestRender()
            End Sub
        AddHandler btnPlus.Click,
            Sub(s As Object, e As EventArgs)
                Dim card As MenuCard = _cards.FirstOrDefault(Function(c) c.MenuId = it.MenuId)
                If card IsNot Nothing AndAlso it.Qty >= card.Stok Then
                    Toast.Warning(Me, "Stok " & it.Name & " tersisa " & card.Stok.ToString())
                    Return
                End If
                it.Qty += 1
                RequestRender()
            End Sub
        row.Controls.Add(btnMinus)
        row.Controls.Add(lblQty)
        row.Controls.Add(btnPlus)

        Dim lblDel As Label = UiHelper.NewLabel(ChrW(&H2715).ToString(), 292, 54, 36, 28,
                                                Theme.SymbolFont(11, FontStyle.Regular),
                                                Theme.ErrorRed, ContentAlignment.MiddleCenter)
        lblDel.Cursor = Cursors.Hand
        AddHandler lblDel.Click,
            Sub(s As Object, e As EventArgs)
                _cart.Remove(it)
                RequestRender()
            End Sub
        row.Controls.Add(lblDel)

        Dim txtNote As New TextBox()
        txtNote.SetBounds(14, 92, 314, 26)
        txtNote.Font = Theme.UiFont(9)
        txtNote.PlaceholderText = "Catatan..."
        txtNote.MaxLength = 255
        txtNote.Text = it.Note
        AddHandler txtNote.TextChanged, Sub(s As Object, e As EventArgs) it.Note = txtNote.Text
        row.Controls.Add(txtNote)

        Return row
    End Function

    Private Function QtyButton(text As String, x As Integer) As Button
        Dim b As New Button()
        b.SetBounds(x, 54, 28, 28)
        b.Text = text
        b.FlatStyle = FlatStyle.Flat
        b.FlatAppearance.BorderColor = Theme.BorderGray
        b.BackColor = Theme.Surface
        b.Font = Theme.UiFont(10, FontStyle.Bold)
        b.Cursor = Cursors.Hand
        b.Padding = New Padding(0)
        Return b
    End Function

    Private Function CurrentTotals() As OrderTotals
        Return OrderService.Calculate(_cart, TryCast(cmbTax.SelectedItem, TaxOption), TryCast(cmbDiscount.SelectedItem, DiscountOption))
    End Function

    Private Sub UpdateTotals()
        Dim t As OrderTotals = CurrentTotals()
        lblSubtotal.Text = UiHelper.Rupiah(t.Subtotal)
        lblCalc.Text = "Pajak " & UiHelper.Rupiah(t.TaxAmount) & "   |   Diskon -" & UiHelper.Rupiah(t.DiscountAmount)
        lblTotal.Text = UiHelper.Rupiah(t.Total)
    End Sub

    Private Sub OnTypeChanged()
        Dim dineIn As Boolean = (UiText.CodeOf(cmbType) = "DINE_IN")
        btnTable.Enabled = dineIn
        If Not dineIn Then
            _selectedMejaId = 0
            _selectedMejaNomor = ""
        End If
        UpdateTableButtonText()
    End Sub

    ' ====================== shortcut keyboard ======================

    ''' <summary>F2 = bayar, Ctrl+F = cari menu (aktif selama fokus ada di halaman ini).</summary>
    Protected Overrides Function ProcessCmdKey(ByRef msg As Message, keyData As Keys) As Boolean
        If keyData = Keys.F2 Then
            DoPay()
            Return True
        ElseIf keyData = (Keys.Control Or Keys.F) Then
            txtSearch.Focus()
            txtSearch.SelectAll()
            Return True
        End If
        Return MyBase.ProcessCmdKey(msg, keyData)
    End Function

    ' ====================== pembayaran ======================

    Private Sub DoPay()
        If _cart.Count = 0 Then
            Toast.Warning(Me, "Pilih menu terlebih dahulu")
            Return
        End If

        Dim orderType As String = UiText.CodeOf(cmbType)
        If orderType = "DINE_IN" AndAlso _selectedMejaId <= 0 Then
            Toast.Warning(Me, "Pilih meja terlebih dahulu")
            PickTable()
            If _selectedMejaId <= 0 Then Return
        End If

        Dim totals As OrderTotals = CurrentTotals()
        Dim tax As TaxOption = TryCast(cmbTax.SelectedItem, TaxOption)
        Dim disc As DiscountOption = TryCast(cmbDiscount.SelectedItem, DiscountOption)
        Dim orderNo As String = ""

        Using dlg As New FrmPayment(totals.Total)
            If dlg.ShowDialog(FindForm()) <> DialogResult.OK Then Return

            Dim o As New NewOrder()
            o.CustomerName = txtCustomer.Text
            o.OrderType = orderType
            If orderType = "DINE_IN" Then o.MejaId = _selectedMejaId
            o.TaxId = If(tax Is Nothing, 0, tax.Id)
            o.DiscountId = If(disc Is Nothing, 0, disc.Id)
            o.Items = New List(Of CartItem)(_cart)
            o.Totals = totals
            o.PayMethod = dlg.Method
            o.Paid = dlg.Paid

            Try
                orderNo = OrderService.SaveOrder(o)
            Catch ex As InvalidOperationException
                Toast.Danger(Me, ex.Message)
                _selectedMejaId = 0
                _selectedMejaNomor = ""
                UpdateTableButtonText()
                Try
                    LoadMenus()
                Catch
                End Try
                Return
            Catch ex As Exception
                UiHelper.ShowError("Gagal menyimpan pesanan:" & vbCrLf & ex.Message)
                Return
            End Try
        End Using

        Toast.Success(Me, "Pesanan " & orderNo & " berhasil dibuat")
        ResetOrder()
    End Sub

    Private Sub ResetOrder()
        _cart.Clear()
        txtCustomer.Clear()
        cmbType.SelectedIndex = 0
        _selectedMejaId = 0
        _selectedMejaNomor = ""
        UpdateTableButtonText()
        cmbTax.SelectedIndex = 0
        cmbDiscount.SelectedIndex = 0
        Try
            LoadMenus()
        Catch
        End Try
        RefreshOrderNumber()
        RenderCart()
    End Sub

End Class
