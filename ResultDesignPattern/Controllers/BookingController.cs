using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using ResultDesignPattern.Services;

namespace ResultDesignPattern.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class BookingController : ControllerBase
    {
        private readonly BookingService _bookingService;
        public BookingController(BookingService bookingService)
        {
            _bookingService = bookingService;
        }
        [HttpPost("NewBook")]
        public async Task<IActionResult> NewBook(Guid userId, int BookshowId)
        {
            var result = await _bookingService.BookTicket(userId, BookshowId);
            return new JsonResult(result);
        }
    }
}
