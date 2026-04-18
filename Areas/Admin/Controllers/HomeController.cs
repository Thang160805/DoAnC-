using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore.Metadata.Internal;

namespace TTTA.Areas.Admin.Controllers
{
    [Area("Admin")]
    public class HomeController: Controller
    {
        public IActionResult Index()
        {
            var role = HttpContext.Session.GetString("AdminRole");
            if (role != "Admin")
            {
                return RedirectToAction("Index", "Login");
            }
            return View();
        }

        public IActionResult Profile()
        {
            return View();
        }
         
        public IActionResult ChangePassword()
        {
            return View();
        }
    
    }
}