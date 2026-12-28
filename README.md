# Intuvis

**See it. Understand it.**

## Overview

Intuvis is a personal, experimental, open-source project exploring a data-driven learning engine that transforms structured data into interactive visual learning experiences. It is intended primarily to support its author's own learning process and is publicly available for anyone who finds the approach interesting or useful.

## Origin and Design Philosophy

The original idea is to ask an artificial intelligence to explain a subject, receive a structured JSON document, and load that document into Intuvis.

**AI-assisted content generation is the original motivation behind Intuvis, not an architectural dependency.**

Intuvis is envisioned as a local-first, offline-capable presentation engine. The origin of a document is irrelevant: it may be authored by an AI, a human, an external application, or a script or automated process. If it conforms to the supported presentation schema, Intuvis should be able to interpret and render it. The engine is not intended to require AI provider integrations, API keys, or external AI services.

## Project Vision

The goal is to explore how structured educational content can combine visual explanations, code, and interaction to make complex concepts easier to understand. The presentation engine should remain independent of the tools used to create its content.

## Intended Workflow

1. Choose a subject to explore.
2. Obtain or write a structured JSON presentation document.
3. Load the document into Intuvis.
4. Explore the rendered visual presentation at your own pace.

## Planned Capabilities

- Presentation slides and progressive explanations.
- IDE-like code visualization with syntax highlighting.
- Code annotations and line highlighting.
- Visual explanations of compilation errors and runtime exceptions.
- Diagrams, shapes, arrows, and relationships.
- Interactive conceptual visualizations.
- Animated transitions.

These are proposed capabilities, not implemented features.

## Technology Stack

The proposed stack is:

- C#
- .NET 10
- Avalonia UI
- JSON for structured presentation data

The final architecture, presentation schema, and implementation details have not yet been established.

## Project Status

Intuvis is in the initial conceptual and pre-development stage. No application code or working presentation engine has been implemented. This repository establishes the project's foundation and documents its intent.

Intuvis is not intended to become a commercial product. There are currently no plans for Microsoft Store distribution or a public product launch.

## License

This project is licensed under the [MIT License](LICENSE).
