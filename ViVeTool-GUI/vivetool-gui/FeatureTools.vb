Option Strict On

Imports System.Diagnostics
Imports System.Drawing
Imports System.IO
Imports System.Linq
Imports System.Text
Imports System.Windows.Forms
Imports Newtonsoft.Json
Imports Telerik.WinControls.UI

Public Class FeatureRelationshipInfo
    Public Property Build As String
    Public Property Kind As String
    Public Property Title As String
    Public Property FeatureIds As UInteger()
    Public Property Note As String
End Class

Public NotInheritable Class FeatureKnowledge
    Public Const SourceUrl As String = "https://pureinfotech.com/vivetool-codes-enable-features-windows-11/"

    Private Shared _relationshipCache As List(Of FeatureRelationshipInfo)

    Private Sub New()
    End Sub

    Public Shared Function RelationshipsFor(featureId As UInteger) As List(Of FeatureRelationshipInfo)
        If featureId = 0UI Then Return New List(Of FeatureRelationshipInfo)()

        If _relationshipCache Is Nothing Then
            Dim catalogPath As String = Path.Combine(Application.StartupPath, "FeatureRelationships.json")
            If Not File.Exists(catalogPath) Then Return New List(Of FeatureRelationshipInfo)()

            Try
                _relationshipCache = JsonConvert.DeserializeObject(Of List(Of FeatureRelationshipInfo))(File.ReadAllText(catalogPath))
            Catch
                _relationshipCache = New List(Of FeatureRelationshipInfo)()
            End Try
        End If

        If _relationshipCache Is Nothing Then Return New List(Of FeatureRelationshipInfo)()
        Return _relationshipCache.Where(Function(item) item.FeatureIds IsNot Nothing AndAlso item.FeatureIds.Contains(featureId)).ToList()
    End Function

    Public Shared Function StateDescription(state As String) As String
        Select Case If(state, String.Empty).Trim()
            Case "Enabled"
                Return "The feature has an enabled override in the state shown by this GUI."
            Case "Disabled"
                Return "The feature has a disabled override in the state shown by this GUI."
            Case "Default"
                Return "No explicit override was returned for the queried state; Windows uses its build or policy default."
            Case "Unsupported (group 15)"
                Return "This GUI's legacy Albacore library cannot read this configuration priority. It does not mean Windows rejected the feature itself."
            Case Else
                Return "This value is reported by the current feature-state query. See the source build and Windows configuration for its exact meaning."
        End Select
    End Function

    Public Shared Function CategoryDescription(category As String) As String
        Select Case If(category, String.Empty).Trim()
            Case "Always Enabled"
                Return "The scanner's symbol catalog classifies this feature as always enabled for the scanned build. This is catalog metadata, not the current override shown in Feature State."
            Case "Enabled By Default"
                Return "The scanner's symbol catalog classifies this feature as enabled by default for the scanned build. This is catalog metadata, not the current override shown in Feature State."
            Case "Disabled by Default", "Disabled By Default"
                Return "The scanner's symbol catalog classifies this feature as disabled by default for the scanned build. This is catalog metadata, not the current override shown in Feature State."
            Case "Always Disabled"
                Return "The scanner's symbol catalog classifies this feature as always disabled for the scanned build. This is catalog metadata, not the current override shown in Feature State."
            Case "Modifiable"
                Return "The original scanner catalog calls this group Unknown. The GUI labels it Modifiable, but that does not guarantee Windows will allow an override."
            Case Else
                Return "This is a scanner catalog category. It describes the scanned build's symbols, not necessarily the current effective feature state."
        End Select
    End Function

    Public Shared Function DetailsText(featureName As String, featureId As UInteger, featureState As String, category As String) As String
        Dim output As New StringBuilder()
        output.AppendLine("Feature: " & If(featureName, String.Empty))
        output.AppendLine("Feature ID: " & featureId.ToString())
        output.AppendLine()

        If featureId = 0UI Then
            output.AppendLine("ID 0 means the symbol scan did not resolve an assigned feature ID for this symbol. The scanner initializes unresolved IDs to 0. It is not an actionable ViVeTool ID, so Enable, Disable, and Google lookup are unavailable for this row.")
        Else
            output.AppendLine("Feature ID is the numeric identifier used by ViVeTool to address a Windows feature flag.")
        End If

        If featureId = 0UI Then
            Dim namingHint As FeatureNamingHint = FeatureNamingKnowledge.FindHint(featureName)
            If namingHint IsNot Nothing Then
                output.AppendLine()
                output.AppendLine(String.Format("Name clue: {0} means {1} in Microsoft documentation.", namingHint.Term, namingHint.Expansion))
                output.AppendLine(namingHint.NameClue)
                output.AppendLine("This is a terminology clue, not confirmation of the feature's behavior. Use the Guide badge in the grid to open the naming guide.")
            End If
        End If

        output.AppendLine()
        output.AppendLine("Feature State: " & If(featureState, String.Empty))
        output.AppendLine(StateDescription(featureState))
        output.AppendLine()
        output.AppendLine("Scanner category: " & If(category, String.Empty))
        output.AppendLine(CategoryDescription(category))
        output.AppendLine()
        output.AppendLine("Known bundles, related IDs, and prerequisite notes")

        If featureId = 0UI Then
            output.AppendLine("No relationships can be attached until the scan resolves a nonzero feature ID.")
        Else
            Dim relationships = RelationshipsFor(featureId)
            If relationships.Count = 0 Then
                output.AppendLine("The bundled guide catalog has no relationship entry for this ID. That does not prove that no dependency exists.")
            Else
                For Each relationship In relationships
                    Dim ids As String = String.Join(", ", relationship.FeatureIds.Select(Function(id) id.ToString()))
                    output.AppendLine()
                    output.AppendLine(String.Format("{0} | {1} | {2}", relationship.Kind, relationship.Build, relationship.Title))
                    output.AppendLine("IDs: " & ids)
                    output.AppendLine(relationship.Note)
                Next
            End If
        End If

        output.AppendLine()
        output.AppendLine("Dependency data is curated from the linked guide and is build-specific. Entries listed together are not automatically a guaranteed order or one-to-one dependency. Verify against the exact Windows build before changing feature flags.")
        Return output.ToString()
    End Function

    Public Shared Function LegendText() As String
        Dim output As New StringBuilder()
        output.AppendLine("Feature ID 0")
        output.AppendLine("The symbol scanner found a feature name but did not resolve an ID. It is a placeholder in the scan output, not a feature you can enable with ID 0.")
        output.AppendLine()
        output.AppendLine("Feature State")
        output.AppendLine("Enabled / Disabled: a returned feature override. Default: no explicit override was returned for the queried state. Unsupported (group 15): this GUI's old library cannot interpret that priority.")
        output.AppendLine()
        output.AppendLine("Scanner categories")
        output.AppendLine("Always Enabled / Always Disabled: the scanner catalog classifies the build's symbol that way.")
        output.AppendLine("Enabled By Default / Disabled By Default: the catalog's default classification; not the current override.")
        output.AppendLine("Modifiable: the source catalog calls this group Unknown. The GUI's label is not a guarantee that Windows will accept a change.")
        output.AppendLine()
        output.AppendLine("The relationships catalog is a small, build-scoped guide. Missing entries do not prove that a feature has no dependency.")
        Return output.ToString()
    End Function
