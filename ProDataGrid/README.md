# ProDataGrid in UVtools

The source comes from [ProDataGrid v12.2.0.1](https://github.com/wieslawsoltes/ProDataGrid/tree/v12.2.0.1),
commit `7ea27e3493dfabeea942f698370c007d891a02d8`. All three 12.2.0.1 NuGet manifests
name that commit. The import includes the DataGrid and its two formula engine
projects. UVtools builds the upstream `net10.0` target it previously consumed
from NuGet. The assembly names, signing key, Avalonia package version used to
build the grid, and embedded themes come from that release.

## Licenses and notices

The package declares MIT. The source also contains Microsoft Public License
headers. The original source headers and the upstream
[ProDataGrid MIT license](licence.md) and [Avalonia MIT license](licence-avalonia.md)
are preserved. [MS-PL files and attribution](ms-pl-files.txt) lists the paths
carrying those headers. See the [complete MS-PL text](license-ms-pl.txt) from the
[SPDX license list](https://spdx.org/licenses/MS-PL.html). UVtools includes these
four notice files under `ThirdPartyLicenses/ProDataGrid` in its publish output.

The MS-PL requires source distributed under its grant to retain its notices and
be distributed under the MS-PL with a copy of the license. Its terms also apply
to compiled redistribution. This import preserves the files' existing notices
and does not relicense them under UVtools' AGPL. The repository and build layout
alone do not establish whether redistribution of the combined app satisfies
both licenses.

## Local changes

- [PR #447](https://github.com/wieslawsoltes/ProDataGrid/pull/447) snapshots the
  rows during pointer-over refresh and prevents row selection synchronization
  from writing back into the selection model. The production diff is in
  [0001](patches/0001-fix-row-selection-reentrancy.patch).
- [PR #445](https://github.com/wieslawsoltes/ProDataGrid/pull/445) gives the bottom
  grid line a fresh clip geometry when the clip changes. The production diff
  is in [0002](patches/0002-refresh-row-bottom-grid-line-clip.patch).
- [PR #448](https://github.com/wieslawsoltes/ProDataGrid/pull/448) changes the
  upstream SourceLink package pin. This copy uses SourceLink from the .NET SDK.
- UVtools supplies isolated build settings for the three projects and explicitly
  imports the upstream reflection feature-switch target in the app project.

## Updating

Check the repository commit in the new NuGet manifests. Copy the three project
source trees and licenses from that revision, preserving headers, and update the
license inventory. Keep the local project settings and adjust the target and
versions to match the package assets UVtools would otherwise consume. From the
UVtools root, use `git apply --directory=ProDataGrid ProDataGrid/patches/<file>`
for each patch still needed. Remove patches already included upstream, then
rerun the crash, theme, build and publish checks.
