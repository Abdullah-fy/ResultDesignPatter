using Microsoft.EntityFrameworkCore;
using ResultDesignPattern.Models;
using ResultDesignPattern.Repositories.IRepositories;
using ResultDesignPattern.utils;

namespace ResultDesignPattern.Repositories
{
    public class UnitOfWork : IUnitOfWork/*, IDisposable*/
    {
        private readonly DBContext _db;
        private readonly ILoggerFactory _loggerFactory;
        private IGenaricRepo<User>? _users;
        private IGenaricRepo<Booking>? _bookings;
        private IGenaricRepo<ShowTime>? _showTimes;
        private ILogger<UnitOfWork> _logger;
        public UnitOfWork(DBContext db, ILoggerFactory loggerFactory, ILogger<UnitOfWork> logger)
        {

            _db = db;
            _loggerFactory = loggerFactory;
            _logger = logger;
        }

        public IGenaricRepo<User> _UserRepo => _users ??= new GenaricRepo<User>(_db, _loggerFactory.CreateLogger<GenaricRepo<DbSet<User>>>());
        public IGenaricRepo<Booking> _BookingRepo => _bookings ??= new GenaricRepo<Booking>(_db, _loggerFactory.CreateLogger<GenaricRepo<DbSet<Booking>>>());
        public IGenaricRepo<ShowTime> _ShowTimesRepo => _showTimes ??= new GenaricRepo<ShowTime>(_db, _loggerFactory.CreateLogger<GenaricRepo<DbSet<ShowTime>>>());

        //public void Dispose()
        //{
        //    _db?.Dispose();
        //}

        public async Task<Result> SaveAsync()
        {
            try
            {
                var rowsAffected = await _db.SaveChangesAsync();
                if (rowsAffected > 0)
                    return Result.Ok();

                return Result.Failure(Error.FailureError("No changes were saved."));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error while saving to database");
                return Result.Failure(Error.UnExpectedError("An error occurred while saving."));
            }
        }
    }
}
