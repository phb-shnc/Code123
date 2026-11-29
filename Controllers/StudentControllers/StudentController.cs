
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Code123.Areas.Student.Controllers
{
    [Area("Student")]
    [Authorize(Roles = "Student,Admin")]
    public class StudentController : Controller
    {
        public IActionResult Index()
        {
            return View("~/Views/Student/Dashboard/Index.cshtml");
        }
    }
}
