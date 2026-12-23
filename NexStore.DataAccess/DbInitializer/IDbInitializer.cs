using System.Threading.Tasks;

namespace NexStore.DataAccess.DbInitializer
{
    public interface IDbInitializer
    {
        Task InitializeAsync();
    }
}
