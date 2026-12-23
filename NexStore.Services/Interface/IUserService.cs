

using NexStore.Entities.Models;

namespace NexStore.Services.Interfaces
{
    public interface IUserService
    {
        IEnumerable<ApplicationUser> GetAllUsersExcept(string currentUserId);
        bool LockUnlockUser(string userId);
    }
}
