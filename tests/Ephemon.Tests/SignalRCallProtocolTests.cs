using System.Buffers;
using System.Text;
using Microsoft.AspNetCore.SignalR;
using Microsoft.AspNetCore.SignalR.Protocol;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using Ephemon.Models.Calls.Infrastructure;
using Ephemon.Services.Serializers.Infrastructure;

namespace Ephemon.Tests;

[TestClass]
public sealed class SignalRCallProtocolTests
{
    [TestMethod]
    public void Call_Should_Bind_Existing_Dial_Frame()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSignalR().AddNewtonsoftJsonProtocol(options =>
            options.PayloadSerializerSettings.Converters.Add(JsonConverters.CallRequest));
        using var provider = services.BuildServiceProvider();
        var resolver = provider.GetRequiredService<IHubProtocolResolver>();
        var protocol = resolver.GetProtocol("json", null);
        Assert.IsNotNull(protocol);
        var binder = new Mock<IInvocationBinder>();
        binder.Setup(item => item.GetParameterTypes("call")).Returns([typeof(ICallRequest)]);
        const string frame = """
            {"type":1,"target":"call","arguments":[{"a":"dial","b":{"a":"caller","b":123,"c":"peer","d":"key"},"c":"signature"}]}
            """;
        var input = new ReadOnlySequence<byte>(Encoding.UTF8.GetBytes(frame + "\u001e"));

        Assert.IsTrue(protocol.TryParseMessage(ref input, binder.Object, out var message));
        var invocation = Assert.IsInstanceOfType<InvocationMessage>(message);
        var call = Assert.IsInstanceOfType<ICallRequest>(invocation.Arguments.Single());
        Assert.AreEqual("dial", call.Method);
        Assert.AreEqual("signature", call.Signature);
        var data = Assert.IsInstanceOfType<IEncryptionHolderCallData>(call.GetData());
        Assert.AreEqual("caller", data.PublicKey);
        Assert.AreEqual(123L, data.TimeStamp);
        Assert.AreEqual("peer", data.PeerPublicKey);
        Assert.AreEqual("key", data.PublicEncryptionKey);
        Assert.IsTrue(input.IsEmpty);
    }
}
