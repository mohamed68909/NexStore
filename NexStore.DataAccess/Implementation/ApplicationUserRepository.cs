

using NexStore.DataAccess.Data;
using NexStore.Entities.Models;
using NexStore.Entities.Repositories;

namespace NexStore.DataAccess.Implementation
{
    public class ApplicationUserRepository : GenericRepository<ApplicationUser>, IApplicationUserRepository
    {
        private readonly ApplicationDbContext _context;
        public ApplicationUserRepository(ApplicationDbContext context) : base(context)
        {
            _context = context;
        }


    }
}
