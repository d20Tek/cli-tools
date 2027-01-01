namespace D20Tek.Tools.UnitTests.NuGetPortfolio.Fakes;

internal class RoutingHttpMessageHandler : HttpMessageHandler
{
    private readonly List<(string UrlFragment, Queue<string> Responses)> _routes = [];
    private readonly List<(string UrlFragment, TimeSpan Delay)> _delays = [];
    private readonly Lock _lock = new();
    private int _slowInFlight;

    public List<Uri> Requests { get; } = [];

    // the most slow requests waiting at the same time, to show requests ran in parallel.
    public int MaxSlowInFlight { get; private set; }

    // returns each response in order for matching requests, repeating the last one.
    public RoutingHttpMessageHandler On(string urlFragment, params string[] responses) =>
        this.ToIdentity().Iter(h => h._routes.Add((urlFragment, new Queue<string>(responses)))).Get();

    // holds matching requests for the delay, or until the request is canceled.
    public RoutingHttpMessageHandler Slow(string urlFragment, TimeSpan delay) =>
        this.ToIdentity().Iter(h => h._delays.Add((urlFragment, delay))).Get();

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
    {
        var uri = request.RequestUri!;
        lock (_lock) Requests.Add(uri);

        var delay = _delays.FirstOrDefault(d => uri.ToString().Contains(d.UrlFragment, StringComparison.Ordinal));
        if (delay.UrlFragment is not null) await WaitAsync(delay.Delay, token);

        var route = _routes.FirstOrDefault(r => uri.ToString().Contains(r.UrlFragment, StringComparison.Ordinal));
        if (route.Responses is null) return new HttpResponseMessage(HttpStatusCode.NotFound);

        string json;
        lock (_lock) json = route.Responses.Count > 1 ? route.Responses.Dequeue() : route.Responses.Peek();
        return new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(json, Encoding.UTF8, "application/json")
        };
    }

    private async Task WaitAsync(TimeSpan delay, CancellationToken token)
    {
        lock (_lock) MaxSlowInFlight = Math.Max(MaxSlowInFlight, ++_slowInFlight);
        try
        {
            await Task.Delay(delay, token);
        }
        finally
        {
            lock (_lock) _slowInFlight--;
        }
    }
}
