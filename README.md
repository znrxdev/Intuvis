# Intuvis

**See it. Understand it.**

## Overview

Intuvis is a personal, experimental, open-source data-driven learning engine that turns structured JSON into interactive visual learning experiences. It is developed primarily to support its author's own learning process and made publicly available for anyone who finds the approach useful or interesting.

## Origin and Design Philosophy

The original idea is to ask an artificial intelligence to explain a subject, receive a structured JSON document, and load it into Intuvis.

**AI-assisted content generation is the original motivation behind Intuvis, not an architectural dependency.**

The same versioned contract accepts content from a human, AI, script or external application. The player needs no AI integration, API key, account or external AI service. Its local-first design interprets data, never executes the lesson's code or follows its external references.

## Project Vision

Explore how readable text, code and diagrams can help explain complex concepts through progressive, reversible visual states. Keep the engine independent of the subject and the content creation tools.

## Intended Workflow

1. Choose a subject and write or generate a document using the [authoring guide](docs/AUTHORING-GUIDE.md) and [v1 JSON Schema](schemas/presentation.v1.schema.json).
2. Save the JSON locally and open it using the desktop application or its integrated play command.
3. Choose a slide in the explorer or choose an authored step in the footer timeline. Selecting a different slide opens its first step.
4. Use Previous, Continue, Next slide and Restart to review the lesson. Left and Right also work while focus is on the reading area or player actions. Turn off presentation animations in Settings whenever preferred.
5. Enter immersive mode from the top bar or with F11. Press Escape to restore the workspace without losing your place.

## Implemented capabilities

- Strict, bounded local JSON import from a file or explicit clipboard paste, with actionable validation diagnostics and preservation of the current deck after failed import.
- Text, read-only C# code visualization with syntax highlighting, line numbers, annotations and highlighted ranges, plus directed diagrams.
- Bounded declarative stack/split composition, adaptive reflow and diagram-local coordinates.
- Full-state progressive steps with reversible navigation and exact state restoration.
- Authored compiler-error and runtime-exception examples, not actual compiler/debugger output.
- Renderer-owned slide/reveal/highlight transitions and diagram movement; persistent animation toggle.
- Formal Draft 2020-12 schema, semantic validator, sample lessons and English authoring documentation.
- Obsidian Violet learning workspace with a welcome view, collapsible slide explorer, interactive step timeline, compact settings and immersive mode.

Not implemented or planned as MVP functionality: arbitrary code execution, a lesson editor, advanced animation timelines, integrations with AI providers, external assets, cloud accounts or telemetry.

## Technology Stack

C# 14, .NET 10, Avalonia UI, AvaloniaEdit/TextMate (local C# grammar), and System.Text.Json. Core has no desktop or AI dependency. Optional Python tooling is used only for independent schema conformance tests.

## Build and play on Windows

Use the .NET 10 SDK or a compatible newer SDK and the .NET 10 runtime.

```powershell
dotnet restore Intuvis.slnx
dotnet build Intuvis.slnx -c Release --no-restore
dotnet test Intuvis.slnx -c Release --no-build --no-restore
dotnet run --project src/Intuvis.Desktop/Intuvis.Desktop.csproj -c Release --no-build -- play "$((Resolve-Path ./samples/enumerators.json).Path)"
```

To produce a local framework-dependent Windows x64 application:

```powershell
dotnet publish src/Intuvis.Desktop/Intuvis.Desktop.csproj -c Release -r win-x64 --self-contained false -o ./artifacts/win-x64
```

From the repository root in Windows CMD:

```cmd
artifacts\win-x64\Intuvis.exe play "%CD%\samples\enumerators.json"
```

If Intuvis.exe is already on PATH, use `intuvis play "C:\Lessons\lesson.json"`. The application does not modify PATH. Launch without arguments for Open JSON or Paste JSON. The [sample lessons](samples/README.md) include an unrelated water-cycle example.

## Code map

| Location | Responsibility |
| --- | --- |
| src/Intuvis.Core | PresentationLoader and ContractReader validate and construct immutable models; PresentationSession projects complete states and navigates. |
| src/Intuvis.Desktop | Program parses startup arguments; LocalInput acquires explicit input; PlayerWindow coordinates import and navigation. |
| src/Intuvis.Desktop/Rendering | PresentationView composes native views, CodeView handles source visualization, and DiagramView draws bounded graph geometry. |
| src/Intuvis.Desktop/Motion | FrameTransition owns bounded visual effects and AnimationPreferences stores the user's setting. |
| tests/Intuvis.Core.Tests | Independent unit tests and fixture corpus. |
| tests/schema-parity | Independent Draft 2020-12 conformance tooling (development-only). |
| tests/desktop-acceptance | Isolated headless desktop behavior checks. |
| docs | [Architecture](docs/ARCHITECTURE.md), [contract](docs/PRESENTATION-CONTRACT.md), [authoring guide](docs/AUTHORING-GUIDE.md), [design system](docs/DESIGN-SYSTEM.md) and [Windows visual acceptance](docs/VISUAL-ACCEPTANCE.md). |

## Project Status

This development branch contains the Obsidian Violet redesign of the experimental MVP. See the [visual acceptance report](docs/VISUAL-ACCEPTANCE.md) for verified behavior, Windows captures and remaining checks.

## License

[MIT License](LICENSE).
