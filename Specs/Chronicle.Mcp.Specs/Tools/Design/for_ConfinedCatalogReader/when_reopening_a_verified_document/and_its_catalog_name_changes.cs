// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Text;
using Cratis.Chronicle.Mcp.Tools.Design.Conformance;

namespace Cratis.Chronicle.Mcp.Tools.Design.for_ConfinedCatalogReader.when_reopening_a_verified_document;

public class and_its_catalog_name_changes : given.a_catalog_document
{
    void Because() => Read(Leaf, Content.Length, (document, identity) =>
    {
        File.Move(_documentPath, Path.Combine(_sandbox.FullName, "saved.play"));
        File.WriteAllText(_documentPath, "modified");
        return LinuxCatalogInterop.ReopenDocument(document, identity);
    });

    [Fact(Skip = LinuxCatalogPlatform.RequiresLinux, SkipType = typeof(LinuxCatalogPlatform), SkipUnless = nameof(LinuxCatalogPlatform.SupportsCatalog))]
    void should_read_the_original_inode() => _outcome.Bytes.ShouldEqual(Encoding.UTF8.GetBytes(Content));
}
