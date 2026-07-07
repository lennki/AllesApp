# Plan - Fix Build Errors by Separating Tests

## Steps
1. Exclude `tests/` directory from `AllesApp.csproj` [[step-1]]
2. Add `AllesApp.UnitTests.csproj` to `AllesApp.slnx` [[step-2]]
3. Verify the build for both projects [[step-3]]
4. Run tests to ensure everything is correct [[step-4]]
