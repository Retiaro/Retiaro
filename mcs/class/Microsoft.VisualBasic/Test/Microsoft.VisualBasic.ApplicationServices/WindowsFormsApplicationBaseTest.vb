Imports System
Imports System.Collections.Generic
Imports System.Threading
Imports System.Windows.Forms
Imports Microsoft.VisualBasic.ApplicationServices
Imports NUnit.Framework

<TestFixture()> _
Public Class WindowsFormsApplicationBaseTest

    Private Class App
        Inherits WindowsFormsApplicationBase

        Public Shared Ready As New ManualResetEvent(False)
        Public Shared NextArguments As String
        Public Shared UiThread, NextThread As Integer

        Public Sub New()
            MyBase.New(AuthenticationMode.Windows)
            IsSingleInstance = True
            ShutdownStyle = ShutdownMode.AfterMainFormCloses
        End Sub

        Protected Overrides Sub OnCreateMainForm()
            UiThread = Thread.CurrentThread.ManagedThreadId
            MainForm = New Form()
            MainForm.ShowInTaskbar = False
            AddHandler MainForm.Shown, Sub() Ready.Set()
        End Sub

        Protected Overrides Sub OnStartupNextInstance(ByVal e As StartupNextInstanceEventArgs)
            NextThread = Thread.CurrentThread.ManagedThreadId
            NextArguments = String.Join("|", New List(Of String)(e.CommandLine).ToArray())
            e.BringToForeground = False
            MainForm.Close()
        End Sub
    End Class

    Private Shared Function Start(ByVal errors As List(Of Exception), ParamArray args As String()) As Thread
        Dim t As New Thread(Sub()
                                Try
                                    Dim app As New App()
                                    app.Run(args)
                                Catch ex As Exception
                                    SyncLock errors
                                        errors.Add(ex)
                                    End SyncLock
                                End Try
                            End Sub)
        t.SetApartmentState(ApartmentState.STA)
        t.IsBackground = True
        t.Start()
        Return t
    End Function

    <Test()> _
    Public Sub SingleInstance()
        If Environment.OSVersion.Platform <> PlatformID.Win32NT Then Assert.Ignore("Needs a display")

        Dim errors As New List(Of Exception)()
        Dim firstThread As Thread = Start(errors, "one")
        Dim ready As Boolean = App.Ready.WaitOne(20000)
        If errors.Count > 0 Then Assert.Fail(errors(0).ToString())
        Assert.IsTrue(ready, "#1")

        Dim secondThread As Thread = Start(errors, "two", "a b")
        Assert.IsTrue(secondThread.Join(20000), "#2")
        If errors.Count > 0 Then Assert.Fail(errors(0).ToString())
        Assert.IsTrue(firstThread.Join(20000), "#3")
        Assert.AreEqual("two|a b", App.NextArguments, "#4")
        Assert.AreEqual(App.UiThread, App.NextThread, "#5")
        Assert.AreEqual(0, errors.Count, "#6")
    End Sub
End Class
