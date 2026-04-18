using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;

namespace TTTA.Areas.Admin.Controllers
{
    [Area("Admin")]
    public class AttendanceController:Controller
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
    
    
    }
}