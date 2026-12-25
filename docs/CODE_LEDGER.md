# Code ledger: MindAttic.Browser

Every tracked source file and the ticket in this repo's tree that accounts for it (MAT-T484; method:
`mindattic-agent-standard/docs/build-up.md`). Regenerate with
`tickets ledger MindAttic.Browser`. Rows marked `assigned`
are written by agents and kept on regeneration; a folder row (ending in `/`) covers every file under it.

**Accounted: 40 of 40 files (100%).** Unseated: 0. Unaccounted: 0.

## Assigned

| Path | Ticket | How | Note |
|---|---|---|---|
| `Directory.Build.props` | M.BRWS-T79 | assigned | build tooling (shared MSBuild props for the Debug/Release build T79 covers) |
| `src/MindAttic.Browser/App.xaml` | M.BRWS-T53 | assigned | composition root (WPF startup resources); T53's own ref already credits MainWindow as its built membrane and App.xaml is the entry point that hosts it |
| `src/MindAttic.Browser/ClipboardService.cs` | M.BRWS-T62 | assigned | the epic's own defining behavior ("lands on the clipboard in one action"), shared tissue between T63 (screenshots) and T67 (recording); T62's ref already names it as built-membrane evidence |
| `src/MindAttic.Browser.Core/CropMath.cs` | M.BRWS-T65 | assigned | pure clamp/resize math used only by CropWindow.xaml.cs, which implements T65's "select, move or resize a box" |
| `src/MindAttic.Browser/CropWindow.xaml` | M.BRWS-T65 | assigned | the crop lightbox UI for T65's select/move/resize behavior; history (M.BRWS-T16) only credits an unrelated package rename |
| `src/MindAttic.Browser/CropWindow.xaml.cs` | M.BRWS-T65 | assigned | crop lightbox interaction logic for T65; history (M.BRWS-T46, T30) only credits later bug-fix chores, not the seated story |
| `src/MindAttic.Browser/MainWindow.xaml` | M.BRWS-T53 | assigned | composition root markup; T53's own ref already credits MainWindow as its built epic membrane (R17), joining T53/T60/T62/T73/T76 |

## Every file

