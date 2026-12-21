### SarifFinding

#### Verification Approach

`SarifFinding` is an immutable record whose only behavior is property storage via its internal constructor.
Tests construct instances via the `InternalsVisibleTo` grant and assert property values. No mocking or file I/O
is required; all test data is constructed inline.

#### Test Environment

Standard xUnit v3 test runner with `dotnet test`. No external files, services, or configuration are required; all
test input is constructed inline within each test method.

#### Acceptance Criteria

All `SarifFindingTests` test methods pass, confirming that the internal constructor stores all properties correctly
and that nullable properties correctly accept `null` values. No `SarifFinding` unit requirement may remain without
at least one named test scenario (IEC 62304 §5.5.2).

#### Test Scenarios

**SarifFinding_Constructor_AllPropertiesProvided_StoresAllProperties**: Construct with all properties provided;
assert each property stores the provided value.
This scenario is tested by `SarifFinding_Constructor_AllPropertiesProvided_StoresAllProperties`.

**SarifFinding_Constructor_NullUri_UriPropertyIsNull**: Construct with `null` URI; assert `Uri` property is `null`.
This scenario is tested by `SarifFinding_Constructor_NullUri_UriPropertyIsNull`.

**SarifFinding_Constructor_NullStartLine_StartLinePropertyIsNull**: Construct with `null` start line; assert
`StartLine` property is `null`.
This scenario is tested by `SarifFinding_Constructor_NullStartLine_StartLinePropertyIsNull`.

**SarifFinding_Constructor_RelatedLocationsProvided_StoresRelatedLocations**: Construct with one related location;
assert `RelatedLocations` holds it with its id, file, and line.
This scenario is tested by `SarifFinding_Constructor_RelatedLocationsProvided_StoresRelatedLocations`.

**SarifFinding_Constructor_NoRelatedLocations_RelatedLocationsEmpty**: Construct two findings with identical values and
no related locations; assert `RelatedLocations` is empty and the two findings are equal.
This scenario is tested by `SarifFinding_Constructor_NoRelatedLocations_RelatedLocationsEmpty`.

**SarifFinding_Equality_EmptyRelatedLocationList_EqualsFindingWithoutRelatedLocations**: Construct one finding without
related locations and one with a freshly allocated empty list; assert they are equal, have equal hash codes, and share
the same empty `RelatedLocations` instance.
This scenario is tested by `SarifFinding_Equality_EmptyRelatedLocationList_EqualsFindingWithoutRelatedLocations`.

**SarifFinding_Equality_RelatedLocations_ComparedByValue**: Construct findings whose related locations are equal in
separate lists, differ in one line number, or are absent; assert the equal ones compare equal with equal hash codes and
the others do not.
This scenario is tested by `SarifFinding_Equality_RelatedLocations_ComparedByValue`.
