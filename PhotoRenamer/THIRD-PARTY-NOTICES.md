# Third-party notices

The components written by others that PhotoRenamer ships, the licence each is taken under with its
whole text, and why that licence is compatible with the GPLv3 PhotoRenamer is under (`LICENSE`).
The About window shows each component's name, role, licence, copyright line and address
(`src/PhotoRenamer.Core/ThirdParty.cs`); a copy of this file is beside `PhotoRenamer.exe` as
`THIRD-PARTY-NOTICES.txt`.

---

## NLog

- Packages: `NLog` 6.2.2, `NLog.Targets.AtomicFile` 6.2.2
- Files: `NLog.dll`, `NLog.Targets.AtomicFile.dll`
- Licence: BSD-3-Clause
- Project: <https://nlog-project.org/>, source <https://github.com/NLog/NLog>

**Role.** Writes the diagnostic log, the text files in the `log` folder beside the program that a
bug report carries (ADR 0003). `NLog.Targets.AtomicFile` is NLog's own file target, which leaves
the operating system to put each write at the end of the file, so two windows writing one log lose
no line. Both packages are built from the same commit of the same repository, and neither carries
a native file.

**Compatibility.** BSD-3-Clause is permissive and compatible with the GPLv3; the Free Software
Foundation lists the modified (3-clause) BSD licence as compatible with the GNU GPL. Its binary
condition asks the copyright notice, the conditions and the disclaimer to go with the
distribution: they follow, word for word from `LICENSE.txt` at the commit 6.2.2 was built from
(`d9ebf82`). Its third condition forbids using the authors' names to endorse PhotoRenamer, which
nothing here does.

> Copyright (c) 2004-2024 Jaroslaw Kowalski <jaak@jkowalski.net>, Kim Christensen, Julian Verdurmen
>
> All rights reserved.
>
> Redistribution and use in source and binary forms, with or without
> modification, are permitted provided that the following conditions
> are met:
>
> * Redistributions of source code must retain the above copyright notice,
>   this list of conditions and the following disclaimer.
>
> * Redistributions in binary form must reproduce the above copyright notice,
>   this list of conditions and the following disclaimer in the documentation
>   and/or other materials provided with the distribution.
>
> * Neither the name of Jaroslaw Kowalski nor the names of its
>   contributors may be used to endorse or promote products derived from this
>   software without specific prior written permission.
>
> THIS SOFTWARE IS PROVIDED BY THE COPYRIGHT HOLDERS AND CONTRIBUTORS "AS IS"
> AND ANY EXPRESS OR IMPLIED WARRANTIES, INCLUDING, BUT NOT LIMITED TO, THE
> IMPLIED WARRANTIES OF MERCHANTABILITY AND FITNESS FOR A PARTICULAR PURPOSE
> ARE DISCLAIMED. IN NO EVENT SHALL THE COPYRIGHT OWNER OR CONTRIBUTORS BE
> LIABLE FOR ANY DIRECT, INDIRECT, INCIDENTAL, SPECIAL, EXEMPLARY, OR
> CONSEQUENTIAL DAMAGES (INCLUDING, BUT NOT LIMITED TO, PROCUREMENT OF
> SUBSTITUTE GOODS OR SERVICES; LOSS OF USE, DATA, OR PROFITS; OR BUSINESS
> INTERRUPTION) HOWEVER CAUSED AND ON ANY THEORY OF LIABILITY, WHETHER IN
> CONTRACT, STRICT LIABILITY, OR TORT (INCLUDING NEGLIGENCE OR OTHERWISE)
> ARISING IN ANY WAY OUT OF THE USE OF THIS SOFTWARE, EVEN IF ADVISED OF
> THE POSSIBILITY OF SUCH DAMAGE.

## MetadataExtractor

- Packages: `MetadataExtractor` 2.9.3
- Files: `MetadataExtractor.dll`
- Licence: Apache-2.0
- Project: <https://github.com/drewnoakes/metadata-extractor-dotnet>

**Role.** Reads the EXIF fields that say when a photo was taken, out of the photo's file (ADR
0005). It reads the file and changes nothing in it. The package holds managed code only.

**Compatibility.** The Free Software Foundation lists the Apache License, version 2.0, as
compatible with version 3 of the GNU GPL (and not with version 2, which PhotoRenamer does not
offer). Its section 4 asks for a copy of the licence, which follows, word for word from `LICENSE`
at the commit 2.9.3 was built from (`15be36f`), and for the content of the project's `NOTICE` file,
which it does not have. PhotoRenamer ships the library unmodified. The package states its copyright as

