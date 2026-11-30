// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Chronicle.Mcp.Connection;
using Cratis.Chronicle.Mcp.Tools.Design.Conformance;
using Microsoft.Win32.SafeHandles;

namespace Cratis.Chronicle.Mcp.Tools.Design.for_ConfinedCatalogReader.given;

public abstract class a_catalog_document : Specification
{
    protected const string Leaf = "model.play";
    protected const string Content = "original";
    protected DirectoryInfo _sandbox;
    protected string _documentPath;
    protected (byte[]? Bytes, bool OverBudget) _outcome;
    protected int _reopens;

    void Establish()
    {
        _sandbox = Directory.CreateTempSubdirectory("mcp-catalog-");
        _documentPath = Path.Combine(_sandbox.FullName, Leaf);
        File.WriteAllText(_documentPath, Content);
    }

    void Destroy() => _sandbox.Delete(recursive: true);

    internal void Read(string entry, int budget, Func<SafeFileHandle, FileIdentity, SafeFileHandle?> reopen)
    {
        var flags = LinuxCatalogInterop.GetFlags()!.Value;
        using var anchor = LinuxCatalogInterop.OpenAnchor(flags);
        var root = LinuxCatalogInterop.OpenRoot(flags, anchor!, _sandbox.FullName[1..]);
        root.ShouldNotBeNull();
        using var reader = new ConfinedCatalogReader(flags, root!, (document, identity) =>
        {
            _reopens++;
            return reopen(document, identity);
        });
        _outcome = reader.Read(entry, budget, TestContext.Current.CancellationToken);
    }
}
