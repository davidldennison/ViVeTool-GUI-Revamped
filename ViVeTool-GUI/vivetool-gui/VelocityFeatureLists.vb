Option Strict On

Imports System
Imports System.Collections.Generic
Imports System.Diagnostics
Imports System.IO
Imports System.Linq
Imports System.Net
Imports System.Text.RegularExpressions
Imports System.Threading.Tasks
Imports System.Windows.Forms
Imports Newtonsoft.Json.Linq

''' <summary>A data-only feature list published by the Windows Velocity Feature Lists project.</summary>
Public NotInheritable Class VelocityFeatureListEntry
    Public Property Channel As String
    Public Property Architecture As String
    Public Property Build As String
    Public Property FileName As String
    Public Property RelativePath As String
    Public Property CommitSha As String
    Public Property Size As Long

    Public ReadOnly Property DisplayName As String
        Get
            Return String.Format("{0} / {1} / {2}", Channel, Architecture, Build)
        End Get
    End Property

    Public Overrides Function ToString() As String
        Return DisplayName
    End Function
End Class

''' <summary>Input for the existing feature-grid background worker.</summary>
Public NotInheritable Class VelocityFeatureListLoadRequest
    Public ReadOnly Property LocalPath As String
    Public ReadOnly Property DisplayName As String
    Public ReadOnly Property Build As String

    Public Sub New(localPath As String, displayName As String, build As String)
        Me.LocalPath = localPath
        Me.DisplayName = displayName
        Me.Build = build
    End Sub
End Class

