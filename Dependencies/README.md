# Bellum Aeternum dependencies

The solution and client projects build the two projects in this directory. They import the public CnCNet projects and compile their sources with local replacements. Building does not patch the submodules. A fresh clone only needs `git submodule update --init --recursive` before the normal client build.

## Existing clones

If your clone used the previous forks, save any local submodule changes first. After updating the main repository, synchronize the outer URL and check out XNAUI before synchronizing the nested Tools URL.

```sh
git submodule sync -- Rampastring.XNAUI
git submodule update --init -- Rampastring.XNAUI
git submodule sync --recursive
git submodule update --init --recursive
git submodule status --recursive
```

Both lines in the status output should start with a space. The CnCNet client 3.0.0 baseline uses XNAUI `e876342` and Tools `24c5d4d`.

## Updating the dependencies

For each project, a local C# file replaces the upstream file at the same relative path. Keep new Bellum changes here. When updating the submodule pins, review changes to these files and bring relevant upstream fixes into the local copies.

| Project | Local file | Purpose |
| --- | --- | --- |
| Rampastring.Tools | `IniFile.cs` | Read packed INI data when the loose file is missing. Writes go to disk. |
| Rampastring.XNAUI | `AssetLoader.cs` | Search registered archives after the file system. |
| Rampastring.XNAUI | `AssetPak.cs` | Read packed assets and directory entries. This file is unique to Bellum. |
| Rampastring.XNAUI | `XNAControls/XNATextBlock.cs` | Preserve blank lines when wrapping text. |

Check the upstream project files for new relative paths or compile exclusions. The XNAUI project here redirects the Tools reference, resolves XNA assemblies and adds the .NET Framework compression reference. Verify the client builds for UniversalGL, WindowsDX, WindowsGL and WindowsXNA, then check that both submodule worktrees remain clean.
