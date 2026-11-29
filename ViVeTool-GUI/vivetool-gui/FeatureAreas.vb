Option Strict On

Imports System.Drawing
Imports System.Linq
Imports System.Text.RegularExpressions
Imports System.Windows.Forms
Imports Telerik.WinControls.Data
Imports Telerik.WinControls.UI

Public NotInheritable Class FeatureArea
    Public Property Name As String
    Public Property Description As String
    Public Property MatchPattern As Regex

    Public Sub New(name As String, description As String, pattern As String)
        Me.Name = name
        Me.Description = description
        MatchPattern = New Regex(pattern, RegexOptions.IgnoreCase Or RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(75))
    End Sub
End Class

''' <summary>
''' Lightweight, name-based topic groupings for the category home page.
''' These are navigation clues, not official classifications of Windows behavior.
''' </summary>
Public NotInheritable Class FeatureAreaCatalog
    Private Shared ReadOnly _areas As List(Of FeatureArea) = CreateAreas()
    Public Shared ReadOnly Property Areas As IReadOnlyList(Of FeatureArea)
        Get
            Return _areas.AsReadOnly()
        End Get
    End Property

    Private Sub New()
    End Sub

    Public Shared Function FindArea(featureName As String) As String
        If String.IsNullOrWhiteSpace(featureName) Then Return "Other named features"
        For Each area As FeatureArea In _areas
            If area.MatchPattern.IsMatch(featureName) Then Return area.Name
        Next
        Return "Other named features"
    End Function

    Private Shared Function CreateAreas() As List(Of FeatureArea)
        Return New List(Of FeatureArea) From {
            New FeatureArea("Desktop Spotlight", "Windows Spotlight and related desktop spotlight experiences.", "Spotlight"),
            New FeatureArea("Graphics & Display", "Graphics, display, composition, and presentation clues such as DXGI and DWM.", "Graphics|DXGI|DWM|DirectX|Display|HDR|GPU|Frame|Composition|MPO|VariableRefresh"),
            New FeatureArea("Desktop & Shell", "Windows desktop, Start, taskbar, Explorer, widgets, and shell experiences.", "StartMenu|StartExperience|Taskbar|Explorer|WindowsShell|ShellExperience|TaskView|Widgets|VirtualDesktop|DesktopWindow"),
            New FeatureArea("AI & Copilot", "Names that refer to AI, Copilot, Recall, or semantic features.", "Copilot|Recall|Semantic|ArtificialIntelligence|(?<![A-Za-z0-9])AI(?=[A-Z_0-9]|$)|(?<=[a-z])AI(?=[A-Z])"),
            New FeatureArea("Setup & Servicing", "Setup, provisioning, updates, and servicing clues such as OOBE, CBS, and Servicing.", "CBS|OOBE|Servicing|Provision|Setup|WaaS|Update"),
            New FeatureArea("Security & Device Management", "Security, identity, policy, and device-management clues such as UAC, LSA, AMSI, and MDM.", "UAC|LSA|AMSI|Defender|Credential|Security|Privacy|MDM|Policy|Secure")
        }
    End Function
End Class