> Copyright Drew Noakes 2002-2026

and the project's licence file reads:

```text

   Copyright 2002-2019 Drew Noakes and contributors
             2014 Imazen LLC (initial conversion from Java to C#)

   Licensed under the Apache License, Version 2.0 (the "License");
   you may not use this code except in compliance with the License.
   You may obtain a copy of the License at

       http://www.apache.org/licenses/LICENSE-2.0

   Unless required by applicable law or agreed to in writing, software
   distributed under the License is distributed on an "AS IS" BASIS,
   WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
   See the License for the specific language governing permissions and
   limitations under the License.

------------------------------------------------------------------------------

                                Apache License
                           Version 2.0, January 2004
                        http://www.apache.org/licenses/

   TERMS AND CONDITIONS FOR USE, REPRODUCTION, AND DISTRIBUTION

   1. Definitions.

      "License" shall mean the terms and conditions for use, reproduction,
      and distribution as defined by Sections 1 through 9 of this document.

      "Licensor" shall mean the copyright owner or entity authorized by
      the copyright owner that is granting the License.

      "Legal Entity" shall mean the union of the acting entity and all
      other entities that control, are controlled by, or are under common
      control with that entity. For the purposes of this definition,
      "control" means (i) the power, direct or indirect, to cause the
      direction or management of such entity, whether by contract or
      otherwise, or (ii) ownership of fifty percent (50%) or more of the
      outstanding shares, or (iii) beneficial ownership of such entity.

      "You" (or "Your") shall mean an individual or Legal Entity
      exercising permissions granted by this License.

      "Source" form shall mean the preferred form for making modifications,
      including but not limited to software source code, documentation
      source, and configuration files.

      "Object" form shall mean any form resulting from mechanical
      transformation or translation of a Source form, including but
      not limited to compiled object code, generated documentation,
      and conversions to other media types.

      "Work" shall mean the work of authorship, whether in Source or
      Object form, made available under the License, as indicated by a
      copyright notice that is included in or attached to the work
      (an example is provided in the Appendix below).

      "Derivative Works" shall mean any work, whether in Source or Object
      form, that is based on (or derived from) the Work and for which the
      editorial revisions, annotations, elaborations, or other modifications
      represent, as a whole, an original work of authorship. For the purposes
      of this License, Derivative Works shall not include works that remain
      separable from, or merely link (or bind by name) to the interfaces of,
      the Work and Derivative Works thereof.

      "Contribution" shall mean any work of authorship, including
      the original version of the Work and any modifications or additions
      to that Work or Derivative Works thereof, that is intentionally
      submitted to Licensor for inclusion in the Work by the copyright owner
      or by an individual or Legal Entity authorized to submit on behalf of
      the copyright owner. For the purposes of this definition, "submitted"
      means any form of electronic, verbal, or written communication sent
      to the Licensor or its representatives, including but not limited to
      communication on electronic mailing lists, source code control systems,
      and issue tracking systems that are managed by, or on behalf of, the
      Licensor for the purpose of discussing and improving the Work, but
      excluding communication that is conspicuously marked or otherwise
      designated in writing by the copyright owner as "Not a Contribution."

      "Contributor" shall mean Licensor and any individual or Legal Entity
      on behalf of whom a Contribution has been received by Licensor and
      subsequently incorporated within the Work.

   2. Grant of Copyright License. Subject to the terms and conditions of
      this License, each Contributor hereby grants to You a perpetual,
      worldwide, non-exclusive, no-charge, royalty-free, irrevocable
      copyright license to reproduce, prepare Derivative Works of,
      publicly display, publicly perform, sublicense, and distribute the
      Work and such Derivative Works in Source or Object form.

   3. Grant of Patent License. Subject to the terms and conditions of
      this License, each Contributor hereby grants to You a perpetual,
      worldwide, non-exclusive, no-charge, royalty-free, irrevocable
      (except as stated in this section) patent license to make, have made,
      use, offer to sell, sell, import, and otherwise transfer the Work,
      where such license applies only to those patent claims licensable
      by such Contributor that are necessarily infringed by their
      Contribution(s) alone or by combination of their Contribution(s)
      with the Work to which such Contribution(s) was submitted. If You
      institute patent litigation against any entity (including a
      cross-claim or counterclaim in a lawsuit) alleging that the Work
      or a Contribution incorporated within the Work constitutes direct
      or contributory patent infringement, then any patent licenses
      granted to You under this License for that Work shall terminate
      as of the date such litigation is filed.

   4. Redistribution. You may reproduce and distribute copies of the
      Work or Derivative Works thereof in any medium, with or without
      modifications, and in Source or Object form, provided that You
      meet the following conditions:

      (a) You must give any other recipients of the Work or
          Derivative Works a copy of this License; and

      (b) You must cause any modified files to carry prominent notices
          stating that You changed the files; and

      (c) You must retain, in the Source form of any Derivative Works
          that You distribute, all copyright, patent, trademark, and
          attribution notices from the Source form of the Work,
          excluding those notices that do not pertain to any part of
          the Derivative Works; and

      (d) If the Work includes a "NOTICE" text file as part of its
          distribution, then any Derivative Works that You distribute must
          include a readable copy of the attribution notices contained
          within such NOTICE file, excluding those notices that do not
          pertain to any part of the Derivative Works, in at least one
          of the following places: within a NOTICE text file distributed
          as part of the Derivative Works; within the Source form or
          documentation, if provided along with the Derivative Works; or,
          within a display generated by the Derivative Works, if and
          wherever such third-party notices normally appear. The contents
          of the NOTICE file are for informational purposes only and
          do not modify the License. You may add Your own attribution
          notices within Derivative Works that You distribute, alongside
          or as an addendum to the NOTICE text from the Work, provided
          that such additional attribution notices cannot be construed
          as modifying the License.

      You may add Your own copyright statement to Your modifications and
      may provide additional or different license terms and conditions
      for use, reproduction, or distribution of Your modifications, or
      for any such Derivative Works as a whole, provided Your use,
      reproduction, and distribution of the Work otherwise complies with
      the conditions stated in this License.

   5. Submission of Contributions. Unless You explicitly state otherwise,
      any Contribution intentionally submitted for inclusion in the Work
      by You to the Licensor shall be under the terms and conditions of
      this License, without any additional terms or conditions.
      Notwithstanding the above, nothing herein shall supersede or modify
      the terms of any separate license agreement you may have executed
      with Licensor regarding such Contributions.

   6. Trademarks. This License does not grant permission to use the trade
      names, trademarks, service marks, or product names of the Licensor,
      except as required for reasonable and customary use in describing the
      origin of the Work and reproducing the content of the NOTICE file.

   7. Disclaimer of Warranty. Unless required by applicable law or
      agreed to in writing, Licensor provides the Work (and each
      Contributor provides its Contributions) on an "AS IS" BASIS,
      WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or
      implied, including, without limitation, any warranties or conditions
      of TITLE, NON-INFRINGEMENT, MERCHANTABILITY, or FITNESS FOR A
      PARTICULAR PURPOSE. You are solely responsible for determining the
      appropriateness of using or redistributing the Work and assume any
      risks associated with Your exercise of permissions under this License.

   8. Limitation of Liability. In no event and under no legal theory,
      whether in tort (including negligence), contract, or otherwise,
      unless required by applicable law (such as deliberate and grossly
      negligent acts) or agreed to in writing, shall any Contributor be
      liable to You for damages, including any direct, indirect, special,
      incidental, or consequential damages of any character arising as a
      result of this License or out of the use or inability to use the
      Work (including but not limited to damages for loss of goodwill,
      work stoppage, computer failure or malfunction, or any and all
      other commercial damages or losses), even if such Contributor
      has been advised of the possibility of such damages.

   9. Accepting Warranty or Additional Liability. While redistributing
      the Work or Derivative Works thereof, You may choose to offer,
      and charge a fee for, acceptance of support, warranty, indemnity,
      or other liability obligations and/or rights consistent with this
      License. However, in accepting such obligations, You may act only
      on Your own behalf and on Your sole responsibility, not on behalf
      of any other Contributor, and only if You agree to indemnify,
      defend, and hold each Contributor harmless for any liability
      incurred by, or claims asserted against, such Contributor by reason
      of your accepting any such warranty or additional liability.

------------------------------------------------------------------------------

MetadataExtractor depends upon the following 3rd party packages with their own
license terms:

- XmpCore (runtime) licensed under BSD

- xUnit (design time) licensed under Apache 2.0
```

