namespace Restaurant.Data.Repository
{
    public interface IParameterRepository : IGenericRepository<Parameter>
    {
        Task<Parameter> GetMaxReservaties();
        Task<Parameter> GetMaxPersonenPerReservatie();
        Task<Parameter> GetMinPersonenPerReservatie();
        Task<Parameter> GetMaxDagenVooruitReserveren();
    }
}
