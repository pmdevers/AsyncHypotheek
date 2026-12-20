using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;

namespace AsyncHypotheek.Features.Channels;

/// <summary>Wire format of a streamed event: the (optionally transformed) payload plus event metadata.</summary>
public record ChannelMessage<TPayload>(TPayload Payload, string EventId, string EventType);

public sealed class ChannelRouteBuilder<TEvent, TPayload> : IEndpointConventionBuilder
{
    private readonly IEndpointConventionBuilder _endpoint;
    private readonly ChannelRouteState<TEvent> _state;

    internal ChannelRouteBuilder(IEndpointConventionBuilder endpoint, ChannelRouteState<TEvent> state)
    {
        _endpoint = endpoint;
        _state = state;
    }

    /// <summary>Only events for which the predicate returns true are streamed. Multiple filters must all match.</summary>
    public ChannelRouteBuilder<TEvent, TPayload> WithFilter(Func<HttpContext, TEvent, bool> filter)
    {
        _state.Filters.Add(filter);
        return this;
    }

    public ChannelRouteBuilder<TEvent, TPayload> WithFilter(Func<TEvent, bool> filter)
        => WithFilter((_, e) => filter(e));

    /// <summary>Replaces the streamed payload. Calling it again replaces the earlier transform.</summary>
    public ChannelRouteBuilder<TEvent, TNew> WithTransform<TNew>(Func<HttpContext, TEvent, TNew> transform)
    {
        _state.Transform = (context, e) => transform(context, e);
        return new ChannelRouteBuilder<TEvent, TNew>(_endpoint, _state);
    }

    public ChannelRouteBuilder<TEvent, TNew> WithTransform<TNew>(Func<TEvent, TNew> transform)
        => WithTransform((_, e) => transform(e));

    public void Add(Action<EndpointBuilder> convention) => _endpoint.Add(convention);

    public void Finally(Action<EndpointBuilder> finallyConvention) => _endpoint.Finally(finallyConvention);
}

internal sealed class ChannelRouteState<TEvent>
{
    public List<Func<HttpContext, TEvent, bool>> Filters { get; } = [];

    public Func<HttpContext, TEvent, object?> Transform { get; set; } = (_, e) => e;
}