''' <summary>Downloads catalog metadata and selected plain-text lists from the upstream repository.</summary>
Public NotInheritable Class VelocityFeatureListService
    Private Const ApiRoot As String = "https://api.github.com/repos/phantomofearth/windows-velocity-feature-lists"
    Private Const RawRoot As String = "https://raw.githubusercontent.com/phantomofearth/windows-velocity-feature-lists"
    Private Const MaxListBytes As Long = 2097152
    Private Shared ReadOnly ListNamePattern As New Regex("^(?<build>[0-9]+\.[0-9]+)\.txt$", RegexOptions.IgnoreCase Or RegexOptions.CultureInvariant)
    Private Shared ReadOnly SafePartPattern As New Regex("^[A-Za-z0-9_-]+$", RegexOptions.CultureInvariant)

    Private NotInheritable Class VelocityWebClient
        Inherits WebClient

        Public Property UseGitHubApiHeaders As Boolean

        Protected Overrides Function GetWebRequest(address As Uri) As WebRequest
            Dim request As HttpWebRequest = DirectCast(MyBase.GetWebRequest(address), HttpWebRequest)
            request.UserAgent = "ViVeTool-GUI-Revamped"
            If UseGitHubApiHeaders Then request.Accept = "application/vnd.github+json"
            Return request
        End Function
    End Class

    Private Sub New()
    End Sub

    Public Shared Async Function RefreshCatalogAsync() As Task(Of List(Of VelocityFeatureListEntry))
        Dim commitJson As String = Await DownloadTextAsync(ApiRoot & "/commits/main", True).ConfigureAwait(False)
        Dim commit As JObject = JObject.Parse(commitJson)
        Dim commitSha As String = CStr(commit("sha"))
        If String.IsNullOrWhiteSpace(commitSha) OrElse Not Regex.IsMatch(commitSha, "^[0-9a-f]{40}$", RegexOptions.IgnoreCase) Then
            Throw New InvalidDataException("GitHub did not return a valid main-branch commit ID.")
        End If

        Dim treeJson As String = Await DownloadTextAsync(ApiRoot & "/git/trees/" & commitSha & "?recursive=1", True).ConfigureAwait(False)
        Dim tree As JObject = JObject.Parse(treeJson)
        If CBool(If(tree("truncated"), New JValue(False))) Then
            Throw New InvalidDataException("GitHub returned an incomplete file catalog.")
        End If

        Dim entries As New List(Of VelocityFeatureListEntry)()
        Dim treeItems As JArray = TryCast(tree("tree"), JArray)
        If treeItems Is Nothing Then Throw New InvalidDataException("GitHub returned an unreadable file catalog.")

        For Each item As JObject In treeItems.OfType(Of JObject)()
            If CStr(item("type")) <> "blob" Then Continue For
            Dim relativePath As String = CStr(item("path"))
            If String.IsNullOrWhiteSpace(relativePath) Then Continue For
            Dim parts As String() = relativePath.Split("/"c)
            If parts.Length <> 3 Then Continue For
            Dim match As Match = ListNamePattern.Match(parts(2))
            If Not match.Success OrElse Not SafePartPattern.IsMatch(parts(0)) OrElse Not SafePartPattern.IsMatch(parts(1)) Then Continue For

            Dim fileSize As Long = 0
            Long.TryParse(CStr(item("size")), fileSize)
            If fileSize <= 0 OrElse fileSize > MaxListBytes Then Continue For

            entries.Add(New VelocityFeatureListEntry With {
                .Channel = parts(0),
                .Architecture = parts(1),
                .Build = match.Groups("build").Value,
                .FileName = parts(2),
                .RelativePath = relativePath,
                .CommitSha = commitSha,
                .Size = fileSize
            })
        Next

        If entries.Count = 0 Then Throw New InvalidDataException("No supported build lists were found in the upstream catalog.")
        Return entries
    End Function

    Public Shared Async Function DownloadAndCacheAsync(entry As VelocityFeatureListEntry) As Task(Of String)
        If entry Is Nothing OrElse Not Regex.IsMatch(entry.CommitSha, "^[0-9a-f]{40}$", RegexOptions.IgnoreCase) Then
            Throw New ArgumentException("The selected feature list is invalid.", NameOf(entry))
        End If
        Dim parts As String() = entry.RelativePath.Split("/"c)
        If parts.Length <> 3 OrElse Not SafePartPattern.IsMatch(parts(0)) OrElse Not SafePartPattern.IsMatch(parts(1)) OrElse Not ListNamePattern.IsMatch(parts(2)) Then
            Throw New InvalidDataException("The selected feature list path is invalid.")
        End If

        Dim cacheRoot As String = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ViVeTool-GUI-Revamped", "FeatureLists", "Velocity")
        Dim targetDirectory As String = Path.Combine(cacheRoot, entry.CommitSha, parts(0), parts(1))
        Dim targetPath As String = Path.Combine(targetDirectory, parts(2))
        If File.Exists(targetPath) AndAlso IsValidFeatureList(File.ReadAllText(targetPath)) Then Return targetPath

        Dim content As String = Await DownloadTextAsync(RawRoot & "/" & entry.CommitSha & "/" & entry.RelativePath, False).ConfigureAwait(False)
        If System.Text.Encoding.UTF8.GetByteCount(content) > MaxListBytes Then Throw New InvalidDataException("The selected feature list is larger than the supported size limit.")
        If Not IsValidFeatureList(content) Then Throw New InvalidDataException("The downloaded file does not look like a ViVeTool feature list.")

        Directory.CreateDirectory(targetDirectory)
        Dim temporaryPath As String = targetPath & ".download.tmp"
        Try
            File.WriteAllText(temporaryPath, content, New System.Text.UTF8Encoding(False))
            If File.Exists(targetPath) Then File.Delete(targetPath)
            File.Move(temporaryPath, targetPath)
        Finally
            If File.Exists(temporaryPath) Then File.Delete(temporaryPath)
        End Try
        Return targetPath
    End Function

    Private Shared Async Function DownloadTextAsync(url As String, useGitHubApi As Boolean) As Task(Of String)
        Using client As New VelocityWebClient With {.UseGitHubApiHeaders = useGitHubApi}
            client.Encoding = System.Text.Encoding.UTF8
            Return Await client.DownloadStringTaskAsync(New Uri(url)).ConfigureAwait(False)
        End Using
    End Function

    Private Shared Function IsValidFeatureList(content As String) As Boolean
        If String.IsNullOrWhiteSpace(content) Then Return False
        Dim hasSection As Boolean = Regex.IsMatch(content, "(?m)^##\s+[^\r\n:]{1,80}:\s*$", RegexOptions.CultureInvariant)
        Dim hasFeature As Boolean = Regex.IsMatch(content, "(?m)^\s*[^#\r\n:][^:\r\n]{0,500}:\s*[0-9]+\s*$", RegexOptions.CultureInvariant)
        Return hasSection AndAlso hasFeature
    End Function
End Class

''' <summary>A small picker for refreshing and loading upstream feature-list snapshots.</summary>
Public NotInheritable Class VelocityFeatureListPickerDialog
    Inherits Form

    Private ReadOnly _channel As New ComboBox()
    Private ReadOnly _architecture As New ComboBox()
    Private ReadOnly _build As New ComboBox()
    Private ReadOnly _status As New Label()
    Private ReadOnly _refreshButton As New Button()
    Private ReadOnly _loadButton As New Button()
    Private ReadOnly _catalog As New List(Of VelocityFeatureListEntry)()
    Private _refreshing As Boolean

    Public Property SelectedEntry As VelocityFeatureListEntry
    Public Property CachedFilePath As String

    Public Sub New()
        Text = "Windows Velocity Feature Lists"
        StartPosition = FormStartPosition.CenterParent
        FormBorderStyle = FormBorderStyle.FixedDialog
        MinimizeBox = False
        MaximizeBox = False
        ShowInTaskbar = False
        ClientSize = New Drawing.Size(500, 220)
        AutoScaleMode = AutoScaleMode.Font

        Dim channelLabel As New Label With {.Text = "Channel", .AutoSize = True, .Location = New Drawing.Point(16, 19)}
        Dim architectureLabel As New Label With {.Text = "Architecture", .AutoSize = True, .Location = New Drawing.Point(16, 58)}
        Dim buildLabel As New Label With {.Text = "Build", .AutoSize = True, .Location = New Drawing.Point(16, 97)}
        ConfigureCombo(_channel, 105, 15)
        ConfigureCombo(_architecture, 105, 54)
        ConfigureCombo(_build, 105, 93)

        _status.Location = New Drawing.Point(16, 129)
        _status.Size = New Drawing.Size(468, 34)
        _status.Text = "Catalogs are downloaded from the upstream repository; lists are cached locally."
        _status.AutoEllipsis = True

        Dim attribution As New LinkLabel With {
            .Text = "Source: phantomofearth/windows-velocity-feature-lists",
            .AutoSize = True,
            .Location = New Drawing.Point(16, 169),
            .LinkColor = Drawing.SystemColors.HotTrack
        }
        AddHandler attribution.LinkClicked, Sub(sender, e) Process.Start(New ProcessStartInfo("https://github.com/phantomofearth/windows-velocity-feature-lists") With {.UseShellExecute = True})

        _refreshButton.Text = "Refresh"
        _refreshButton.Size = New Drawing.Size(86, 28)
        _refreshButton.Location = New Drawing.Point(303, 185)
        _loadButton.Text = "Load"
        _loadButton.Size = New Drawing.Size(86, 28)
        _loadButton.Location = New Drawing.Point(398, 185)
        _loadButton.Enabled = False
        Dim cancelButton As New Button With {.Text = "Cancel", .Size = New Drawing.Size(86, 28), .Location = New Drawing.Point(208, 185), .DialogResult = DialogResult.Cancel}
        AcceptButton = _loadButton
        CancelButton = cancelButton

        Controls.AddRange(New Control() {channelLabel, architectureLabel, buildLabel, _channel, _architecture, _build, _status, attribution, _refreshButton, cancelButton, _loadButton})
        AddHandler _channel.SelectedIndexChanged, AddressOf ChannelChanged
        AddHandler _architecture.SelectedIndexChanged, AddressOf ArchitectureChanged
        AddHandler _build.SelectedIndexChanged, AddressOf BuildChanged
        AddHandler _refreshButton.Click, Async Sub(sender, e) Await RefreshCatalog()
        AddHandler _loadButton.Click, Async Sub(sender, e) Await DownloadSelection()
        AddHandler Shown, Async Sub(sender, e) Await RefreshCatalog()
    End Sub

    Private Shared Sub ConfigureCombo(combo As ComboBox, x As Integer, y As Integer)
        combo.DropDownStyle = ComboBoxStyle.DropDownList
        combo.Location = New Drawing.Point(x, y)
        combo.Size = New Drawing.Size(379, 24)
        combo.Anchor = AnchorStyles.Top Or AnchorStyles.Left Or AnchorStyles.Right
    End Sub

    Private Async Function RefreshCatalog() As Task
        If _refreshing Then Return
        _refreshing = True
        _refreshButton.Enabled = False
        _loadButton.Enabled = False
        _status.Text = "Checking the latest GitHub catalog..."
        Try
            Dim refreshed As List(Of VelocityFeatureListEntry) = Await VelocityFeatureListService.RefreshCatalogAsync()
            _catalog.Clear()
            _catalog.AddRange(refreshed)
            _channel.Items.Clear()
            _architecture.Items.Clear()
            _build.Items.Clear()
            For Each name As String In _catalog.Select(Function(item) item.Channel).Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(Function(item) item, StringComparer.OrdinalIgnoreCase)
                _channel.Items.Add(name)
            Next
            If _channel.Items.Count > 0 Then _channel.SelectedIndex = 0
            _status.Text = String.Format("{0} lists from main @ {1}. Choose a matching channel and build; no nearest-build fallback is used.", _catalog.Count, _catalog(0).CommitSha.Substring(0, 7))
        Catch ex As Exception
            _status.Text = "Could not refresh catalog: " & ex.Message
        Finally
            _refreshing = False
            _refreshButton.Enabled = True
        End Try
    End Function

    Private Sub ChannelChanged(sender As Object, e As EventArgs)
        _architecture.Items.Clear()
        _build.Items.Clear()
        If _channel.SelectedItem Is Nothing Then Return
        Dim channelName As String = CStr(_channel.SelectedItem)
        For Each name As String In _catalog.Where(Function(item) String.Equals(item.Channel, channelName, StringComparison.OrdinalIgnoreCase)).Select(Function(item) item.Architecture).Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(Function(item) item, StringComparer.OrdinalIgnoreCase)
            _architecture.Items.Add(name)
        Next
        If _architecture.Items.Count > 0 Then _architecture.SelectedIndex = 0
    End Sub

    Private Sub ArchitectureChanged(sender As Object, e As EventArgs)
        _build.Items.Clear()
        If _channel.SelectedItem Is Nothing OrElse _architecture.SelectedItem Is Nothing Then Return
        Dim channelName As String = CStr(_channel.SelectedItem)
        Dim architectureName As String = CStr(_architecture.SelectedItem)
        Dim builds As List(Of VelocityFeatureListEntry) = _catalog.
            Where(Function(item) String.Equals(item.Channel, channelName, StringComparison.OrdinalIgnoreCase) AndAlso String.Equals(item.Architecture, architectureName, StringComparison.OrdinalIgnoreCase)).
            OrderByDescending(Function(item) ParseBuild(item.Build)).
            ThenByDescending(Function(item) item.Build, StringComparer.OrdinalIgnoreCase).
            ToList()
        For Each item As VelocityFeatureListEntry In builds
            _build.Items.Add(item)
        Next
        If _build.Items.Count > 0 Then _build.SelectedIndex = 0
        BuildChanged(_build, EventArgs.Empty)
    End Sub

    Private Sub BuildChanged(sender As Object, e As EventArgs)
        Dim selected As VelocityFeatureListEntry = TryCast(_build.SelectedItem, VelocityFeatureListEntry)
        _loadButton.Enabled = selected IsNot Nothing AndAlso Not _refreshing
    End Sub

    Private Async Function DownloadSelection() As Task
        Dim selected As VelocityFeatureListEntry = TryCast(_build.SelectedItem, VelocityFeatureListEntry)
        If selected Is Nothing Then Return
        _loadButton.Enabled = False
        _refreshButton.Enabled = False
        _status.Text = "Downloading and validating " & selected.DisplayName & "..."
        Try
            CachedFilePath = Await VelocityFeatureListService.DownloadAndCacheAsync(selected)
            SelectedEntry = selected
            DialogResult = DialogResult.OK
            Close()
        Catch ex As Exception
            _status.Text = "Could not load list: " & ex.Message
        Finally
            If Not IsDisposed Then
                _refreshButton.Enabled = True
                _loadButton.Enabled = _build.SelectedItem IsNot Nothing
            End If
        End Try
    End Function

    Private Shared Function ParseBuild(value As String) As Decimal
        Dim parsed As Decimal
        If Decimal.TryParse(value, Globalization.NumberStyles.Number, Globalization.CultureInfo.InvariantCulture, parsed) Then Return parsed
        Return Decimal.MinValue
    End Function
End Class
