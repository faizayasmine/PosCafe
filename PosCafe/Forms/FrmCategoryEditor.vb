Imports System.Data
Imports System.Windows.Forms

Public Class FrmCategoryEditor
    Inherits FrmDialogBase

    Private ReadOnly _id As Integer
    Private ReadOnly txtNama As New TextBox()
    Private ReadOnly txtKet As New TextBox()

    Public Sub New(id As Integer)
        MyBase.New(If(id = 0, "Tambah Kategori", "Perbarui Kategori"), 460, If(id = 0, "Simpan", "Perbarui"))
        _id = id

        txtNama.PlaceholderText = "Masukkan nama kategori"
        txtNama.MaxLength = 100
        txtKet.PlaceholderText = "Masukkan keterangan"
        txtKet.MaxLength = 255
        AddRow("Nama Kategori", txtNama)
        AddRow("Keterangan", txtKet)
        FinishLayout()

        If id <> 0 Then
            Dim dt As DataTable = Db.QueryTable("SELECT nama_kategori, keterangan FROM categories WHERE id = @id", Db.P("@id", id))
            If dt.Rows.Count > 0 Then
                txtNama.Text = dt.Rows(0)("nama_kategori").ToString()
                txtKet.Text = dt.Rows(0)("keterangan").ToString()
            End If
        End If
    End Sub

    Protected Overrides Function OnSave() As Boolean
        Dim nama As String = txtNama.Text.Trim()
        If nama = "" Then
            Toast.Warning(Me, "Nama kategori wajib diisi.")
            txtNama.Focus()
            Return False
        End If

        If _id = 0 Then
            Db.Execute("INSERT INTO categories (nama_kategori, keterangan) VALUES (@n, @k)",
                       Db.P("@n", nama), Db.P("@k", NullIfEmpty(txtKet.Text)))
        Else
            Db.Execute("UPDATE categories SET nama_kategori = @n, keterangan = @k WHERE id = @id",
                       Db.P("@n", nama), Db.P("@k", NullIfEmpty(txtKet.Text)), Db.P("@id", _id))
        End If
        Return True
    End Function

End Class
