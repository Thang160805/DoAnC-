using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TTTA.Areas.Admin.Models.Course;
using TTTA.Models;

namespace TTTA.Areas.Admin.Controllers
{
    [Area("Admin")]
    public class CourseController : Controller
    {
        private readonly DataContext _context;

        public CourseController(DataContext dataContext)
        {
            _context = dataContext;
        }

        public async Task<IActionResult> Index(string? search, string? level, int page = 1, int pageSize = 6)
        {
            var role = HttpContext.Session.GetString("AdminRole");
            if (role != "Admin")
            {
                return RedirectToAction("Index", "Login");
            }

            if (page < 1) page = 1;
            if (pageSize <= 0) pageSize = 6;

            var query = _context.Courses
                .AsNoTracking()
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                search = search.Trim();
                query = query.Where(t =>
                    t.CourseName.Contains(search) ||
                    t.CourseCode.Contains(search));
            }

            if (!string.IsNullOrWhiteSpace(level))
            {
                level = level.Trim();
                query = query.Where(t =>
                    t.Level != null && t.Level.Contains(level));
            }

            var totalItems = await query.CountAsync();
            var totalPages = (int)Math.Ceiling(totalItems / (double)pageSize);
            if (totalPages > 0 && page > totalPages)
            {
                page = totalPages;
            }

            var list = await query
                .OrderBy(t => t.Id)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(t => new CourseResponse
                {
                    Id = t.Id,
                    CourseCode = t.CourseCode,
                    CourseName = t.CourseName,
                    Level = t.Level,
                    Duration = t.Duration,
                    Price = t.Price,
                    Status = t.Status
                })
                .ToListAsync();

            var model = new CourseIndexViewModel
            {
                Items = list,
                Search = search,
                Level = level,
                CurrentPage = page,
                PageSize = pageSize,
                TotalItems = totalItems,
                TotalPages = totalPages
            };

            return View(model);
        }

        [HttpGet]
        public IActionResult CreateCourse()
        {
            return View();
        }

        [HttpPost]
        [AutoValidateAntiforgeryToken]
        public async Task<IActionResult> CreateCourse(Courses courses)
        {
            var courseCodeExist = await _context.Courses.AnyAsync(c => c.CourseCode == courses.CourseCode);
            if (courseCodeExist)
            {
                TempData["ToastMessage"] = "Khóa học đã tồn tại";
                TempData["ToastType"] = "error";
                return RedirectToAction(nameof(CreateCourse));
            }

            courses.Status = "OpenRegistration";
            courses.CreatedAt = DateTime.Now;
            courses.UpdatedAt = DateTime.Now;
            _context.Courses.Add(courses);
            await _context.SaveChangesAsync();

            TempData["ToastMessage"] = "Tạo khóa học thành công.";
            TempData["ToastType"] = "success";
            return RedirectToAction("Index");
        }

        public async Task<IActionResult> CourseDetail(long? id)
        {
            if (id == null || id == 0)
            {
                return NotFound();
            }

            var courseDetail = await _context.Courses
                .Select(t => new CourseDetailReponse
                {
                    Id = t.Id,
                    CourseCode = t.CourseCode,
                    CourseName = t.CourseName,
                    Description = t.Description,
                    Level = t.Level,
                    Duration = t.Duration,
                    Price = t.Price,
                    Status = t.Status,
                    UpdatedAt = t.UpdatedAt
                })
                .FirstOrDefaultAsync(t => t.Id == id);

            if (courseDetail == null)
            {
                return NotFound();
            }

            return View(courseDetail);
        }

