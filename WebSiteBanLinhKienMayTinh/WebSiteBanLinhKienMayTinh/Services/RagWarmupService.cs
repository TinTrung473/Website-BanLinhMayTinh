namespace WebSiteBanLinhKienMayTinh.Services;

public class RagWarmupService : IHostedService
{
    private readonly IServiceProvider _services;

    public RagWarmupService(IServiceProvider services) => _services = services;

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        using var scope = _services.CreateScope();
        var knowledge = scope.ServiceProvider.GetRequiredService<IProductKnowledgeService>();
        await knowledge.RefreshAsync();
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}