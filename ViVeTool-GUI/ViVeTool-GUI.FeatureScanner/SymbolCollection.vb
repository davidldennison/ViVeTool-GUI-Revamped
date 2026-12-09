Option Strict On

Imports System
Imports System.Collections.Generic
Imports System.Diagnostics
Imports System.IO
Imports System.Text
Imports System.Threading
Imports System.Xml.Serialization

' Saved form preferences only. No scan queue, checkpoint, pause, or resume state.
Public Class SymbolScanPreferences
    Public Property RootPath As String
    Public Property EnabledDefaultServers As New List(Of Boolean)()
    Public Property AdditionalServers As New List(Of String)()

    Private Shared ReadOnly Property SettingsPath As String
        Get
            Return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ViVeTool-GUI-Revamped", "SymbolScanner", "preferences.xml")
        End Get
    End Property

    Public Shared Function Load() As SymbolScanPreferences
        If File.Exists(SettingsPath) Then
            Try
                Using stream = File.OpenRead(SettingsPath)
                    Return DirectCast(New XmlSerializer(GetType(SymbolScanPreferences)).Deserialize(stream), SymbolScanPreferences)
                End Using
            Catch ex As Exception When TypeOf ex Is IOException OrElse TypeOf ex Is InvalidOperationException
                'Ignore damaged preferences; normal defaults remain usable.
            End Try
        End If
        Return New SymbolScanPreferences()
    End Function

    Public Sub Save()
        Directory.CreateDirectory(Path.GetDirectoryName(SettingsPath))
        Dim temporary = SettingsPath & ".tmp"
        Using stream = File.Create(temporary)
            Dim serializer As New XmlSerializer(GetType(SymbolScanPreferences))
            serializer.Serialize(stream, Me)
        End Using
        If File.Exists(SettingsPath) Then
            File.Replace(temporary, SettingsPath, Nothing)
        Else
            File.Move(temporary, SettingsPath)
        End If
    End Sub
End Class

