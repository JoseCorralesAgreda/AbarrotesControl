using AbarrotesControl.Core.Entities;

namespace AbarrotesControl.Services.Interfaces;

public interface IEntradaService
{
    Task<List<EntradaMercaderia>> GetAllAsync();
    Task<EntradaMercaderia> GetByIdAsync(int id);
    Task<EntradaMercaderia> InsertAsync(EntradaMercaderia entrada);
}
