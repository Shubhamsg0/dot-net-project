using Microsoft.AspNetCore.Mvc;

namespace EventProject.Backend.Controllers
{
    [Route("api/misc")]
    [ApiController]
    public class MiscController : ControllerBase
    {
        [HttpGet("services")]
        public IActionResult GetServices()
        {
            return Ok(new List<string> { "Photography", "Catering", "Decoration", "Music/DJ", "Venue", "Makeup", "Florist", "Transport" });
        }

        [HttpGet("locations")]
        public IActionResult GetLocations()
        {
            return Ok(new List<string> { "Mumbai", "Pune", "Delhi", "Bangalore", "Hyderabad" });
        }
    }
}
