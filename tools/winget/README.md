# winget package

`manifests/` holds the manifest for [winget-pkgs](https://github.com/microsoft/winget-pkgs), so people can run:

```
winget install MostafaSamyFayez.CPSolutionSaver
```

After the first version is accepted, new versions only need an update PR. With
[wingetcreate](https://github.com/microsoft/winget-create):

```
wingetcreate update MostafaSamyFayez.CPSolutionSaver --version 3.0.2 --urls https://github.com/MostafaSamyFayez/CP-Solution-Saver-NET/releases/download/v3.0.2/CPSolutionSaver-win-Setup.exe --submit
```

The app updates itself too (Velopack), so a winget install keeps working between winget versions.