        [HttpGet]
        public async Task<IActionResult> EditCourse(long? id)
        {
            var role = HttpContext.Session.GetString("AdminRole");
            if (role != "Admin")
            {
                return RedirectToAction("Index", "Login");
            }

            if (id == null || id == 0)
            {
                return NotFound();
            }

            var course = await _context.Courses
                .AsNoTracking()
                .Where(t => t.Id == id)
                .Select(t => new CourseRequest
                {
                    CourseCode = t.CourseCode,
                    CourseName = t.CourseName,
                    Description = t.Description,
                    Level = t.Level,
                    Duration = t.Duration,
                    Price = t.Price,
                    MaxStudents = t.MaxStudents,
                    MinStudents = t.MinStudents
                })
                .FirstOrDefaultAsync();

            if (course == null)
            {
                TempData["ToastMessage"] = "Không tìm thấy khóa học.";
                TempData["ToastType"] = "error";
                return RedirectToAction("Index");
            }

            ViewBag.CourseId = id.Value;
            return View(course);
        }

        [HttpPost]
        [AutoValidateAntiforgeryToken]
        public async Task<IActionResult> EditCourse(long id, CourseRequest courseRequest)
        {
            var courseCodeExist = await _context.Courses.AnyAsync(c => c.CourseCode == courseRequest.CourseCode && c.Id != id);
            if (courseCodeExist)
            {
                TempData["ToastMessage"] = "Khóa học đã tồn tại";
                TempData["ToastType"] = "error";
                ViewBag.CourseId = id;
                return View(courseRequest);
            }

            var course = await _context.Courses.FirstOrDefaultAsync(c => c.Id == id);
            if (course == null)
            {
                TempData["ToastMessage"] = "Không tìm thấy khóa học.";
                TempData["ToastType"] = "error";
                return RedirectToAction("Index");
            }

            try
            {
                course.CourseCode = courseRequest.CourseCode;
                course.CourseName = courseRequest.CourseName;
                course.Description = courseRequest.Description;
                course.Level = courseRequest.Level;
                course.Duration = courseRequest.Duration;
                course.Price = courseRequest.Price;
                course.MaxStudents = courseRequest.MaxStudents;
                course.MinStudents = courseRequest.MinStudents;
                course.Status = "OpenRegistration";
                course.UpdatedAt = DateTime.Now;

                await _context.SaveChangesAsync();

                TempData["ToastMessage"] = "Cập nhật khóa học thành công.";
                TempData["ToastType"] = "success";
                return RedirectToAction("Index");
            }
            catch (Exception ex)
            {
                TempData["ToastMessage"] = "Cập nhật thất bại: " + ex.Message;
                TempData["ToastType"] = "error";
                ViewBag.CourseId = id;
                return View(courseRequest);
            }
        }

        [HttpGet]
        public IActionResult CourseSchedule(long? courseId)
        {
            return RedirectToAction("Index", "Schedule", new { area = "Admin", courseId });
        }

        public async Task<IActionResult> DeleteCourse(long? id)
        {
            if (id == null || id == 0)
            {
                TempData["ToastMessage"] = "Khóa học không hợp lệ.";
                TempData["ToastType"] = "error";
                return RedirectToAction("Index");
            }

            var course = await _context.Courses.FirstOrDefaultAsync(c => c.Id == id);
            if (course == null)
            {
                TempData["ToastMessage"] = "Không tìm thấy khóa học.";
                TempData["ToastType"] = "error";
                return RedirectToAction("Index");
            }

            try
            {
                var classes = await _context.Classes
                    .Where(c => c.CourseId == id)
                    .ToListAsync();

                var classIds = classes.Select(c => c.Id).ToList();

                var enrollments = await _context.Enrollments
                    .Where(e => classIds.Contains(e.ClassId))
                    .ToListAsync();

                var studentCourses = await _context.StudentCourses
                    .Where(sc => sc.CourseId == id)
                    .ToListAsync();

                _context.Enrollments.RemoveRange(enrollments);
                _context.Classes.RemoveRange(classes);
                _context.StudentCourses.RemoveRange(studentCourses);
                _context.Courses.Remove(course);

                await _context.SaveChangesAsync();

                TempData["ToastMessage"] = "Xóa khóa học thành công.";
                TempData["ToastType"] = "success";
            }
            catch (Exception ex)
            {
                TempData["ToastMessage"] = "Xóa thất bại: " + ex.Message;
                TempData["ToastType"] = "error";
            }

            return RedirectToAction("Index");
        }
    }
}
