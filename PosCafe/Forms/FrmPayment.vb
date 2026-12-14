Imports System.Drawing
Imports System.Globalization
Imports System.Windows.Forms

''' <summary>Dialog pembayaran: Total, Metode, Bayar, Kembalian.</summary>
Public Class FrmPayment
    Inherits FrmDialogBase

    Private ReadOnly _total As Decimal
    Private ReadOnly _idn As New CultureInfo("id-ID")
    Private ReadOnly lblTotal As Label
    Private ReadOnly cmbMethod As New ComboBox()
    Private ReadOnly txtBayar As New TextBox()
    Private ReadOnly txtKembali As New TextBox()
    Private _updating As Boolean

    Public Property Method As String = "CASH"
    Public Property Paid As Decimal

    Public Sub New(total As Decimal)
        MyBase.New("Payment", 420, "Submit")
        _total = total

        lblTotal = UiHelper.NewLabel(UiHelper.Rupiah(total), 0, 0, 200, 30, Theme.UiFont(14, FontStyle.Bold), Theme.Brown)
        AddRow("Total", lblTotal)

        cmbMethod.DropDownStyle = ComboBoxStyle.DropDownList
        cmbMethod.Items.AddRange(New Object() {UiText.Entry("CASH"), UiText.Entry("QRIS"), UiText.Entry("DEBIT"), UiText.Entry("TRANSFER")})
        cmbMethod.SelectedIndex = 0
        AddRow("Metode", cmbMethod)

        txtBayar.PlaceholderText = "Masukkan jumlah bayar"
        txtBayar.MaxLength = 14
        AddHandler txtBayar.KeyPress, Sub(s As Object, e As KeyPressEventArgs) If Not Char.IsControl(e.KeyChar) AndAlso Not Char.IsDigit(e.KeyChar) Then e.Handled = True
        AddRow("Bayar", txtBayar)

        txtKembali.ReadOnly = True
        txtKembali.BackColor = Theme.FieldReadOnly
        txtKembali.Text = "0"
        AddRow("Kembalian", txtKembali)

        Dim btnPas As New Button()
        btnPas.Text = "Uang Pas"
        btnPas.FlatStyle = FlatStyle.Flat
        btnPas.FlatAppearance.BorderColor = Theme.BorderGray
        btnPas.BackColor = Theme.Surface
        btnPas.Font = Theme.UiFont(9)
        btnPas.Cursor = Cursors.Hand
        btnPas.TabStop = False
        AddHandler btnPas.Click, Sub(s As Object, e As EventArgs) txtBayar.Text = CDec(_total).ToString("0", CultureInfo.InvariantCulture)
        AddRow("", btnPas, 30)
        btnPas.Width = 110
        FinishLayout()

        AddHandler cmbMethod.SelectedIndexChanged, Sub(s As Object, e As EventArgs) OnMethodChanged()
        AddHandler txtBayar.TextChanged, Sub(s As Object, e As EventArgs) OnBayarChanged()
        AddHandler Me.Shown, Sub(s As Object, e As EventArgs) txtBayar.Focus()
    End Sub

    Private Sub OnMethodChanged()
        Dim isCash As Boolean = (UiText.CodeOf(cmbMethod) = "CASH")
        txtBayar.Enabled = isCash
        If Not isCash Then
            txtBayar.Text = CDec(_total).ToString("0", CultureInfo.InvariantCulture)
        Else
            txtBayar.Clear()
            txtBayar.Focus()
        End If
    End Sub

    Private Sub OnBayarChanged()
        If _updating Then Return
        _updating = True
        Dim paid As Decimal = 0D
        If NumberHelper.TryParseDigits(txtBayar.Text, paid) Then
            txtBayar.Text = paid.ToString("N0", _idn)
            txtBayar.SelectionStart = txtBayar.Text.Length
        Else
            paid = 0D
            txtBayar.Text = ""
        End If
        _updating = False

        Dim kembali As Decimal = paid - _total
        txtKembali.Text = kembali.ToString("N0", _idn)
        txtKembali.ForeColor = If(kembali < 0D, Theme.ErrorRed, Theme.TextDark)
    End Sub

    Protected Overrides Function OnSave() As Boolean
        Dim m As String = UiText.CodeOf(cmbMethod)
        Dim paid As Decimal = 0D
        If m = "CASH" Then
            If Not NumberHelper.TryParseDigits(txtBayar.Text, paid) Then
                Toast.Warning(Me, "Masukkan jumlah uang yang dibayarkan.")
                txtBayar.Focus()
                Return False
            End If
            If paid < _total Then
                Toast.Warning(Me, "Uang yang dibayarkan kurang dari total.")
                txtBayar.Focus()
                Return False
            End If
        Else
            paid = _total
        End If
        Method = m
        Me.Paid = paid
        Return True
    End Function

End Class
