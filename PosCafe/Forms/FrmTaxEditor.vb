Imports System.Data
Imports System.Globalization
Imports System.Windows.Forms

Public Class FrmTaxEditor
    Inherits FrmDialogBase

    Private ReadOnly _id As Integer
    Private ReadOnly txtNama As New TextBox()
    Private ReadOnly txtRate As New TextBox()

    Public Sub New(id As Integer)
        MyBase.New(If(id = 0, "Tambah Pajak", "Perbarui Pajak"), 440, If(id = 0, "Simpan", "Perbarui"))
        _id = id

        txtNama.PlaceholderText = "Contoh: PPN"
        txtNama.MaxLength = 100
        txtRate.PlaceholderText = "Contoh: 11 (dalam persen)"
        txtRate.MaxLength = 6
        AddHandler txtRate.KeyPress, Sub(s As Object, e As KeyPressEventArgs) If Not Char.IsControl(e.KeyChar) AndAlso Not Char.IsDigit(e.KeyChar) AndAlso e.KeyChar <> "."c AndAlso e.KeyChar <> ","c Then e.Handled = True
        AddRow("Nama Pajak", txtNama)
        AddRow("Tarif (%)", txtRate)
        FinishLayout()

        If id <> 0 Then
            Dim dt As DataTable = Db.QueryTable("SELECT nama_tax, rate FROM taxes WHERE id = @id", Db.P("@id", id))
            If dt.Rows.Count > 0 Then
                txtNama.Text = dt.Rows(0)("nama_tax").ToString()
                txtRate.Text = Convert.ToDecimal(dt.Rows(0)("rate")).ToString("0.##", CultureInfo.InvariantCulture)
            End If
        End If
    End Sub

    Protected Overrides Function OnSave() As Boolean
        Dim nama As String = txtNama.Text.Trim()
        If nama = "" Then
            Toast.Warning(Me, "Nama pajak wajib diisi.")
            txtNama.Focus()
            Return False
        End If
        Dim rate As Decimal
        If Not NumberHelper.TryParseDecimal(txtRate.Text, rate) OrElse rate <= 0 OrElse rate > 100 Then
            Toast.Warning(Me, "Tarif harus berupa angka lebih dari 0 dan maksimal 100.")
            txtRate.Focus()
            Return False
        End If

        If _id = 0 Then
            Db.Execute("INSERT INTO taxes (nama_tax, rate) VALUES (@n, @r)", Db.P("@n", nama), Db.P("@r", rate))
        Else
            Db.Execute("UPDATE taxes SET nama_tax = @n, rate = @r WHERE id = @id", Db.P("@n", nama), Db.P("@r", rate), Db.P("@id", _id))
        End If
        Return True
    End Function

End Class
