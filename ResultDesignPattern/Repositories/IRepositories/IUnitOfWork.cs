using ResultDesignPattern.Models;
using ResultDesignPattern.utils;

namespace ResultDesignPattern.Repositories.IRepositories
{
    public interface IUnitOfWork /*: IDisposable*/
    {
        IGenaricRepo<User> _UserRepo { get; }
        IGenaricRepo<Booking> _BookingRepo { get; }
        IGenaricRepo<ShowTime> _ShowTimesRepo { get; }
        public Task<Result> SaveAsync();
    }
}
