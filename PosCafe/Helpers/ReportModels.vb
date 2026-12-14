Imports System.Data
Imports System.Drawing

Public Enum ReportAlign
    Left
    Center
    Right
End Enum

Public Enum ReportItemKind
    Text
    Rect
    Line
End Enum

Public Class ReportColumn
    Public Property Header As String = ""
    Public Property DataName As String = ""
    Public Property Weight As Single = 10.0F
    Public Property Align As ReportAlign = ReportAlign.Left
    Public Property IsMoney As Boolean

    Public Sub New(header As String, dataName As String, weight As Single, align As ReportAlign, isMoney As Boolean)
        Me.Header = header
        Me.DataName = dataName
        Me.Weight = weight
        Me.Align = align
        Me.IsMoney = isMoney
    End Sub
End Class

Public Class ReportDefinition
    Public Property Title As String = ""
    Public Property Period As String = ""
    Public Property Landscape As Boolean
    Public Property FileBaseName As String = "Laporan"
    Public Property Columns As New List(Of ReportColumn)()
    Public Property Data As New DataTable()
End Class

''' <summary>Satu elemen gambar di halaman laporan (satuan: point, 1/72 inci). Line: (X,Y) ke (X+W, Y+H).</summary>
Public Class ReportItem
    Public Kind As ReportItemKind
    Public X As Single
    Public Y As Single
    Public W As Single
    Public H As Single
    Public Text As String = ""
    Public Size As Single = 9.0F
    Public Bold As Boolean
    Public Italic As Boolean
    Public TextColor As Color = Color.Black
    Public FillColor As Color = Color.Empty
    Public LineColor As Color = Color.Empty
    Public LineWidth As Single = 0.5F
End Class

Public Class ReportPage
    Public Width As Single
    Public Height As Single
    Public ReadOnly Items As New List(Of ReportItem)()
End Class
