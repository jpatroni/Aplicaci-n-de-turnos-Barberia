using Xunit;

namespace Barberia.Api.Tests;

// Evita competir por la creación/eliminación de bases en SQL Express de desarrollo.
[CollectionDefinition("SqlLocal", DisableParallelization = true)]
public sealed class SqlLocalCollection { }
