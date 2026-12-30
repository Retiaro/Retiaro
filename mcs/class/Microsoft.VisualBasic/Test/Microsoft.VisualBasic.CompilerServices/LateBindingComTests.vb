' LateBindingComTests.vb - late binding on COM objects
'
' Authors:
'   Piery Garot <piery@garot.net>

Imports System
Imports Microsoft.VisualBasic
Imports NUnit.Framework

<TestFixture()> _
Public Class LateBindingComTests
    Private o As Object

    <SetUp()> _
    Public Sub SetUp()
        If Environment.OSVersion.Platform <> PlatformID.Win32NT Then
            Assert.Ignore("COM needs Windows.")
        End If
        o = CreateObject("Scripting.Dictionary")
    End Sub

    <Test()> _
    Public Sub Members()
        o.CompareMode = 1
        Assert.AreEqual(1, o.CompareMode, "#1")
        o.Add("a", 1)
        Assert.AreEqual(1, o.Count, "#2")
        Assert.IsTrue(CBool(o.Exists("A")), "#3")
    End Sub

    <Test()> _
    Public Sub DefaultMember()
        o("a") = 5
        Assert.AreEqual(5, o("a"), "#1")
        Assert.AreEqual(5, o.Item("a"), "#2")
        o.Item("a") = "x"
        Assert.AreEqual("x", o("a"), "#3")
    End Sub

    <Test()> _
    Public Sub Enumeration()
        Dim keys As String = ""
        o.Add("a", 1)
        o.Add("b", 2)
        For Each key As Object In o
            keys &= CStr(key)
        Next
        Assert.AreEqual("ab", keys, "#1")
    End Sub

    <Test()> _
    Public Sub CallByNameOnCom()
        CallByName(o, "Add", CallType.Method, "a", 1)
        CallByName(o, "CompareMode", CallType.Get)
        Assert.AreEqual(1, CallByName(o, "Count", CallType.Get), "#1")
        CallByName(o, "Item", CallType.Let, "a", 3)
        Assert.AreEqual(3, CallByName(o, "Item", CallType.Get, "a"), "#2")
    End Sub

    <Test(), ExpectedException(GetType(MissingMemberException))> _
    Public Sub MissingMember()
        o.Missing()
    End Sub
End Class
