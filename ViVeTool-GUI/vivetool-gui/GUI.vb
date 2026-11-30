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
Imports AutoUpdaterDotNET, Newtonsoft.Json.Linq, Albacore.ViVe, System.Runtime.InteropServices, Telerik.WinControls.UI

''' <summary>
''' ViVeTool GUI
''' </summary>
Partial Public Class GUI
    Private _gridFontSize As Single = 10.0F
    Private Const MinimumGridFontSize As Single = 9.0F
    Private Const MaximumGridFontSize As Single = 18.0F

    ''' <summary>
    ''' P/Invoke constants
    ''' </summary>
    Private Const WM_SYSCOMMAND As Integer = &H112
    Private Const MF_STRING As Integer = &H0
    Private Const MF_SEPARATOR As Integer = &H800
    ReadOnly TempJSONUsedInDevelopment As String = "{
  ""sha"": ""afeb63367f1bd15d63cfe30541a9a6ee51b940dd"",
  ""url"": ""https://api.github.com/repos/riverar/mach2/git/trees/afeb63367f1bd15d63cfe30541a9a6ee51b940dd"",
  ""tree"": [
    {
      ""path"": ""17643.txt"",
      ""mode"": ""100644"",
      ""type"": ""blob"",
      ""sha"": ""ad8db3758b98fe1e6501077a06af93671f82a5d6"",
      ""size"": 2534810,
      ""url"": ""https://api.github.com/repos/riverar/mach2/git/blobs/ad8db3758b98fe1e6501077a06af93671f82a5d6""
    },
    {
      ""path"": ""17643_17650_diff.patch"",
      ""mode"": ""100644"",
      ""type"": ""blob"",
      ""sha"": ""d977490592e8ccf31238b08b9c99550c703e5271"",
      ""size"": 7575,
      ""url"": ""https://api.github.com/repos/riverar/mach2/git/blobs/d977490592e8ccf31238b08b9c99550c703e5271""
    },
    {
      ""path"": ""17650.txt"",
      ""mode"": ""100644"",
      ""type"": ""blob"",
      ""sha"": ""61f1358312c832eae48d218d0ac86c1b3e576540"",
      ""size"": 39631,
      ""url"": ""https://api.github.com/repos/riverar/mach2/git/blobs/61f1358312c832eae48d218d0ac86c1b3e576540""
    },
    {
      ""path"": ""17650_17655_diff.patch"",
      ""mode"": ""100644"",
      ""type"": ""blob"",
      ""sha"": ""428821fa035728c38fc22d681fdc1e9748516bcc"",
      ""size"": 2496,
      ""url"": ""https://api.github.com/repos/riverar/mach2/git/blobs/428821fa035728c38fc22d681fdc1e9748516bcc""
    },
    {
      ""path"": ""22543.txt"",
      ""mode"": ""100644"",
      ""type"": ""blob"",
      ""sha"": ""2217ec332eccb0094cfd04cb94e1ff77b636da81"",
      ""size"": 73548,
      ""url"": ""https://api.github.com/repos/riverar/mach2/git/blobs/2217ec332eccb0094cfd04cb94e1ff77b636da81""
    }  ],
  ""truncated"": false
}"
    Dim LineStage As String = String.Empty

    ''' <summary>
    ''' P/Invoke declaration. Used to Insert the About Menu Element, into the System Menu. Function get's the System Menu
    ''' </summary>
    ''' <param name="hWnd"></param>
    ''' <param name="bRevert"></param>
    ''' <returns></returns>
    <DllImport("user32.dll", CharSet:=CharSet.Auto, SetLastError:=True)>
    Private Shared Function GetSystemMenu(hWnd As IntPtr, bRevert As Boolean) As IntPtr
    End Function

    ''' <summary>
    ''' P/Invoke declaration. Used to Insert the About Menu Element, into the System Menu. Function Appends to the System Menu
    ''' </summary>
    ''' <param name="hMenu"></param>
    ''' <param name="uFlags"></param>
    ''' <param name="uIDNewItem"></param>
    ''' <param name="lpNewItem"></param>
    ''' <returns></returns>
    <DllImport("user32.dll", CharSet:=CharSet.Auto, SetLastError:=True)>
    Private Shared Function AppendMenu(hMenu As IntPtr, uFlags As Integer, uIDNewItem As Integer, lpNewItem As String) As Boolean
    End Function

    ''' <summary>
    ''' Load Event, Populates the Build Combo Box
    ''' </summary>
    ''' <param name="sender">Default sender Object</param>
    ''' <param name="e">Default EventArgs</param>
    Private Sub GUI_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        _gridFontSize = RGV_MainGridView.Font.Size

        'Listen to Application Crashes and show CrashReporter.Net if one occurs.
        AddHandler Application.ThreadException, AddressOf CrashReporter.ApplicationThreadException
        AddHandler AppDomain.CurrentDomain.UnhandledException, AddressOf CrashReporter.CurrentDomainOnUnhandledException

        'Make a Background Thread that handles Background Tasks
        Dim BackgroundThread As New Threading.Thread(AddressOf BackgroundTasks) With {
            .IsBackground = True
        }
        BackgroundThread.SetApartmentState(Threading.ApartmentState.STA)
        BackgroundThread.Start()

        'Disable the close button in the search row
        RGV_MainGridView.MasterView.TableSearchRow.ShowCloseButton = False
    End Sub

    ''' <summary>
    ''' Background Tasks to be executed in a Thread
    ''' </summary>
    Private Sub BackgroundTasks()
        'This downstream build does not use the upstream GUI's update feed.
        'Enable updates only after this edition has its own published and verified feed.

        'Populate the Build Combo Box, but first check if the PC is connected to the Internet, otherwise the GUI will crash without giving any helpful Information on WHY
        PopulateBuildComboBox_Check()
    End Sub

    ''' <summary>
    ''' Check for Internet Connectivity before trying to populate the Build Combo Box
    ''' </summary>
    Private Sub PopulateBuildComboBox_Check()
        'Add manual option
        Invoke(Sub() RDDL_Build.Items.Add("Load manually..."))

        If CheckForInternetConnection() Then
            'Populate the Build Combo Box
            PopulateBuildComboBox()

            'Set Ready Label
            Invoke(Sub() RLE_StatusLabel.Text = "Ready. Select a build from the Combo Box to get started, or alternatively press F12 to manually change a Feature.")
        Else
            Invoke(Sub()
                       'First, disable the Combo Box
                       RDDL_Build.Enabled = True
                       RDDL_Build.Text = "Network Error"

                       'Second, change the Status Label
                       RLE_StatusLabel.Text = "Network Functions disabled. Press F12 to manually change a Feature."

                       'Third, Show an error message
                       Dim RTD As New RadTaskDialogPage With {
                            .Caption = " A Network Exception occurred",
                            .Heading = "A Network Exception occurred",
                            .Text = "ViVeTool-GUI-Revamped is unable to populate the Build Combo Box, if the Device isn't connected to the Internet, or if the GitHub API is unreachable." & vbNewLine & vbNewLine & "You are still able to manually change a Feature ID by pressing F12, and able to load a local Feature List.",
                            .Icon = RadTaskDialogIcon.ShieldWarningYellowBar
                        }
                       RTD.CommandAreaButtons.Add(RadTaskDialogButton.Close)
                       RadTaskDialog.ShowDialog(RTD)
                   End Sub)
        End If
    End Sub

    ''' <summary>
    ''' Populates the Build Combo Box. Used at the Form_Load Event
    ''' </summary>
    Private Sub PopulateBuildComboBox()
        Dim RepoURL As String = "https://api.github.com/repos/riverar/mach2/git/trees/master"
        Dim FeaturesFolderURL As String = String.Empty

        'Gets the URL of the features Folder that is used in section 2
