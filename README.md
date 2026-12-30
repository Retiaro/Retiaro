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

**Experimental.** There is no release yet.

Full builds and an installer were tried on LiberNT in virtual machines, 32-bit and 64-bit. Other systems are not a goal.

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
| `System.Data` | Accept the `Network Library` keyword and `SqlConnectionStringBuilder.NetworkLibrary` |
| | Disposing of an OLE DB object no longer ends the application. OLE DB itself is still missing |
| `System.Uri`, cookies, `System.Diagnostics.Process`, `System.Xml`, `System.Runtime.Serialization` | Fixes from the source code published by Microsoft |
| All | Keep the old behaviors for applications made for an older .NET Framework, as .NET Framework does |
| Runtime | Read a null array field of a native structure as a null array |
| | Return the text that a native function writes in a `StringBuilder` made of several pieces |
| | Accept an array with empty elements in a COM `VARIANT`. It used to end the application |
| COM | Pass `DBNull`, `Type.Missing` and `char` in a `VARIANT` as .NET Framework does |
| | Use the default value of an argument that a COM caller marks as omitted |
| | Call COM objects with `Type.InvokeMember`, `dynamic` and the late binding of Visual Basic, and list their items with `foreach` |
| | Convert the dates of managed methods called from COM |
| | Return the strings that native code writes in an array |
| `System.Threading.Thread` | Accept `SetApartmentState` with the state that the thread already has |
| `System.IO.FileSystemWatcher` | Give names relative to the watched directory |
| | Report files deleted with their directory, and files in subdirectories when the filter has no wildcard. Renaming is still reported as a deletion and a creation |
| .NET Remoting | Accept the `secure` property on IPC channels. It is recorded only: the channel does not check or protect anything more |
| `RuntimeEnvironment` | End the runtime directory with a backslash |
| Configuration | Read the `machine.config` of the .NET Framework 4 directory, where installers add their settings. It has to be installed with its `settings.map`. Applications made for .NET Framework 2.0 to 3.5 read this file too, not their own |
| | Accept a `machine.config` left by Wine Mono |
| | Keep the settings and connection strings of `machine.config` when the application has its own. As on .NET Framework, adding a name that it already has is an error |
| `Mono.Runtime` | Hidden from applications, so that they do not expect Mono on Unix. The tools that come with the runtime still see it. Set `WINE_MONO_HIDETYPES=0` to show it |
| WMI | Add `wminet_utils.dll`, the native library of `System.Management`. An installer has to put it in `lib\x86` and `lib\x86_64` of the runtime. A copy that the system has in the .NET Framework directory is left alone |

[corefx](https://github.com/wine-mono/corefx/tree/wine-mono) is included in `external/corefx`, without its history, which is in its own repository. The other components in `external` are submodules.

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
