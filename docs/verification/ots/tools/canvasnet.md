## CanvasNet

### Verification Approach

CanvasNet is verified through its built-in `--validate` self-validation mechanism. The build-docs job runs
`dotnet canvasnet --validate --results artifacts/canvasnet-self-validation.trx`, and every document it then compiles
runs the CanvasNet Pandoc filter.

### Test Environment

Tests require:

- A writable temporary directory for output files.
- No network access.

### Acceptance Criteria

The four self-validation scenarios below must pass with zero failures.

### Test Scenarios

**CanvasNetTool_PandocFilter**: Runs the Pandoc filter protocol on a document and confirms the diagrams are drawn.
This scenario is tested by `CanvasNetTool_PandocFilter`.

**CanvasNetTool_RenderSvg**: Renders an SVG image and confirms the output image.
This scenario is tested by `CanvasNetTool_RenderSvg`.

**CanvasNetTool_RenderPng**: Renders an image to PNG and confirms the output image.
This scenario is tested by `CanvasNetTool_RenderPng`.

**CanvasNetTool_Compare**: Compares two images and confirms the reported difference.
This scenario is tested by `CanvasNetTool_Compare`.
