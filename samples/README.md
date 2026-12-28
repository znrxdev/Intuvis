# Example presentations

These self-contained JSON lessons use the same versioned presentation contract and renderer. They require no AI service, external assets, or executable lesson code.

## Play a lesson

From the repository root in PowerShell, using the .NET 10 SDK or a compatible newer SDK:

```powershell
dotnet run --project .\src\Intuvis.Desktop\Intuvis.Desktop.csproj -- play "$((Resolve-Path .\samples\enumerators.json).Path)"
dotnet run --project .\src\Intuvis.Desktop\Intuvis.Desktop.csproj -- play "$((Resolve-Path .\samples\water-cycle.json).Path)"
```

Run one command at a time. Quoting the resolved path keeps paths containing spaces intact. If the published Intuvis.exe is on your PATH (or in your current directory), you can instead use Windows CMD from the repository root:

```cmd
intuvis play "%CD%\samples\enumerators.json"
intuvis play "%CD%\samples\water-cycle.json"
```

Alternatively, launch Intuvis without arguments and choose **Open JSON**, or copy the raw JSON and select **Paste JSON**. Use the Slide Explorer, step timeline, or **Continue**, **Next slide**, **Previous** and **Restart** to navigate and replay the lesson. Turn off **Presentation animations** in Settings to inspect the same states without motion. At small window widths, scroll the reading area or diagram as needed.

## What each lesson teaches

- Eight slides and sixteen states introduce sequence traversal, `foreach` and manual traversal. In Walk the collection, the Position marker moves from Before first through each item to After end. Each step pairs that marker with its authored position, outcome of `MoveNext()` and value of `Current`. The authored CS0029 and InvalidOperationException examples illustrate a type error and why modifying a `List<T>` during enumeration invalidates its enumerator. The lesson shows a safer alternative and summarizes the sequence. [Enumerator lesson](enumerators.json)
- [water-cycle.json](water-cycle.json): Two slides and six states model one simplified path through evaporation, condensation, precipitation, and runoff. This non-code lesson uses the same generic text, diagram, emphasis and navigation primitives as the enumerator lesson.

## Author your own

Copy a sample to a new local JSON file, edit its title and a caption, and reimport without rebuilding Intuvis. Use the [Authoring Guide](../docs/AUTHORING-GUIDE.md), [Presentation Contract](../docs/PRESENTATION-CONTRACT.md) and [v1 schema](../schemas/presentation.v1.schema.json) to create supported new slides and steps. The schema checks structural conformance; the Core importer additionally checks semantic constraints. Do not add scripts, execution instructions, external assets or arbitrary file references.

The player neither compiles nor runs lesson code, and replaying a trace does not call .NET runtime methods.

## Learning references

- [C# iteration statements](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/statements/iteration-statements)
- [List<T>.Enumerator.MoveNext](https://learn.microsoft.com/en-us/dotnet/api/system.collections.generic.list-1.enumerator.movenext?view=net-10.0)
- [Compiler error CS0029](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/compiler-messages/cs0029)
- [USGS Water Cycle](https://www.usgs.gov/special-topics/water-science-school/water-cycle)
