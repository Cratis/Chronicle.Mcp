// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Chronicle.Mcp.Tools.Design.for_ConfinedCatalogReader.when_validating_a_document;

public class and_it_is_not_admissible : given.a_catalog_document
{
    const string DirectoryEntry = "directory.play";
    (byte[]? Bytes, bool OverBudget) _directoryOutcome;

    void Establish() => Directory.CreateDirectory(Path.Combine(_sandbox.FullName, DirectoryEntry));

    void Because()
    {
        Read(DirectoryEntry, Content.Length, (_, _) => null);
        _directoryOutcome = _outcome;
        Read(Leaf, Content.Length - 1, (_, _) => null);
    }

    [Fact(Skip = LinuxCatalogPlatform.RequiresLinux, SkipType = typeof(LinuxCatalogPlatform), SkipUnless = nameof(LinuxCatalogPlatform.SupportsCatalog))]
    void should_not_reopen_either_document() => _reopens.ShouldEqual(0);

    [Fact(Skip = LinuxCatalogPlatform.RequiresLinux, SkipType = typeof(LinuxCatalogPlatform), SkipUnless = nameof(LinuxCatalogPlatform.SupportsCatalog))]
    void should_refuse_the_directory() => _directoryOutcome.ShouldEqual((null, false));

    [Fact(Skip = LinuxCatalogPlatform.RequiresLinux, SkipType = typeof(LinuxCatalogPlatform), SkipUnless = nameof(LinuxCatalogPlatform.SupportsCatalog))]
    void should_report_the_size_budget_refusal() => _outcome.ShouldEqual((null, true));
}
