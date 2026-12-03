package SarifMark_Validation {
    private import SoftwareItemMetadata::*;

    part def Validation {
        doc /* Self-validation test runner. */

        metadata info : SoftwareInfo {
            sourceFiles = ("src/DemaConsulting.SarifMark/SelfTest/Validation.cs");
            testFiles = ("test/DemaConsulting.SarifMark.Tests/SelfTest/ValidationTests.cs");
            designFiles = ("docs/design/sarifmark/self-test/validation.md");
            verificationFiles = ("docs/verification/sarifmark/self-test/validation.md");
            requirementFiles = ("docs/reqstream/sarifmark/self-test/validation.yaml");
        }
    }

    // Writes the self-validation results as TRX or JUnit files with TestResults
    dependency Validation to OtsDependencies::TestResultsPackage;
}
