using System.Threading.Tasks;
using NexStore.Entities.Models;

namespace NexStore.Services.Interfaces
{
    public interface ITokenService
    {
        string CreateToken(ApplicationUser user, IList<string> roles);
    }
}
