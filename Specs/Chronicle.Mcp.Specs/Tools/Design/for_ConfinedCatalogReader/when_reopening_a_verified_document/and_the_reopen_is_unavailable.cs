// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Chronicle.Mcp.Tools.Design.for_ConfinedCatalogReader.when_reopening_a_verified_document;

public class and_the_reopen_is_unavailable : given.a_catalog_document
{
    void Because() => Read(Leaf, Content.Length, (_, _) => null);

    [Fact(Skip = LinuxCatalogPlatform.RequiresLinux, SkipType = typeof(LinuxCatalogPlatform), SkipUnless = nameof(LinuxCatalogPlatform.SupportsCatalog))]
    void should_attempt_to_reopen_the_verified_inode() => _reopens.ShouldEqual(1);

    [Fact(Skip = LinuxCatalogPlatform.RequiresLinux, SkipType = typeof(LinuxCatalogPlatform), SkipUnless = nameof(LinuxCatalogPlatform.SupportsCatalog))]
    void should_refuse_the_read_without_falling_back_to_the_name() => _outcome.ShouldEqual((null, false));
}
