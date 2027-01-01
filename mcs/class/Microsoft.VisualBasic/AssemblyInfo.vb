'
' AssemblyInfo.vb
'
' Authors:
'   Miguel de Icaza (miguel@novell.com)
'   Mizrahi Rafael (rafim@mainsoft.com)

'
' Copyright (C) 2002-2006 Mainsoft Corporation.
' Copyright (C) 2006 Novell (http://www.novell.com)
'
' Permission is hereby granted, free of charge, to any person obtaining
' a copy of this software and associated documentation files (the
' "Software"), to deal in the Software without restriction, including
' without limitation the rights to use, copy, modify, merge, publish,
' distribute, sublicense, and/or sell copies of the Software, and to
' permit persons to whom the Software is furnished to do so, subject to
' the following conditions:
' 
' The above copyright notice and this permission notice shall be
' included in all copies or substantial portions of the Software.
' 
' THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND,
' EXPRESS OR IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF
' MERCHANTABILITY, FITNESS FOR A PARTICULAR PURPOSE AND
' NONINFRINGEMENT. IN NO EVENT SHALL THE AUTHORS OR COPYRIGHT HOLDERS BE
' LIABLE FOR ANY CLAIM, DAMAGES OR OTHER LIABILITY, WHETHER IN AN ACTION
' OF CONTRACT, TORT OR OTHERWISE, ARISING FROM, OUT OF OR IN CONNECTION
' WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE SOFTWARE.
'
Imports System
Imports System.Reflection
Imports System.Resources
Imports System.Runtime.CompilerServices
Imports System.Runtime.InteropServices
Imports System.Security

<Assembly: AssemblyTitle("Microsoft.VisualBasic.dll")> 
<Assembly: AssemblyDescription("Microsoft.VisualBasic.dll")> 
<Assembly: AssemblyDefaultAlias("Microsoft.VisualBasic.dll")> 
<Assembly: AssemblyCompany("Mono development team")> 
<Assembly: AssemblyProduct("Mono Common Language Infrastructure")> 
<Assembly: AssemblyCopyright("(c) Various Mono authors")> 
<Assembly: AssemblyVersion("10.0.0.0")> 
<Assembly: AssemblyFileVersion("14.8.9032.0")> 
<Assembly: AssemblyInformationalVersion("14.8.9032.0")> 
<Assembly: SatelliteContractVersion("10.0.0.0")> 
<Assembly: NeutralResourcesLanguage("en-US")> 
<Assembly: CLSCompliant(True)> 
<Assembly: ComVisible(True)> 
<Assembly: AllowPartiallyTrustedCallers()> 
<Assembly: SecurityRules(SecurityRuleSet.Level2)> 
<Assembly: CompilationRelaxations(CompilationRelaxations.NoStringInterning)> 
<Assembly: RuntimeCompatibility(WrapNonExceptionThrows:=True)> 

Namespace Microsoft.VisualBasic.CompilerServices
    Friend NotInheritable Class _Version
        Friend Const Major As Integer = 14
        Friend Const Minor As Integer = 0
        Friend Const Build As Integer = 9032
    End Class
End Namespace
