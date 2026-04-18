using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;

namespace TTTA.Areas.Teacher.Controllers
{
    [Area("Teacher")]
    public class HomeController:Controller
    {
        public IActionResult Index()
        {
            var role = HttpContext.Session.GetString("TeacherRole");
            if (role != "Teacher")
            {
                return RedirectToAction("Index", "Login");
            }
            return View();
        }

        
    
    }
}