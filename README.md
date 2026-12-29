# Intuvis

**See it. Understand it.**

## Overview

Intuvis is a personal, open-source learning engine that turns structured JSON into interactive visual lessons in the Obsidian Violet workspace. The first functional prototype is v0.1.0 on `main`. This branch contains the experimental **0.2.0-cognitive.3** build. Presentation documents continue to use **`schemaVersion: 1`**.

The Cognitive Learning Experience experiment adds optional Guided Focus, Refocus (Ctrl+R), reading profiles, content-aware layouts, Ivory Violet and independent ambient and semantic motion. See the [theme and motion refinement](docs/IVORY-VIOLET-AND-MOTION.md). The experiment uses its own preferences under `%LOCALAPPDATA%\Intuvis.Cognitive`. Its learning outcomes remain a subject for personal evaluation. See the [research](docs/research/COGNITIVE-LEARNING-RESEARCH.md), [design](docs/COGNITIVE-EXPERIENCE-DESIGN.md), [adaptive layouts](docs/ADAPTIVE-LAYOUTS.md) and [evaluation protocol](docs/PERSONAL-EVALUATION-PROTOCOL.md).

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
- Renderer-owned slide/reveal/highlight transitions and diagram movement, with independent persistent semantic, diagram ambience and workspace ambience preferences.
- Formal Draft 2020-12 schema, semantic validator, sample lessons and English authoring documentation.
- Obsidian Violet learning workspace with a welcome view, collapsible slide explorer, interactive step timeline, compact settings and immersive mode.

## Technology Stack

C# 14, .NET 10, Avalonia UI, AvaloniaEdit/TextMate (local C# grammar), and System.Text.Json. Core has no desktop or AI dependency. Optional Python tooling is used only for independent schema conformance tests.

## Install the stable version on Windows

Run the per-user installer from the stable `main` checkout with PowerShell 7 on Windows x64. It uses the .NET 10 SDK or a compatible newer SDK. The published application requires the .NET 10 x64 Runtime. For this experimental branch, use the separate publication command in Build and verify and launch that executable by its full path to keep the stable CLI installation available.

```powershell
.\scripts\Install-Intuvis.ps1
```

The installer publishes to `%LOCALAPPDATA%\Programs\Intuvis` and adds that folder once to the current user's PATH. It uses the same location for updates. Close Intuvis before reinstalling. The installer retains the previous installation in a sibling `Intuvis.backup-<id>` folder.

Open a fresh CMD or PowerShell from Windows after installation. An already running terminal or a new tab in an existing terminal host may still have its original environment. Restart that host if it still reports that the command is missing.

## CLI usage

In CMD, use `where` to see the resolved executable.

```cmd
where intuvis
intuvis
intuvis play "C:\Lessons\lesson.json"
intuvis play ".\lesson with spaces.json"
```

In PowerShell, use `Get-Command` to see the resolved executable.

```powershell
Get-Command intuvis
intuvis
intuvis play "C:\Lessons\lesson.json"
```

With no arguments, Intuvis opens the welcome screen. `play` opens a local JSON file and resolves relative paths from the calling shell's working directory. Use quotes around paths with spaces. The [sample lessons](samples/README.md) include an enumerator trace and an unrelated water-cycle example.

## Build and verify

```powershell
dotnet restore Intuvis.slnx
dotnet build Intuvis.slnx -c Release --no-restore
dotnet test Intuvis.slnx -c Release --no-build --no-restore
dotnet run --project tests/desktop-acceptance/DesktopAcceptance.csproj -c Release
dotnet run --project src/Intuvis.Desktop/Intuvis.Desktop.csproj -c Release --no-build -- play "$((Resolve-Path ./samples/enumerators.json).Path)"
```

To produce a local framework-dependent Windows x64 application:

```powershell
dotnet publish src/Intuvis.Desktop/Intuvis.Desktop.csproj -c Release -r win-x64 --self-contained false -o ./artifacts/cognitive-learning-experience/win-x64
```

From the repository root in Windows CMD:

```cmd
artifacts\cognitive-learning-experience\win-x64\Intuvis.exe play "%CD%\samples\enumerators.json"
```

Independent JSON Schema checks use Python. Follow the setup and run instructions for the [schema parity suite](tests/schema-parity/README.md).

## Author presentations

Start with a sample or create a JSON document with `schemaVersion: 1`. Define slides, content and complete step states in authored order. Use the formal schema for structural checks and open the lesson in Intuvis for semantic validation and visual review. [Authoring guide](docs/AUTHORING-GUIDE.md) · [Formal JSON Schema](schemas/presentation.v1.schema.json) · [Presentation contract](docs/PRESENTATION-CONTRACT.md)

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

## Known limitations

- The command opens the Windows desktop player. Argument and import errors appear in the window.
- Lessons are authored in an external editor. The interpreter displays declarative examples and authored state. Code execution, runtime inspection and external assets are outside the v1 contract.
- Dense diagrams can have crossing connectors or overlapping labels. Physical 280 Hz frame pacing, cross-monitor DPI transitions and screen-reader narration remain unverified. [Windows visual acceptance](docs/VISUAL-ACCEPTANCE.md)

## License

[MIT License](LICENSE).
