Imports System.Data
Imports System.Globalization
Imports System.Windows.Forms

Public Class FrmDiscountEditor
    Inherits FrmDialogBase

    Private ReadOnly _id As Integer
    Private ReadOnly txtNama As New TextBox()
    Private ReadOnly cmbType As New ComboBox()
    Private ReadOnly txtValue As New TextBox()
    Private ReadOnly lblHint As Label

    Public Sub New(id As Integer)
        MyBase.New(If(id = 0, "Tambah Diskon", "Perbarui Diskon"), 460, If(id = 0, "Simpan", "Perbarui"))
        _id = id

        txtNama.PlaceholderText = "Contoh: Diskon Member 10%"
        txtNama.MaxLength = 100
        cmbType.DropDownStyle = ComboBoxStyle.DropDownList
        cmbType.Items.Add(UiText.Entry("PERCENT"))
        cmbType.Items.Add(UiText.Entry("FIXED"))
        cmbType.SelectedIndex = 0
        txtValue.MaxLength = 12
        AddHandler txtValue.KeyPress, Sub(s As Object, e As KeyPressEventArgs) If Not Char.IsControl(e.KeyChar) AndAlso Not Char.IsDigit(e.KeyChar) AndAlso e.KeyChar <> "."c AndAlso e.KeyChar <> ","c Then e.Handled = True

        AddRow("Nama Diskon", txtNama)
        AddRow("Tipe", cmbType)
        AddRow("Nilai", txtValue)
        lblHint = UiHelper.NewLabel("", FieldX, 0, 260, 22, Theme.UiFont(8.5F), Theme.TextMuted)
        AddRow("", lblHint, 22)
        FinishLayout()

        AddHandler cmbType.SelectedIndexChanged, Sub(s As Object, e As EventArgs) UpdateHint()
        UpdateHint()

        If id <> 0 Then
            Dim dt As DataTable = Db.QueryTable("SELECT nama_discount, type, value FROM discounts WHERE id = @id", Db.P("@id", id))
            If dt.Rows.Count > 0 Then
                txtNama.Text = dt.Rows(0)("nama_discount").ToString()
                UiText.SelectCode(cmbType, dt.Rows(0)("type").ToString())
                txtValue.Text = Convert.ToDecimal(dt.Rows(0)("value")).ToString("0.##", CultureInfo.InvariantCulture)
            End If
        End If
    End Sub

    Private Sub UpdateHint()
        If UiText.CodeOf(cmbType) = "PERCENT" Then
            txtValue.PlaceholderText = "Contoh: 10"
            lblHint.Text = "Persen dari subtotal (1 - 100)"
        Else
            txtValue.PlaceholderText = "Contoh: 10000"
            lblHint.Text = "Potongan tetap dalam rupiah"
        End If
    End Sub

    Protected Overrides Function OnSave() As Boolean
        Dim nama As String = txtNama.Text.Trim()
        If nama = "" Then
            Toast.Warning(Me, "Nama diskon wajib diisi.")
            txtNama.Focus()
            Return False
        End If

        Dim type As String = UiText.CodeOf(cmbType)
        Dim value As Decimal
        If type = "PERCENT" Then
            If Not NumberHelper.TryParseDecimal(txtValue.Text, value) OrElse value <= 0 OrElse value > 100 Then
                Toast.Warning(Me, "Untuk tipe Persen, nilai harus antara 0 sampai 100.")
                txtValue.Focus()
                Return False
            End If
        Else
            If Not NumberHelper.TryParseDigits(txtValue.Text, value) OrElse value <= 0 Then
                Toast.Warning(Me, "Untuk tipe Nominal, nilai harus berupa nominal rupiah lebih dari 0.")
                txtValue.Focus()
                Return False
            End If
        End If

        If _id = 0 Then
            Db.Execute("INSERT INTO discounts (nama_discount, type, value) VALUES (@n, @t, @v)",
                       Db.P("@n", nama), Db.P("@t", type), Db.P("@v", value))
        Else
            Db.Execute("UPDATE discounts SET nama_discount = @n, type = @t, value = @v WHERE id = @id",
                       Db.P("@n", nama), Db.P("@t", type), Db.P("@v", value), Db.P("@id", _id))
        End If
        Return True
    End Function

End Class