End Class

Public Class FeatureSearchCandidate
    Public Property Row As GridViewRowInfo
    Public Property FeatureName As String
    Public Property FeatureId As UInteger
    Public Property FeatureState As String
    Public Property Category As String
    Public Property MatchScore As Double

    Public Overrides Function ToString() As String
        Return String.Format("{0}   [ID {1}]   {2}   ({3:P0})", FeatureName, FeatureId.ToString(), FeatureState, MatchScore)
    End Function
End Class

Public Class FuzzyFeatureSearchDialog
    Inherits Form

    Private ReadOnly _candidates As List(Of FeatureSearchCandidate)
    Private ReadOnly _queryBox As New TextBox()
    Private ReadOnly _results As New ListBox()
    Private ReadOnly _status As New Label()
    Private ReadOnly _selectButton As New Button()
    Private _selectedRow As GridViewRowInfo

    Public ReadOnly Property SelectedRow As GridViewRowInfo
        Get
            Return _selectedRow
        End Get
    End Property

    Public Sub New(candidates As IEnumerable(Of FeatureSearchCandidate))
        _candidates = If(candidates, Enumerable.Empty(Of FeatureSearchCandidate)()).ToList()

        Text = "Fuzzy Search Features"
        StartPosition = FormStartPosition.CenterParent
        FormBorderStyle = FormBorderStyle.Sizable
        MinimumSize = New Size(560, 380)
        ClientSize = New Size(760, 520)
        AutoScaleMode = AutoScaleMode.Dpi
        KeyPreview = True

        Dim prompt As New Label With {
            .Text = "Search feature names or IDs. Typos are allowed; results come from the currently visible feature rows.",
            .Dock = DockStyle.Fill,
            .TextAlign = ContentAlignment.MiddleLeft
        }

        _queryBox.Dock = DockStyle.Fill
        _queryBox.Margin = New Padding(0, 6, 0, 8)

        _results.Dock = DockStyle.Fill
        _results.IntegralHeight = False

        _status.Dock = DockStyle.Fill
        _status.TextAlign = ContentAlignment.MiddleLeft

        _selectButton.Text = "Select"
        _selectButton.Enabled = False
        _selectButton.DialogResult = DialogResult.None
        _selectButton.Size = New Size(92, 30)
        AddHandler _selectButton.Click, New EventHandler(AddressOf SelectCurrentResult)

        Dim cancelButton As New Button With {
            .Text = "Cancel",
            .DialogResult = DialogResult.Cancel,
            .Size = New Size(92, 30)
        }

        Dim buttonPanel As New FlowLayoutPanel With {
            .Dock = DockStyle.Fill,
            .FlowDirection = FlowDirection.RightToLeft,
            .WrapContents = False,
            .Padding = New Padding(0, 4, 0, 0)
        }
        buttonPanel.Controls.Add(cancelButton)
        buttonPanel.Controls.Add(_selectButton)

        Dim layout As New TableLayoutPanel With {
            .Dock = DockStyle.Fill,
            .ColumnCount = 1,
            .RowCount = 5,
            .Padding = New Padding(12)
        }
        layout.RowStyles.Add(New RowStyle(SizeType.Absolute, 42.0F))
        layout.RowStyles.Add(New RowStyle(SizeType.Absolute, 34.0F))
        layout.RowStyles.Add(New RowStyle(SizeType.Percent, 100.0F))
        layout.RowStyles.Add(New RowStyle(SizeType.Absolute, 30.0F))
        layout.RowStyles.Add(New RowStyle(SizeType.Absolute, 42.0F))
        layout.Controls.Add(prompt, 0, 0)
        layout.Controls.Add(_queryBox, 0, 1)
        layout.Controls.Add(_results, 0, 2)
        layout.Controls.Add(_status, 0, 3)
        layout.Controls.Add(buttonPanel, 0, 4)
        Controls.Add(layout)

        AcceptButton = _selectButton
        CancelButton = cancelButton
        AddHandler _queryBox.TextChanged, AddressOf QueryChanged
        AddHandler _results.DoubleClick, AddressOf SelectCurrentResult
        AddHandler _results.SelectedIndexChanged, AddressOf ResultSelectionChanged
        AddHandler _results.KeyDown, AddressOf ResultsKeyDown
        RefreshResults()
    End Sub

    Private Sub QueryChanged(sender As Object, e As EventArgs)
        RefreshResults()
    End Sub

    Private Sub ResultSelectionChanged(sender As Object, e As EventArgs)
        _selectButton.Enabled = _results.SelectedItem IsNot Nothing
    End Sub

    Private Sub ResultsKeyDown(sender As Object, e As KeyEventArgs)
        If e.KeyCode = Keys.Enter Then
            SelectCurrentResult(sender, EventArgs.Empty)
            e.Handled = True
            e.SuppressKeyPress = True
        End If
    End Sub

    Private Sub SelectCurrentResult(sender As Object, e As EventArgs)
        Dim selected = TryCast(_results.SelectedItem, FeatureSearchCandidate)
        If selected Is Nothing Then Return

        _selectedRow = selected.Row
        DialogResult = DialogResult.OK
        Close()
    End Sub

    Private Sub RefreshResults()
        Dim query = Normalize(_queryBox.Text)
        Dim matches As List(Of FeatureSearchCandidate)

        If query.Length = 0 Then
            matches = _candidates.OrderBy(Function(item) item.FeatureName, StringComparer.OrdinalIgnoreCase).Take(250).ToList()
            For Each item In matches
                item.MatchScore = 0.0R
            Next
        Else
            matches = New List(Of FeatureSearchCandidate)()
            For Each item In _candidates
                Dim score = ScoreCandidate(query, item)
                If score >= 0.42R Then
                    item.MatchScore = score
                    matches.Add(item)
                End If
            Next
            matches = matches.OrderByDescending(Function(item) item.MatchScore).ThenBy(Function(item) item.FeatureName, StringComparer.OrdinalIgnoreCase).Take(250).ToList()
        End If

        _results.BeginUpdate()
        _results.Items.Clear()
        For Each item In matches
            _results.Items.Add(item)
        Next
        If _results.Items.Count > 0 Then _results.SelectedIndex = 0
        _results.EndUpdate()

        _status.Text = String.Format("{0} result(s) shown; up to 250 are displayed.", matches.Count)
        _selectButton.Enabled = _results.SelectedItem IsNot Nothing
    End Sub

    Private Shared Function ScoreCandidate(query As String, candidate As FeatureSearchCandidate) As Double
        Dim normalizedName = Normalize(candidate.FeatureName)
        Dim normalizedId = Normalize(candidate.FeatureId.ToString())

        If normalizedName.Contains(query) OrElse normalizedId.Contains(query) Then Return 1.0R

        Dim best = Similarity(query, normalizedName)
        For Each token In If(candidate.FeatureName, String.Empty).Split(New Char() {" "c, "-"c, "_"c, "."c, "/"c}, StringSplitOptions.RemoveEmptyEntries)
            best = Math.Max(best, Similarity(query, Normalize(token)))
        Next
        Return best
    End Function

    Private Shared Function Similarity(left As String, right As String) As Double
        If left.Length = 0 OrElse right.Length = 0 Then Return 0.0R
        If left = right Then Return 1.0R
        If left.Length <= 2 OrElse right.Length <= 2 Then Return 0.0R

        Dim previous(right.Length) As Integer
        Dim current(right.Length) As Integer
        For j As Integer = 0 To right.Length
            previous(j) = j
        Next

        For i As Integer = 1 To left.Length
            current(0) = i
            For j As Integer = 1 To right.Length
                Dim substitutionCost As Integer = If(left(i - 1) = right(j - 1), 0, 1)
                current(j) = Math.Min(Math.Min(current(j - 1) + 1, previous(j) + 1), previous(j - 1) + substitutionCost)
            Next
            Array.Copy(current, previous, current.Length)
        Next

        Return 1.0R - (CDbl(previous(right.Length)) / CDbl(Math.Max(left.Length, right.Length)))
    End Function

    Private Shared Function Normalize(value As String) As String
        Return New String(If(value, String.Empty).Where(Function(character) Char.IsLetterOrDigit(character)).Select(Function(character) Char.ToLowerInvariant(character)).ToArray())
    End Function
