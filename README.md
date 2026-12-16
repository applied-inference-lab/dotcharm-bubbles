# DotCharm.Bubbles

A **.NET 11** (`net11.0`) feature-for-feature port of [charmbracelet/bubbles](https://github.com/charmbracelet/bubbles) (**v2**, `charm.land/bubbles/v2`) — reusable, SSH-friendly TUI components for C#, built on [`DotCharm.BubbleTea`](https://github.com/applied-inference-lab/dotcharm-bubbletea), [`DotCharm.Lipgloss`](https://github.com/applied-inference-lab/dotcharm-lipgloss), and [`DotCharm.Harmonica`](https://github.com/applied-inference-lab/dotcharm-harmonica).

[![CI](https://github.com/applied-inference-lab/dotcharm-bubbles/actions/workflows/ci.yml/badge.svg)](https://github.com/applied-inference-lab/dotcharm-bubbles/actions/workflows/ci.yml)
[![NuGet](https://img.shields.io/nuget/v/DotCharm.Bubbles.svg)](https://www.nuget.org/packages/DotCharm.Bubbles/)
[![License: MIT](https://img.shields.io/badge/License-MIT-blue.svg)](LICENSE)

### The `DotCharm` Ecosystem

1. **[`DotCharm.Harmonica`](https://github.com/applied-inference-lab/dotcharm-harmonica)** — Damped springs & 2D/3D projectile kinematics.
2. **[`DotCharm.Lipgloss`](https://github.com/applied-inference-lab/dotcharm-lipgloss)** — Terminal styling, borders, layout, tables, trees, lists, and canvas/layer compositing.
3. **[`DotCharm.BubbleTea`](https://github.com/applied-inference-lab/dotcharm-bubbletea)** — Elm-architecture TUI runtime (v2).
4. **`DotCharm.Bubbles`** *(this repo)* — Reusable TUI components powered by `DotCharm.BubbleTea`, `DotCharm.Lipgloss`, and `DotCharm.Harmonica`.

## Features

- **SSH-First Streaming String Assembly**: Every component renders purely via in-memory `StringBuilder` / `DotCharm.Lipgloss` ANSI string assembly with zero `System.Console` calls, making them natively compatible with SSH sessions and headless `ProgramOptions.WithInput`/`WithOutput` testing.
- **15 Ported Bubbles v2 Components**:
  - **Key & Help**: `KeyBinding`, `KeyMatcher`, `HelpModel` (short & full multi-column help with width truncation).
  - **Cursor**: `CursorModel` (`Blink`, `Static`, `Hide` virtual cursor).
  - **Spinner**: `SpinnerModel` with all 12 built-in `Spinners` presets (`Line`, `Dot`, `MiniDot`, `Jump`, `Pulse`, `Points`, `Globe`, `Moon`, `Monkey`, `Meter`, `Hamburger`, `Ellipsis`).
  - **Timer & Stopwatch**: `TimerModel` (countdown + `TimerTimeoutMsg`) and `StopwatchModel` (monotonic count-up).
  - **Paginator**: `PaginatorModel` (`Arabic` & `Dots` styles, `GetSliceBounds`).
  - **Progress**: `ProgressModel` with solid fills, CIELAB `DotCharm.Lipgloss` gradients, and `DotCharm.Harmonica` spring animations.
  - **Viewport**: `ViewportModel` with soft-wrap, horizontal scrolling, left gutters, per-line styling, and mouse wheel support.
  - **TextInput & TextArea**: `TextInputModel` (echo modes, validation, suggestions, virtual & hardware `BubbleTea.Cursor`) and `TextAreaModel` (multi-line editing, line numbers, prompts).
  - **Table, List, FilePicker & Tree**: `TableModel`, `ListModel` (with fuzzy filtering, pagination, and `DefaultDelegate`), `FilePickerModel`, and `TreeModel`.
- **NativeAOT & Trimming Ready**: `IsAotCompatible` and `IsTrimmable` enabled.

## Installation

```bash
dotnet add package DotCharm.Bubbles
```

## Usage

```csharp
using DotCharm.Bubbles.Progress;
using DotCharm.BubbleTea;

Tea.NewProgram(new ProgressApp()).Run();

sealed class ProgressApp : IModel
{
    private readonly ProgressModel _progress = ProgressModel.New(
        ProgressModel.WithDefaultBlend(),
        ProgressModel.WithWidth(44));

    public Cmd? Init() => _progress.SetPercent(0.75);

    public (IModel Model, Cmd? Command) Update(IMsg msg)
    {
        if (msg is KeyPressMsg kp && kp.Matches("q", "ctrl+c"))
            return (this, Tea.Quit);

        (_, var cmd) = _progress.Update(msg);
        return (this, cmd);
    }

    public View View() => Tea.NewView($"\n  {_progress.View()}\n\n  Press q to quit.\n");
}
```

## API Parity (Go `charm.land/bubbles/v2` → .NET 11)

| Go (`charm.land/bubbles/v2/...`) | C# (`DotCharm.Bubbles.*`) |
|---|---|
| `key` (`Binding`, `Matches`) | `DotCharm.Bubbles.Key` (`KeyBinding`, `KeyMatcher`) |
| `help` (`Model`, `KeyMap`, `Styles`) | `DotCharm.Bubbles.Help` (`HelpModel`, `IKeyMap`, `HelpStyles`) |
| `cursor` (`Model`, `Mode`) | `DotCharm.Bubbles.Cursor` (`CursorModel`, `CursorMode`) |
| `spinner` (`Model`, `Spinner`) | `DotCharm.Bubbles.Spinner` (`SpinnerModel`, `Spinners`) |
| `timer` (`Model`, `TimeoutMsg`) | `DotCharm.Bubbles.Timer` (`TimerModel`, `TimerTimeoutMsg`) |
| `stopwatch` (`Model`) | `DotCharm.Bubbles.Stopwatch` (`StopwatchModel`) |
| `paginator` (`Model`, `Type`) | `DotCharm.Bubbles.Paginator` (`PaginatorModel`, `PaginatorType`) |
| `progress` (`Model`, `WithDefaultBlend`) | `DotCharm.Bubbles.Progress` (`ProgressModel`) |
| `viewport` (`Model`, `GutterFunc`) | `DotCharm.Bubbles.Viewport` (`ViewportModel`, `GutterFunc`) |
| `textinput` (`Model`, `EchoMode`) | `DotCharm.Bubbles.TextInput` (`TextInputModel`, `EchoMode`) |
| `textarea` (`Model`) | `DotCharm.Bubbles.TextArea` (`TextAreaModel`) |
| `table` (`Model`, `Column`, `Row`) | `DotCharm.Bubbles.Table` (`TableModel`, `Column`) |
| `list` (`Model`, `Item`, `DefaultDelegate`) | `DotCharm.Bubbles.List` (`ListModel`, `IItem`, `DefaultDelegate`) |
| `filepicker` (`Model`) | `DotCharm.Bubbles.FilePicker` (`FilePickerModel`) |
| `tree` (`Model`, `Node`) | `DotCharm.Bubbles.Tree` (`TreeModel`, `TreeNode`) |

## Running the Terminal Samples

```bash
dotnet run --project samples/SpinnerSample -c Release
dotnet run --project samples/ProgressSample -c Release
dotnet run --project samples/TextInputSample -c Release
dotnet run --project samples/TableSample -c Release
dotnet run --project samples/BubblesGallery -c Release
```

### Visual Parity (Go Original vs .NET 11 Port)

![Components Parity](docs/images/components-parity.png)

![Bubbles Gallery Showcase](docs/images/gallery-showcase.png)

## Building, Testing & Packing

```bash
dotnet test DotCharm.Bubbles.slnx -c Release
dotnet pack src/DotCharm.Bubbles/DotCharm.Bubbles.csproj -c Release
```
