'ViVeTool-GUI - Windows Feature Control GUI for ViVeTool
'Copyright (C) 2022  Peter Strick / Peters Software Solutions
'
'This program is free software: you can redistribute it and/or modify
'it under the terms of the GNU General Public License as published by
'the Free Software Foundation, either version 3 of the License, or
'(at your option) any later version.
'
'This program is distributed in the hope that it will be useful,
'but WITHOUT ANY WARRANTY; without even the implied warranty of
'MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
'GNU General Public License for more details.
'
'You should have received a copy of the GNU General Public License
'along with this program.  If not, see <https://www.gnu.org/licenses/>.
Option Strict On
Imports Telerik.WinControls, Telerik.WinControls.UI
Imports System.Collections.Generic

''' <summary>
''' ViVeTool GUI - Feature Scanner
''' </summary>
Public Class ScannerUI
    Private WithEvents Proc As Process
    Private Delegate Sub AppendStdOutDelegate(text As String)
    Private Delegate Sub AppendStdErrDelegate(text As String)
    Private _rootPathField As TextBox
    Private _serverChecks As New List(Of CheckBox)()
    Private _serverPathFields As New List(Of TextBox)()
    Private _customServerFields As New List(Of TextBox)()
    Private _skipDownloadButton As Button
    Private _stopDownloadButton As Button
    Private ReadOnly _featureProcessGate As New Object()
    Private _collection As SymbolCollection
    Private _matchingImageRoot As String = "C:\"
    Private _featureScanActive As Boolean
    Private _downloadActive As Boolean
    Private _closeAfterStop As Boolean
    Private _setupConfigured As Boolean
    Private _preferences As SymbolScanPreferences
    Public BuildNumber As String = My.Computer.Registry.GetValue("HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows NT\CurrentVersion", "CurrentBuildNumber", Nothing).ToString

    Private Shared ReadOnly DefaultServerNames As String() = {
        "Microsoft (default)", "NuGet symbols", "NVIDIA driver symbols", "CUDA Toolkit symbols"
    }
    Private Shared ReadOnly DefaultServerUrls As String() = {
        "https://msdl.microsoft.com/download/symbols",
        "https://symbols.nuget.org/download/symbols",
        "https://driver-symbols.nvidia.com/",
        "https://cudatoolkit-symbols.nvidia.com/"
    }

    Private Sub ConfigureScanSetupControls()
        If _setupConfigured Then Return
        _setupConfigured = True
        FSW_SymbolPath.EnableRaisingEvents = False

        Me.Text = "ViVeTool GUI - Revamped Feature Scanner"
        Me.Size = New Size(880, 620)
        Me.MinimumSize = New Size(850, 570)
        RPVP_Setup.AutoScroll = True
        RL_Introduction.Location = New Point(0, 3)
        RL_Introduction.Size = New Size(820, 48)
        RL_Introduction.Text = "Download matching PDBs for executable images under the selected root. Choose the symbol servers below, or scan an existing PDB folder directly with Mach2."
        RL_Introduction.TextAlignment = ContentAlignment.TopLeft

        Dim rootLabel = MakeSetupLabel("Scan root", 6, 58, 118)
        _preferences = SymbolScanPreferences.Load()
        Dim configuredRoot = If(String.IsNullOrWhiteSpace(_preferences.RootPath), "C:\", _preferences.RootPath)
        _rootPathField = MakeSetupTextBox(configuredRoot, 131, 55, 581)
        RPVP_Setup.Controls.Add(rootLabel)
        RPVP_Setup.Controls.Add(_rootPathField)

        RL_DbgPath.Location = New Point(6, 88)
        RTB_DbgPath.Location = New Point(131, 84)
        RTB_DbgPath.Size = New Size(581, 28)
        RL_SymbolPath.Text = "Symbols folder"
        RL_SymbolPath.Location = New Point(6, 119)
        RTB_SymbolPath.Location = New Point(131, 115)
        RTB_SymbolPath.Size = New Size(581, 28)
        RTB_SymbolPath.ReadOnly = False
        If String.IsNullOrWhiteSpace(RTB_SymbolPath.Text) Then
            RTB_SymbolPath.Text = "F:\Symbols-FULL"
        End If
        RB_DbgPath_Browse.Location = New Point(718, 84)
        RB_SymbolPath_Browse.Location = New Point(718, 115)

        Dim defaultsBox As New GroupBox With {
            .Text = "Symbol servers (Microsoft selected by default)",
            .Location = New Point(6, 147),
            .Size = New Size(808, 108),
            .Anchor = AnchorStyles.Top Or AnchorStyles.Left Or AnchorStyles.Right
        }
        For index = 0 To DefaultServerNames.Length - 1
            Dim rowY = 19 + index * 21
            Dim selected = New CheckBox With {
                .Text = DefaultServerNames(index),
                .Checked = If(_preferences.EnabledDefaultServers IsNot Nothing AndAlso _preferences.EnabledDefaultServers.Count > index,
                              _preferences.EnabledDefaultServers(index), index = 0),
                .AutoSize = False,
                .Location = New Point(8, rowY),
                .Size = New Size(155, 20),
                .Tag = index
            }
            Dim pathField = New TextBox With {
                .Location = New Point(166, rowY),
                .Size = New Size(630, 20),
                .Anchor = AnchorStyles.Top Or AnchorStyles.Left Or AnchorStyles.Right,
                .ReadOnly = True
            }
            _serverChecks.Add(selected)
            _serverPathFields.Add(pathField)
            defaultsBox.Controls.Add(selected)
            defaultsBox.Controls.Add(pathField)
        Next
        RPVP_Setup.Controls.Add(defaultsBox)

        Dim customBox As New GroupBox With {
            .Text = "Additional symbol servers (optional; enter a URL or a complete srv*/symsrv* path)",
            .Location = New Point(6, 260),
            .Size = New Size(808, 133),
            .Anchor = AnchorStyles.Top Or AnchorStyles.Left Or AnchorStyles.Right
        }
        For index = 0 To 4
            Dim customLabel As New Label With {
                .Text = "Server " & (index + 1).ToString(),
                .Location = New Point(8, 21 + index * 21),
                .Size = New Size(72, 20),
                .TextAlign = ContentAlignment.MiddleLeft
            }
            Dim customField As New TextBox With {
                .Location = New Point(82, 21 + index * 21),
                .Size = New Size(714, 20),
                .Anchor = AnchorStyles.Top Or AnchorStyles.Left Or AnchorStyles.Right
            }
            If _preferences.AdditionalServers IsNot Nothing AndAlso _preferences.AdditionalServers.Count > index Then
                customField.Text = _preferences.AdditionalServers(index)
            End If
            _customServerFields.Add(customField)
            customBox.Controls.Add(customLabel)
            customBox.Controls.Add(customField)
        Next
        RPVP_Setup.Controls.Add(customBox)

        Dim selectAll As New Button With {.Text = "Select all four", .Location = New Point(6, 400), .Size = New Size(140, 30)}
        AddHandler selectAll.Click, Sub()
                                        For Each server In _serverChecks
                                            server.Checked = True
                                        Next
                                    End Sub
        RPVP_Setup.Controls.Add(selectAll)
        RB_Continue.Text = "Download Symbols"
        RB_Continue.Location = New Point(303, 400)
        RB_Continue.Size = New Size(150, 30)
        _skipDownloadButton = New Button With {
            .Text = "Scan Existing Symbols",
            .Location = New Point(462, 400),
            .Size = New Size(172, 30)
        }
        AddHandler _skipDownloadButton.Click, AddressOf SkipSymbolDownload_Click
        RPVP_Setup.Controls.Add(_skipDownloadButton)

        _stopDownloadButton = New Button With {
            .Text = "Stop Download",
            .Enabled = False,
            .Location = New Point(692, 145),
            .Size = New Size(120, 28),
            .Anchor = AnchorStyles.Top Or AnchorStyles.Right
        }
        AddHandler _stopDownloadButton.Click, AddressOf StopDownload_Click
        RPVP_DownloadPDB.Controls.Add(_stopDownloadButton)
        RL_DownloadIntroduction.Location = New Point(6, 6)
        RL_DownloadIntroduction.Text = "Collecting matching symbols from the selected image root. Detailed output is saved in the symbols folder. When collection finishes, this scanner starts Mach2 automatically. Stop ends collection and leaves downloaded files in place."
        RL_DownloadIntroduction.Size = New Size(808, 125)
        RTB_PDBDownloadStatus.Location = New Point(6, 184)
        RTB_PDBDownloadStatus.Size = New Size(808, 285)

        If String.IsNullOrWhiteSpace(RTB_DbgPath.Text) AndAlso IO.File.Exists(SymbolCollection.DefaultSymChk) Then
            RTB_DbgPath.Text = SymbolCollection.DefaultSymChk
        End If
        UpdateDefaultServerPaths()
        AddHandler RTB_SymbolPath.TextChanged, AddressOf SymbolPath_TextChanged
    End Sub

    Private Function MakeSetupLabel(text As String, x As Integer, y As Integer, width As Integer) As Label
        Return New Label With {.Text = text, .Location = New Point(x, y), .Size = New Size(width, 24), .TextAlign = ContentAlignment.MiddleLeft}
    End Function

    Private Function MakeSetupTextBox(text As String, x As Integer, y As Integer, width As Integer) As TextBox
        Return New TextBox With {.Text = text, .Location = New Point(x, y), .Size = New Size(width, 24), .Anchor = AnchorStyles.Top Or AnchorStyles.Left Or AnchorStyles.Right}
    End Function

    Private Sub SymbolPath_TextChanged(sender As Object, e As EventArgs)
        UpdateDefaultServerPaths()
    End Sub

    Private Sub UpdateDefaultServerPaths()
        For index = 0 To _serverPathFields.Count - 1
            _serverPathFields(index).Text = DefaultServerUrls(index)
        Next
    End Sub

    Private Function BuildSymbolServerPath() As String
        Dim servers As New List(Of String)()
        For index = 0 To _serverChecks.Count - 1
            If _serverChecks(index).Checked Then servers.Add(DefaultServerUrls(index))
        Next
        servers.AddRange(_customServerFields.Select(Function(field) field.Text.Trim()).Where(Function(value) value.Length > 0))
        Return SymbolCollection.BuildSymbolPath(RTB_SymbolPath.Text.Trim(), servers)
    End Function

    Private Sub SaveScanPreferences()
        If _preferences Is Nothing Then _preferences = New SymbolScanPreferences()
        _preferences.RootPath = _rootPathField.Text.Trim()
        _preferences.EnabledDefaultServers = _serverChecks.Select(Function(item) item.Checked).ToList()
        _preferences.AdditionalServers = _customServerFields.Select(Function(item) item.Text.Trim()).ToList()
        _preferences.Save()
    End Sub

    ''' <summary>
    ''' Debugging Tools/symchk.exe Path Browse Button
    ''' </summary>
    ''' <param name="sender">Default sender Object</param>
    ''' <param name="e">Default EventArgs</param>
    Private Sub RB_DbgPath_Browse_Click(sender As Object, e As EventArgs) Handles RB_DbgPath_Browse.Click
        Dim OFD As New OpenFileDialog With {
            .InitialDirectory = "C:\",
            .Title = "Path to symchk.exe from the Windows Debugging Tools",
            .Filter = "Symbol Checker|symchk.exe"
        }

        If OFD.ShowDialog() = DialogResult.OK Then
            RTB_DbgPath.Text = OFD.FileName
        End If
    End Sub

    ''' <summary>
    ''' Symbol Path Browse Button
    ''' </summary>
    ''' <param name="sender">Default sender Object</param>
    ''' <param name="e">Default EventArgs</param>
    Private Sub RB_SymbolPath_Browse_Click(sender As Object, e As EventArgs) Handles RB_SymbolPath_Browse.Click
        Dim FBD As New FolderBrowserDialog With {
            .ShowNewFolderButton = True,
            .Description = "Select a symbols folder to download into, or an existing PDB folder to scan."
        }

        If FBD.ShowDialog() = DialogResult.OK Then
            RTB_SymbolPath.Text = FBD.SelectedPath
        End If
    End Sub

    ''' <summary>
    ''' Show a ToolTip for 15 Seconds when hovering over RTB_SymbolPath
    ''' </summary>
    ''' <param name="sender">Default sender Object</param>
    ''' <param name="e">ToolTipTextNeeded EventArgs</param>
    Private Sub RTB_DbgPath_ToolTipTextNeeded(sender As Object, e As ToolTipTextNeededEventArgs) Handles RTB_DbgPath.ToolTipTextNeeded
        e.ToolTip.AutoPopDelay = 15000
        e.ToolTipText = "Example Path: C:\Program Files\Windows Kits\10\Debuggers\x64\symchk.exe"
    End Sub

    ''' <summary>
    ''' Show a ToolTip for 15 Seconds when hovering over RTB_SymbolPath
    ''' </summary>
    ''' <param name="sender">Default sender Object</param>
    ''' <param name="e">ToolTipTextNeeded EventArgs</param>
    Private Sub RTB_SymbolPath_ToolTipTextNeeded(sender As Object, e As ToolTipTextNeededEventArgs) Handles RTB_SymbolPath.ToolTipTextNeeded
        e.ToolTip.AutoPopDelay = 15000
        e.ToolTipText = "Use an existing PDB folder to regenerate the feature list without downloading again."
    End Sub

    ''' <summary>
    ''' Start collection after validating the selected paths and symbol servers.
    ''' </summary>
    ''' <param name="sender">Default sender Object</param>
    ''' <param name="e">Default EventArgs</param>
    Private Sub RB_Continue_Click(sender As Object, e As EventArgs) Handles RB_Continue.Click
        If _downloadActive OrElse _featureScanActive Then Return
        Try
            _matchingImageRoot = IO.Path.GetFullPath(_rootPathField.Text.Trim())
            _collection = New SymbolCollection(_matchingImageRoot, RTB_SymbolPath.Text.Trim(), RTB_DbgPath.Text.Trim(), BuildSymbolServerPath())
            _collection.Validate()
            SaveScanPreferences()
            My.Settings.DebuggerPath = RTB_DbgPath.Text.Trim()
            My.Settings.SymbolPath = IO.Path.GetFullPath(RTB_SymbolPath.Text.Trim())
            My.Settings.Save()
            RPVP_Setup.Enabled = False
            RPVP_Done.Enabled = False
            RPVP_ScanPDB.Enabled = False
            RPVP_DownloadPDB.Enabled = True
            RPV_Main.SelectedPage = RPVP_DownloadPDB
            RTB_PDBDownloadStatus.Clear()
            _stopDownloadButton.Enabled = True
            _downloadActive = True
            Dim worker As New Threading.Thread(AddressOf DownloadPDBFiles) With {.IsBackground = True}
            worker.Start()
        Catch ex As Exception
            MessageBox.Show(ex.Message, "Symbol collection setup", MessageBoxButtons.OK, MessageBoxIcon.Error)
        End Try
    End Sub

    Private Sub SkipSymbolDownload_Click(sender As Object, e As EventArgs)
        If _downloadActive OrElse _featureScanActive Then Return
        If Not IO.Directory.Exists(RTB_SymbolPath.Text.Trim()) Then
            MessageBox.Show("Choose an existing folder containing PDB files. Results depend on the available symbols and matching images.", "Symbols folder required", MessageBoxButtons.OK, MessageBoxIcon.Information)
            Return
        End If
        If Not IO.File.Exists(IO.Path.Combine(Application.StartupPath, "mach2.exe")) Then
            MessageBox.Show("mach2.exe was not found next to the scanner.", "Mach2 missing", MessageBoxButtons.OK, MessageBoxIcon.Error)
            Return
        End If
        Try
            _matchingImageRoot = IO.Path.GetFullPath(_rootPathField.Text.Trim())
            If Not IO.Directory.Exists(_matchingImageRoot) Then Throw New IO.DirectoryNotFoundException("Image root not found: " & _matchingImageRoot)
            My.Settings.SymbolPath = IO.Path.GetFullPath(RTB_SymbolPath.Text.Trim())
            My.Settings.Save()
            SaveScanPreferences()
        Catch ex As Exception
            MessageBox.Show(ex.Message, "Symbol folder", MessageBoxButtons.OK, MessageBoxIcon.Error)
            Return
        End Try
        RPVP_Setup.Enabled = False
        RPVP_Done.Enabled = False
        RPVP_DownloadPDB.Enabled = False
        RPVP_ScanPDB.Enabled = True
        RPV_Main.SelectedPage = RPVP_ScanPDB
        _featureScanActive = True
        Dim worker As New Threading.Thread(AddressOf RunFeatureScan) With {.IsBackground = True}
        worker.Start()
    End Sub

    Private Sub StopDownload_Click(sender As Object, e As EventArgs)
        _stopDownloadButton.Enabled = False
        If _collection IsNot Nothing Then _collection.Cancel()
    End Sub

    Private Sub ScannerUI_FormClosing(sender As Object, e As FormClosingEventArgs) Handles MyBase.FormClosing
        If Not _downloadActive AndAlso Not _featureScanActive Then Return
        e.Cancel = True
        _closeAfterStop = True
        If _downloadActive AndAlso _collection IsNot Nothing Then _collection.Cancel()
        SyncLock _featureProcessGate
            If _featureScanActive AndAlso Proc IsNot Nothing Then
                Try
                    If Not Proc.HasExited Then Proc.Kill()
                Catch ex As InvalidOperationException
                    'The process may have already exited, or may not have started yet.
                End Try
            End If
        End SyncLock
    End Sub

    Private Sub FinishOperation()
        Invoke(Sub()
                   _downloadActive = False
                   _featureScanActive = False
                   _stopDownloadButton.Enabled = False
                   RPVP_Setup.Enabled = True
                   If _closeAfterStop Then Me.Close()
               End Sub)
    End Sub

    Private Sub RunFeatureScan()
        Try
            ScanPDBFiles()
        Finally
            FinishOperation()
        End Try
    End Sub

    Private Sub DownloadPDBFiles()
        Try
            Dim result = _collection.Run(Sub(line) AppendStdOut(line & Environment.NewLine))
            If _closeAfterStop Then Return
            If _collection.Cancelled Then
                AppendStdOut("Collection stopped. Downloaded symbols remain in the selected folder." & Environment.NewLine)
                Return
            End If
            If Not _collection.HasSummary Then
                Throw New InvalidOperationException("SymChk exited without a completion summary (exit code " & result.ToString() & "). See " & _collection.LogPath)
            End If
            AppendStdOut("Symbol collection finished. Log: " & _collection.LogPath & Environment.NewLine)
            Invoke(Sub()
                       _featureScanActive = True
                       _downloadActive = False
                       _stopDownloadButton.Enabled = False
                       RPVP_DownloadPDB.Enabled = False
                       RPVP_ScanPDB.Enabled = True
                       RPV_Main.SelectedPage = RPVP_ScanPDB
                   End Sub)
            If Not _closeAfterStop Then ScanPDBFiles()
        Catch ex As Exception
            If Not _closeAfterStop Then
                Invoke(Sub() MessageBox.Show(ex.Message, "Symbol collection stopped", MessageBoxButtons.OK, MessageBoxIcon.Error))
            End If
        Finally
            FinishOperation()
        End Try
    End Sub

    Private Sub MyProcess_ErrorDataReceived(sender As Object, e As DataReceivedEventArgs) Handles Proc.ErrorDataReceived
        AppendStdErr(e.Data & Environment.NewLine)
    End Sub

    ''' <summary>
    ''' Send the Standard Output to AppendStdOut
    ''' </summary>
    ''' <param name="sender">Default sender Object</param>
    ''' <param name="e">DataReceived EventArgs</param>
    Private Sub MyProcess_OutputDataReceived(sender As Object, e As DataReceivedEventArgs) Handles Proc.OutputDataReceived
        AppendStdOut(e.Data & Environment.NewLine)
    End Sub

    ''' <summary>
    ''' Append Standard Process Output to RTB_PDBDownloadStatus
    ''' </summary>
    ''' <param name="text">Text to append</param>
    Private Sub AppendStdOut(text As String)
        If RTB_PDBDownloadStatus.InvokeRequired Then
            Dim myDelegate As New AppendStdOutDelegate(AddressOf AppendStdOut)
            If Not IsDisposed AndAlso IsHandleCreated Then BeginInvoke(myDelegate, text)
        Else
            If RTB_PDBDownloadStatus.TextLength > 50000 Then
                RTB_PDBDownloadStatus.Select(0, 25000)
                RTB_PDBDownloadStatus.SelectedText = "[Earlier status removed from the window; full details remain in the scan log.]" & Environment.NewLine
            End If
            RTB_PDBDownloadStatus.AppendText(text)
        End If
    End Sub

    ''' <summary>
    ''' Append Error Process Output to RTB_PDBDownloadStatus
    ''' </summary>
    ''' <param name="text">Text to append</param>
    Private Sub AppendStdErr(text As String)
        If RTB_PDBDownloadStatus.InvokeRequired Then
            Dim myDelegate As New AppendStdErrDelegate(AddressOf AppendStdErr)
            If Not IsDisposed AndAlso IsHandleCreated Then BeginInvoke(myDelegate, text)
        Else
            RTB_PDBDownloadStatus.AppendText(text)
        End If
    End Sub

    ''' <summary>
    ''' When a PDB File is downloaded, display the File Name in the Text Box
    ''' </summary>
    ''' <param name="sender">Default sender Object</param>
    ''' <param name="e">IO.FileSystem EventArgs</param>
    Private Sub FSW_SymbolPath_Created(sender As Object, e As IO.FileSystemEventArgs) Handles FSW_SymbolPath.Created
        RTB_PDBDownloadStatus.AppendText("[" & Date.Now.TimeOfDay.Hours & ":" & Date.Now.TimeOfDay.Minutes & "] Symbol " & e.Name & " downloaded." & vbNewLine)
    End Sub

    Private Sub ScanPDBFiles()
        Invoke(Sub()
                   RL_SymbolSize.Text = "Symbol folder: " & My.Settings.SymbolPath
                   RL_SymbolFiles.Text = "Scanning PDBs with Mach2..."
                   RL_SymbolFolders.Text = "Matching image root: " & _matchingImageRoot
               End Sub)

        'Scan the .pdb files
        Proc = New Process()
        With Proc.StartInfo
            .FileName = Application.StartupPath & "\mach2.exe" 'Path to mach2.exe
            Dim matchingImageRoot = SymbolCollection.QuoteArgument(_matchingImageRoot)
            .Arguments = "scan " & SymbolCollection.QuoteArgument(My.Settings.SymbolPath) & " -i " & matchingImageRoot &
                         " -o " & SymbolCollection.QuoteArgument(IO.Path.Combine(My.Settings.SymbolPath, BuildNumber & ".txt")) & " -u -s"
            .WorkingDirectory = Application.StartupPath 'Set the Working Directory to the path of mach2
            .UseShellExecute = True 'mach2 will crash without this
            .CreateNoWindow = False 'Create a Window
            .WindowStyle = ProcessWindowStyle.Hidden 'Keep the scanner workflow in this form
            .RedirectStandardError = False 'mach2 will crash without this
            .RedirectStandardOutput = False 'mach2 will crash without this
        End With

        Dim scanSucceeded As Boolean = False
        Try
            If Not IO.Directory.Exists(My.Settings.SymbolPath) Then
                Throw New IO.DirectoryNotFoundException("The configured symbol folder does not exist: " & My.Settings.SymbolPath)
            End If
            If Not IO.File.Exists(Proc.StartInfo.FileName) Then
                Throw New IO.FileNotFoundException("Mach2 was not found next to the feature scanner.", Proc.StartInfo.FileName)
            End If

            Do
                If _closeAfterStop Then Exit Do
                SyncLock _featureProcessGate
                    If _closeAfterStop Then Exit Do
                    Proc.Start()
                End SyncLock
                Proc.WaitForExit()
                If _closeAfterStop Then Exit Do

                If Proc.ExitCode = 0 Then
                    Dim scanOutputPath = IO.Path.Combine(My.Settings.SymbolPath, BuildNumber & ".txt")
                    If Not IO.File.Exists(scanOutputPath) OrElse New IO.FileInfo(scanOutputPath).Length = 0 Then
                        Throw New IO.InvalidDataException("Mach2 reported success but did not create a non-empty feature list: " & scanOutputPath)
                    End If
                    Dim scanErrorPath = scanOutputPath & ".scan-errors.txt"
                    If IO.File.Exists(scanErrorPath) Then
                        Dim firstErrorReportLine = IO.File.ReadLines(scanErrorPath).FirstOrDefault()
                        If Not String.IsNullOrWhiteSpace(firstErrorReportLine) AndAlso
                           firstErrorReportLine.IndexOf("skipped 0 PDB", StringComparison.OrdinalIgnoreCase) < 0 Then
                            Invoke(Sub() MessageBox.Show("Mach2 completed with one or more unreadable PDB files. The feature list may be partial." & vbNewLine & vbNewLine &
                                                         "Review the PDB error report before relying on missing IDs:" & vbNewLine & scanErrorPath,
                                                         "Feature scan completed with warnings", MessageBoxButtons.OK, MessageBoxIcon.Warning))
                        End If
                    End If
                    scanSucceeded = True
                    Exit Do
                End If

                Dim retryChoice As DialogResult = DialogResult.Cancel
                Invoke(Sub()
                           retryChoice = MessageBox.Show(
                               "Mach2 could not complete the symbol scan (exit code " & Proc.ExitCode.ToString() & ")." & vbNewLine &
                               "Verify the selected symbols folder and matching image root. Retry the scan?",
                               "Feature scan failed", MessageBoxButtons.RetryCancel, MessageBoxIcon.Error, MessageBoxDefaultButton.Button2)
                       End Sub)
                If retryChoice <> DialogResult.Retry Then Exit Do
            Loop
        Catch ex As Exception
            Invoke(Sub()
                       MessageBox.Show("The feature scan could not be started or completed." & vbNewLine & vbNewLine & ex.Message,
                                       "Feature scan failed", MessageBoxButtons.OK, MessageBoxIcon.Error)
                   End Sub)
        End Try

        SyncLock _featureProcessGate
            Proc.Dispose()
            Proc = Nothing
        End SyncLock
        If _closeAfterStop Then Return
        If Not scanSucceeded Then
            Invoke(Sub() RTB_PDBDownloadStatus.AppendText("Scan failed or was cancelled. Correct the error and start a new scan." & vbNewLine))
            Return
        End If

        'Disable the current tab and move to the Done Tab only after a successful scan.
        Invoke(Sub()
                   RPVP_Done.Enabled = True
                   RPV_Main.SelectedPage = RPVP_Done
                   RPVP_ScanPDB.Enabled = False
               End Sub)
        Done()
    End Sub

    ''' <summary>
    ''' Last things to do in the Done Tab.
    ''' </summary>
    Private Sub Done()
        'Replace Labels
        Invoke(Sub()
                   RL_OutputFile.Text = "Output File: " & My.Settings.SymbolPath & "\" & BuildNumber & ".txt"
                   RB_OA_DeleteSymbolPath.Text = "Delete " & My.Settings.SymbolPath
                   RL_Done.Text.Replace("Features.txt", BuildNumber & ".txt")
                   RB_OA_CopyFeaturesTXT.Text.Replace("Features.txt", BuildNumber & ".txt")
               End Sub)

        'Show Notification
        Invoke(Sub()
                   Try
                       Dim RDA_Done As New RadDesktopAlert With {
                        .CaptionText = "Debug Symbol Scan complete",
                        .ContentText = "The Debug Symbol Scan is complete. Return to the ViVeTool GUI Feature Scanner to find out more.",
                        .Opacity = 1,
                        .ShowCloseButton = True,
                        .ShowPinButton = False,
                        .ShowOptionsButton = False,
                        .AutoClose = False,
                        .AutoSize = True,
                        .CanMove = False,
                        .FadeAnimationType = FadeAnimationType.FadeOut,
                        .IsPinned = True,
                        .PopupAnimationDirection = RadDirection.Up
                    }
                       RDA_Done.Show()
                   Catch ex As Exception
                       'Sometimes, again rarely the RadDesktopAlert will fail so we fall back to a god ol' message box
                       MsgBox("The Debug Symbol Scan is complete. Return to the ViVeTool GUI Feature Scanner to find out more.", vbInformation, "Debug Symbol Scan complete")
                   End Try
               End Sub)
    End Sub

    ''' <summary>
    ''' Copy the Features.txt File to the Desktop
    ''' </summary>
    ''' <param name="sender">Default sender Object</param>
    ''' <param name="e">Default EventArgs</param>
    Private Sub RB_OA_CopyFeaturesTXT_Click(sender As Object, e As EventArgs) Handles RB_OA_CopyFeaturesTXT.Click
        Try
            IO.File.Copy(My.Settings.SymbolPath & "\" & BuildNumber & ".txt", My.Computer.FileSystem.SpecialDirectories.Desktop & "\" & BuildNumber & ".txt")
            Dim RTD As New RadTaskDialogPage With {
                       .Caption = " File Copy successful",
                       .Heading = BuildNumber & ".txt was successfully copied to your desktop.",
                       .Icon = RadTaskDialogIcon.ShieldSuccessGreenBar
                   }

            'Show the Message Box
            RadTaskDialog.ShowDialog(RTD)
        Catch ex As Exception
            'Create a Button that on Click, copies the Exception Text
            Dim CopyExAndClose As New RadTaskDialogButton With {
                    .Text = "Copy Exception and Close"
                }
            AddHandler CopyExAndClose.Click, New EventHandler(Sub()
                                                                  Try
                                                                      My.Computer.Clipboard.SetText(ex.ToString)
                                                                  Catch clipex As Exception
                                                                      'Do nothing
                                                                  End Try
                                                              End Sub)

            Dim RTD As New RadTaskDialogPage With {
                        .Caption = " An Exception occurred",
                        .Heading = "An Exception occurred",
                        .Text = "An Exception occurred while trying to copy " & BuildNumber & ".txt to your desktop.",
                        .Icon = RadTaskDialogIcon.ShieldErrorRedBar
                    }

            'Add the Exception Text to the Expander
            RTD.Expander.Text = ex.Message

            'Set the Text for the "Collapse Info" and "More Info" Buttons
            RTD.Expander.ExpandedButtonText = "Collapse Exception"
            RTD.Expander.CollapsedButtonText = "Show Exception"

            'Add the Button to the Message Box
            RTD.CommandAreaButtons.Add(CopyExAndClose)

            'Show the Message Box
            RadTaskDialog.ShowDialog(RTD)
        End Try
    End Sub

    ''' <summary>
    ''' Delete the Symbol Folder
    ''' </summary>
    ''' <param name="sender">Default sender Object</param>
    ''' <param name="e">Default EventArgs</param>
    Private Sub RB_OA_DeleteSymbolPath_Click(sender As Object, e As EventArgs) Handles RB_OA_DeleteSymbolPath.Click
        Try
            IO.Directory.Delete(My.Settings.SymbolPath, True)
            Dim RTD As New RadTaskDialogPage With {
                       .Caption = " Symbol Folder deleted successfully",
                       .Heading = My.Settings.SymbolPath & "was successfully deleted.",
                       .Icon = RadTaskDialogIcon.ShieldSuccessGreenBar
                   }

            'Show the Message Box
            RadTaskDialog.ShowDialog(RTD)
        Catch ex As Exception
            'Create a Button that on Click, copies the Exception Text
            Dim CopyExAndClose As New RadTaskDialogButton With {
                    .Text = "Copy Exception and Close"
                }
            AddHandler CopyExAndClose.Click, New EventHandler(Sub()
                                                                  Try
                                                                      My.Computer.Clipboard.SetText(ex.ToString)
                                                                  Catch clipex As Exception
                                                                      'Do nothing
                                                                  End Try
                                                              End Sub)

            Dim RTD As New RadTaskDialogPage With {
                        .Caption = " An Exception occurred",
                        .Heading = "An Exception occurred",
                        .Text = "An Exception occurred while trying to delete " & My.Settings.SymbolPath,
                        .Icon = RadTaskDialogIcon.ShieldErrorRedBar
                    }

            'Add the Exception Text to the Expander
            RTD.Expander.Text = ex.Message

            'Set the Text for the "Collapse Info" and "More Info" Buttons
            RTD.Expander.ExpandedButtonText = "Collapse Exception"
            RTD.Expander.CollapsedButtonText = "Show Exception"

            'Add the Button to the Message Box
            RTD.CommandAreaButtons.Add(CopyExAndClose)

            'Show the Message Box
            RadTaskDialog.ShowDialog(RTD)
        End Try
    End Sub

    ''' <summary>
    ''' Form Load Event. Loads the labels and configures CrashReporter.Net
    ''' </summary>
    ''' <param name="sender">Default sender Object</param>
    ''' <param name="e">Default EventArgs</param>
    Private Sub ScannerUI_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        ConfigureScanSetupControls()
        RL_InfoScan.Text = "Mach2 scans the selected PDB folder and writes a feature list into that folder. Both download-and-scan and Scan Existing Symbols use this same workflow. Matching images are searched under the selected scan root. Results depend on the symbols and matching images available."
        'Listen to Application Crashes and show CrashReporter.Net if one occurs.
        AddHandler Application.ThreadException, AddressOf CrashReporter.ApplicationThreadException
        AddHandler AppDomain.CurrentDomain.UnhandledException, AddressOf CrashReporter.CurrentDomainOnUnhandledException

        'Load About Labels
        Dim ApplicationTitle As String
        If My.Application.Info.Title <> "" Then
            ApplicationTitle = My.Application.Info.Title
        Else
            ApplicationTitle = IO.Path.GetFileNameWithoutExtension(My.Application.Info.AssemblyName)
        End If
        RL_ProductName.Text = My.Application.Info.ProductName
        RL_Version.Text = String.Format("Version {0}", My.Application.Info.Version.ToString)
        RL_License.Text = My.Application.Info.Copyright
        RL_Description.Text = My.Application.Info.Description
    End Sub

    ''' <summary>
    ''' Changes the Application theme depending on the ToggleState
    ''' </summary>
    ''' <param name="sender">Default sender Object</param>
    ''' <param name="args">StateChanging EventArgs</param>
    Private Sub RTB_ThemeToggle_ToggleStateChanging(sender As Object, args As StateChangingEventArgs) Handles RTB_ThemeToggle.ToggleStateChanging
        If args.NewValue = Telerik.WinControls.Enumerations.ToggleState.On Then
            ThemeResolutionService.ApplicationThemeName = "FluentDark"
            RTB_ThemeToggle.Text = "Dark Theme"
            RTB_ThemeToggle.Image = My.Resources.icons8_moon_and_stars_24
            My.Settings.DarkMode = True
        Else
            ThemeResolutionService.ApplicationThemeName = "Fluent"
            RTB_ThemeToggle.Text = "Light Theme"
            RTB_ThemeToggle.Image = My.Resources.icons8_sun_24
            My.Settings.DarkMode = False
        End If
    End Sub

    ''' <summary>
    ''' Changes the Application theme, using the System Theme depending on the ToggleState
    ''' </summary>
    ''' <param name="sender">Default sender Object</param>
    ''' <param name="args">StateChanged EventArgs</param>
    Private Sub RTB_UseSystemTheme_ToggleStateChanged(sender As Object, args As StateChangedEventArgs) Handles RTB_UseSystemTheme.ToggleStateChanged
        If args.ToggleState = Telerik.WinControls.Enumerations.ToggleState.On Then
            My.Settings.UseSystemTheme = True
            Dim AppsUseLightTheme_CurrentUserDwordKey As Microsoft.Win32.RegistryKey = My.Computer.Registry.CurrentUser.OpenSubKey("Software\Microsoft\Windows\CurrentVersion\Themes\Personalize")
            Dim AppsUseLightTheme_CurrentUserDwordValue As Object = AppsUseLightTheme_CurrentUserDwordKey.GetValue("SystemUsesLightTheme")
            If CInt(AppsUseLightTheme_CurrentUserDwordValue) = 0 Then
                RTB_ThemeToggle.ToggleState = Enumerations.ToggleState.On
                RTB_ThemeToggle.Image = My.Resources.icons8_moon_and_stars_24
            Else
                RTB_ThemeToggle.ToggleState = Enumerations.ToggleState.Off
                RTB_ThemeToggle.Image = My.Resources.icons8_sun_24
            End If
        Else
            My.Settings.UseSystemTheme = False
        End If
    End Sub
End Class
