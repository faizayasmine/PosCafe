Imports System.Data
Imports System.Drawing
Imports System.Globalization
Imports System.Windows.Forms

Public Class FrmMenuEditor
    Inherits FrmDialogBase

    Private ReadOnly _id As Integer
    Private ReadOnly cmbKategori As New ComboBox()
    Private ReadOnly txtNama As New TextBox()
    Private ReadOnly cmbTipe As New ComboBox()
    Private ReadOnly cmbSuhu As New ComboBox()
    Private ReadOnly txtHarga As New TextBox()
    Private ReadOnly txtStok As New TextBox()
    Private ReadOnly pic As New PictureBox()
    Private _currentRel As String = ""
    Private _pickedFile As String = ""

    Public Sub New(id As Integer)
        MyBase.New(If(id = 0, "Tambah Menu", "Perbarui Menu"), 460, If(id = 0, "Simpan", "Perbarui"))
        _id = id

        ' --- data menu (bila edit) ---
        Dim data As DataRow = Nothing
        If id <> 0 Then
            Dim dt As DataTable = Db.QueryTable("SELECT * FROM menus WHERE id = @id", Db.P("@id", id))
            If dt.Rows.Count > 0 Then data = dt.Rows(0)
        End If
        Dim curCat As Integer = 0
        If data IsNot Nothing Then curCat = Convert.ToInt32(data("category_id"))

        ' --- isi pilihan ---
        cmbKategori.DropDownStyle = ComboBoxStyle.DropDownList
        cmbKategori.Items.Add(New ComboItem(0, "Pilih Kategori"))
        Dim cats As DataTable = Db.QueryTable(
            "SELECT id, nama_kategori FROM categories ORDER BY id")
        For Each r As DataRow In cats.Rows
            cmbKategori.Items.Add(New ComboItem(Convert.ToInt32(r("id")), r("nama_kategori").ToString()))
        Next
        cmbKategori.SelectedIndex = 0

        FillCombo(cmbTipe, "Pilih Tipe", "DRINK", "FOOD")
        FillCombo(cmbSuhu, "Pilih Suhu (khusus minuman)", "HOT", "COLD")
        AddHandler cmbTipe.SelectedIndexChanged, Sub(s As Object, e As EventArgs) UpdateSuhuState()

        txtNama.PlaceholderText = "Masukkan nama menu"
        txtNama.MaxLength = 100
        txtHarga.PlaceholderText = "Masukkan harga"
        txtHarga.MaxLength = 10
        AddHandler txtHarga.KeyPress, Sub(s As Object, e As KeyPressEventArgs) If Not Char.IsControl(e.KeyChar) AndAlso Not Char.IsDigit(e.KeyChar) Then e.Handled = True
        txtStok.PlaceholderText = "Masukkan stok"
        txtStok.MaxLength = 6
        AddHandler txtStok.KeyPress, Sub(s As Object, e As KeyPressEventArgs) If Not Char.IsControl(e.KeyChar) AndAlso Not Char.IsDigit(e.KeyChar) Then e.Handled = True

        ' --- gambar ---
        Dim imgHost As New Panel()
        pic.SetBounds(0, 0, 100, 100)
        pic.BorderStyle = BorderStyle.FixedSingle
        pic.SizeMode = PictureBoxSizeMode.Zoom
        pic.Image = ImageStore.Placeholder(100, 100)
        Dim btnPick As New Button()
        btnPick.SetBounds(108, 0, 34, 30)
        btnPick.Text = Char.ConvertFromUtf32(&H1F50D)
        btnPick.FlatStyle = FlatStyle.Flat
        btnPick.FlatAppearance.BorderColor = Theme.BorderGray
        btnPick.BackColor = Theme.Surface
        btnPick.Font = Theme.IconFont(10)
        btnPick.Cursor = Cursors.Hand
        AddHandler btnPick.Click, Sub(s As Object, e As EventArgs) PickImage()
        imgHost.Controls.Add(pic)
        imgHost.Controls.Add(btnPick)

        AddRow("Kategori", cmbKategori)
        AddRow("Nama Menu", txtNama)
        AddRow("Tipe Menu", cmbTipe)
        AddRow("Suhu", cmbSuhu)
        AddRow("Harga", txtHarga)
        AddRow("Stok", txtStok)
        AddRow("Gambar", imgHost, 104)
        FinishLayout()

        ' --- isi nilai (bila edit) ---
        If data IsNot Nothing Then
            For i As Integer = 0 To cmbKategori.Items.Count - 1
                If DirectCast(cmbKategori.Items(i), ComboItem).Value = curCat Then cmbKategori.SelectedIndex = i
            Next
            txtNama.Text = data("nama_menu").ToString()
            UiText.SelectCode(cmbTipe, data("tipe").ToString())
            UpdateSuhuState()
            If Not IsDBNull(data("suhu")) Then UiText.SelectCode(cmbSuhu, data("suhu").ToString())
            txtHarga.Text = Convert.ToDecimal(data("harga")).ToString("0", CultureInfo.InvariantCulture)
            txtStok.Text = Convert.ToInt32(data("stok")).ToString(CultureInfo.InvariantCulture)
            If Not IsDBNull(data("gambar")) Then _currentRel = data("gambar").ToString()
            Dim existing As Image = ImageStore.LoadImage(_currentRel)
            If existing IsNot Nothing Then
                pic.Image = ImageStore.FitImage(existing, 100, 100)
                existing.Dispose()
            End If
        Else
            UpdateSuhuState()
        End If
    End Sub

    Private Sub UpdateSuhuState()
        Dim isDrink As Boolean = (UiText.CodeOf(cmbTipe) = "DRINK")
        cmbSuhu.Enabled = isDrink
        If Not isDrink AndAlso cmbSuhu.Items.Count > 0 Then cmbSuhu.SelectedIndex = 0
    End Sub

    Private Shared Sub FillCombo(cmb As ComboBox, ParamArray items() As String)
        cmb.DropDownStyle = ComboBoxStyle.DropDownList
        cmb.Items.Add(New CodeItem("", items(0)))
        For i As Integer = 1 To items.Length - 1
            cmb.Items.Add(UiText.Entry(items(i)))
        Next
        cmb.SelectedIndex = 0
    End Sub

    Private Sub PickImage()
        Using dlg As New OpenFileDialog()
            dlg.Title = "Pilih Gambar Menu"
            dlg.Filter = "Gambar (*.jpg;*.jpeg;*.png;*.bmp;*.gif)|*.jpg;*.jpeg;*.png;*.bmp;*.gif|Semua file (*.*)|*.*"
            If dlg.ShowDialog(Me) <> DialogResult.OK Then Return
            Dim img As Image = ImageStore.LoadFile(dlg.FileName)
            If img Is Nothing Then
                Toast.Warning(Me, "File bukan gambar yang valid.")
                Return
            End If
            pic.Image = ImageStore.FitImage(img, 100, 100)
            img.Dispose()
            _pickedFile = dlg.FileName
        End Using
    End Sub

    Protected Overrides Function OnSave() As Boolean
        Dim cat As ComboItem = TryCast(cmbKategori.SelectedItem, ComboItem)
        If cat Is Nothing OrElse cat.Value = 0 Then
            Toast.Warning(Me, "Pilih kategori terlebih dahulu.")
            Return False
        End If
        Dim nama As String = txtNama.Text.Trim()
        If nama = "" Then
            Toast.Warning(Me, "Nama menu wajib diisi.")
            txtNama.Focus()
            Return False
        End If
        If cmbTipe.SelectedIndex <= 0 Then
            Toast.Warning(Me, "Pilih tipe menu.")
            Return False
        End If
        Dim tipe As String = UiText.CodeOf(cmbTipe)
        If tipe = "DRINK" AndAlso cmbSuhu.SelectedIndex <= 0 Then
            Toast.Warning(Me, "Pilih suhu untuk menu minuman.")
            Return False
        End If

        Dim digits As String = New String(txtHarga.Text.Where(Function(ch) Char.IsDigit(ch)).ToArray())
        Dim harga As Decimal
        If digits = "" OrElse Not Decimal.TryParse(digits, NumberStyles.None, CultureInfo.InvariantCulture, harga) OrElse harga <= 0 Then
            Toast.Warning(Me, "Harga harus berupa angka lebih dari 0.")
            txtHarga.Focus()
            Return False
        End If

        Dim stokDigits As String = New String(txtStok.Text.Where(Function(ch) Char.IsDigit(ch)).ToArray())
        Dim stok As Integer
        If stokDigits = "" OrElse Not Integer.TryParse(stokDigits, NumberStyles.None, CultureInfo.InvariantCulture, stok) OrElse stok < 0 Then
            Toast.Warning(Me, "Stok harus berupa angka 0 atau lebih.")
            txtStok.Focus()
            Return False
        End If

        Dim suhuVal As Object = Nothing
        If tipe = "DRINK" Then suhuVal = UiText.CodeOf(cmbSuhu)

        Dim rel As String = _currentRel
        If _pickedFile <> "" Then rel = ImageStore.SaveImage(_pickedFile, nama)
        Dim gambar As Object = Nothing
        If rel <> "" Then gambar = rel

        If _id = 0 Then
            Db.Execute("INSERT INTO menus (category_id, nama_menu, tipe, suhu, harga, stok, gambar) " &
                       "VALUES (@c, @n, @t, @s, @h, @stk, @g)",
                       Db.P("@c", cat.Value), Db.P("@n", nama), Db.P("@t", tipe),
                       Db.P("@s", suhuVal), Db.P("@h", harga),
                       Db.P("@stk", stok), Db.P("@g", gambar))
        Else
            Db.Execute("UPDATE menus SET category_id=@c, nama_menu=@n, tipe=@t, suhu=@s, harga=@h, stok=@stk, gambar=@g " &
                       "WHERE id=@id",
                       Db.P("@c", cat.Value), Db.P("@n", nama), Db.P("@t", tipe),
                       Db.P("@s", suhuVal), Db.P("@h", harga),
                       Db.P("@stk", stok), Db.P("@g", gambar), Db.P("@id", _id))
        End If
        Return True
    End Function

End Class