#Region "1. Get the URL of the features folder"
        'Required Headers for the GitHub API
        Dim WebClientRepo As New WebClient With {
            .Encoding = System.Text.Encoding.UTF8
        }
        WebClientRepo.Headers.Add(HttpRequestHeader.ContentType, "application/json; charset=utf-8")
        WebClientRepo.Headers.Add(HttpRequestHeader.UserAgent, "ViVeTool-GUI-Revamped")

        'Get the "tree" array from the API JSON Result
        Try
            Dim ContentsJSONRepo As String = WebClientRepo.DownloadString(RepoURL)
            Dim JSONObjectRepo As JObject = JObject.Parse(ContentsJSONRepo)
            Dim JSONArrayRepo As JArray = CType(JSONObjectRepo.SelectToken("tree"), JArray)

            'Look in the JSON Array for the element: "path" = "features"
            For Each element In JSONArrayRepo
                If element("path").ToString = "features" Then
                    FeaturesFolderURL = element("url").ToString
                End If
            Next

        Catch webex As WebException
            Dim CopyExAndClose As New RadTaskDialogButton With {
                .Text = "Copy Exception and Close"
            }
            AddHandler CopyExAndClose.Click, New EventHandler(Sub()
                                                                  Try
                                                                      My.Computer.Clipboard.SetText(DirectCast(webex.Response, HttpWebResponse).StatusDescription)
                                                                  Catch clipex As Exception
                                                                      'Do nothing
                                                                  End Try
                                                              End Sub)

            Dim RTD As New RadTaskDialogPage With {
                    .Caption = " A Network Exception occurred",
                    .Heading = "A Network Exception occurred. Your IP may have been temporarily rate limited by the GitHub API for an hour.",
                    .Icon = RadTaskDialogIcon.ShieldErrorRedBar
                }
            Try
                RTD.Expander.Text = "GitHub API Response: " & DirectCast(webex.Response, HttpWebResponse).StatusDescription
            Catch ex As Exception
                RTD.Expander.Text = webex.ToString
            End Try
            RTD.Expander.ExpandedButtonText = "Collapse Exception"
            RTD.Expander.CollapsedButtonText = "Show Exception"
            RTD.CommandAreaButtons.Add(CopyExAndClose)
            RadTaskDialog.ShowDialog(RTD)
        Catch ex As Exception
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
                    .Heading = "An unknown Exception occurred.",
                    .Icon = RadTaskDialogIcon.ShieldErrorRedBar
                }
            RTD.Expander.Text = ex.ToString
            RTD.Expander.ExpandedButtonText = "Collapse Exception"
            RTD.Expander.CollapsedButtonText = "Show Exception"
            RTD.CommandAreaButtons.Add(CopyExAndClose)
            RadTaskDialog.ShowDialog(RTD)
        End Try
