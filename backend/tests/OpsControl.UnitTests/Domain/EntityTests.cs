using OpsControl.Domain.Common;

namespace OpsControl.UnitTests.Domain;

public class EntityTests
{
    private sealed class SampleEntity : Entity;

    [Fact]
    public void NewEntityGetsVersion7Guid()
    {
        var entity = new SampleEntity();

        Assert.NotEqual(Guid.Empty, entity.Id);
        Assert.Equal(7, entity.Id.Version);
    }

    [Fact]
    public void IdsCreatedLaterSortAfterEarlierOnes()
    {
        // Guid v7 empieza por la marca de tiempo: los índices de la base de datos se llenan en orden
        var first = new SampleEntity();
        Thread.Sleep(2);
        var second = new SampleEntity();

        Assert.True(string.CompareOrdinal(first.Id.ToString(), second.Id.ToString()) < 0);
    }
}
