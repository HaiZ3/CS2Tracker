using Microsoft.AspNetCore.Mvc;

namespace CS2Tracker_MVC.Controllers
{
    public class ErrorsController : Controller
    {
        [Route("Errors/{statusCode}")]
        public IActionResult HttpStatusCodeHandler(int statusCode)
        {
            Response.StatusCode = statusCode;

            return statusCode switch
            {
                400 => View("BadRequest"),
                404 => View("NotFound"),
                500 => View("InternalServerError"),
                _ => View("Error")
            };
        }
    }
}
