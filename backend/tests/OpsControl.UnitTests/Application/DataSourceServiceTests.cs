using Microsoft.Extensions.Logging.Abstractions;
using OpsControl.Application.Common;
using OpsControl.Application.Sources;
using OpsControl.UnitTests.Validation;
using OpsControl.Domain.Sources;

namespace OpsControl.UnitTests.Application;

public class DataSourceServiceTests
{
    private readonly FakeDataSourceRepository _repository = new();
    private readonly FakeUnitOfWork _unitOfWork = new();
    private readonly DataSourceService _service;

    public DataSourceServiceTests() =>
        _service = new DataSourceService(_repository, Rules.Engine(), _unitOfWork, NullLogger<DataSourceService>.Instance);

    [Fact]
    public async Task CreateSavesTheSourceWithNormalizedCode()
    {
        var result = await _service.CreateAsync(new CreateDataSourceCommand("ventas", "ERP de ventas", SourceKind.Sales), default);

        Assert.True(result.IsSuccess);
        Assert.Equal("VENTAS", result.Value.Code);
        Assert.Equal(1, _unitOfWork.SaveCount);
    }

    [Fact]
    public async Task ANewSourceStartsWithTheFiveRulesEnabled()
    {
        await _service.CreateAsync(new CreateDataSourceCommand("ventas", "ERP de ventas", SourceKind.Sales), default);

        var source = Assert.Single(await _repository.ListAsync(default));
        Assert.Equal(["R1", "R2", "R3", "R4", "R5"], source.Rules.Select(r => r.Code));
        Assert.All(source.Rules, rule => Assert.True(rule.IsEnabled));
    }

    [Fact]
    public async Task CreateWithTakenCodeIsAConflictAndSavesNothing()
    {
        _repository.Add(DataSource.Create("VENTAS", "ERP de ventas", SourceKind.Sales));

        // "ventas" en minúsculas también choca: se compara el código ya normalizado
        var result = await _service.CreateAsync(new CreateDataSourceCommand("ventas", "Otro ERP", SourceKind.Sales), default);

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorType.Conflict, result.Error!.Type);
        Assert.Equal("sources.code_taken", result.Error.Code);
        Assert.Equal(0, _unitOfWork.SaveCount);
    }

    [Fact]
    public async Task DuplicateRejectedByTheDatabaseIsAlsoAConflict()
    {
        // Simula la carrera: la comprobación dijo "no existe", pero otra petición guardó antes que nosotros
        _unitOfWork.ThrowDuplicateOnSave = true;

        var result = await _service.CreateAsync(new CreateDataSourceCommand("ventas", "ERP de ventas", SourceKind.Sales), default);

        Assert.Equal("sources.code_taken", result.Error!.Code);
    }

    [Fact]
    public async Task GetUnknownIdIsNotFound()
    {
        var result = await _service.GetAsync(Guid.CreateVersion7(), default);

        Assert.Equal(ErrorType.NotFound, result.Error!.Type);
    }

    [Fact]
    public async Task UpdateRenamesAndDeactivates()
    {
        var source = DataSource.Create("VENTAS", "ERP de ventas", SourceKind.Sales);
        _repository.Add(source);

        var result = await _service.UpdateAsync(source.Id, new UpdateDataSourceCommand("ERP comercial", IsActive: false), default);

        Assert.Equal("ERP comercial", result.Value.Name);
        Assert.False(result.Value.IsActive);
        Assert.Equal(1, _unitOfWork.SaveCount);
    }

    [Fact]
    public async Task UpdateUnknownIdIsNotFoundAndSavesNothing()
    {
        var result = await _service.UpdateAsync(Guid.CreateVersion7(), new UpdateDataSourceCommand("Nombre", true), default);

        Assert.Equal(ErrorType.NotFound, result.Error!.Type);
        Assert.Equal(0, _unitOfWork.SaveCount);
    }

    [Fact]
    public async Task ListIsOrderedByCodeAsTheRepositoryReturnsIt()
    {
        _repository.Add(DataSource.Create("FACTURAS", "Facturación", SourceKind.Billing));
        _repository.Add(DataSource.Create("VENTAS", "ERP de ventas", SourceKind.Sales));

        var list = await _service.ListAsync(default);

        Assert.Equal(["FACTURAS", "VENTAS"], list.Select(s => s.Code));
    }

    // Dobles de prueba: el caso de uso solo conoce los contratos, así que no hace falta base de datos
    private sealed class FakeDataSourceRepository : IDataSourceRepository
    {
        private readonly List<DataSource> _items = [];

        public Task<IReadOnlyList<DataSource>> ListAsync(CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<DataSource>>([.. _items.OrderBy(s => s.Code, StringComparer.Ordinal)]);

        public Task<DataSource?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
            Task.FromResult(_items.Find(s => s.Id == id));

        public Task<bool> CodeExistsAsync(string code, CancellationToken cancellationToken) =>
            Task.FromResult(_items.Exists(s => s.Code == code));

        public void Add(DataSource source) => _items.Add(source);
    }

    private sealed class FakeUnitOfWork : IUnitOfWork
    {
        public int SaveCount { get; private set; }

        public bool ThrowDuplicateOnSave { get; set; }

        public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            if (ThrowDuplicateOnSave)
                throw new DuplicateKeyException("Valor repetido en ix_data_sources_code.");

            SaveCount++;
            return Task.FromResult(1);
        }
    }
}