## XmpCore

- Packages: `XmpCore` 6.1.10.1
- Files: `XmpCore.dll`
- Licence: BSD-3-Clause
- Project: <https://github.com/drewnoakes/xmp-core-dotnet>

**Role.** MetadataExtractor needs it for the XMP part of a photo. PhotoRenamer uses nothing that it
reads. The package holds managed code only.

**Which licence.** The library is a port to .NET, by Yakov Danila, Nathanael Jones, Drew Noakes and
other contributors, of Adobe's XMP library for Java. The package has no licence file: its metadata
and the project's README name, as "the same BSD license", the page where Adobe offered the Java
library, <https://www.adobe.com/devnet/xmp/library/eula-xmp-library-java.html>. The text below is
the one of that page, as the Internet Archive kept it on 2016-01-16 (read on 2026-12-26). Adobe declares
the same library under "The BSD 3-Clause License" at Maven Central (`com.adobe.xmp:xmpcore`).

**Compatibility.** The text is the modified (3-clause) BSD licence, with Adobe's name in its third
condition; it is permissive, and the Free Software Foundation lists it as compatible with the GNU
GPL. Its binary condition asks the copyright notice, the conditions and the disclaimer to go with
the distribution: they follow. Its third condition forbids using the authors' names to endorse
PhotoRenamer, which nothing here does.

