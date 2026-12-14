Imports System.Drawing
Imports System.Windows.Forms
Imports MySqlConnector

''' <summary>
''' Kerangka dialog tambah/ubah (modal). Turunan: panggil AddRow(...) untuk tiap isian,
''' lalu FinishLayout(), dan isi OnSave() (True bila berhasil disimpan).
''' </summary>
Public MustInherit Class FrmDialogBase
    Inherits Form

    Protected Const LabelX As Integer = 30
    Protected Const FieldX As Integer = 160

    Private ReadOnly _btnSave As New Button()
    Private ReadOnly _btnCancel As New Button()
    Private ReadOnly _btnClose As New Button()
    Private ReadOnly _fields As New List(Of Control)()
    Private ReadOnly _sepBottom As New Panel()
    Private ReadOnly _formWidth As Integer
    Private _y As Integer = 84

    Protected Sub New(title As String, formWidth As Integer, saveText As String)
        _formWidth = formWidth
        Text = title
        AutoScaleDimensions = New SizeF(96.0F, 96.0F)
        AutoScaleMode = AutoScaleMode.Dpi
        FormBorderStyle = FormBorderStyle.FixedDialog
        MaximizeBox = False
        MinimizeBox = False
        ShowInTaskbar = False
        StartPosition = FormStartPosition.CenterParent
        BackColor = Theme.Surface
        Font = Theme.UiFont(9.5F)
        ClientSize = New Size(formWidth, 300)

        Controls.Add(UiHelper.NewLabel(title, LabelX, 20, formWidth - 100, 32, Theme.UiFont(13), Theme.TextDark))

        _btnClose.Text = ChrW(&H2715).ToString()
        _btnClose.SetBounds(formWidth - 56, 20, 28, 32)
        _btnClose.FlatStyle = FlatStyle.Flat
        _btnClose.FlatAppearance.BorderSize = 0
        _btnClose.FlatAppearance.MouseOverBackColor = Theme.ErrorTint
        _btnClose.FlatAppearance.MouseDownBackColor = Theme.ErrorTint
        _btnClose.BackColor = Theme.Surface
        _btnClose.ForeColor = Theme.TextMuted
        _btnClose.Font = Theme.SymbolFont(11, FontStyle.Regular)
        _btnClose.Cursor = Cursors.Hand
        _btnClose.DialogResult = DialogResult.Cancel
        Controls.Add(_btnClose)

        Dim sepTop As New Panel()
        sepTop.SetBounds(LabelX, 62, formWidth - 2 * LabelX, 1)
        sepTop.BackColor = Theme.BorderGray
        Controls.Add(sepTop)

        _sepBottom.BackColor = Theme.BorderGray
        Controls.Add(_sepBottom)

        _btnSave.Text = saveText
        UiHelper.StyleButton(_btnSave, Theme.Brown, Color.White)
        UiHelper.MakeRounded(_btnSave, 5)
        Controls.Add(_btnSave)

        _btnCancel.Text = "Batal"
        _btnCancel.FlatStyle = FlatStyle.Flat
        _btnCancel.FlatAppearance.BorderColor = Theme.BorderGray
        _btnCancel.BackColor = Theme.Surface
        _btnCancel.ForeColor = Theme.TextDark
        _btnCancel.Font = Theme.UiFont(10)
        _btnCancel.Cursor = Cursors.Hand
        _btnCancel.DialogResult = DialogResult.Cancel
        Controls.Add(_btnCancel)

        AddHandler _btnSave.Click, Sub(s As Object, e As EventArgs) DoSave()
        AcceptButton = _btnSave
        CancelButton = _btnCancel
    End Sub

    ''' <summary>Tambah satu baris isian: label di kiri, kontrol di kanan.</summary>
    Protected Sub AddRow(labelText As String, ctl As Control, Optional rowHeight As Integer = 32)
        Controls.Add(UiHelper.NewLabel(labelText, LabelX, _y, FieldX - LabelX - 8, 32, Theme.UiFont(9.5F), Theme.TextDark))
        If TypeOf ctl Is TextBox OrElse TypeOf ctl Is ComboBox Then ctl.Font = Theme.UiFont(10)
        ctl.SetBounds(FieldX, _y, _formWidth - FieldX - LabelX, rowHeight)
        If rowHeight = 32 Then ctl.Top = _y + (32 - ctl.Height) \ 2
        Controls.Add(ctl)
        _fields.Add(ctl)
        _y += rowHeight + 14
    End Sub

    Protected Sub FinishLayout()
        _sepBottom.SetBounds(LabelX, _y + 2, _formWidth - 2 * LabelX, 1)
        Dim by As Integer = _y + 20
        _btnSave.SetBounds(_formWidth \ 2 - 108, by, 100, 38)
        _btnCancel.SetBounds(_formWidth \ 2 + 8, by, 100, 38)
        ClientSize = New Size(_formWidth, by + 38 + 26)

        ' urutan Tab: isian dari atas ke bawah -> Simpan -> Batal -> tombol tutup
        Dim idx As Integer = 0
        For Each fld As Control In _fields
            fld.TabIndex = idx
            idx += 1
        Next
        _btnSave.TabIndex = idx
        _btnCancel.TabIndex = idx + 1
        _btnClose.TabIndex = idx + 2

        ' fokus awal ke isian pertama yang bisa diketik/dipilih
        For Each fld As Control In _fields
            If TypeOf fld Is TextBox OrElse TypeOf fld Is ComboBox OrElse TypeOf fld Is DateTimePicker Then
                ActiveControl = fld
                Exit For
            End If
        Next
    End Sub

    Protected MustOverride Function OnSave() As Boolean

    Private Sub DoSave()
        Try
            If OnSave() Then DialogResult = DialogResult.OK
        Catch ex As MySqlException When ex.ErrorCode = MySqlErrorCode.DuplicateKeyEntry
            UiHelper.ShowError("Data dengan nama / nomor yang sama sudah ada (bisa jadi berstatus Non Aktif)." & vbCrLf &
                               "Gunakan nama lain atau aktifkan kembali data lama lewat filter ""Non Aktif"".", "Data Duplikat")
        Catch ex As Exception
            UiHelper.ShowError(ex.Message, "Gagal menyimpan")
        End Try
    End Sub

    Protected Shared Function NullIfEmpty(s As String) As Object
        If String.IsNullOrWhiteSpace(s) Then Return Nothing
        Return s.Trim()
    End Function

End Class