End Class

Public Class FeatureDetailsDialog
    Inherits Form

    Public Sub New(featureName As String, featureId As UInteger, featureState As String, category As String)
        Text = "Feature Information"
        StartPosition = FormStartPosition.CenterParent
        FormBorderStyle = FormBorderStyle.Sizable
        MinimumSize = New Size(600, 440)
        ClientSize = New Size(760, 600)
        AutoScaleMode = AutoScaleMode.Dpi

        Dim details As New TextBox With {
            .Multiline = True,
            .ReadOnly = True,
            .ScrollBars = ScrollBars.Vertical,
            .WordWrap = True,
            .Dock = DockStyle.Fill,
            .Font = SystemFonts.MessageBoxFont
        }
        details.Text = FeatureKnowledge.DetailsText(featureName, featureId, featureState, category)

        Dim sourceLink As New LinkLabel With {
            .Text = "Open the Pureinfotech feature-code guide",
            .AutoSize = True,
            .Dock = DockStyle.Left,
            .Margin = New Padding(4, 10, 0, 0)
        }
        AddHandler sourceLink.LinkClicked, Sub(sender, e) Process.Start(New ProcessStartInfo(FeatureKnowledge.SourceUrl) With {.UseShellExecute = True})

        Dim closeButton As New Button With {
            .Text = "Close",
            .DialogResult = DialogResult.OK,
            .Dock = DockStyle.Right,
            .Width = 88
        }

        Dim footer As New Panel With {.Dock = DockStyle.Bottom, .Height = 42, .Padding = New Padding(0, 8, 0, 0)}
        footer.Controls.Add(closeButton)
        footer.Controls.Add(sourceLink)
        Controls.Add(details)
        Controls.Add(footer)
        AcceptButton = closeButton
    End Sub
