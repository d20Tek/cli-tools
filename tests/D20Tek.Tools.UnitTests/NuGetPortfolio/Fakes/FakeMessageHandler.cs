namespace D20Tek.Tools.UnitTests.NuGetPortfolio.Fakes;

internal class RoutingHttpMessageHandler : HttpMessageHandler
{
    private readonly List<(string UrlFragment, Queue<string> Responses)> _routes = [];

    public List<Uri> Requests { get; } = [];

    // returns each response in order for matching requests, repeating the last one.
    public RoutingHttpMessageHandler On(string urlFragment, params string[] responses) =>
        this.ToIdentity().Iter(h => h._routes.Add((urlFragment, new Queue<string>(responses)))).Get();

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
    {
        var uri = request.RequestUri!;
        Requests.Add(uri);

        var route = _routes.FirstOrDefault(r => uri.ToString().Contains(r.UrlFragment, StringComparison.Ordinal));
        if (route.Responses is null) return Task.FromResult(new HttpResponseMessage(HttpStatusCode.NotFound));

        var json = route.Responses.Count > 1 ? route.Responses.Dequeue() : route.Responses.Peek();
        return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(json, Encoding.UTF8, "application/json")
        });
    }
}
