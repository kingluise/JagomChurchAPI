using JAGOM.Core.Entities;
using JAGOM.Core.Interfaces;
using JAGOM.Infrastructure.Data;
using Microsoft.EntityFrameworkCore.Storage;
using System.Threading.Tasks;

namespace JAGOM.Infrastructure.Repositories
{
    public class UnitOfWork : IUnitOfWork
    {
        private readonly ApplicationDbContext _context;
        private IDbContextTransaction? _transaction;

        public UnitOfWork(ApplicationDbContext context)
        {
            _context = context;
            Users = new Repository<User>(context);
            Branches = new Repository<Branch>(context);
            Members = new Repository<Member>(context);
            Attendances = new Repository<Attendance>(context);
            UsherSubmissions = new Repository<UsherSubmission>(context);
        }

        public IRepository<User> Users { get; private set; }
        public IRepository<Branch> Branches { get; private set; }
        public IRepository<Member> Members { get; private set; }
        public IRepository<Attendance> Attendances { get; private set; }
        public IRepository<UsherSubmission> UsherSubmissions { get; private set; }

        public async Task<int> CompleteAsync()
        {
            return await _context.SaveChangesAsync();
        }

        public async Task BeginTransactionAsync()
        {
            _transaction = await _context.Database.BeginTransactionAsync();
        }

        public async Task CommitTransactionAsync()
        {
            if (_transaction != null)
            {
                await _transaction.CommitAsync();
                await _transaction.DisposeAsync();
                _transaction = null;
            }
        }

        public async Task RollbackTransactionAsync()
        {
            if (_transaction != null)
            {
                await _transaction.RollbackAsync();
                await _transaction.DisposeAsync();
                _transaction = null;
            }
        }

        public void Dispose()
        {
            _transaction?.Dispose();
            _context.Dispose();
        }
    }
}