## SonarScanner

SonarScanner for .NET (`dotnet-sonarscanner`) is the tool that publishes the static analysis and test
coverage of the build to SonarCloud.

### Purpose

SonarScanner was chosen because it is the SonarSource scanner for MSBuild projects, which SonarCloud
requires to analyze a .NET build.

### Features Used

- **Analysis begin and end** around the build (`begin` and `end`).
- **Coverage import** of the OpenCover reports of the test run.

### Integration Pattern

SonarScanner is invoked as a .NET tool restored from the tool manifest:

1. The build job runs `dotnet dotnet-sonarscanner begin` with the project key, organization, and coverage
   report paths.
2. The job builds and tests the solution with coverage.
3. `dotnet dotnet-sonarscanner end` uploads the analysis to SonarCloud.
4. The build-docs job retrieves the result with SonarMark, and FileAssert checks the generated report.

No application-level code in SarifMark references SonarScanner.