End Class

Partial Public Class GUI
    Private _revampedFeatureMenu As ContextMenuStrip
    Private _featureDetailsMenuItem As ToolStripMenuItem
    Private _googleSearchMenuItem As ToolStripMenuItem
    Private _velocityListsButton As RadButton
    Private _velocityListsToolTip As ToolTip

    Private Sub GUI_RevampedFeaturesLoad(sender As Object, e As EventArgs) Handles MyBase.Load
        KeyPreview = True
        InitializeRevampedFeatureMenu()
        InitializeVelocityListsButton()
        InitializeFeatureAreasHome()
        InitializeFeatureNamingBadge()

        'Run after the upstream selection handler so ID 0 cannot re-enable the action button.
        AddHandler RGV_MainGridView.SelectionChanged, AddressOf UpdateFeatureActionAvailability
        UpdateFeatureActionAvailability(Me, EventArgs.Empty)
    End Sub

    Private Sub InitializeVelocityListsButton()
        _velocityListsButton = New RadButton With {
            .Name = "RB_VelocityLists",
            .Text = "Lists",
            .Size = New Size(40, 28),
            .Location = New Point(131, 5),
            .ThemeName = "Fluent"
        }
        _velocityListsToolTip = New ToolTip()
        _velocityListsToolTip.SetToolTip(_velocityListsButton, "Browse and refresh Windows Velocity feature lists")
        AddHandler _velocityListsButton.Click, AddressOf OpenVelocityFeatureLists
        P_CommandPanel.Controls.Add(_velocityListsButton)
        _velocityListsButton.BringToFront()

        RL_BuildComboBoxORManaully.Location = New Point(175, 10)
        RB_ManuallySetFeature.Location = New Point(198, 4)
        RB_ManuallySetFeature.Size = New Size(200, 30)
    End Sub

    Private Sub OpenVelocityFeatureLists(sender As Object, e As EventArgs)
        If BGW_PopulateGridView.IsBusy Then
            MessageBox.Show(Me, "Wait for the current feature list to finish loading before opening another one.", "Feature list is loading", MessageBoxButtons.OK, MessageBoxIcon.Information)
            Return
        End If

        Using picker As New VelocityFeatureListPickerDialog()
            If picker.ShowDialog(Me) <> DialogResult.OK OrElse picker.SelectedEntry Is Nothing Then Return
            If BGW_PopulateGridView.IsBusy Then Return

            RDDL_Build.CloseDropDown()
            RDDL_Build.SelectedIndex = -1
            RDDL_Build.Enabled = False
            RGV_MainGridView.MasterView.TableSearchRow.Search("")
            RGV_MainGridView.MasterView.TableSearchRow.IsVisible = False
            BGW_PopulateGridView.RunWorkerAsync(New VelocityFeatureListLoadRequest(picker.CachedFilePath, picker.SelectedEntry.DisplayName, picker.SelectedEntry.Build))
        End Using
    End Sub

    Private Sub InitializeRevampedFeatureMenu()
        _revampedFeatureMenu = New ContextMenuStrip()

        Dim fuzzySearchItem As New ToolStripMenuItem("Fuzzy search loaded features... (Ctrl+Shift+F)")
        AddHandler fuzzySearchItem.Click, AddressOf ShowFuzzyFeatureSearch
        _revampedFeatureMenu.Items.Add(fuzzySearchItem)
        _revampedFeatureMenu.Items.Add(New ToolStripSeparator())

        _featureDetailsMenuItem = New ToolStripMenuItem("Feature information, bundles, and dependencies")
        AddHandler _featureDetailsMenuItem.Click, AddressOf ShowSelectedFeatureDetails
        _revampedFeatureMenu.Items.Add(_featureDetailsMenuItem)

        _googleSearchMenuItem = New ToolStripMenuItem("Search Google for ViVeTool ID")
        AddHandler _googleSearchMenuItem.Click, AddressOf SearchGoogleForSelectedFeature
        _revampedFeatureMenu.Items.Add(_googleSearchMenuItem)

        _revampedFeatureMenu.Items.Add(New ToolStripSeparator())
        Dim explainItem As New ToolStripMenuItem("Explain IDs and feature states")
        AddHandler explainItem.Click, AddressOf ShowFeatureLegend
        _revampedFeatureMenu.Items.Add(explainItem)

        AddHandler _revampedFeatureMenu.Opening, AddressOf RevampedFeatureMenu_Opening
        RGV_MainGridView.ContextMenuStrip = _revampedFeatureMenu
    End Sub

    Private Sub RGV_MainGridView_RightClickSelectRow(sender As Object, e As MouseEventArgs) Handles RGV_MainGridView.MouseDown
        If e.Button <> MouseButtons.Right Then Return

        Dim clickedCell As GridCellElement = TryCast(RGV_MainGridView.ElementTree.GetElementAtPoint(e.Location), GridCellElement)
        If clickedCell IsNot Nothing AndAlso clickedCell.RowInfo IsNot Nothing Then
            RGV_MainGridView.CurrentRow = clickedCell.RowInfo
        End If
    End Sub

    Private Sub RevampedFeatureMenu_Opening(sender As Object, e As System.ComponentModel.CancelEventArgs)
        Dim featureId As UInteger
        Dim hasFeatureRow As Boolean = TryGetFeatureId(RGV_MainGridView.CurrentRow, featureId)
        _featureDetailsMenuItem.Enabled = hasFeatureRow
        _googleSearchMenuItem.Enabled = hasFeatureRow AndAlso featureId <> 0UI
    End Sub

    Private Function TryGetFeatureId(row As GridViewRowInfo, ByRef featureId As UInteger) As Boolean
        featureId = 0UI
        If row Is Nothing OrElse row.Cells.Count <= 1 Then Return False
        Return UInteger.TryParse(Convert.ToString(row.Cells(1).Value), featureId)
    End Function

    Private Sub UpdateFeatureActionAvailability(sender As Object, e As EventArgs)
        Dim row As GridViewRowInfo = RGV_MainGridView.CurrentRow
        Dim featureId As UInteger
        If Not TryGetFeatureId(row, featureId) OrElse featureId = 0UI OrElse row.Cells.Count <= 2 Then
            RDDB_PerformAction.Enabled = False
            Return
        End If

        Dim featureState As String = Convert.ToString(row.Cells(2).Value)
        RDDB_PerformAction.Enabled = Not featureState.StartsWith("Unsupported (group 15)", StringComparison.Ordinal)
    End Sub

    Private Sub ShowSelectedFeatureDetails(sender As Object, e As EventArgs)
        Dim row As GridViewRowInfo = RGV_MainGridView.CurrentRow
        Dim featureId As UInteger
        If Not TryGetFeatureId(row, featureId) Then Return

        Dim featureName As String = Convert.ToString(row.Cells(0).Value)
        Dim featureState As String = If(row.Cells.Count > 2, Convert.ToString(row.Cells(2).Value), "Unknown")
        Dim category As String = If(row.Cells.Count > 3, Convert.ToString(row.Cells(3).Value), "Unknown")
        Using details As New FeatureDetailsDialog(featureName, featureId, featureState, category)
            details.ShowDialog(Me)
        End Using
    End Sub

    Private Sub SearchGoogleForSelectedFeature(sender As Object, e As EventArgs)
        Dim featureId As UInteger
        If Not TryGetFeatureId(RGV_MainGridView.CurrentRow, featureId) OrElse featureId = 0UI Then Return

        Dim url As String = "https://www.google.com/search?q=" & Uri.EscapeDataString("vivetool id " & featureId.ToString())
        Try
            Process.Start(New ProcessStartInfo(url) With {.UseShellExecute = True})
        Catch ex As Exception
            MessageBox.Show("Could not open the browser: " & ex.Message, "Google Search", MessageBoxButtons.OK, MessageBoxIcon.Error)
        End Try
    End Sub

    Private Sub ShowFeatureLegend(sender As Object, e As EventArgs)
        MessageBox.Show(FeatureKnowledge.LegendText(), "Feature IDs and states", MessageBoxButtons.OK, MessageBoxIcon.Information)
    End Sub

    Private Sub ShowFuzzyFeatureSearch(sender As Object, e As EventArgs)
        Dim candidates As New List(Of FeatureSearchCandidate)()
        For Each row As GridViewRowInfo In RGV_MainGridView.Rows
            If Not row.IsVisible Then Continue For

            Dim featureId As UInteger
            If Not TryGetFeatureId(row, featureId) Then Continue For

            candidates.Add(New FeatureSearchCandidate With {
                .Row = row,
                .FeatureName = Convert.ToString(row.Cells(0).Value),
                .FeatureId = featureId,
                .FeatureState = If(row.Cells.Count > 2, Convert.ToString(row.Cells(2).Value), "Unknown"),
                .Category = If(row.Cells.Count > 3, Convert.ToString(row.Cells(3).Value), "Unknown")
            })
        Next

        Using searchDialog As New FuzzyFeatureSearchDialog(candidates)
            If searchDialog.ShowDialog(Me) = DialogResult.OK AndAlso searchDialog.SelectedRow IsNot Nothing Then
                RGV_MainGridView.CurrentRow = searchDialog.SelectedRow
            End If
        End Using
    End Sub

    Private Sub GUI_RevampedShortcut(sender As Object, e As KeyEventArgs) Handles MyBase.KeyDown
        If e.Control AndAlso e.Shift AndAlso e.KeyCode = Keys.F Then
            ShowFuzzyFeatureSearch(Me, EventArgs.Empty)
            e.Handled = True
            e.SuppressKeyPress = True
        End If
    End Sub
End Class
