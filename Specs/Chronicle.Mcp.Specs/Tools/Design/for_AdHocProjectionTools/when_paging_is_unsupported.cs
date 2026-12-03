// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Chronicle.Mcp.Tools.Design;
using NSubstitute;

namespace Cratis.Chronicle.Mcp.Specs.Tools.Design.for_AdHocProjectionTools;

public class when_paging_is_unsupported : given.a_sequence
{
    Exception _error;

    void Establish() => _pages = _ => throw new Grpc.Core.RpcException(new(Grpc.Core.StatusCode.Unimplemented, "Synthetic unsupported"));

    async Task Because() => _error = await Catch.Exception(() => AdHocProjectionTools.RunAdHocProjection(_services, _configuration, "Hired"));

    [Fact] void should_decline() => Assert.IsType<InvalidOperationException>(_error);
    [Fact] void should_not_fall_back_to_an_unbounded_read() => Assert.DoesNotContain(_sequences.ReceivedCalls(), call => call.GetMethodInfo().Name == "FromSequenceNumber");
}
