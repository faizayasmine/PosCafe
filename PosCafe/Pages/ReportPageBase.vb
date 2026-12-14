Imports System.Windows.Forms

''' <summary>Dasar halaman laporan: tabel + tombol Preview / PDF / Excel (tanpa filter Aktif).</summary>
Public MustInherit Class ReportPageBase
    Inherits MasterPageBase

    Protected MustOverride ReadOnly Property ReportTitle As String

    Protected Overridable ReadOnly Property ReportPeriod As String
        Get
            Return ""
        End Get
    End Property

    Protected Overridable ReadOnly Property IsLandscape As Boolean
        Get
            Return False
        End Get
    End Property

    Protected Sub New(title As String, breadcrumb As String, icon As String)
        MyBase.New(title, breadcrumb, icon)
    End Sub

    Protected Overrides ReadOnly Property ShowActiveFilter As Boolean
        Get
            Return False
        End Get
    End Property

    Protected Overrides ReadOnly Property TableName As String
        Get
            Return "orders"
        End Get
    End Property

    Protected Overrides ReadOnly Property ExportName As String
        Get
            Return ReportTitle
        End Get
    End Property

    Protected Function ReportToolbar() As List(Of ToolbarButton)
        Dim list As New List(Of ToolbarButton)()
        list.Add(New ToolbarButton("preview", "Pratinjau", True, 100, AddressOf DoPreview))
        list.Add(New ToolbarButton("pdf", "PDF", False, 60, AddressOf DoPdf))
        list.Add(New ToolbarButton("excel", "Excel", False, 75, AddressOf DoExport))
        Return list
    End Function

    Protected Overrides Function GetToolbarButtons() As List(Of ToolbarButton)
        Return ReportToolbar()
    End Function

    Private Function BuildDefinition() As ReportDefinition
        Dim d As New ReportDefinition()
        d.Title = ReportTitle
        d.Period = ReportPeriod
        d.Landscape = IsLandscape
        d.FileBaseName = ReportTitle
        d.Columns = GetReportColumns()
        d.Data = AllData
        Return d
    End Function

    Private Function HasData() As Boolean
        If AllData.Rows.Count = 0 Then
            Toast.Warning(Me, "Tidak ada data untuk dilaporkan")
            Return False
        End If
        Return True
    End Function

    Private Sub DoPreview()
        If HasData() Then ReportService.Preview(BuildDefinition(), FindForm())
    End Sub

    Private Sub DoPdf()
        If HasData() Then ReportService.SavePdf(BuildDefinition(), FindForm())
    End Sub

    Protected Overrides Function ShowEditor(id As Integer) As Boolean
        Return False
    End Function

    Protected Overrides Sub OnRowActivated()
        ' laporan bersifat read-only
    End Sub

End Class
