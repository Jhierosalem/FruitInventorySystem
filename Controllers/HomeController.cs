using Microsoft.AspNetCore.Mvc;

namespace FruitAPI.Controllers;

public class HomeController : Controller
{
    public IActionResult Index()
    {
        return View();
    }
}