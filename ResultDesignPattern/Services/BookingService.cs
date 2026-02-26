using ResultDesignPattern.Models;
using ResultDesignPattern.Repositories;
using ResultDesignPattern.Repositories.IRepositories;
using ResultDesignPattern.utils;
using System;

namespace ResultDesignPattern.Services
{
    public class BookingService
    {
        private readonly IUnitOfWork _unitOfWork;
        public BookingService(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }
        public async Task<Result> BookTicket(Guid UserId, int? showtimeid)
        {
            if (UserId == Guid.Empty)
                return Result.Failure(Error.ValidationError("UserId cannot be empty"));
            if (showtimeid is null)
                return Result.Failure(Error.ValidationError("Booking must have a value."));

            var userResult = await _unitOfWork._UserRepo.GetByIdAsync<User>(predicate: a => a.UserID == UserId);
            if (userResult.IsFailure)
                return Result.Failure(Error.NotFoundError("User not found."));

            var showtimeResult = await _unitOfWork._ShowTimesRepo.GetByIdAsync<ShowTime>(predicate: a => a.ShowTimeID == showtimeid);
            if (showtimeResult.IsFailure)
                return Result.Failure(Error.NotFoundError("Show not found."));

            if (showtimeResult.Value.ShowDate <= DateTime.UtcNow)
                return Result.Failure(Error.ValidationError("Show has ended."));
            if (showtimeResult.Value.AvailableSeats == 0)
                return Result.Failure(Error.ValidationError("No available seats."));
            if (userResult.Value.Balance < showtimeResult.Value.TicketPrice)
                return Result.Failure(Error.ValidationError("Your balance is less than the ticket price."));

            var existingBooking = await _unitOfWork._BookingRepo.GetByIdAsync<Booking>(predicate: a => a.UserID == UserId && a.ShowtimeID == showtimeid);
            if (existingBooking.IsSuccess)
                return Result.Failure(Error.FailureError("You have already booked this show."));

            var newBooking = new Booking
            {
                UserID = UserId,
                ShowtimeID = showtimeid,
                BookingDate = DateTime.UtcNow
            };

            var insertResult = await _unitOfWork._BookingRepo.InsertAsync(newBooking);
            if (insertResult.IsFailure)
                return Result.Failure(insertResult.Errors.First());

            var saved = await _unitOfWork.SaveAsync();
            if (saved.IsSuccess)
            {
                var inserted = new Booking
                {
                    UserID = insertResult.Value.UserID,
                    ShowtimeID = insertResult.Value.ShowtimeID,
                    BookingDate = insertResult.Value.BookingDate
                };
                return Result<Booking>.Ok(inserted);
            }

            return Result.Failure(Error.UnExpectedError("Unexpected error occurred while booking."));
        }
    }
}
