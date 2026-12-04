using EquipmentRegister.Application.Repositories;

namespace EquipmentRegister.Api;

/// <summary>
/// Reads both data files once while the app starts. A wrong data folder or a broken file then stops
/// the app with the file named in the log, instead of serving an empty or failing register.
/// </summary>
public sealed class StartupDataCheck(
    IEquipmentRepository equipmentRepository,
    ICategoryRepository categoryRepository) : IHostedService
{
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        await categoryRepository.ListCategoriesAsync(cancellationToken);
        await equipmentRepository.ListEquipmentPageAsync(
            new EquipmentListQuery { IncludeCancelled = true },
            pageSize: 1,
            cancellationToken);
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
