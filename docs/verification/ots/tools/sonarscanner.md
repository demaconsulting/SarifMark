## SonarScanner

### Verification Approach

SonarScanner has no self-validation. It is verified by the evidence its CI run produces: the build job publishes
the analysis to SonarCloud, the build-docs job retrieves the result with SonarMark into
`docs/code_quality/generated/sonar-quality.md`, and the FileAssert `code-quality` tests check that report.

### Test Environment

Tests require:

- The `SONAR_TOKEN` secret and network access to SonarCloud (CI only).

### Acceptance Criteria

The FileAssert scenario below must pass with zero failures.

### Test Scenarios

**SonarScanner_AnalysisPublished**: Confirms the SonarCloud report exists and contains the project analysis heading and
its quality-gate status. This scenario is tested by `SonarScanner_AnalysisPublished`.