' One recursive SymChk process shared by the existing form and the CLI.
Public NotInheritable Class SymbolCollection
    Public Const DefaultSymChk As String = "C:\Program Files (x86)\Windows Kits\10\Debuggers\x64\symchk.exe"
    Public Shared ReadOnly DefaultServers As String() = {
        "https://msdl.microsoft.com/download/symbols",
        "https://symbols.nuget.org/download/symbols",
        "https://driver-symbols.nvidia.com/",
        "https://cudatoolkit-symbols.nvidia.com/"
    }
    Private ReadOnly _root As String
    Private ReadOnly _output As String
    Private ReadOnly _symchk As String
    Private ReadOnly _symbols As String
    Private ReadOnly _processGate As New Object()
    Private _process As Process
    Private _cancelled As Integer
    Private _failedSummary As Boolean
    Private _passedSummary As Boolean
    Public Property LogPath As String

    Public ReadOnly Property Cancelled As Boolean
        Get
            Return Interlocked.CompareExchange(_cancelled, 0, 0) <> 0
        End Get
    End Property

    Public ReadOnly Property HasSummary As Boolean
        Get
            Return _failedSummary AndAlso _passedSummary
        End Get
    End Property

    Public Sub New(root As String, output As String, symchk As String, symbols As String)
        _root = Path.GetFullPath(root)
        _output = Path.GetFullPath(output)
        _symchk = Path.GetFullPath(symchk)
        _symbols = symbols
    End Sub

    Public Sub Validate()
        If Not Directory.Exists(_root) Then Throw New DirectoryNotFoundException("Image root not found: " & _root)
        If Not File.Exists(_symchk) Then Throw New FileNotFoundException("Select an existing symchk.exe.", _symchk)
        If String.IsNullOrWhiteSpace(_symbols) Then Throw New ArgumentException("Select at least one symbol server.")
    End Sub

    Public Shared Function BuildSymbolPath(output As String, servers As IEnumerable(Of String)) As String
        Dim paths As New List(Of String)()
        Dim cache = Path.Combine(Path.GetFullPath(output), "Cache")
        For Each server In servers
            Dim value = server.Trim()
            If value.Length = 0 Then Continue For
            If value.IndexOfAny(New Char() {Convert.ToChar(34), Convert.ToChar(13), Convert.ToChar(10)}) >= 0 Then Throw New ArgumentException("A symbol server entry cannot contain quotes or newlines.")
            If value.StartsWith("srv*", StringComparison.OrdinalIgnoreCase) OrElse value.StartsWith("symsrv*", StringComparison.OrdinalIgnoreCase) Then
                paths.Add(value)
            Else
                Dim address As Uri = Nothing
                If Not Uri.TryCreate(value, UriKind.Absolute, address) OrElse
                   (address.Scheme <> Uri.UriSchemeHttps AndAlso address.Scheme <> Uri.UriSchemeHttp) Then
                    Throw New ArgumentException("Enter a symbol server URL or a complete srv*/symsrv* entry.")
                End If
                paths.Add("srv*" & cache & "*" & value)
            End If
        Next
        If paths.Count = 0 Then Throw New ArgumentException("Select at least one symbol server.")
        Return String.Join(";", paths)
    End Function

    Public Shared Function QuoteArgument(value As String) As String
        'Windows command-line quoting, including a trailing backslash in C:\.
        Dim result As New StringBuilder("""")
        Dim slashes = 0
        For Each character In value
            If character = "\"c Then
                slashes += 1
            Else
                result.Append("\"c, If(character = """"c, slashes * 2 + 1, slashes))
                result.Append(character)
                slashes = 0
            End If
        Next
        result.Append("\"c, slashes * 2)
        result.Append(""""c)
        Return result.ToString()
    End Function

    Public Sub Cancel()
        Interlocked.Exchange(_cancelled, 1)
        SyncLock _processGate
            If _process Is Nothing Then Return
            Try
                If Not _process.HasExited Then _process.Kill()
            Catch ex As InvalidOperationException
                'Already stopped.
            End Try
        End SyncLock
    End Sub

    Public Function Run(status As Action(Of String)) As Integer
        Validate()
        Directory.CreateDirectory(Path.Combine(_output, "Cache"))
        Dim logs = Path.Combine(_output, "Logs")
        Directory.CreateDirectory(logs)
        LogPath = Path.Combine(logs, "symbols-" & DateTime.Now.ToString("yyyyMMdd-HHmmss") & "-" & Guid.NewGuid().ToString("N").Substring(0, 8) & ".log")
        Using writer As New StreamWriter(LogPath, False, New UTF8Encoding(False), 65536), child As New Process()
            Dim outputGate As New Object()
            Dim clock = Stopwatch.StartNew()
            child.StartInfo = New ProcessStartInfo With {
                .FileName = _symchk,
                .Arguments = "/r " & QuoteArgument(_root) & " /se " & QuoteArgument(_symbols) & " /oc " & QuoteArgument(_output),
                .WorkingDirectory = Path.GetDirectoryName(_symchk),
                .UseShellExecute = False, .CreateNoWindow = True,
                .RedirectStandardOutput = True, .RedirectStandardError = True
            }
            Dim record As Action(Of String) =
                Sub(line)
                    If line Is Nothing Then Return
                    SyncLock outputGate
                        writer.WriteLine(line)
                        Dim summary = line.StartsWith("SYMCHK:", StringComparison.OrdinalIgnoreCase) AndAlso line.Contains(" files")
                        If line.IndexOf("FAILED files", StringComparison.OrdinalIgnoreCase) >= 0 Then _failedSummary = True
                        If line.IndexOf("PASSED + IGNORED files", StringComparison.OrdinalIgnoreCase) >= 0 Then _passedSummary = True
                        If summary OrElse clock.ElapsedMilliseconds >= 1000 Then
                            writer.Flush()
                            status(line)
                            clock.Restart()
                        End If
                    End SyncLock
                End Sub
            AddHandler child.OutputDataReceived, Sub(sender, e) record(e.Data)
            AddHandler child.ErrorDataReceived, Sub(sender, e) record(e.Data)
            writer.WriteLine(child.StartInfo.FileName & " " & child.StartInfo.Arguments)
            status("Collecting symbols recursively from " & _root & ". Log: " & LogPath)
            Try
                SyncLock _processGate
                    If Cancelled Then Return 130
                    child.Start()
                    _process = child
                End SyncLock
                child.BeginOutputReadLine()
                child.BeginErrorReadLine()
                child.WaitForExit()
                writer.Flush()
                Return child.ExitCode
            Finally
                SyncLock _processGate
                    _process = Nothing
                End SyncLock
            End Try
        End Using
    End Function
End Class
