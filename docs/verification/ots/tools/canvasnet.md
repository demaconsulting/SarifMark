## CanvasNet

### Verification Approach

CanvasNet is verified through its built-in `--validate` self-validation mechanism. The build-docs job runs
`dotnet canvasnet --validate --results artifacts/canvasnet-self-validation.trx`, which exercises the built-in test
suite and records the results for ReqStream. In addition, `lint.ps1` runs `docs/images/render-hero.ps1 -Check`,
which draws `docs/images/hero.svg` with `canvasnet render`, compares the drawing with the committed `hero.png` with
`canvasnet compare` (within a small pixel-difference tolerance), and fails when the committed PNG is missing or
differs. A passing check shows that the renderer and the comparison work on the real banner and that the committed
banner is current.

### Test Environment

Tests require:

- A writable temporary directory for output files.
- No network access.

### Acceptance Criteria

The two self-validation scenarios below must pass with zero failures.

### Test Scenarios

**CanvasNetTool_RenderPng**: Renders an SVG drawing to PNG and confirms the output image.
This scenario is tested by `CanvasNetTool_RenderPng`.

**CanvasNetTool_Compare**: Compares two images and confirms that identical images pass and differing images are
reported with a non-zero exit code.
This scenario is tested by `CanvasNetTool_Compare`.
