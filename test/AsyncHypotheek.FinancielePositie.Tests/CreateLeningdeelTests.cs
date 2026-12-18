using AsyncHypotheek.FinancielePositie.Domain;
using AsyncHypotheek.FinancielePositie.Features.Leningdelen;
using Confluent.Kafka;
using Microsoft.AspNetCore.Http;
using MinimalKafka;
using MinimalKafka.Producing;

namespace AsyncHypotheek.FinancielePositie.Tests;

public class CreateLeningdeelTests
{
    [Test]
    [Arguments(0, 1)]
    [Arguments(12, 0)]
    [Arguments(12, 13)]
    public async Task InvalidPeriodsAreRejectedWithoutCallingDependencies(int looptijd, int rentevast)
    {
        var request = new CreateLeningdeel.Request(FinancieringId.New(), new DateOnly(2026, 1, 1), looptijd, rentevast);
        var result = await CreateLeningdeel.HandleAsync(request, null!, null!, CancellationToken.None);
        await Assert.That(((IStatusCodeHttpResult)result).StatusCode).IsEqualTo(400);
    }

    [Test]
    public async Task MissingFinancieringIsRejectedWithoutProducingAnEvent()
    {
        var clientFactory = new TestClientFactory(new HttpResponseMessage(System.Net.HttpStatusCode.NotFound));
        var request = new CreateLeningdeel.Request(FinancieringId.New(), new DateOnly(2026, 1, 1), 120, 60);
        var result = await CreateLeningdeel.HandleAsync(request, clientFactory, null!, CancellationToken.None);
        await Assert.That(((IStatusCodeHttpResult)result).StatusCode).IsEqualTo(404);
    }

    [Test]
    public async Task ExistingFinancieringProducesEventAndReturnsAccepted()
    {
        var producer = new RecordingProducer();
        var financieringId = FinancieringId.New();
        var request = new CreateLeningdeel.Request(financieringId, new DateOnly(2026, 1, 1), 120, 60);
        var result = await CreateLeningdeel.HandleAsync(request, new TestClientFactory(new HttpResponseMessage(System.Net.HttpStatusCode.OK)), producer, CancellationToken.None);

        await Assert.That(((IStatusCodeHttpResult)result).StatusCode).IsEqualTo(202);
        await Assert.That(producer.Topic).IsEqualTo(LeningdeelProjector.EventsTopic);
        await Assert.That(producer.Event!.Id).IsEqualTo(producer.Key);
        await Assert.That(producer.Event.FinancieringId).IsEqualTo(financieringId);
        await Assert.That(producer.Event.Looptijd).IsEqualTo(120);
        await Assert.That(producer.Event.Rentevasteperiode).IsEqualTo(60);
    }

    [Test]
    public async Task MissingRequiredFieldsAreRejected()
    {
        var request = new CreateLeningdeel.Request(FinancieringId.Empty, default, 120, 60);
        var result = await CreateLeningdeel.HandleAsync(request, null!, null!, CancellationToken.None);
        await Assert.That(((IStatusCodeHttpResult)result).StatusCode).IsEqualTo(400);
    }

    [Test]
    public async Task FinancieringServiceFailureDoesNotProduceEvent()
    {
        var factory = new TestClientFactory(new HttpResponseMessage(System.Net.HttpStatusCode.ServiceUnavailable));
        var request = new CreateLeningdeel.Request(FinancieringId.New(), new DateOnly(2026, 1, 1), 120, 60);
        await Assert.That(async () => await CreateLeningdeel.HandleAsync(request, factory, null!, CancellationToken.None))
            .Throws<HttpRequestException>();
    }

    private sealed class RecordingProducer : IKafkaProducer
    {
        public string? Topic { get; private set; }
        public Guid Key { get; private set; }
        public LeningdeelCreated? Event { get; private set; }

        public Task<DeliveryResult<byte[], byte[]>> ProduceAsync<TKey, TValue>(string topic, TKey key, TValue value,
            KafkaHeaders? headers = null, string? format = null, CancellationToken cancellationToken = default)
        {
            Topic = topic;
            Key = (Guid)(object)key!;
            Event = (LeningdeelCreated)(object)value!;
            return Task.FromResult(new DeliveryResult<byte[], byte[]>());
        }
    }

    private sealed class TestClientFactory(HttpResponseMessage response) : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) => new(new TestHandler(response)) { BaseAddress = new UriBuilder(Uri.UriSchemeHttp, "localhost").Uri };
    }

    private sealed class TestHandler(HttpResponseMessage response) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            => Task.FromResult(response);
    }
}