| Path | Status | Ticket | From | Other tickets in its history |
|---|---|---|---|---|
| `Directory.Build.props` | accounted | M.BRWS-T79 | assigned |  |
| `run.ps1` | accounted | M.BRWS-T39 | history | M.BRWS-T39 |
| `src/MindAttic.Browser/App.xaml` | accounted | M.BRWS-T53 | assigned |  |
| `src/MindAttic.Browser/App.xaml.cs` | accounted | M.BRWS-T10 | history | M.BRWS-T10 M.BRWS-T39 |
| `src/MindAttic.Browser/AutoWebNavWindow.xaml` | accounted | M.BRWS-T13 | history | M.BRWS-T13 |
| `src/MindAttic.Browser/AutoWebNavWindow.xaml.cs` | accounted | M.BRWS-T13 | history | M.BRWS-T13 |
| `src/MindAttic.Browser.Core/BrowserLog.cs` | accounted | M.BRWS-T10 | history | M.BRWS-T10 |
| `src/MindAttic.Browser.Core/BrowserSettings.cs` | accounted | M.BRWS-T42 | history | M.BRWS-T42 M.BRWS-T13 M.BRWS-T12 |
| `src/MindAttic.Browser.Core/BrowserTarget.cs` | accounted | M.BRWS-T39 | history | M.BRWS-T39 |
| `src/MindAttic.Browser.Core/CaptureFiles.cs` | accounted | M.BRWS-T39 | history | M.BRWS-T39 |
| `src/MindAttic.Browser/ClipboardService.cs` | accounted | M.BRWS-T62 | assigned |  |
| `src/MindAttic.Browser.Core/CropMath.cs` | accounted | M.BRWS-T65 | assigned |  |
| `src/MindAttic.Browser/CropWindow.xaml` | accounted | M.BRWS-T65 | assigned |  |
| `src/MindAttic.Browser/CropWindow.xaml.cs` | accounted | M.BRWS-T65 | assigned |  |
| `src/MindAttic.Browser/HistoryWindow.xaml` | accounted | M.BRWS-T12 | history | M.BRWS-T12 |
| `src/MindAttic.Browser/HistoryWindow.xaml.cs` | accounted | M.BRWS-T10 | history | M.BRWS-T10 M.BRWS-T12 |
| `src/MindAttic.Browser/MainWindow.xaml` | accounted | M.BRWS-T53 | assigned |  |
| `src/MindAttic.Browser/MainWindow.xaml.cs` | accounted | M.BRWS-T10 | history | M.BRWS-T10 M.BRWS-T39 M.BRWS-T35 M.BRWS-T13 M.BRWS-T12 |
| `src/MindAttic.Browser.Core/Operator/AnthropicToolCallingLlm.cs` | accounted | M.BRWS-T13 | history | M.BRWS-T13 |
| `src/MindAttic.Browser.Core/Operator/AnthropicToolClient.cs` | accounted | M.BRWS-T13 | history | M.BRWS-T13 |
| `src/MindAttic.Browser.Core/Operator/IToolCallingLlm.cs` | accounted | M.BRWS-T13 | history | M.BRWS-T13 |
| `src/MindAttic.Browser.Core/Operator/IWebNavTool.cs` | accounted | M.BRWS-T13 | history | M.BRWS-T13 |
| `src/MindAttic.Browser.Core/Operator/KeyPoolFailover.cs` | accounted | M.BRWS-T13 | history | M.BRWS-T13 |
| `src/MindAttic.Browser.Core/Operator/OperatorEvent.cs` | accounted | M.BRWS-T13 | history | M.BRWS-T13 |
| `src/MindAttic.Browser.Core/Operator/Tools/CheckCheckboxTool.cs` | accounted | M.BRWS-T13 | history | M.BRWS-T13 |
| `src/MindAttic.Browser.Core/Operator/Tools/ChooseOptionTool.cs` | accounted | M.BRWS-T13 | history | M.BRWS-T13 |
| `src/MindAttic.Browser.Core/Operator/Tools/ClickTool.cs` | accounted | M.BRWS-T13 | history | M.BRWS-T13 |
| `src/MindAttic.Browser.Core/Operator/Tools/NavigateTool.cs` | accounted | M.BRWS-T13 | history | M.BRWS-T13 |
| `src/MindAttic.Browser.Core/Operator/Tools/PressEnterTool.cs` | accounted | M.BRWS-T13 | history | M.BRWS-T13 |
| `src/MindAttic.Browser.Core/Operator/Tools/ReadPageTool.cs` | accounted | M.BRWS-T13 | history | M.BRWS-T13 |
| `src/MindAttic.Browser.Core/Operator/Tools/SearchTool.cs` | accounted | M.BRWS-T13 | history | M.BRWS-T13 |
| `src/MindAttic.Browser.Core/Operator/Tools/SelectDropdownTool.cs` | accounted | M.BRWS-T13 | history | M.BRWS-T13 |
| `src/MindAttic.Browser.Core/Operator/Tools/SetFieldTool.cs` | accounted | M.BRWS-T13 | history | M.BRWS-T13 |
| `src/MindAttic.Browser.Core/Operator/Tools/UploadFileTool.cs` | accounted | M.BRWS-T13 | history | M.BRWS-T13 |
| `src/MindAttic.Browser.Core/Operator/Tools/WaitTool.cs` | accounted | M.BRWS-T13 | history | M.BRWS-T13 |
| `src/MindAttic.Browser.Core/Operator/WebNavOperatorService.cs` | accounted | M.BRWS-T13 | history | M.BRWS-T13 |
| `src/MindAttic.Browser.Core/Operator/WebNavToolRegistry.cs` | accounted | M.BRWS-T13 | history | M.BRWS-T13 |
| `tests/MindAttic.Browser.Tests/BrowserLogTests.cs` | accounted | M.BRWS-T10 | history | M.BRWS-T10 |
| `tests/MindAttic.Browser.Tests/BrowserTests.cs` | accounted | M.BRWS-T12 | history | M.BRWS-T12 |
| `tests/MindAttic.Browser.Tests/LampSettingsTests.cs` | accounted | M.BRWS-T42 | history | M.BRWS-T42 |
