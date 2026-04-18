using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TTTA.Areas.Admin.Models.Course;
using TTTA.Models;

namespace TTTA.Areas.Admin.Controllers
{
    [Area("Admin")]
    public class ScheduleController : Controller
    {
        private readonly DataContext _context;

        public ScheduleController(DataContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> Index(long? courseId)
        {
            var role = HttpContext.Session.GetString("AdminRole");
            if (role != "Admin")
            {
                return RedirectToAction("Index", "Login");
            }

            var courseOptions = await _context.Courses
                .AsNoTracking()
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
                .OrderBy(t => t.CourseName)
                .ToListAsync();

            var selectedCourseId = courseId ?? courseOptions.FirstOrDefault()?.Id;

            var scheduleItems = new List<CourseSchedules>();
            if (selectedCourseId.HasValue)
            {
                scheduleItems = await _context.CourseSchedules
                    .AsNoTracking()
                    .Where(t => t.CourseId == selectedCourseId.Value)
                    .ToListAsync();

                scheduleItems = scheduleItems
                    .OrderBy(t => GetDayOrder(t.DayOfWeek))
                    .ThenBy(t => t.StartTime)
                    .ToList();
            }

            ViewBag.CourseOptions = courseOptions;
            ViewBag.SelectedCourseId = selectedCourseId;
            ViewBag.ScheduleItems = scheduleItems;

            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SaveCourseSchedule(long? scheduleId, CourseScheduleRequest request)
        {
            var role = HttpContext.Session.GetString("AdminRole");
            if (role != "Admin")
            {
                return RedirectToAction("Index", "Login");
            }

            if (request.CourseId <= 0)
            {
                TempData["ToastMessage"] = "Vui lòng chọn khóa học để lưu lịch học.";
                TempData["ToastType"] = "error";
                return RedirectToAction(nameof(Index));
            }

            var courseExists = await _context.Courses
                .AsNoTracking()
                .AnyAsync(t => t.Id == request.CourseId);

            if (!courseExists)
            {
                TempData["ToastMessage"] = "Không tìm thấy khóa học để lưu lịch học.";
                TempData["ToastType"] = "error";
                return RedirectToAction(nameof(Index));
            }

            if (request.StartTime >= request.EndTime)
            {
                TempData["ToastMessage"] = "Giờ kết thúc phải lớn hơn giờ bắt đầu.";
                TempData["ToastType"] = "error";
                return RedirectToAction(nameof(Index), new { courseId = request.CourseId });
            }

            if (scheduleId.HasValue)
            {
                var schedule = await _context.CourseSchedules
                    .FirstOrDefaultAsync(t => t.Id == scheduleId.Value && t.CourseId == request.CourseId);

                if (schedule == null)
                {
                    TempData["ToastMessage"] = "Không tìm thấy lịch học cần chỉnh sửa.";
                    TempData["ToastType"] = "error";
                    return RedirectToAction(nameof(Index), new { courseId = request.CourseId });
                }

                schedule.DayOfWeek = request.DayOfWeek;
                schedule.StartTime = request.StartTime;
                schedule.EndTime = request.EndTime;
                schedule.UpdatedAt = DateTime.Now;

                TempData["ToastMessage"] = "Đã cập nhật lịch học.";
                TempData["ToastType"] = "success";
            }
            else
            {
                var schedule = new CourseSchedules
                {
                    CourseId = request.CourseId,
                    DayOfWeek = request.DayOfWeek,
                    StartTime = request.StartTime,
                    EndTime = request.EndTime,
                    CreatedAt = DateTime.Now,
                    UpdatedAt = DateTime.Now
                };

                _context.CourseSchedules.Add(schedule);

                TempData["ToastMessage"] = "Đã tạo lịch học mới.";
                TempData["ToastType"] = "success";
            }

            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index), new { courseId = request.CourseId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteCourseSchedule(long id, long courseId)
        {
            var role = HttpContext.Session.GetString("AdminRole");
            if (role != "Admin")
            {
                return RedirectToAction("Index", "Login");
            }

            var schedule = await _context.CourseSchedules
                .FirstOrDefaultAsync(t => t.Id == id && t.CourseId == courseId);

            if (schedule == null)
            {
                TempData["ToastMessage"] = "Không tìm thấy lịch học để xóa.";
                TempData["ToastType"] = "error";
                return RedirectToAction(nameof(Index), new { courseId });
            }

            _context.CourseSchedules.Remove(schedule);
            await _context.SaveChangesAsync();

            TempData["ToastMessage"] = "Đã xóa lịch học.";
            TempData["ToastType"] = "success";

            return RedirectToAction(nameof(Index), new { courseId });
        }

        private static int GetDayOrder(string? dayOfWeek)
        {
            return (dayOfWeek ?? string.Empty).Trim().ToLowerInvariant() switch
            {
                "monday" or "thứ 2" or "thu 2" => 1,
                "tuesday" or "thứ 3" or "thu 3" => 2,
                "wednesday" or "thứ 4" or "thu 4" => 3,
                "thursday" or "thứ 5" or "thu 5" => 4,
                "friday" or "thứ 6" or "thu 6" => 5,
                "saturday" or "thứ 7" or "thu 7" => 6,
                "sunday" or "chủ nhật" or "chu nhat" => 7,
                _ => 99
            };
        }
    }
}