#End Region
#Region "2. Get the features folder File Contents"
        'returns JSON File Contents of riverar/mach2/features

        'Required Headers for the GitHub API
        Dim WebClientFeatures As New WebClient With {
            .Encoding = System.Text.Encoding.UTF8
        }
        WebClientFeatures.Headers.Add(HttpRequestHeader.ContentType, "application/json; charset=utf-8")
        WebClientFeatures.Headers.Add(HttpRequestHeader.UserAgent, "ViVeTool-GUI-Revamped")

        'Get the "tree" array from the API JSON Result
        Try
            '[DEV] Use Dev JSON to not get rate limited while Testing/Developing
            'Dim ContentsJSON As String = TempJSONUsedInDevelopment
            Dim ContentsJSONFeatures As String = WebClientFeatures.DownloadString(FeaturesFolderURL)
            Dim JSONObjectFeatures As JObject = JObject.Parse(ContentsJSONFeatures)
            Dim JSONArrayFeatures As JArray = CType(JSONObjectFeatures.SelectToken("tree"), JArray)

            Dim tempList As New List(Of String)

            For Each element In JSONArrayFeatures
                Select Case element("path").ToString.Split(CChar(".")).Length
                    Case 0 ' No File name or Extension. Not used in the Mach2 repo and impossible
                        ' Do nothing
                    Case 1 ' Filename; Not used in the Mach2 repo
                        ' Do nothing
                    Case 2 ' Filename.Extension; Ex: 22449.txt
                        If element("path").ToString.Split(CChar("."))(1) = "txt" Then
                            tempList.Add(element("path").ToString.Split(CChar("."))(0))
                        End If
                    Case 3 ' File.File.Extension; Ex: 22000.1.txt or 22449_22454_diff.patch
                        If element("path").ToString.Split(CChar("."))(2) = "txt" Then
                            tempList.Add(element("path").ToString.Split(CChar("."))(0) & "." & element("path").ToString.Split(CChar("."))(1))
                        End If
                    Case 4 ' File.File.File.Extension; Ex: 18980.1_18985.1_diff.patch. Usually used for Diffs in the Mach2 Repo
                        ' Do Nothing
                End Select
            Next

            Invoke(Sub()
                       'Add the Items of tempList to the Combo Box
                       RDDL_Build.Items.AddRange(tempList)

                       'Deselect any Item
                       RDDL_Build.SelectedIndex = -1

                       'Set default Text
                       RDDL_Build.Text = "Select Build..."

                       'Add the Handler
                       AddHandler RDDL_Build.SelectedIndexChanged, AddressOf PopulateDataGridView
                   End Sub)
            'Enable the Combo Box
            Invoke(Sub() RDDL_Build.Enabled = True)

            'Auto-load the newest Build if it is Enabled in the Settings
            If My.Settings.AutoLoad Then
                Invoke(Sub() RDDL_Build.SelectedItem = RDDL_Build.Items.Item(1))
            End If
        Catch webex As WebException
            Dim CopyExAndClose As New RadTaskDialogButton With {
                .Text = "Copy Exception and Close"
            }
            AddHandler CopyExAndClose.Click, New EventHandler(Sub()
                                                                  Try
                                                                      My.Computer.Clipboard.SetText(DirectCast(webex.Response, HttpWebResponse).StatusDescription)
                                                                  Catch clipex As Exception
                                                                      'Do nothing
                                                                  End Try
                                                              End Sub)

            Dim RTD As New RadTaskDialogPage With {
                    .Caption = " A Network Exception occurred",
                    .Heading = "A Network Exception occurred. Your IP may have been temporarily rate limited by the GitHub API for an hour.",
                    .Icon = RadTaskDialogIcon.ShieldErrorRedBar
                }
            Try
                RTD.Expander.Text = "GitHub API Response: " & DirectCast(webex.Response, HttpWebResponse).StatusDescription
            Catch ex As Exception
                RTD.Expander.Text = webex.ToString
            End Try
            RTD.Expander.ExpandedButtonText = "Collapse Exception"
            RTD.Expander.CollapsedButtonText = "Show Exception"
            RTD.CommandAreaButtons.Add(CopyExAndClose)
            RadTaskDialog.ShowDialog(RTD)
        Catch ex As Exception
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
                    .Heading = "An unknown Exception occurred.",
                    .Icon = RadTaskDialogIcon.ShieldErrorRedBar
                }
            RTD.Expander.Text = ex.ToString
            RTD.Expander.ExpandedButtonText = "Collapse Exception"
            RTD.Expander.CollapsedButtonText = "Show Exception"
            RTD.CommandAreaButtons.Add(CopyExAndClose)
            RadTaskDialog.ShowDialog(RTD)
        End Try
