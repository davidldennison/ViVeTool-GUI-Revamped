Option Strict On

Imports System.IO
Imports System
Imports System.Collections.Generic
Imports System.Linq

Module Program
    Sub Main(args As String())
        Try
            If args Is Nothing OrElse args.Length = 0 OrElse args.Contains("--help", StringComparer.OrdinalIgnoreCase) OrElse args.Contains("/?", StringComparer.OrdinalIgnoreCase) Then
                ShowUsage()
                Environment.ExitCode = 0
                Return
            End If

            Dim rootPath = "C:\"
            Dim outputPath = "F:\Symbols-FULL"
            Dim symChkPath = "C:\Program Files (x86)\Windows Kits\10\Debuggers\x64\symchk.exe"
            Dim allDefaultServers = False
            Dim userServers As New List(Of String)()
            Dim index = 0
            While index < args.Length
                Select Case args(index).ToLowerInvariant()
                    Case "--collect"
                        ' Explicitly start collection using defaults.
                    Case "--root"
                        rootPath = NextValue(args, index)
                    Case "--output"
                        outputPath = NextValue(args, index)
                    Case "--symchk"
                        symChkPath = NextValue(args, index)
                    Case "--all-default-servers"
                        allDefaultServers = True
                    Case "--server"
                        userServers.Add(NextValue(args, index))
                    Case Else
                        Throw New ArgumentException("Unknown option: " & args(index))
                End Select
                index += 1
            End While

            Dim servers As New List(Of String)()
            If allDefaultServers Then
                servers.AddRange(SymbolCollection.DefaultServers)
            Else
                servers.Add(SymbolCollection.DefaultServers(0))
            End If
            servers.AddRange(userServers)
            Dim collection As New SymbolCollection(rootPath, outputPath, symChkPath, SymbolCollection.BuildSymbolPath(outputPath, servers))
            AddHandler Console.CancelKeyPress, Sub(sender, eventArgs)
                                                   eventArgs.Cancel = True
                                                   Console.WriteLine("Stopping symbol collection...")
                                                   collection.Cancel()
                                               End Sub
            Console.WriteLine("Root: " & rootPath)
            Console.WriteLine("Symbols: " & outputPath)
            Dim result = collection.Run(Sub(message) Console.WriteLine(message))
            Environment.ExitCode = If(collection.Cancelled, 130, result)
            Console.WriteLine("Log: " & collection.LogPath)
            If Not collection.Cancelled AndAlso collection.HasSummary Then
                Console.WriteLine("Collection finished. Missing symbols are listed in the log; run Mach2 separately to extract feature IDs.")
            ElseIf Not collection.Cancelled Then
                Console.Error.WriteLine("SymChk exited without a completion summary.")
                If Environment.ExitCode = 0 Then Environment.ExitCode = 1
            End If
        Catch ex As Exception
            Console.Error.WriteLine(ex.ToString())
            ShowUsage()
            Environment.ExitCode = 1
        End Try
    End Sub

    Private Function NextValue(args As String(), ByRef index As Integer) As String
        index += 1
        If index >= args.Length OrElse args(index).StartsWith("--", StringComparison.Ordinal) Then
            Throw New ArgumentException("Missing value for " & args(index - 1))
        End If
        Return args(index)
    End Function

    Private Sub ShowUsage()
        Console.WriteLine("ViVeTool Revamped Symbol Scan CLI")
        Console.WriteLine("  --collect             Collect symbols with the default root and Microsoft server")
        Console.WriteLine("  --root <folder>       Image tree to crawl (default C:\)")
        Console.WriteLine("  --output <folder>     Symbol output/cache root (default F:\Symbols-FULL)")
        Console.WriteLine("  --symchk <path>       Full path to symchk.exe")
        Console.WriteLine("  --all-default-servers Use Microsoft, NuGet, NVIDIA, and CUDA symbol servers")
        Console.WriteLine("  --server <url|path>   Add a URL or complete srv*/symsrv* path; repeatable")
        Console.WriteLine("Ctrl+C stops collection. A later run starts a new traversal; downloaded files remain cached.")
    End Sub
End Module
