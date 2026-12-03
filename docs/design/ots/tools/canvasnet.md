## CanvasNet

CanvasNet (`DemaConsulting.CanvasNet.Tool`) is the tool that draws the diagrams and images of the
documentation.

### Purpose

CanvasNet was chosen because it renders diagrams and images on .NET, both as a Pandoc filter while the
documents are compiled and from the command line, so the documentation needs no separate drawing tools.

### Features Used

- **Pandoc filter** (`canvasnet pandoc-filter`), started by the `docs/filters/canvasnet.lua` shim.
- **SVG rendering** to PNG and **image comparison** (`render-hero.ps1` and its `-Check` mode).
- **Self-validation** (`--validate`).

### Integration Pattern

CanvasNet is invoked as a .NET tool restored from the tool manifest:

1. Every document definition lists `docs/filters/canvasnet.lua`, so Pandoc runs CanvasNet once per
   document in the build-docs job.
2. `docs/images/render-hero.ps1` draws the README hero banner and, with `-Check`, compares it with the
   committed PNG.
3. The build-docs job runs `dotnet canvasnet --validate --results artifacts/canvasnet-self-validation.trx`
   to collect self-validation evidence.

No application-level code in SarifMark references CanvasNet.