#End Region
    End Sub

    ''' <summary>
    ''' Override of OnHandleCreated(e As EventArgs).
    ''' Appends the About Element into the System Menu
    ''' </summary>
    ''' <param name="e">Default EventArgs</param>
    Protected Overrides Sub OnHandleCreated(e As EventArgs)
        MyBase.OnHandleCreated(e)

        ' Get a handle to a copy of this form's system (window) menu
        Dim hSysMenu As IntPtr = GetSystemMenu(Me.Handle, False)

        ' Add a separator
        AppendMenu(hSysMenu, MF_SEPARATOR, 0, String.Empty)

        ' Add the Manually set Feature ID menu item
        AppendMenu(hSysMenu, MF_STRING, 2, "Manually Set Feature ID")

        ' Add a separator
        AppendMenu(hSysMenu, MF_SEPARATOR, 0, String.Empty)

        ' Add the About menu item
        AppendMenu(hSysMenu, MF_STRING, 1, "&About…")
    End Sub

    ''' <summary>
    ''' Overrides WndProc(ByRef m As Message).
    ''' Checks if the message ID and performs an action depending on the ID. Example: ID 1 Shows the About Dialog.
    ''' </summary>
    ''' <param name="m">Windows Forms Message to be sent.</param>
    Protected Overrides Sub WndProc(ByRef m As Message)
        MyBase.WndProc(m)

        ' Test if the About item was selected from the system menu
        If (m.Msg = WM_SYSCOMMAND) AndAlso (CInt(m.WParam) = 1) Then
            AboutAndSettings.ShowDialog()
        ElseIf (m.Msg = WM_SYSCOMMAND) AndAlso (CInt(m.WParam) = 2) Then
            SetManual.ShowDialog()
        End If
    End Sub

    ''' <summary>
    ''' Disables the Combo Box and runs the Background Worker each time the Combo Box Selected Index changes.
    ''' </summary>
    ''' <param name="sender">Default sender Object</param>
    ''' <param name="e">Default EventArgs</param>
    Private Sub PopulateDataGridView(sender As Object, e As EventArgs) 'Handles RDDL_Build.SelectedIndexChanged
        'Disable Animations and selection. Helps with flickering
        Telerik.WinControls.AnimatedPropertySetting.AnimationsEnabled = False
        RGV_MainGridView.SelectionMode = GridViewSelectionMode.None

        'Close Combo Box. This needs to be done, because in some cases the Combo Box is half closed and half opened, allowing the user to change it, while the Background Worker is running, which will result in an exception.
        RDDL_Build.CloseDropDown()

        'Disable Combo Box
        RDDL_Build.Enabled = False

        'Remove the Search Row temporarily
        RGV_MainGridView.MasterView.TableSearchRow.Search("")
        RGV_MainGridView.MasterView.TableSearchRow.IsVisible = False

        'If "Load manually..." is selected, then load from a TXT File, else load normally
        If RDDL_Build.Text = "Load manually..." Then
            Dim TXTThread As New Threading.Thread(AddressOf LoadFromManualTXT) With {
                .IsBackground = True
            }
            TXTThread.SetApartmentState(Threading.ApartmentState.STA)
            TXTThread.Start()
        ElseIf RDDL_Build.Text = Nothing Then
            'Do Nothing
        Else
            'Run Background Worker
            BGW_PopulateGridView.RunWorkerAsync()
        End If
    End Sub

    ''' <summary>
    ''' Same code as BGW_PopulateGridView.RunWorkerAsync(), just that it get's the Feature List locally instead of from GitHub
    ''' </summary>
    Private Sub LoadFromManualTXT()
        'Make a new OpenFileDialog
        Dim OFD As New OpenFileDialog With {
                .InitialDirectory = "C:\",
                .Title = "Path to a Feature List",
                .Filter = "Feature List|*.txt"
            }

        If OFD.ShowDialog() = DialogResult.OK AndAlso IO.File.Exists(OFD.FileName) Then
            'Remove all Group Descriptors
            Invoke(Sub() RGV_MainGridView.GroupDescriptors.Clear())

            'Set Status Label
            Invoke(Sub() RLE_StatusLabel.Text = "Populating the Data Grid View... This can take a while.")
            'Clear Data Grid View
            Invoke(Sub()
                       ClearFeatureAreaFilter()
                       RGV_MainGridView.Rows.Clear()
                       ResetFeatureAreaCounts()
                       UpdateFeatureAreaHome()
                   End Sub)

            'For each line add a grid view entry
            Dim unsupportedGroupCount As Integer = 0
            Try
                For Each Line In IO.File.ReadAllLines(OFD.FileName)
                    If Line = "## Unknown:" Then
                        LineStage = "Modifiable"
                    ElseIf Line = "## Always Enabled:" Then
                        LineStage = "Always Enabled"
                    ElseIf Line = "## Enabled By Default:" Then
                        LineStage = "Enabled By Default"
                    ElseIf Line = "## Disabled By Default:" Then
                        LineStage = "Disabled by Default"
                    ElseIf Line = "## Always Disabled:" Then
                        LineStage = "Always Disabled"
                    End If
                    'Split the Line at the :
                    Dim Str As String() = Line.Split(CChar(":"))

                    'If the Line is not empty, continue
                    If Line IsNot "" AndAlso Line.Contains("#") = False Then
                        If Str.Length < 2 Then Continue For

                        Dim featureName As String = Str(0).Trim()
                        Dim featureIdText As String = Str(1).Trim()

                        'A group value of 15 is outside the range supported by this Albacore.ViVe version.
                        'Keep the feature visible, but report its state as unavailable instead of aborting the whole list.
                        Try
                            Dim State As String = RtlFeatureManager.QueryFeatureConfiguration(CUInt(featureIdText), FeatureConfigurationSection.Runtime).EnabledState.ToString
                            Invoke(Sub() AddCategorizedFeatureRow(featureName, featureIdText, State, LineStage))
                        Catch ex As NullReferenceException
                            Invoke(Sub() AddCategorizedFeatureRow(featureName, featureIdText, "Default", LineStage))
                        Catch ex As ArgumentException
                            If ex.Message <> "Group must not be more than 14" Then Throw
                            unsupportedGroupCount += 1
                            Invoke(Sub() AddCategorizedFeatureRow(featureName, featureIdText, "Unsupported (group 15)", LineStage))
                        End Try
                    End If
                Next
                'Move to the first row, remove the selection and change the Status Label to Done.
                Invoke(Sub()
                           If RGV_MainGridView.Rows.Count > 0 Then
                               RGV_MainGridView.CurrentRow = RGV_MainGridView.Rows.Item(0)
                               RGV_MainGridView.CurrentRow = Nothing
                           End If
                           If unsupportedGroupCount = 0 Then
                               RLE_StatusLabel.Text = "Done."
                           Else
                               RLE_StatusLabel.Text = String.Format("Done. {0} feature(s) have an unsupported group (15).", unsupportedGroupCount)
                           End If
                       End Sub)

                'Enable Grouping
                Dim LineGroup As New Telerik.WinControls.Data.GroupDescriptor()
                LineGroup.GroupNames.Add("FeatureInfo", ComponentModel.ListSortDirection.Ascending)
                Invoke(Sub() RGV_MainGridView.GroupDescriptors.Add(LineGroup))
                Invoke(Sub() ShowFeatureAreaHome())
            Catch ex As Exception
                Invoke(Sub()
                           'Catch Any Exception that may occur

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

                           'Fancy Message Box
                           Dim RTD As New RadTaskDialogPage With {
                                    .Caption = " An Exception occurred",
                                    .Heading = "An unknown Exception occurred.",
                                    .Icon = RadTaskDialogIcon.ShieldErrorRedBar
                                }

                           'Add the Exception Text to the Expander
                           RTD.Expander.Text = ex.ToString

                           'Set the Text for the "Collapse Info" and "More Info" Buttons
                           RTD.Expander.ExpandedButtonText = "Collapse Exception"
                           RTD.Expander.CollapsedButtonText = "Show Exception"

                           'Add the Button to the Message Box
                           RTD.CommandAreaButtons.Add(CopyExAndClose)

                           'Show the Message Box
                           RadTaskDialog.ShowDialog(RTD)

                           'Clear the selection
                           RDDL_Build.SelectedIndex = -1
                           RDDL_Build.Enabled = True

                           'Make the Search Row Visible
                           RGV_MainGridView.MasterView.TableSearchRow.IsVisible = True
                       End Sub)
            End Try
        Else
            'Clear the selection
            Invoke(Sub()
                       RDDL_Build.SelectedIndex = -1
                       RDDL_Build.Enabled = True
                   End Sub)

            'Resume searching
            Invoke(Sub()
                       'Make the Search Row Visible
                       RGV_MainGridView.MasterView.TableSearchRow.IsVisible = True
                   End Sub)
        End If
    End Sub

    ''' <summary>
    ''' Background Worker that populates the Grid View with the following steps:
    ''' 1. Set Status Label and Clear Grid View Rows
    ''' 2. Prepare WebClient and Download a FeatureID Text File, corresponding to the selected Build to %TEMP%
    ''' 3. Fix the Line Formatting of the Text File and remove Comments
    ''' 4. For Each Line, add the Feature Name and Feature ID to the Grid View, while also determining the Feature EnabledState and adding that to the Grid View as well.
    ''' 5. At last, Move to the First Row, Clear the selection and change the Status Label to Done.
    ''' </summary>
    ''' <param name="sender">Default sender Object</param>
    ''' <param name="e">Default EventArgs</param>
    Private Sub BGW_PopulateGridView_DoWork(sender As Object, e As System.ComponentModel.DoWorkEventArgs) Handles BGW_PopulateGridView.DoWork
        If Not BGW_PopulateGridView.CancellationPending Then
            Dim velocityRequest As VelocityFeatureListLoadRequest = TryCast(e.Argument, VelocityFeatureListLoadRequest)
            Dim selectedBuild As String = If(velocityRequest Is Nothing, RDDL_Build.Text, velocityRequest.Build)

            'Debug
            Diagnostics.Debug.WriteLine("Loading Build " & If(velocityRequest Is Nothing, RDDL_Build.Text, velocityRequest.DisplayName))

            'Remove all Group Descriptors
            Invoke(Sub() RGV_MainGridView.GroupDescriptors.Clear())

            'Set Status Label
            Invoke(Sub() RLE_StatusLabel.Text = If(velocityRequest Is Nothing, "Populating the Data Grid View... This can take a while.", "Loading " & velocityRequest.DisplayName & "... This can take a while."))

            'Clear Data Grid View
            'Fix for a weird Bug that happens randomly while clearing the rows if the search row has text in it
            Try
                Invoke(Sub()
                       ClearFeatureAreaFilter()
                       RGV_MainGridView.Rows.Clear()
                       ResetFeatureAreaCounts()
                       UpdateFeatureAreaHome()
                   End Sub)
            Catch ex As Exception
                Diagnostics.Debug.WriteLine("Exception while clearing row. Build: " & RDDL_Build.Text & ". " & ex.Message)
            End Try

            'Prepare Web Client and download Build TXT
            Dim downloadedTempPath As String = Nothing
            Dim featureListLines As String()
            If velocityRequest IsNot Nothing Then
                featureListLines = IO.File.ReadAllLines(velocityRequest.LocalPath)
            Else
                Dim WebClient As New WebClient With {
                        .Encoding = System.Text.Encoding.UTF8
                    }
                downloadedTempPath = IO.Path.GetTempPath & RDDL_Build.Text & ".txt"
                WebClient.DownloadFile("https://raw.githubusercontent.com/riverar/mach2/master/features/" & RDDL_Build.Text & ".txt", downloadedTempPath)
                featureListLines = IO.File.ReadAllLines(downloadedTempPath)
            End If

            'For each line add a grid view entry
            For Each Line In featureListLines

                'Check Line Stage, used for Grouping
                Try
                    Dim buildNumber As Integer
                    Dim buildPart As String = selectedBuild.Split("."c)(0)
                    If Integer.TryParse(buildPart, buildNumber) AndAlso buildNumber >= 17704 Then
                        If Line = "## Unknown:" Then
                            LineStage = "Modifiable"
                        ElseIf Line = "## Always Enabled:" Then
                            LineStage = "Always Enabled"
                        ElseIf Line = "## Enabled By Default:" Then
                            LineStage = "Enabled By Default"
                        ElseIf Line = "## Disabled By Default:" Then
                            LineStage = "Disabled by Default"
                        ElseIf Line = "## Always Disabled:" Then
                            LineStage = "Always Disabled"
                        End If
                    Else
                        LineStage = "Select Build 17704 or higher to use Grouping"
                    End If
                Catch ex As Exception
                    LineStage = "Error"
                End Try

                'Split the Line at the :
                Dim Str As String() = Line.Split(CChar(":"))

                'If the Line is not empty, continue
                If Line IsNot "" AndAlso Line.Contains("#") = False Then
                    'Remove any Spaces from the first Str Array (Feature Name) and second Str Array (Feature ID)
                    Str(0).Replace(" ", "")
                    Str(1).Replace(" ", "")

                    'Get the Feature Enabled State from the currently processing line.
                    'RtlFeatureManager.QueryFeatureConfiguration will return Enabled, Disabled or throw a NullReferenceException for Default
                    Try
                        Dim State As String = RtlFeatureManager.QueryFeatureConfiguration(CUInt(Str(1)), FeatureConfigurationSection.Runtime).EnabledState.ToString
                        Invoke(Sub() AddCategorizedFeatureRow(Str(0), Str(1), State, LineStage))
                    Catch ex As ArgumentException
                        If ex.Message = "Group must not be more than 14" Then
                            Invoke(Sub() AddCategorizedFeatureRow(Str(0), Str(1), "Unsupported (group 15)", LineStage))
                        Else
                            Invoke(Sub() AddCategorizedFeatureRow(Str(0), Str(1), "Default", LineStage))
                        End If
                    Catch ex As Exception
                        Invoke(Sub() AddCategorizedFeatureRow(Str(0), Str(1), "Default", LineStage))
                    End Try
                End If
            Next

            'Move to the first row, remove the selection and change the Status Label to Done.
            Invoke(Sub()
                       If RGV_MainGridView.Rows.Count > 0 Then
                           RGV_MainGridView.CurrentRow = RGV_MainGridView.Rows.Item(0)
                           RGV_MainGridView.CurrentRow = Nothing
                       End If
                       RLE_StatusLabel.Text = If(velocityRequest Is Nothing, "Done.", "Done. Loaded " & velocityRequest.DisplayName & ".")
                       ShowFeatureAreaHome()
                   End Sub)

            'Delete Feature List from %TEMP%
            If downloadedTempPath IsNot Nothing Then IO.File.Delete(downloadedTempPath)

            'Enable Grouping
            Dim LineGroup As New Telerik.WinControls.Data.GroupDescriptor()
            LineGroup.GroupNames.Add("FeatureInfo", ComponentModel.ListSortDirection.Ascending)
            Invoke(Sub() RGV_MainGridView.GroupDescriptors.Add(LineGroup))

            'Enable Animations and selection
            Invoke(Sub()
                       Telerik.WinControls.AnimatedPropertySetting.AnimationsEnabled = True
                       RGV_MainGridView.SelectionMode = GridViewSelectionMode.FullRowSelect
                   End Sub)

            'Make the Search Row Visible
            Invoke(Sub()
                       RGV_MainGridView.MasterView.TableSearchRow.IsVisible = True
                   End Sub)
        Else
            Return
        End If
    End Sub

    ''' <summary>
    ''' Upon Background Worker Completion, stop the Background Worker and re-enable the Combo Box
    ''' </summary>
    ''' <param name="sender">Default sender Object</param>
    ''' <param name="e">Default EventArgs</param>
    Private Sub BGW_PopulateGridView_RunWorkerCompleted(sender As Object, e As System.ComponentModel.RunWorkerCompletedEventArgs) Handles BGW_PopulateGridView.RunWorkerCompleted
        'End BGW
        BGW_PopulateGridView.CancelAsync()

        'Enable the Build Combo Box
        RDDL_Build.Enabled = True
        ShowFeatureAreaHome()
    End Sub

    ''' <summary>
    ''' Enable Feature Button, enables the currently selected Feature.
    ''' </summary>
    ''' <param name="sender">Default sender Object</param>
    ''' <param name="e">Default EventArgs</param>
    Private Sub RMI_ActivateF_Click(sender As Object, e As EventArgs) Handles RMI_ActivateF.Click
        ApplyFeatureAction(FeatureEnabledState.Enabled)
    End Sub

    ''' <summary>
    ''' Disable Feature Button, disables the currently selected Feature.
    ''' </summary>
    ''' <param name="sender">Default sender Object</param>
    ''' <param name="e">Default EventArgs</param>
    Private Sub RMI_DeactivateF_Click(sender As Object, e As EventArgs) Handles RMI_DeactivateF.Click
        ApplyFeatureAction(FeatureEnabledState.Disabled)
    End Sub

    ''' <summary>
    ''' Revert Feature Button, reverts the currently selected Feature back to default values.
    ''' </summary>
    ''' <param name="sender">Default sender Object</param>
    ''' <param name="e">Default EventArgs</param>
    Private Sub RMI_RevertF_Click(sender As Object, e As EventArgs) Handles RMI_RevertF.Click
        ApplyFeatureAction(FeatureEnabledState.Default)
    End Sub

    Private Sub ApplyFeatureAction(featureState As FeatureEnabledState)
        Dim searchRow = RGV_MainGridView.MasterView.TableSearchRow
        Dim savedSearchCriteria As String = searchRow.SearchCriteria
        Dim savedResultIndex As Integer = searchRow.CurrentResultIndex
        Dim selectedRow As GridViewRowInfo = RGV_MainGridView.CurrentRow
        Dim wasSearchSuspended As Boolean = searchRow.IsSearchSuspended

        If selectedRow Is Nothing OrElse selectedRow Is searchRow Then
            If RGV_MainGridView.SelectedRows.Count > 0 Then
                selectedRow = RGV_MainGridView.SelectedRows(0)
            End If
        End If

        Dim featureId As UInteger
        If selectedRow Is Nothing OrElse selectedRow.Cells.Count <= 1 OrElse _
            Not UInteger.TryParse(Convert.ToString(selectedRow.Cells(1).Value), featureId) Then
            RLE_StatusLabel.Text = "Select a feature row before performing an action."
            Return
        End If

        If Not wasSearchSuspended Then searchRow.SuspendSearch()

        Try
            SetConfig(featureState, selectedRow, featureId)
        Finally
            If Not wasSearchSuspended Then
                Dim wasSearchAsync As Boolean = searchRow.IsSearchAsync
                Try
                    'Recalculate synchronously so the active result can be restored before async search moves it.
                    searchRow.IsSearchAsync = False
                    searchRow.ResumeSearch()

                    If Not String.IsNullOrEmpty(savedSearchCriteria) AndAlso searchRow.SearchCriteria <> savedSearchCriteria Then
                        searchRow.Search(savedSearchCriteria)
                    End If

                    If savedResultIndex >= 0 AndAlso searchRow.CurrentSearchResultsCount > 0 Then
                        Dim targetResultIndex As Integer = Math.Min(savedResultIndex, searchRow.CurrentSearchResultsCount - 1)
                        For resultStep As Integer = 0 To searchRow.CurrentSearchResultsCount - 1
                            If searchRow.CurrentResultIndex = targetResultIndex Then Exit For
                            searchRow.SelectNextSearchResult()
                        Next
                    ElseIf selectedRow IsNot Nothing Then
                        RGV_MainGridView.CurrentRow = selectedRow
                    End If
                Finally
                    searchRow.IsSearchAsync = wasSearchAsync
                End Try
            End If
        End Try
    End Sub

    ''' <summary>
    ''' Set's the Feature Configuration. Uses the FeatureEnabledState parameter to set the EnabledState of the Feature
    ''' </summary>
    ''' <param name="FeatureEnabledState">Specifies what Enabled State the Feature should be in. Can be either Enabled, Disabled or Default</param>
    Private Sub SetConfig(FeatureEnabledState As FeatureEnabledState, selectedRow As GridViewRowInfo, featureId As UInteger)
        Try
            If selectedRow Is Nothing OrElse selectedRow.Cells.Count = 0 Then
                RLE_StatusLabel.Text = "No feature is selected."
                Return
            End If

            If featureId = 0UI Then
                RLE_StatusLabel.Text = "This feature has no resolved ID, so it cannot be changed."
                MessageBox.Show("This feature has an unresolved ID (0). Resolve its ID before changing its configuration.",
                                "Feature ID unavailable", MessageBoxButtons.OK, MessageBoxIcon.Information)
                Return
            End If

            'Initialize Variables
            Dim _enabledStateOptions, _variant, _variantPayloadKind, _variantPayload, _group As Integer
            _enabledStateOptions = 1
            _group = 4

            'FeatureConfiguration Variable
            Dim _configs As New List(Of FeatureConfiguration) From {
                New FeatureConfiguration() With {
                    .FeatureId = featureId,
                    .EnabledState = FeatureEnabledState,
                    .EnabledStateOptions = _enabledStateOptions,
                    .Group = _group,
                    .[Variant] = _variant,
                    .VariantPayload = _variantPayload,
                    .VariantPayloadKind = _variantPayloadKind,
                    .Action = FeatureConfigurationAction.UpdateEnabledState
                }
            }

            'Set's the selected Feature to it's specified EnabledState. If anything goes wrong, display a Error Message in the Status Label.
            'On Successful Operations; 
            'RtlFeatureManager.SetBootFeatureConfigurations(_configs) returns True
            'and RtlFeatureManager.SetLiveFeatureConfigurations(_configs, FeatureConfigurationSection.Runtime) returns 0
            Dim bootConfigurationAccepted As Boolean = RtlFeatureManager.SetBootFeatureConfigurations(_configs)
            Dim runtimeStatus As Integer = Integer.MaxValue
            If bootConfigurationAccepted Then
                runtimeStatus = RtlFeatureManager.SetLiveFeatureConfigurations(_configs, FeatureConfigurationSection.Runtime)
            End If
            If Not bootConfigurationAccepted OrElse runtimeStatus >= 1 Then
                'Set Status Label
                RLE_StatusLabel.Text = If(Not bootConfigurationAccepted,
                    "Windows rejected the boot configuration for " & Convert.ToString(selectedRow.Cells(0).Value),
                    "Boot configuration was accepted, but runtime update failed (" & runtimeStatus.ToString() & ") for " & Convert.ToString(selectedRow.Cells(0).Value))

                'Fancy Message Box
                Dim RTD As New RadTaskDialogPage With {
                    .Caption = " An Error occurred",
                    .Heading = "An Error occurred while trying to set Feature " & Convert.ToString(selectedRow.Cells(0).Value) & " to " & FeatureEnabledState.ToString,
                    .Icon = RadTaskDialogIcon.Error
                }

                'Add a Close Button instead of a OK Button
                RTD.CommandAreaButtons.Add(RadTaskDialogButton.Close)

                'Show the Message Box
                RadTaskDialog.ShowDialog(RTD)
            Else
                'Set Status Label
                RLE_StatusLabel.Text = "Successfully set feature configuration for " & Convert.ToString(selectedRow.Cells(0).Value) & " with Value " & FeatureEnabledState.ToString

                'Set Cell Text
                If selectedRow.Cells.Count > 2 Then
                    selectedRow.Cells.Item(2).Value = FeatureEnabledState.ToString
                End If

                'Fancy Message Box
                Dim RTD As New RadTaskDialogPage With {
                    .Caption = " Success",
                    .Heading = "Successfully set Feature " & Convert.ToString(selectedRow.Cells(0).Value) & " to " & FeatureEnabledState.ToString,
                    .Icon = RadTaskDialogIcon.ShieldSuccessGreenBar
                }

                'Add a Close Button instead of a OK Button
                RTD.CommandAreaButtons.Add(RadTaskDialogButton.Close)

                'Show the Message Box
                RadTaskDialog.ShowDialog(RTD)
            End If
        Catch ex As Exception
            'Catch Any Exception that may occur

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

            'Fancy Message Box
            Dim RTD As New RadTaskDialogPage With {
                    .Caption = " An Exception occurred",
                    .Heading = "An unknown Exception occurred.",
                    .Icon = RadTaskDialogIcon.ShieldErrorRedBar
                }

            'Add the Exception Text to the Expander
            RTD.Expander.Text = ex.ToString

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
    ''' Selection Changed Event. Used to enable the RDDB_PerformAction Button, upon selecting a row.
    ''' </summary>
    ''' <param name="sender">Default sender Object</param>
    ''' <param name="e">Default EventArgs</param>
    Private Sub RGV_MainGridView_SelectionChanged(sender As Object, e As EventArgs) Handles RGV_MainGridView.SelectionChanged
        If RGV_MainGridView.CurrentRow Is Nothing Then
            RDDB_PerformAction.Enabled = False
        Else
            Dim featureState As String = Convert.ToString(RGV_MainGridView.CurrentRow.Cells(2).Value)
            RDDB_PerformAction.Enabled = Not featureState.StartsWith("Unsupported (group 15)", StringComparison.Ordinal)
        End If
    End Sub

    ''' <summary>
    ''' Click Event. Used to show the About Box
    ''' </summary>
    ''' <param name="sender">Default sender Object</param>
    ''' <param name="e">Default EventArgs</param>
    Private Sub RB_About_Click(sender As Object, e As EventArgs) Handles RB_About.Click
        AboutAndSettings.ShowDialog()
    End Sub

    ''' <summary>
    ''' Show the Manually Set Feature ID UI when F12 is pressed
    ''' </summary>
    ''' <param name="sender">Default sender Object</param>
    ''' <param name="e">Key EventArgs</param>
    Private Sub GUI_KeyDown(sender As Object, e As KeyEventArgs) Handles MyBase.KeyDown
        If e.Control Then
            Select Case e.KeyCode
                Case Keys.Add, Keys.Oemplus
                    SetGridFontSize(_gridFontSize + 1.0F)
                    e.Handled = True
                    e.SuppressKeyPress = True
                    Return
                Case Keys.Subtract, Keys.OemMinus
                    SetGridFontSize(_gridFontSize - 1.0F)
                    e.Handled = True
                    e.SuppressKeyPress = True
                    Return
                Case Keys.D0, Keys.NumPad0
                    SetGridFontSize(10.0F)
                    e.Handled = True
                    e.SuppressKeyPress = True
                    Return
            End Select
        End If

        If e.KeyCode = Keys.F12 Then
            SetManual.ShowDialog()
        End If
    End Sub

    Private Sub SetGridFontSize(newSize As Single)
        _gridFontSize = Math.Max(MinimumGridFontSize, Math.Min(MaximumGridFontSize, newSize))
        RGV_MainGridView.Font = New System.Drawing.Font(RGV_MainGridView.Font.FontFamily, _gridFontSize, RGV_MainGridView.Font.Style)
    End Sub

    ''' <summary>
    ''' Shows the UI to manually set a Feature ID
    ''' </summary>
    ''' <param name="sender">Default sender Object</param>
    ''' <param name="e">Default EventArgs</param>
    Private Sub RB_ManuallySetFeature_Click(sender As Object, e As EventArgs) Handles RB_ManuallySetFeature.Click
        SetManual.ShowDialog()
    End Sub

    ''' <summary>
    ''' Basic Internet Connectivity Check by trying to check if github.com is accessible
    ''' </summary>
    ''' <returns>True if http://www.github.com responds. False if not</returns>
    Public Shared Function CheckForInternetConnection() As Boolean
        Try
            Using client = New WebClient()
                Using stream = client.OpenRead("http://www.github.com")
                    Return True
                End Using
            End Using
        Catch
            Return False
        End Try
    End Function

    ''' <summary>
    ''' Form Closing Event. Used to forcefully close ViVeTool GUI and it's Threads
    ''' </summary>
    ''' <param name="sender">Default sender Object</param>
    ''' <param name="e">FormClosing EventArgs</param>
    Private Sub GUI_FormClosing(sender As Object, e As FormClosingEventArgs) Handles Me.FormClosing
        'Exit all running Threads forcefully, should fix ObjectDisposed Exceptions
        Diagnostics.Process.GetCurrentProcess().Kill()
    End Sub
End Class