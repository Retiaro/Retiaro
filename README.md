<p align="center">
  <img src="logo.svg" width="128" alt="Retiaro logo: a trident over a net">
</p>

<h1 align="center">Retiaro</h1>

<p align="center"><b>Run .NET Framework applications on LiberNT.</b></p>

Retiaro runs applications made for .NET Framework 4.8.1 and earlier on [LiberNT](https://github.com/LiberNT/LiberNT). For applications made for .NET 5 or later, use [.NET](https://dotnet.microsoft.com) instead.

Retiaro is a fork of [Wine Mono](https://github.com/wine-mono/wine-mono). It adds its own fixes, developed with the help of AI, and regularly takes in the improvements made by Wine Mono.

It also uses the [.NET Framework source code](https://github.com/microsoft/referencesource) that Microsoft published under the MIT license, to behave as closely as possible to .NET Framework 4.8.1.

The name comes from the *retiarius*, the Roman gladiator who fought with a net.

## Status

**Experimental.** Version 1.1.1 is the latest release. It was tried on LiberNT in virtual machines, 32-bit and 64-bit. Other systems are not a goal.

## Install

Download `retiaro-netinstall.exe` from the [latest release](https://github.com/Retiaro/Retiaro/releases/latest) and run it. It downloads the latest version, checks it and installs it. Run it again to update.

Without an Internet connection, use the `.msi` file of the same page. Retiaro replaces Wine Mono, and does not install over Microsoft's .NET Framework.

## How we work

1. Start from a real application that fails.
2. Write a small test for the cause.
3. Measure it on Windows 11 with .NET Framework 4.8.1.
4. Fix Retiaro, then compare again.

## What is different

Retiaro starts from [Mono as used by Wine Mono](https://github.com/wine-mono/mono/tree/787986268c8c2cef2a04c2ae117e3c2f009a605c) on 21 December 2026, and takes in updates from that project. The whole history of Mono up to that point is kept here. Retiaro adds:

| Area | Change |
|---|---|
| `System.DirectoryServices` | Open `WinNT://` paths with ADSI |
| `System.Security.AccessControl` | Clear the inheritance flags that do not apply to the object |
| | Only set the owner and the group when they are known |
| | Copy the protection of an access list with the list |
| | Read and write audit rules, and save the rules that `Purge…Rules` and `Set…RuleProtection` change |
| `System.Data` | Accept the `Network Library` keyword and `SqlConnectionStringBuilder.NetworkLibrary` |
| | `System.Data.OleDb` works, with the code that Microsoft published under the MIT license. The system must have the OLE DB core components and a provider: .NET Framework does not install them either |
| | `SqlConnection` connects to a local SQL Server through shared memory. `.\SQLEXPRESS` works with the default settings of SQL Server Express |
| `System.Uri`, cookies, `System.Diagnostics.Process`, `System.Xml`, `System.Runtime.Serialization` | Fixes from the source code published by Microsoft |
| All | Keep the old behaviors for applications made for an older .NET Framework, as .NET Framework does |
| Runtime | Read a null array field of a native structure as a null array |
| | Return the text that a native function writes in a `StringBuilder` made of several pieces |
| | Accept an array with empty elements in a COM `VARIANT`. It used to end the application |
| | Run methods whose blocks of code are in any order, as obfuscators write them |
| | Convert a value stored in a place of another type, as .NET Framework does. Some operations between unrelated types are still refused |
| | Choose between metadata heaps with the same name as .NET Framework does |
| | Throw an exception for many kinds of broken code which used to end the application |
| | Use null instead of most invalid references, which used to end the application when memory was collected |
| | Fix overflow checks between an `int32` and a native integer, and `brtrue` and `brfalse` on a floating point value |
| | Fix a crash when a domain is unloaded during a call, and a silent exit when an assembly is loaded for reflection only and then run |
| | Load a class when the type of one of its fields or virtual methods is missing. Only the code which uses it fails |
| | Close the file when a `FileStream` created from a `SafeFileHandle` is closed |
| | Give native code its own copy of the `LPWStr` and `LPTStr` strings of a structure, of a parameter passed by reference and of an array, and free them as .NET Framework does. Some of these calls used to end the application |
| | Provide `clrjit.dll`, and compile the methods of the application through the `compileMethod` function of `getJit` when a program replaces it |
| | Prepare methods with `RuntimeHelpers.PrepareMethod` and `PrepareDelegate`, which used to do nothing |
| | Run explicit static constructors and module initializers before the first method of the class or module is compiled, and module initializers in each application domain |
| Visual Basic | Build `Microsoft.VisualBasic` from the .NET Framework reference source |
| `System.Drawing` | `Icon` leaves the stream it reads open, and `Icon.Save` writes all the data of the icon |
| Languages | Use the number separators, currency symbols and infinity symbols of Windows 11 |
| COM | Pass `DBNull`, `Type.Missing` and `char` in a `VARIANT` as .NET Framework does |
| | Use the default value of an argument that a COM caller marks as omitted |
| | Call COM objects with `Type.InvokeMember`, `dynamic` and the late binding of Visual Basic, and list their items with `foreach` |
| | Convert the dates of managed methods called from COM |
| | Return the strings that native code writes in an array |
| | Give `ref` interface parameters back to the program, pass `object[]` parameters as arrays of `VARIANT`, and keep the pending error information after a failed cast |
| | Return arrays from COM methods and callbacks, and pass arrays of interfaces as .NET Framework does |
| Certificates | Read PFX files that use AES and SHA-2, files without a MAC, and files with elliptic curve keys. A wrong password is always refused |
| | Add, read and remove certificates in the Windows certificate stores. Only RSA private keys can be saved |
| | Use certificates with ECDSA keys, also in TLS servers |
| `System.Security.Cryptography` | `CngKey`, `ECDsaCng`, `ECDiffieHellmanCng`, `RSACng`, `AesCng` and `TripleDESCng` call `ncrypt` and `bcrypt` |
| WCF | Build `System.ServiceModel` and `System.IdentityModel` from the source code published by Microsoft. `WSHttpBinding` works, and TCP and named pipes are protected as the binding asks. They used to run without protection |
| `NegotiateStream` | The server side works, on Windows only |
| `HttpWebRequest`, `HttpListener` | Support `Negotiate`, `NTLM` and `Kerberos`, and the extended protection |
| | Do not use a connection again for another user |
| | Give the errors of .NET Framework, and send a request again in the same cases |
| | `HttpListener` listens on IPv4 and IPv6 |
| Workflow | Add `System.Activities` and `System.Activities.DurableInstancing` |
| `System.Transactions` | Support dependent transactions, and refuse new resources once the transaction has ended |
| `System.Threading.Overlapped` | Keep the user data pinned until the structure is freed |
| ASP.NET charts | Add `System.Web.DataVisualization`. The Visual Studio designer is not included |
| Event logs | Add `EventLogReader` and the rest of `System.Diagnostics.Eventing.Reader`, and make `EventProvider` write events |
| Location | Add `System.Device`. The position needs the location service of the system |
| Add-ins | Add `System.AddIn`, `System.AddIn.Contract` and their tools, written for this project |
| Web sign-in | Add `System.IdentityModel.Services`, written for this project: WS-Federation sign-in and cookie sessions. Use `MachineKeySessionSecurityTokenHandler` for the session cookies |
| ASP.NET | Sign the data protected by `MachineKey`, and use the same `machineKey` defaults as .NET Framework. Data protected by an older version cannot be read any more |
| | Show response cookies in the request, and drop them from error pages |
| | Apply the access rules of a site to all the names that open the same file, or refuse the address |
| `System.Xml.Linq` | Support data binding to `XElement` and `XAttribute` |
| `System.Diagnostics.Process` | Open the processes of services that run under another account |
| `KeyContainerPermission` | Accept the valid flags |
| `System.Threading.Thread` | Accept `SetApartmentState` with the state that the thread already has |
| `System.IO.FileSystemWatcher` | Give names relative to the watched directory |
| | Report files deleted with their directory, and files in subdirectories when the filter has no wildcard. Renaming is still reported as a deletion and a creation |
| .NET Remoting | Accept the `secure` property on IPC channels. It is recorded only: the channel does not check or protect anything more |
| | Keep the port of an IPC channel open between calls, and throw `RemotingException` when it cannot be reached |
| `RuntimeEnvironment` | End the runtime directory with a backslash |
| Configuration | Build `System.Configuration` from the .NET Framework reference source |
| | Read the `machine.config` of the .NET Framework 4 directory, where installers add their settings. It has to be installed with its `settings.map`. Applications made for .NET Framework 2.0 to 3.5 read this file too, not their own |
| | Accept a `machine.config` left by Wine Mono |
| | Keep the settings and connection strings of `machine.config` when the application has its own. As on .NET Framework, adding a name that it already has is an error |
| | Fix an endless loop on an element that was accepted but not read |
| `Mono.Runtime` | Hidden from applications, so that they do not expect Mono on Unix. The tools that come with the runtime still see it. Set `WINE_MONO_HIDETYPES=0` to show it |
| WMI | Add `wminet_utils.dll`, the native library of `System.Management`. An installer has to put it in `lib\x86` and `lib\x86_64` of the runtime. A copy that the system has in the .NET Framework directory is left alone |

[corefx](https://github.com/wine-mono/corefx/tree/wine-mono) is included in `external/corefx`, without its history, which is in its own repository. The other components in `external` are submodules.

## What does not work yet

These are defects to fix, not choices. The main ones:

- **Protected applications:** tried with our test programs and one real application only.
- **WPF:** it is not in this repository. The fixes made for it are in the build files of each release.
- **Web sign-in:** the `ClaimsPrincipalPermission` attribute is accepted but not enforced.
- **WCF:** transactions between programs, performance counters, `UdpBinding` and MSMQ are missing.
- **Kerberos:** not tested in a domain.
- **Workflow:** the designer, Windows Workflow Foundation 3 and workflow services are missing. Saving workflows to SQL Server was not tried.
- **Add-ins:** the security level of an add-in is accepted but not enforced. Add-ins run with full trust, so do not load one that you do not trust.
- **OLE DB:** distributed transactions are missing.

Some features also need functions that LiberNT does not have yet. They are to be fixed in LiberNT, and Retiaro does not work around them:

- OLE DB needs `oledb32`.
- RSA keys over 1024 bits, OAEP, ECDH and imported ECDSA keys need more of `ncrypt`.
- Windows authentication, also used by WCF over TCP, needs more of `secur32`.
- Watching an event log needs `EvtSubscribe`.
- Listing WMI subclasses and waiting for WMI events need more of `wbemprox`.

## Reporting a problem

Open an issue here with the application, its version, the system you use and the error message. Please do not report Retiaro problems to Wine or Wine Mono.

## AI assistance

The changes above were written with Claude Code. Wine and Wine Mono do not accept AI-generated code: do not submit these changes to them.

## Credits and license

Retiaro would not exist without Mono, Wine Mono, Microsoft and .NET Foundation contributors. The licenses of the original code are unchanged, and their copyright notices are kept:

- Mono: see [LICENSE](LICENSE) and [PATENTS.TXT](PATENTS.TXT).
- .NET Framework reference source: MIT, Copyright (c) Microsoft Corporation. See [LICENSE.txt](mcs/class/referencesource/LICENSE.txt).
- corefx: MIT, Copyright (c) .NET Foundation and Contributors. See [LICENSE.TXT](external/corefx/LICENSE.TXT) and [THIRD-PARTY-NOTICES.TXT](external/corefx/THIRD-PARTY-NOTICES.TXT).

Retiaro is an independent project. It is not affiliated with, or supported by, Microsoft, Wine or Wine Mono. .NET is a trademark of Microsoft.
