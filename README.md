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
| `System.Uri`, cookies, `System.Diagnostics.Process`, `System.Xml`, `System.Runtime.Serialization` | Fixes from the source code published by Microsoft |
| All | Keep the old behaviors for applications made for an older .NET Framework, as .NET Framework does |
| Runtime | Read a null array field of a native structure as a null array |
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
