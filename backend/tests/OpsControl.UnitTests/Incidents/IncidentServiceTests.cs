using Microsoft.Extensions.Logging.Abstractions;
using OpsControl.Application.Incidents;
using OpsControl.Domain.Common;
using OpsControl.Domain.Incidents;
using OpsControl.UnitTests.Importing;

namespace OpsControl.UnitTests.Incidents;

public class IncidentServiceTests
{
    private static readonly Actor Ana = new("Ana", UserRole.Analyst);

    private readonly InMemoryIncidents _incidents = new();
    private readonly CountingUnitOfWork _unitOfWork = new();
    private readonly IncidentService _service;

    public IncidentServiceTests() =>
        _service = new IncidentService(_incidents, _unitOfWork, TimeProvider.System, NullLogger<IncidentService>.Instance);

    [Fact]
    public async Task TheHistoryTellsTheWholeStoryInOrder()
    {
        var id = Open();
        await _service.AssignAsync(id, "Ana", new Actor("Luis", UserRole.Supervisor), default);
        await _service.StartReviewAsync(id, "Pido la factura", Ana, default);

        var detail = await _service.ResolveAsync(id, "Factura emitida", Ana, default);

        Assert.Equal(["Abierta", "Asignada a Ana", "En revisión", "Resuelta"], detail.Value.History.Select(e => e.Description));
        Assert.Equal(["Sistema", "Luis", "Ana", "Ana"], detail.Value.History.Select(e => e.ActorName));
        Assert.Equal(3, _unitOfWork.SaveCount);
    }

    [Fact]
    public async Task ARejectedChangeIsNotSaved()
    {
        var id = Open();

        await Assert.ThrowsAsync<DomainException>(() => _service.ResolveAsync(id, "Sin revisar", Ana, default));

        Assert.Equal(0, _unitOfWork.SaveCount);
    }

    [Fact]
    public async Task UnknownIncidentIsNotFound() =>
        Assert.Equal("incidents.not_found", (await _service.ResolveAsync(Guid.NewGuid(), "x", Ana, default)).Error!.Code);

    private Guid Open()
    {
        var incident = Incident.Open("V-1008 · Venta sin factura", "C2", "V-1008", IncidentPriority.Medium, Guid.CreateVersion7(), DateTimeOffset.UtcNow);
        _incidents.AddRange([incident]);
        return incident.Id;
    }
}
