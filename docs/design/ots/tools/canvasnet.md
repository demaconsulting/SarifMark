## CanvasNet

CanvasNet (`DemaConsulting.CanvasNet.Tool`) is the tool that draws the README banner of the
repository at authoring time.

### Purpose

CanvasNet was chosen because it renders the SVG source of the README banner
(`docs/images/hero.svg`) to the PNG image that the README shows (`docs/images/hero.png`) on .NET, and
compares a fresh drawing with the committed PNG, so the repository needs no separate drawing tools. The
documents of the repository are compiled by PrintMark, which draws their diagrams itself, so CanvasNet is
not a part of the document pipeline.

### Features Used

- **SVG rendering** to PNG (`canvasnet render`), used by `docs/images/render-hero.ps1`.
- **Image comparison** against difference thresholds (`canvasnet compare`), used by
  `docs/images/render-hero.ps1 -Check`.
- **Self-validation** (`--validate`).

### Integration Pattern

CanvasNet is invoked as a .NET tool restored from the tool manifest:

1. `docs/images/render-hero.ps1` draws the README banner with `dotnet canvasnet render` and, with
   `-Check`, compares a fresh drawing with the committed PNG with `dotnet canvasnet compare`.
2. `lint.ps1` runs the check, which fails when the committed `hero.png` is missing or differs from a
   fresh drawing of `hero.svg`.
3. `fix.ps1` runs the check and, when it fails, redraws `hero.png` from `hero.svg`. Running the check
   first keeps a drawing that differs only within the tolerance (for example on another operating
   system) from rewriting the committed PNG.
4. The build-docs job runs `dotnet canvasnet --validate --results artifacts/canvasnet-self-validation.trx`
   to collect self-validation evidence.

No application-level code in SarifMark references CanvasNet.