Partial Public Class GUI
    Private Const FeatureAreaColumnName As String = "FeatureArea"
    Private Const CategoryButtonName As String = "RB_FeatureAreas"

    Private _featureAreaHome As Panel
    Private _featureAreaCards As FlowLayoutPanel
    Private _featureAreaHeading As Label
    Private _featureAreaSummary As Label
    Private _featureAreaButton As RadButton
    Private _activeFeatureAreaFilter As FilterDescriptor
    Private _featureAreaColumnReady As Boolean
    Private _featureAreaDataLoaded As Boolean
    Private ReadOnly _featureAreaCounts As New Dictionary(Of String, Integer)(StringComparer.Ordinal)

    Private Sub InitializeFeatureAreasHome()
        ResetFeatureAreaCounts()
        EnsureFeatureAreaColumn()
        CreateFeatureAreaHome()

        _featureAreaButton = New RadButton With {
            .Name = CategoryButtonName,
            .Text = "All Features",
            .Size = New Size(112, 28),
            .Location = New Point(776, 5),
            .ThemeName = "Fluent"
        }
        AddHandler _featureAreaButton.Click, AddressOf ToggleFeatureAreaHome
        P_CommandPanel.Controls.Add(_featureAreaButton)
        _featureAreaButton.BringToFront()

        RGV_MainGridView.Visible = False
        _featureAreaHome.Visible = True
        _featureAreaHome.BringToFront()
        UpdateFeatureAreaHome()
    End Sub

    Private Sub EnsureFeatureAreaColumn()
        If _featureAreaColumnReady Then Return
        _featureAreaColumnReady = True
        If RGV_MainGridView.MasterTemplate.Columns.Contains(FeatureAreaColumnName) Then Return

        Dim areaColumn As New GridViewTextBoxColumn With {
            .Name = FeatureAreaColumnName,
            .HeaderText = "Feature Area",
            .IsVisible = False,
            .ReadOnly = True,
            .AllowGroup = False,
            .AllowHide = False,
            .AllowSort = False,
            .VisibleInColumnChooser = False
        }
        RGV_MainGridView.MasterTemplate.Columns.Add(areaColumn)
    End Sub

    Private Sub CreateFeatureAreaHome()
        _featureAreaHome = New Panel With {
            .Name = "P_FeatureAreaHome",
            .Dock = DockStyle.Fill,
            .AutoScroll = True,
            .BackColor = SystemColors.Control,
            .Visible = False
        }

        Dim header As New Panel With {
            .Dock = DockStyle.Top,
            .Height = 116,
            .Padding = New Padding(24, 18, 24, 8),
            .BackColor = SystemColors.Control
        }
        Dim heading As New Label With {
            .AutoSize = True,
            .Text = "Explore Windows feature areas",
            .Font = New Font("Segoe UI", 20.0!, FontStyle.Bold),
            .Location = New Point(24, 14),
            .ForeColor = SystemColors.ControlText
        }
        _featureAreaHeading = heading

        Dim summary As New Label With {
            .AutoSize = False,
            .Text = "Choose a build or load a feature list to see matching names grouped below.",
            .Font = New Font("Segoe UI", 10.0!),
            .Location = New Point(26, 58),
            .Size = New Size(930, 48),
            .ForeColor = SystemColors.ControlText
        }
        _featureAreaSummary = summary
        header.Controls.Add(summary)
        header.Controls.Add(heading)

        _featureAreaCards = New FlowLayoutPanel With {
            .Dock = DockStyle.Fill,
            .AutoScroll = True,
            .FlowDirection = FlowDirection.LeftToRight,
            .WrapContents = True,
            .Padding = New Padding(20, 10, 20, 20),
            .BackColor = SystemColors.Control
        }

        _featureAreaHome.Controls.Add(_featureAreaCards)
        _featureAreaHome.Controls.Add(header)
        P_DataPanel.Controls.Add(_featureAreaHome)
        _featureAreaHome.BringToFront()
    End Sub

    Private Sub AddCategorizedFeatureRow(featureName As String, featureId As String, state As String, stage As String)
        Dim areaName As String = FeatureAreaCatalog.FindArea(featureName)
        RGV_MainGridView.Rows.Add(featureName, featureId, state, stage, areaName)
        If Not _featureAreaCounts.ContainsKey(areaName) Then _featureAreaCounts(areaName) = 0
        _featureAreaCounts(areaName) += 1
        _featureAreaDataLoaded = True
    End Sub

    Private Sub ResetFeatureAreaCounts()
        _featureAreaCounts.Clear()
        For Each area As FeatureArea In FeatureAreaCatalog.Areas
            _featureAreaCounts(area.Name) = 0
        Next
        _featureAreaCounts("Other named features") = 0
        _featureAreaDataLoaded = False
    End Sub

    Private Sub ToggleFeatureAreaHome(sender As Object, e As EventArgs)
        If _featureAreaHome Is Nothing Then Return
        If _featureAreaHome.Visible Then
            ShowFeatureList(Nothing)
        Else
            ShowFeatureAreaHome()
        End If
    End Sub

    Private Sub ShowFeatureAreaHome()
        If _featureAreaHome Is Nothing Then Return
        ClearFeatureAreaFilter()
        UpdateFeatureAreaHome()
        RGV_MainGridView.Visible = False
        _featureAreaHome.Visible = True
        _featureAreaHome.BringToFront()
        _featureAreaButton.Text = "All Features"
        RDDB_PerformAction.Enabled = False
    End Sub

    Private Sub ShowFeatureList(areaName As String)
        If _activeFeatureAreaFilter IsNot Nothing Then
            RGV_MainGridView.MasterTemplate.FilterDescriptors.Remove(_activeFeatureAreaFilter)
            _activeFeatureAreaFilter = Nothing
        End If

        If Not String.IsNullOrWhiteSpace(areaName) Then
            _activeFeatureAreaFilter = New FilterDescriptor(FeatureAreaColumnName, FilterOperator.IsEqualTo, areaName)
            RGV_MainGridView.MasterTemplate.FilterDescriptors.Add(_activeFeatureAreaFilter)
        End If

        _featureAreaHome.Visible = False
        RGV_MainGridView.Visible = True
        RGV_MainGridView.BringToFront()
        _featureAreaButton.Text = "Feature Areas"
        UpdateFeatureActionAvailability(Me, EventArgs.Empty)
        RLE_StatusLabel.Text = If(String.IsNullOrWhiteSpace(areaName), "Showing all loaded features.", "Showing features grouped as " & areaName & ".")
    End Sub

    Private Sub ClearFeatureAreaFilter()
        If _activeFeatureAreaFilter Is Nothing Then Return
        RGV_MainGridView.MasterTemplate.FilterDescriptors.Remove(_activeFeatureAreaFilter)
        _activeFeatureAreaFilter = Nothing
    End Sub

    Private Sub OpenFeatureArea(areaName As String)
        If Not _featureAreaDataLoaded Then
            MessageBox.Show(Me, "Choose a build or load a local feature list before browsing this area.", "Feature list not loaded", MessageBoxButtons.OK, MessageBoxIcon.Information)
            Return
        End If

        ShowFeatureList(areaName)
    End Sub

    Private Sub UpdateFeatureAreaHome()
        If _featureAreaCards Is Nothing Then Return

        Dim counts As Dictionary(Of String, Integer) = _featureAreaCounts
        _featureAreaSummary.Text = If(_featureAreaDataLoaded,
            "Counts are from the loaded feature list. Areas are inferred from names to help browsing; they do not prove what a feature does.",
            "Choose a build or load a feature list to see matching names grouped below. Areas are inferred from names and are only a browsing aid.")

        _featureAreaCards.SuspendLayout()
        Try
            _featureAreaCards.Controls.Clear()
            Dim definitions As IEnumerable(Of FeatureArea) = FeatureAreaCatalog.Areas
            If _featureAreaDataLoaded Then
                definitions = definitions.Where(Function(area) counts(area.Name) > 0)
            End If

            For Each area As FeatureArea In definitions
                AddFeatureAreaCard(area.Name, area.Description, counts(area.Name), _featureAreaDataLoaded)
            Next

            If Not _featureAreaDataLoaded OrElse counts("Other named features") > 0 Then
                AddFeatureAreaCard("Other named features", "Named features that do not match one of the current topic rules.", counts("Other named features"), _featureAreaDataLoaded)
            End If

            If _featureAreaDataLoaded AndAlso counts.Values.Sum() = 0 Then
                _featureAreaSummary.Text = "No feature rows were found in the loaded list. Check the selected file or build."
            End If
        Finally
            _featureAreaCards.ResumeLayout()
        End Try
    End Sub

    Private Sub AddFeatureAreaCard(areaName As String, description As String, count As Integer, dataLoaded As Boolean)
        Dim card As New Panel With {
            .Width = 300,
            .Height = 156,
            .Margin = New Padding(10),
            .Padding = New Padding(14),
            .BorderStyle = BorderStyle.FixedSingle,
            .BackColor = SystemColors.Window
        }
        Dim title As New Label With {
            .AutoSize = False,
            .Text = areaName,
            .Font = New Font("Segoe UI", 12.0!, FontStyle.Bold),
            .Location = New Point(14, 12),
            .Size = New Size(268, 27),
            .ForeColor = SystemColors.ControlText
        }
        Dim detail As New Label With {
            .AutoSize = False,
            .Text = description,
            .Font = New Font("Segoe UI", 9.0!),
            .Location = New Point(15, 43),
            .Size = New Size(266, 51),
            .ForeColor = SystemColors.ControlText
        }
        Dim countLabel As New Label With {
            .AutoSize = True,
            .Text = If(dataLoaded, count.ToString() & " feature(s)", "Load a list to see matches"),
            .Font = New Font("Segoe UI", 9.0!, FontStyle.Bold),
            .Location = New Point(15, 111),
            .ForeColor = SystemColors.ControlText
        }
        Dim browse As New RadButton With {
            .Text = "Browse",
            .Size = New Size(82, 28),
            .Location = New Point(200, 108),
            .ThemeName = "Fluent",
            .Enabled = dataLoaded AndAlso count > 0
        }
        AddHandler browse.Click, Sub(sender, e) OpenFeatureArea(areaName)

        card.Controls.Add(title)
        card.Controls.Add(detail)
        card.Controls.Add(countLabel)
        card.Controls.Add(browse)
        _featureAreaCards.Controls.Add(card)
    End Sub
End Class
