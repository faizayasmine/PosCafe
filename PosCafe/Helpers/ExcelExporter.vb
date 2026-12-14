Imports System.Data
Imports System.Globalization
Imports System.IO
Imports System.IO.Compression
Imports System.Security
Imports System.Text

Public Class ExportColumn
    Public Property Header As String = ""
    Public Property DataName As String = ""
    Public Property IsMoney As Boolean

    Public Sub New(header As String, dataName As String, Optional isMoney As Boolean = False)
        Me.Header = header
        Me.DataName = dataName
        Me.IsMoney = isMoney
    End Sub
End Class

''' <summary>Menulis file .xlsx sederhana (tanpa library tambahan): header berwarna, angka, lebar kolom otomatis.</summary>
Public Module ExcelExporter

    Public Sub Save(path As String, sheetName As String, data As DataTable, columns As List(Of ExportColumn))
        Dim colCount As Integer = columns.Count + 1 ' kolom pertama = No
        Dim widths(colCount - 1) As Double
        widths(0) = 6

        Dim sb As New StringBuilder()
        sb.Append("<?xml version='1.0' encoding='UTF-8' standalone='yes'?>")
        sb.Append("<worksheet xmlns='http://schemas.openxmlformats.org/spreadsheetml/2006/main'>")

        ' --- hitung lebar kolom ---
        For c As Integer = 0 To columns.Count - 1
            Dim w As Double = columns(c).Header.Length
            For Each r As DataRow In data.Rows
                Dim v As Object = r(columns(c).DataName)
                If v IsNot Nothing AndAlso v IsNot DBNull.Value Then
                    w = Math.Max(w, UiText.ColumnText(columns(c).DataName, Convert.ToString(v, CultureInfo.InvariantCulture)).Length)
                End If
            Next
            widths(c + 1) = Math.Min(w + 3, 60)
        Next
        sb.Append("<cols>")
        For c As Integer = 0 To colCount - 1
            Dim n As String = (c + 1).ToString(CultureInfo.InvariantCulture)
            sb.Append("<col min='").Append(n).Append("' max='").Append(n).Append("' width='")
            sb.Append(widths(c).ToString(CultureInfo.InvariantCulture)).Append("' customWidth='1'/>")
        Next
        sb.Append("</cols><sheetData>")

        ' --- header ---
        sb.Append("<row r='1'>")
        AppendText(sb, 0, 1, "No", 1)
        For c As Integer = 0 To columns.Count - 1
            AppendText(sb, c + 1, 1, columns(c).Header, 1)
        Next
        sb.Append("</row>")

        ' --- data ---
        Dim rowNum As Integer = 1
        For i As Integer = 0 To data.Rows.Count - 1
            rowNum += 1
            sb.Append("<row r='").Append(rowNum.ToString(CultureInfo.InvariantCulture)).Append("'>")
            AppendNumber(sb, 0, rowNum, i + 1, 0)
            For c As Integer = 0 To columns.Count - 1
                Dim v As Object = data.Rows(i)(columns(c).DataName)
                If v Is Nothing OrElse v Is DBNull.Value Then Continue For
                If IsNumber(v) Then
                    AppendNumber(sb, c + 1, rowNum, v, If(columns(c).IsMoney, 2, 0))
                ElseIf TypeOf v Is DateTime Then
                    AppendText(sb, c + 1, rowNum, CDate(v).ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture), 0)
                Else
                    AppendText(sb, c + 1, rowNum, UiText.ColumnText(columns(c).DataName, Convert.ToString(v, CultureInfo.InvariantCulture)), 0)
                End If
            Next
            sb.Append("</row>")
        Next
        sb.Append("</sheetData></worksheet>")

        Dim safeSheet As String = SafeSheetName(sheetName)
        Using fs As New FileStream(path, FileMode.Create, FileAccess.Write)
            Using zip As New ZipArchive(fs, ZipArchiveMode.Create)
                AddEntry(zip, "[Content_Types].xml", ContentTypesXml)
                AddEntry(zip, "_rels/.rels", RootRelsXml)
                AddEntry(zip, "xl/workbook.xml",
                    "<?xml version='1.0' encoding='UTF-8' standalone='yes'?>" &
                    "<workbook xmlns='http://schemas.openxmlformats.org/spreadsheetml/2006/main' xmlns:r='http://schemas.openxmlformats.org/officeDocument/2006/relationships'>" &
                    "<sheets><sheet name='" & SecurityElement.Escape(safeSheet) & "' sheetId='1' r:id='rId1'/></sheets></workbook>")
                AddEntry(zip, "xl/_rels/workbook.xml.rels", WorkbookRelsXml)
                AddEntry(zip, "xl/styles.xml", StylesXml)
                AddEntry(zip, "xl/worksheets/sheet1.xml", sb.ToString())
            End Using
        End Using
    End Sub

    Private Sub AppendText(sb As StringBuilder, colIdx As Integer, rowNum As Integer, text As String, style As Integer)
        sb.Append("<c r='").Append(ColName(colIdx)).Append(rowNum.ToString(CultureInfo.InvariantCulture)).Append("' t='inlineStr'")
        If style > 0 Then sb.Append(" s='").Append(style.ToString(CultureInfo.InvariantCulture)).Append("'")
        sb.Append("><is><t xml:space='preserve'>").Append(SecurityElement.Escape(text)).Append("</t></is></c>")
    End Sub

    Private Sub AppendNumber(sb As StringBuilder, colIdx As Integer, rowNum As Integer, value As Object, style As Integer)
        sb.Append("<c r='").Append(ColName(colIdx)).Append(rowNum.ToString(CultureInfo.InvariantCulture)).Append("'")
        If style > 0 Then sb.Append(" s='").Append(style.ToString(CultureInfo.InvariantCulture)).Append("'")
        sb.Append("><v>").Append(Convert.ToString(value, CultureInfo.InvariantCulture)).Append("</v></c>")
    End Sub

    Private Function ColName(idx As Integer) As String
        Dim s As String = ""
        Dim n As Integer = idx + 1
        While n > 0
            Dim m As Integer = (n - 1) Mod 26
            s = ChrW(65 + m) & s
            n = (n - 1) \ 26
        End While
        Return s
    End Function

    Private Function IsNumber(v As Object) As Boolean
        Select Case Type.GetTypeCode(v.GetType())
            Case TypeCode.SByte, TypeCode.Byte, TypeCode.Int16, TypeCode.UInt16, TypeCode.Int32, TypeCode.UInt32,
                 TypeCode.Int64, TypeCode.UInt64, TypeCode.Single, TypeCode.Double, TypeCode.Decimal
                Return True
        End Select
        Return False
    End Function

    Private Function SafeSheetName(name As String) As String
        Dim s As String = name
        For Each ch As Char In New Char() {"["c, "]"c, ":"c, "*"c, "?"c, "/"c, "\"c}
            s = s.Replace(ch, " "c)
        Next
        s = s.Trim()
        If s = "" Then s = "Sheet1"
        If s.Length > 31 Then s = s.Substring(0, 31)
        Return s
    End Function

    Private Sub AddEntry(zip As ZipArchive, name As String, content As String)
        Dim entry As ZipArchiveEntry = zip.CreateEntry(name)
        Using w As New StreamWriter(entry.Open(), New UTF8Encoding(False))
            w.Write(content)
        End Using
    End Sub

    Private ReadOnly ContentTypesXml As String =
        "<?xml version='1.0' encoding='UTF-8' standalone='yes'?>" &
        "<Types xmlns='http://schemas.openxmlformats.org/package/2006/content-types'>" &
        "<Default Extension='rels' ContentType='application/vnd.openxmlformats-package.relationships+xml'/>" &
        "<Default Extension='xml' ContentType='application/xml'/>" &
        "<Override PartName='/xl/workbook.xml' ContentType='application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml'/>" &
        "<Override PartName='/xl/worksheets/sheet1.xml' ContentType='application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml'/>" &
        "<Override PartName='/xl/styles.xml' ContentType='application/vnd.openxmlformats-officedocument.spreadsheetml.styles+xml'/>" &
        "</Types>"

    Private ReadOnly RootRelsXml As String =
        "<?xml version='1.0' encoding='UTF-8' standalone='yes'?>" &
        "<Relationships xmlns='http://schemas.openxmlformats.org/package/2006/relationships'>" &
        "<Relationship Id='rId1' Type='http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument' Target='xl/workbook.xml'/>" &
        "</Relationships>"

    Private ReadOnly WorkbookRelsXml As String =
        "<?xml version='1.0' encoding='UTF-8' standalone='yes'?>" &
        "<Relationships xmlns='http://schemas.openxmlformats.org/package/2006/relationships'>" &
        "<Relationship Id='rId1' Type='http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet' Target='worksheets/sheet1.xml'/>" &
        "<Relationship Id='rId2' Type='http://schemas.openxmlformats.org/officeDocument/2006/relationships/styles' Target='styles.xml'/>" &
        "</Relationships>"

    ' style 0 = normal, 1 = header (putih di atas coklat tua, tebal), 2 = angka #,##0
    Private ReadOnly StylesXml As String =
        "<?xml version='1.0' encoding='UTF-8' standalone='yes'?>" &
        "<styleSheet xmlns='http://schemas.openxmlformats.org/spreadsheetml/2006/main'>" &
        "<fonts count='2'><font><sz val='11'/><name val='Calibri'/></font>" &
        "<font><b/><sz val='11'/><color rgb='FFFFFFFF'/><name val='Calibri'/></font></fonts>" &
        "<fills count='3'><fill><patternFill patternType='none'/></fill><fill><patternFill patternType='gray125'/></fill>" &
        "<fill><patternFill patternType='solid'><fgColor rgb='FF2B130B'/><bgColor indexed='64'/></patternFill></fill></fills>" &
        "<borders count='1'><border><left/><right/><top/><bottom/><diagonal/></border></borders>" &
        "<cellStyleXfs count='1'><xf numFmtId='0' fontId='0' fillId='0' borderId='0'/></cellStyleXfs>" &
        "<cellXfs count='3'>" &
        "<xf numFmtId='0' fontId='0' fillId='0' borderId='0' xfId='0'/>" &
        "<xf numFmtId='0' fontId='1' fillId='2' borderId='0' xfId='0' applyFont='1' applyFill='1'/>" &
        "<xf numFmtId='3' fontId='0' fillId='0' borderId='0' xfId='0' applyNumberFormat='1'/>" &
        "</cellXfs></styleSheet>"

End Module
