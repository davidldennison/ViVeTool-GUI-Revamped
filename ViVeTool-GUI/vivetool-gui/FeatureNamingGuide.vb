Option Strict On

Imports System.Collections.Generic
Imports System.Diagnostics
Imports System.Drawing
Imports System.IO
Imports System.Text.RegularExpressions
Imports System.Windows.Forms
Imports Newtonsoft.Json
Imports Telerik.WinControls
Imports Telerik.WinControls.UI

Public Class FeatureNamingGuideCatalog
    Public Property Entries As List(Of FeatureNamingHint)
End Class

Public Class FeatureNamingHint
    Public Property Term As String
    Public Property Expansion As String
    Public Property MatchPattern As String
    Public Property NameClue As String
    Public Property Appearances As Integer
    Public Property DistinctNames As Integer
    Public Property Snapshots As Integer
    Public Property SourceUrl As String
End Class

''' <summary>Loads evidence-backed acronym entries used by the optional name-guide badge.</summary>
Public NotInheritable Class FeatureNamingKnowledge
    Private Shared _entries As List(Of FeatureNamingHint)
    Private Shared _patterns As List(Of Regex)

    Private Sub New()
    End Sub

    Public Shared ReadOnly Property HasEntries As Boolean
        Get
            EnsureLoaded()
            Return _entries IsNot Nothing AndAlso _entries.Count > 0
        End Get
    End Property

    Public Shared Function FindHint(featureName As String) As FeatureNamingHint
        If String.IsNullOrWhiteSpace(featureName) Then Return Nothing
        EnsureLoaded()
        If _entries Is Nothing OrElse _patterns Is Nothing Then Return Nothing

        For index As Integer = 0 To _entries.Count - 1
            If _patterns(index).IsMatch(featureName) Then Return _entries(index)
        Next
        Return Nothing
    End Function

    Private Shared Sub EnsureLoaded()
        If _entries IsNot Nothing Then Return
        _entries = New List(Of FeatureNamingHint)()
        _patterns = New List(Of Regex)()

        Dim catalogPath As String = Path.Combine(Application.StartupPath, "FeatureNamingGuide.json")
        If Not File.Exists(catalogPath) Then Return

        Try
            Dim catalog As FeatureNamingGuideCatalog = JsonConvert.DeserializeObject(Of FeatureNamingGuideCatalog)(File.ReadAllText(catalogPath))
            If catalog Is Nothing OrElse catalog.Entries Is Nothing Then Return
            For Each entry As FeatureNamingHint In catalog.Entries
                If entry Is Nothing OrElse String.IsNullOrWhiteSpace(entry.Term) OrElse String.IsNullOrWhiteSpace(entry.MatchPattern) Then Continue For
                Try
                    _patterns.Add(New Regex(entry.MatchPattern, RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(100)))
                    _entries.Add(entry)
                Catch ex As ArgumentException
                    'Ignore malformed optional entries rather than preventing the feature list from loading.
                End Try
            Next
        Catch ex As Exception
            _entries.Clear()
            _patterns.Clear()
        End Try
    End Sub
End Class

Partial Public Class GUI
    Private Const FeatureNamingColumnName As String = "FeatureNamingGuide"
    Private ReadOnly _featureNamingCache As New Dictionary(Of String, FeatureNamingHint)(StringComparer.Ordinal)
    Private _featureNamingBadgeReady As Boolean

    Private Sub InitializeFeatureNamingBadge()
        If _featureNamingBadgeReady Then Return
        _featureNamingBadgeReady = True

        'Avoid adding an empty badge column if the optional local glossary is missing.
        If Not FeatureNamingKnowledge.HasEntries Then Return

        Dim column As New GridViewTextBoxColumn() With {
            .Name = FeatureNamingColumnName,
            .HeaderText = "Name clue",
            .Width = 82,
            .MinWidth = 72,
            .ReadOnly = True,
            .AllowGroup = False,
            .AllowHide = False,
            .AllowReorder = False,
            .AllowSort = False,
            .VisibleInColumnChooser = False
        }
        RGV_MainGridView.MasterTemplate.Columns.Add(column)
        AddHandler RGV_MainGridView.CellFormatting, AddressOf FeatureNamingCellFormatting
        AddHandler RGV_MainGridView.CellClick, AddressOf FeatureNamingCellClick
    End Sub

    Private Function GetFeatureNamingHint(featureName As String) As FeatureNamingHint
        If featureName Is Nothing Then Return Nothing
        Dim hint As FeatureNamingHint = Nothing
        If _featureNamingCache.TryGetValue(featureName, hint) Then Return hint
        hint = FeatureNamingKnowledge.FindHint(featureName)
        _featureNamingCache(featureName) = hint
        Return hint
    End Function

    Private Sub FeatureNamingCellFormatting(sender As Object, e As CellFormattingEventArgs)
        If e.CellElement Is Nothing OrElse e.CellElement.ColumnInfo Is Nothing OrElse e.CellElement.ColumnInfo.Name <> FeatureNamingColumnName Then Return

        Dim dataRow As GridViewDataRowInfo = TryCast(e.CellElement.RowInfo, GridViewDataRowInfo)
        Dim hint As FeatureNamingHint = Nothing
        If dataRow IsNot Nothing Then
            hint = GetFeatureNamingHint(Convert.ToString(dataRow.Cells("FeatureName").Value))
        End If

        e.CellElement.TextAlignment = ContentAlignment.MiddleCenter
        e.CellElement.GradientStyle = GradientStyles.Solid
        If hint Is Nothing Then
            e.CellElement.Text = String.Empty
            e.CellElement.DrawFill = False
            e.CellElement.ForeColor = SystemColors.ControlText
            e.CellElement.BackColor = SystemColors.Window
            e.CellElement.ToolTipText = String.Empty
        Else
            e.CellElement.Text = "Guide"
            e.CellElement.DrawFill = True
            e.CellElement.BackColor = Color.FromArgb(219, 239, 255)
            e.CellElement.ForeColor = Color.FromArgb(0, 92, 145)
            e.CellElement.ToolTipText = String.Format("{0}: {1}. {2} Click to open the feature naming guide.", hint.Term, hint.Expansion, hint.NameClue)
        End If
    End Sub

    Private Sub FeatureNamingCellClick(sender As Object, e As GridViewCellEventArgs)
        If e.Column Is Nothing OrElse e.Column.Name <> FeatureNamingColumnName Then Return
        Dim dataRow As GridViewDataRowInfo = TryCast(e.Row, GridViewDataRowInfo)
        If dataRow Is Nothing OrElse GetFeatureNamingHint(Convert.ToString(dataRow.Cells("FeatureName").Value)) Is Nothing Then Return

        Dim guidePath As String = Path.Combine(Application.StartupPath, "FEATURE-NAMING-GUIDE.md")
        If Not File.Exists(guidePath) Then
            MessageBox.Show(Me, "The feature naming guide was not found beside the application.", "Naming guide unavailable", MessageBoxButtons.OK, MessageBoxIcon.Information)
            Return
        End If

        Try
            Process.Start(New ProcessStartInfo(guidePath) With {.UseShellExecute = True})
        Catch ex As Exception
            MessageBox.Show(Me, "Could not open the feature naming guide: " & ex.Message, "Naming guide unavailable", MessageBoxButtons.OK, MessageBoxIcon.Information)
        End Try
    End Sub
End Class
