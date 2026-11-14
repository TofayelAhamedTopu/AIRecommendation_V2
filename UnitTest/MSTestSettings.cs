using Microsoft.VisualStudio.TestTools.UnitTesting;

/// [REFERENCE]: MSTestSettings
/// [PURPOSE]: Configures global test execution settings, such as parallelization.
[assembly: Parallelize(Scope = ExecutionScope.MethodLevel)]
