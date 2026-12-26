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
