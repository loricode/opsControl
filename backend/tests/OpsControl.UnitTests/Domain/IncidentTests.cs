using OpsControl.Domain.Common;
using OpsControl.Domain.Incidents;

namespace OpsControl.UnitTests.Domain;

public class IncidentTests
{
    private static readonly Actor Ana = new("Ana", UserRole.Analyst);
    private static readonly Actor Luis = new("Luis", UserRole.Supervisor);
    private static readonly DateTimeOffset Monday = new(2026, 12, 7, 8, 2, 0, TimeSpan.FromHours(-5));

    private static Incident NewIncident() => Incident.Open("Fecha inexistente en V-1004", "R2", "V-1004", IncidentPriority.Medium, Guid.CreateVersion7(), Monday);

    [Fact]
    public void NewIncidentIsOpenWithOneEvent()
    {
        var incident = NewIncident();

        Assert.Equal(IncidentStatus.Open, incident.Status);
        Assert.Single(incident.Events);
    }

    [Fact]
    public void StartReviewRecordsWhoWhenAndWhy()
    {
        // HU-05: queda registrado quién, cuándo y el comentario
        var incident = NewIncident();
        var at = Monday.AddHours(2);

        incident.StartReview(Ana, "Pido la fecha a ventas", at);

        var last = incident.Events.Last();
        Assert.Equal(IncidentStatus.InReview, incident.Status);
        Assert.Equal("Ana", last.ActorName);
        Assert.Equal(at, last.OccurredAt);
        Assert.Equal("Pido la fecha a ventas", last.Comment);
    }

    [Fact]
    public void OnlySupervisorCanAssign()
    {
        var incident = NewIncident();

        Assert.Throws<ForbiddenActionException>(() => incident.AssignTo("Ana", Ana, Monday));

        incident.AssignTo("Ana", Luis, Monday);
        Assert.Equal("Ana", incident.AssignedTo);
    }

    [Fact]
    public void AnalystCannotDiscard()
    {
        var incident = NewIncident();
        incident.StartReview(Ana, null, Monday);

        Assert.Throws<ForbiddenActionException>(() => incident.Discard(Ana, "No era un error", Monday));
        Assert.Equal(IncidentStatus.InReview, incident.Status);
    }

    [Fact]
    public void SupervisorCanDiscardDuringReview()
    {
        var incident = NewIncident();
        incident.StartReview(Ana, null, Monday);

        incident.Discard(Luis, "Venta anulada en el ERP", Monday);

        Assert.Equal(IncidentStatus.Discarded, incident.Status);
        Assert.True(incident.IsClosed);
    }

    [Fact]
    public void CannotResolveWithoutReview()
    {
        var incident = NewIncident();

        var error = Assert.Throws<DomainException>(() => incident.Resolve(Ana, "Corregida", Monday));

        Assert.Equal("Una incidencia Abierta no puede pasar a Resuelta.", error.Message);
    }

    [Fact]
    public void ClosedIncidentRejectsAnyChange()
    {
        // HU-05: Resuelta y Descartada son estados finales
        var incident = NewIncident();
        incident.StartReview(Ana, null, Monday);
        incident.Resolve(Ana, "Fecha corregida en el origen", Monday);

        Assert.Throws<DomainException>(() => incident.StartReview(Ana, null, Monday));
        Assert.Throws<DomainException>(() => incident.AssignTo("Ana", Luis, Monday));
    }

    [Fact]
    public void EventsCannotBeModifiedFromOutside()
    {
        var incident = NewIncident();

        Assert.IsNotType<List<IncidentEvent>>(incident.Events);
    }
}