> Copyright (c) 2009, Adobe Systems Incorporated
>
> All rights reserved.
>
> Redistribution and use in source and binary forms, with or without modification, are permitted
> provided that the following conditions are met:
>
> * Redistributions of source code must retain the above copyright notice, this list of conditions
>   and the following disclaimer.
>
> * Redistributions in binary form must reproduce the above copyright notice, this list of
>   conditions and the following disclaimer in the documentation and/or other materials provided
>   with the distribution.
>
> * Neither the name of Adobe Systems Incorporated, nor the names of its contributors may be used to
>   endorse or promote products derived from this software without specific prior written
>   permission.
>
> THIS SOFTWARE IS PROVIDED BY THE COPYRIGHT HOLDERS AND CONTRIBUTORS "AS IS" AND ANY EXPRESS OR
> IMPLIED WARRANTIES, INCLUDING, BUT NOT LIMITED TO, THE IMPLIED WARRANTIES OF MERCHANTABILITY AND
> FITNESS FOR A PARTICULAR PURPOSE ARE DISCLAIMED. IN NO EVENT SHALL THE COPYRIGHT OWNER OR
> CONTRIBUTORS BE LIABLE FOR ANY DIRECT, INDIRECT, INCIDENTAL, SPECIAL, EXEMPLARY, OR CONSEQUENTIAL
> DAMAGES (INCLUDING, BUT NOT LIMITED TO, PROCUREMENT OF SUBSTITUTE GOODS OR SERVICES; LOSS OF USE,
> DATA, OR PROFITS; OR BUSINESS INTERRUPTION) HOWEVER CAUSED AND ON ANY THEORY OF LIABILITY, WHETHER
> IN CONTRACT, STRICT LIABILITY, OR TORT (INCLUDING NEGLIGENCE OR OTHERWISE) ARISING IN ANY WAY OUT
> OF THE USE OF THIS SOFTWARE, EVEN IF ADVISED OF THE POSSIBILITY OF SUCH DAMAGE.

## .NET 10 and WPF

- Files: every file beside `PhotoRenamer.exe` that is neither the program's own nor named above
  (`coreclr.dll`, `System.*.dll`, `PresentationFramework.dll`, `wpfgfx_cor3.dll` and the others),
  and the start-up code of `PhotoRenamer.exe`
- Licence: MIT, with the runtime's own third-party notices
- Project: <https://dotnet.microsoft.com/>, source <https://github.com/dotnet/runtime> and
  <https://github.com/dotnet/wpf>

**Role.** Runs the program: a release carries the .NET 10 runtime and WPF, the toolkit of the window,
so that .NET need not be installed.

**Licence.** The .NET Foundation's MIT licence, and the notices of the code of others inside the
runtime, are two files beside this one, which the publish copies unchanged from the
`Microsoft.NETCore.App` runtime pack it uses (its `LICENSE.TXT` and `THIRD-PARTY-NOTICES.TXT`):

- `DOTNET-LICENSE.txt`
- `DOTNET-THIRD-PARTY-NOTICES.txt`

The `Microsoft.WindowsDesktop.App` runtime pack, WPF, carries the same MIT licence and no notices
file of its own; WPF's repository keeps one, at the tag of each runtime version:
<https://github.com/dotnet/wpf/blob/v10.0.16/THIRD-PARTY-NOTICES.TXT> for 10.0.16. The runtime's
version is in `PhotoRenamer.runtimeconfig.json`.

**Compatibility.** MIT is permissive and compatible with the GPLv3.
