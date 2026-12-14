Imports System.Data
Imports System.Windows.Forms

Public Class FrmMejaEditor
    Inherits FrmDialogBase

    Private ReadOnly _id As Integer
    Private ReadOnly txtNomor As New TextBox()

    Public Sub New(id As Integer)
        MyBase.New(If(id = 0, "Tambah Meja", "Perbarui Meja"), 420, If(id = 0, "Simpan", "Perbarui"))
        _id = id

        txtNomor.PlaceholderText = "Contoh: Meja 21"
        txtNomor.MaxLength = 20
        AddRow("Nomor Meja", txtNomor)
        FinishLayout()

        If id <> 0 Then
            Dim dt As DataTable = Db.QueryTable("SELECT nomor_meja FROM meja WHERE id = @id", Db.P("@id", id))
            If dt.Rows.Count > 0 Then
                txtNomor.Text = dt.Rows(0)("nomor_meja").ToString()
            End If
        End If
    End Sub

    Protected Overrides Function OnSave() As Boolean
        Dim nomor As String = txtNomor.Text.Trim()
        If nomor = "" Then
            Toast.Warning(Me, "Nomor meja wajib diisi.")
            txtNomor.Focus()
            Return False
        End If

        If _id = 0 Then
            Db.Execute("INSERT INTO meja (nomor_meja) VALUES (@n)", Db.P("@n", nomor))
        Else
            Db.Execute("UPDATE meja SET nomor_meja = @n WHERE id = @id",
                       Db.P("@n", nomor), Db.P("@id", _id))
        End If
        Return True
    End Function

End Class
