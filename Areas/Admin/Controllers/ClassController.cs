using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using TTTA.Areas.Admin.Models.Class;
using TTTA.Models;

namespace TTTA.Areas.Admin.Controllers
{
    [Area("Admin")]
    public class ClassController : Controller
    {
        private readonly DataContext _context;
        public ClassController(DataContext dataContext)
        {
            _context = dataContext;
        }
        [HttpGet]
        public async Task<IActionResult> Index(string? search, string? status, int page = 1, int pageSize = 6)
        {
            var role = HttpContext.Session.GetString("AdminRole");
            if (role != "Admin")
            {
                return RedirectToAction("Index", "Login");
            }

            if (page < 1) page = 1;
            if (pageSize <= 0) pageSize = 6;

            var classQuery = _context.Classes
                .AsNoTracking()
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                search = search.Trim();
                classQuery = classQuery.Where(c =>
                    c.ClassName.Contains(search) ||
                    _context.Teacher_Class
                        .Where(tc => tc.ClassId == c.Id)
                        .Join(
                            _context.Teachers.Include(t => t.User),
                            tc => tc.TeacherId,
                            teacher => teacher.Id,
                            (tc, teacher) => teacher.User.FullName)
                        .Any(name => name.Contains(search)));
            }

            if (!string.IsNullOrWhiteSpace(status))
            {
                status = status.Trim();
                classQuery = classQuery.Where(c => c.Status == status);
            }

            var totalItems = await classQuery.CountAsync();
            var totalPages = (int)Math.Ceiling(totalItems / (double)pageSize);
            if (totalPages > 0 && page > totalPages)
            {
                page = totalPages;
            }

            var activeCount = await classQuery.CountAsync(c => c.Status == "Active");
            var plannedCount = await classQuery.CountAsync(c => c.Status == "Planned");
            var fullCount = await classQuery
                .Where(c => c.MaxStudents > 0)
                .CountAsync(c => _context.Enrollments.Count(e => e.ClassId == c.Id) >= c.MaxStudents);

            var items = await classQuery
                .OrderBy(c => c.ClassName)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(c => new ClassReponse
                {
                    Id = c.Id,
                    ClassName = c.ClassName,
                    TeacherName = _context.Teacher_Class
                        .Where(tc => tc.ClassId == c.Id)
                        .Join(
                            _context.Teachers.Include(t => t.User),
                            tc => tc.TeacherId,
                            teacher => teacher.Id,
                            (tc, teacher) => teacher.User.FullName)
                        .FirstOrDefault() ?? "Chưa phân công",
                    CountTeacherInClass = _context.Teacher_Class.Count(tc => tc.ClassId == c.Id),
                    CurrentStudentCount = _context.Enrollments.Count(e => e.ClassId == c.Id),
                    MaxStudents = c.MaxStudents,
                    Status = c.Status,
                    Schedules = _context.Schedules
                        .Where(s => s.ClassId == c.Id)
                        .OrderBy(s => s.StartTime)
                        .Select(s => new ClassScheduleItemView
                        {
                            Id = s.Id,
                            DayOfWeek = s.DayOfWeek,
                            StartTime = s.StartTime
                        })
                        .ToList()
                })
                .ToListAsync();

            var model = new ClassIndexViewModel
            {
                Items = items,
                Search = search,
                Status = status,
                CurrentPage = page,
                PageSize = pageSize,
                TotalItems = totalItems,
                TotalPages = totalPages,
                ActiveCount = activeCount,
                PlannedCount = plannedCount,
                FullCount = fullCount
            };

            return View(model);
        }
        [HttpGet]
        public async Task<IActionResult> CreateClass()
        {
            var role = HttpContext.Session.GetString("AdminRole");
            if (role != "Admin")
            {
                return RedirectToAction("Index", "Login");
            }
            var ListCourse = await _context.Courses.Select(c => new CourseViewModel
            {
                Id = c.Id,
                CourseName = c.CourseName
            })
                .ToListAsync();
            return View(ListCourse);
        }
        [HttpPost]
        [AutoValidateAntiforgeryToken]
        public async Task<IActionResult> CreateClass(Classes classes)
        {
            var ClassExist = await _context.Classes.AnyAsync(c => c.ClassName == classes.ClassName);
            if (ClassExist)
            {
                TempData["ToastMessage"] = "Lớp đã tồn tại.";
                TempData["ToastType"] = "error";
                return RedirectToAction(nameof(CreateClass));
            }

            classes.Status = "Planned";
            classes.CreatedAt = DateTime.Now;
            classes.UpdatedAt = DateTime.Now;
            _context.Classes.Add(classes);
            await _context.SaveChangesAsync();

            TempData["ToastMessage"] = "Tạo lớp thành công.";
            TempData["ToastType"] = "success";
            return RedirectToAction("Index");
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
            var CourseCodeExist = await _context.Courses.AnyAsync(c => c.CourseCode == courses.CourseCode);
            if (CourseCodeExist)
            {
                TempData["ToastMessage"] = "Khóa học đã tồn tại.";
                TempData["ToastType"] = "error";
                return RedirectToAction(nameof(CreateCourse));
            }

            courses.CreatedAt = DateTime.Now;
            courses.UpdatedAt = DateTime.Now;
            _context.Courses.Add(courses);
            await _context.SaveChangesAsync();

            TempData["ToastMessage"] = "Tạo khóa học thành công.";
            TempData["ToastType"] = "success";
            return RedirectToAction("Index");
        }

        [HttpGet]
        public async Task<IActionResult> AddTeacherToClass(long? ClassId)
        {
            var role = HttpContext.Session.GetString("AdminRole");
            if (role != "Admin")
            {
                return RedirectToAction("Index", "Login");
            }

            var model = new AddTeacherClassViewModel
            {
                SelectedClassId = ClassId,
                ClassItemViews = await _context.Classes
                    .Select(c => new ClassItemViewModel
                    {
                        Id = c.Id,
                        ClassName = c.ClassName
                    })
                    .ToListAsync(),

                TeacherItemViews = await _context.Teachers
                    .Where(t => !ClassId.HasValue || !_context.Teacher_Class
                        .Any(c => c.ClassId == ClassId && c.TeacherId == t.Id))
                    .Select(t => new TeacherItemViewModel
                    {
                        TeacherId = t.Id,
                        TeacherName = t.User.FullName
                    })
                    .ToListAsync()
            };

            return View(model);
        }

        [HttpPost]
        [AutoValidateAntiforgeryToken]
        public async Task<IActionResult> AddTeacherToClass(Teacher_Class teacher_class)
        {
            var Teacher_ClassExist = await _context.Teacher_Class.AnyAsync(tc => tc.TeacherId == teacher_class.TeacherId && tc.ClassId == teacher_class.ClassId);
            if (Teacher_ClassExist)
            {
                TempData["ToastMessage"] = "Giáo viên đã tồn tại trong lớp.";
                TempData["ToastType"] = "error";
                return RedirectToAction(nameof(AddTeacherToClass), new { ClassId = teacher_class.ClassId });
            }

            _context.Add(teacher_class);
            await _context.SaveChangesAsync();

            TempData["ToastMessage"] = "Thêm giáo viên thành công.";
            TempData["ToastType"] = "success";
            return RedirectToAction("Index");
        }

        [HttpGet]
        public async Task<ActionResult> AddStudentToClass(long? CourseId, long? ClassId)
        {
            var role = HttpContext.Session.GetString("AdminRole");
            if (role != "Admin")
            {
                return RedirectToAction("Index", "Login");
            }

            var selectedCourse = CourseId;
            var selectedClass = ClassId;

            var model = new AddStudentClassViewModel
            {
                CourseItemViews = await _context.Courses.Select(
                    c => new CourseViewModel
                    {
                        Id = c.Id,
                        CourseName = c.CourseName
                    }
                ).ToListAsync(),

                ClassItemViews = await _context.Classes.Where(c => c.CourseId == CourseId)
                    .Select(c => new ClassItemViewModel
                    {
                        Id = c.Id,
                        ClassName = c.ClassName
                    }).ToListAsync(),

                StudentItemViews = await _context.StudentCourses.Where(sc => sc.CourseId == CourseId)
                    .Where(sc => !_context.Enrollments
                        .Any(e => e.StudentId == sc.StudentId && e.Class.CourseId == sc.CourseId))
                    .Select(sc => new StudentItemViewModel
                    {
                        Id = sc.StudentId,
                        StudentName = sc.Student.User.FullName,
                        CourseName = sc.Course.CourseName
                    }).ToListAsync(),

                SelectedCourseId = CourseId,
                SelectedClassId = ClassId
            };

            return View(model);
        }

        [HttpPost]
        [AutoValidateAntiforgeryToken]
        public async Task<IActionResult> AddStudentToClass(CourseRequest request)
        {
            var role = HttpContext.Session.GetString("AdminRole");
            if (role != "Admin")
            {
                return RedirectToAction("Index", "Login");
            }

            if (!request.CourseId.HasValue)
            {
                TempData["ToastMessage"] = "Vui lòng chọn khóa học.";
                TempData["ToastType"] = "error";
                return RedirectToAction(nameof(AddStudentToClass));
            }

            if (!request.ClassId.HasValue)
            {
                TempData["ToastMessage"] = "Vui lòng chọn lớp.";
                TempData["ToastType"] = "error";
                return RedirectToAction(nameof(AddStudentToClass), new { courseId = request.CourseId });
            }

            if (request.StudentIds == null || request.StudentIds.Count == 0)
            {
                TempData["ToastMessage"] = "Vui lòng chọn ít nhất một học viên.";
                TempData["ToastType"] = "error";
                return RedirectToAction(nameof(AddStudentToClass), new { courseId = request.CourseId, classId = request.ClassId });
            }

            var selectedClass = await _context.Classes
                .AsNoTracking()
                .FirstOrDefaultAsync(c => c.Id == request.ClassId.Value && c.CourseId == request.CourseId.Value);

            if (selectedClass == null)
            {
                TempData["ToastMessage"] = "Lớp không thuộc khóa học đã chọn.";
                TempData["ToastType"] = "error";
                return RedirectToAction(nameof(AddStudentToClass), new { courseId = request.CourseId });
            }

            var validStudentIds = await _context.StudentCourses
                .AsNoTracking()
                .Where(sc => sc.CourseId == request.CourseId.Value && request.StudentIds.Contains(sc.StudentId))
                .Select(sc => sc.StudentId)
                .Distinct()
                .ToListAsync();

            if (validStudentIds.Count == 0)
            {
                TempData["ToastMessage"] = "Không có học viên hợp lệ cho khóa học này.";
                TempData["ToastType"] = "error";
                return RedirectToAction(nameof(AddStudentToClass), new { courseId = request.CourseId, classId = request.ClassId });
            }

            var existingStudentIds = await _context.Enrollments
                .Where(e => e.ClassId == request.ClassId.Value && validStudentIds.Contains(e.StudentId))
                .Select(e => e.StudentId)
                .ToListAsync();

            var newEnrollments = validStudentIds
                .Except(existingStudentIds)
                .Select(studentId => new Enrollments
                {
                    StudentId = studentId,
                    ClassId = request.ClassId.Value,
                    Status = "Active",
                    CreatedAt = DateTime.Now,
                    UpdatedAt = DateTime.Now
                })
                .ToList();

            if (newEnrollments.Count == 0)
            {
                TempData["ToastMessage"] = "Các học viên đã có trong lớp này.";
                TempData["ToastType"] = "error";
                return RedirectToAction(nameof(AddStudentToClass), new { courseId = request.CourseId, classId = request.ClassId });
            }

            _context.Enrollments.AddRange(newEnrollments);
            await _context.SaveChangesAsync();

            TempData["ToastMessage"] = $"Đã thêm {newEnrollments.Count} học viên vào lớp.";
            TempData["ToastType"] = "success";
            return RedirectToAction(nameof(AddStudentToClass), new { courseId = request.CourseId, classId = request.ClassId });
        }

        [HttpGet]
        public async Task<IActionResult> ClassSchedule(long? classId)
        {
            var role = HttpContext.Session.GetString("AdminRole");
            if (role != "Admin")
            {
                return RedirectToAction("Index", "Login");
            }

            var classItems = await _context.Classes
                .AsNoTracking()
                .OrderBy(c => c.ClassName)
                .Select(c => new ClassScheduleClassItemViewModel
                {
                    Id = c.Id,
                    ClassName = c.ClassName,
                    CourseName = _context.Courses
                        .Where(course => course.Id == c.CourseId)
                        .Select(course => course.CourseName)
                        .FirstOrDefault() ?? "Chưa có khóa học",
                    Status = c.Status,
                    MaxStudents = c.MaxStudents,
                    StartDate = c.StartDate
                })
                .ToListAsync();

            var teacherLookup = await _context.Teacher_Class
                .AsNoTracking()
                .Join(
                    _context.Teachers.Include(t => t.User),
                    tc => tc.TeacherId,
                    teacher => teacher.Id,
                    (tc, teacher) => new
                    {
                        tc.ClassId,
                        TeacherName = teacher.User.FullName
                    })
                .ToListAsync();

            foreach (var item in classItems)
            {
                item.Teachers = teacherLookup
                    .Where(x => x.ClassId == item.Id)
                    .Select(x => x.TeacherName)
                    .Distinct()
                    .ToList();
            }

            var selectedClassId = classId;
            if (!selectedClassId.HasValue && classItems.Count > 0)
            {
                selectedClassId = classItems[0].Id;
            }

            var RoomClass = await _context.Classrooms.Select(c => new RoomClassItemViewModel
            {
                Id = c.Id,
                RoomCode = c.RoomCode
            }).ToListAsync();

            var model = new ClassScheduleViewModel
            {
                SelectedClassId = selectedClassId,
                Classes = classItems,
                Rooms = RoomClass
            };

            return View(model);
        }

        [HttpPost]
        [AutoValidateAntiforgeryToken]
        public async Task<IActionResult> ClassSchedule(ClassScheduleRequest request)
        {
            var role = HttpContext.Session.GetString("AdminRole");
            if (role != "Admin")
            {
                return RedirectToAction("Index", "Login");
            }

            var selectedClass = await _context.Classes
                .AsNoTracking()
                .FirstOrDefaultAsync(c => c.Id == request.ClassId);

            if (selectedClass == null)
            {
                TempData["ToastMessage"] = "Không tìm thấy lớp cần xếp lịch.";
                TempData["ToastType"] = "error";
                return RedirectToAction(nameof(ClassSchedule));
            }

            if (string.IsNullOrWhiteSpace(request.DayOfWeek))
            {
                TempData["ToastMessage"] = "Vui lòng chọn ngày học.";
                TempData["ToastType"] = "error";
                return RedirectToAction(nameof(ClassSchedule), new { classId = request.ClassId });
            }

            request.DayOfWeek = request.DayOfWeek.Trim();

            if (request.StartTime >= request.EndTime)
            {
                TempData["ToastMessage"] = "Giờ bắt đầu phải nhỏ hơn giờ kết thúc.";
                TempData["ToastType"] = "error";
                return RedirectToAction(nameof(ClassSchedule), new { classId = request.ClassId });
            }

            var teacherIds = await _context.Teacher_Class
                .AsNoTracking()
                .Where(tc => tc.ClassId == request.ClassId)
                .Select(tc => tc.TeacherId)
                .Distinct()
                .ToListAsync();

            if (!teacherIds.Any())
            {
                TempData["ToastMessage"] = "Lớp này chưa được phân công giáo viên, không thể tạo lịch học.";
                TempData["ToastType"] = "error";
                return RedirectToAction(nameof(ClassSchedule), new { classId = request.ClassId });
            }

            if (teacherIds.Count > 1)
            {
                TempData["ToastMessage"] = "Lớp này đang có nhiều hơn một giáo viên. Vui lòng kiểm tra lại phân công giáo viên.";
                TempData["ToastType"] = "error";
                return RedirectToAction(nameof(ClassSchedule), new { classId = request.ClassId });
            }

            var teacherId = teacherIds[0];

            var teacherConflict = await _context.Schedules
                .AsNoTracking()
                .Join(
                    _context.Teacher_Class.AsNoTracking(),
                    schedule => schedule.ClassId,
                    teacherClass => teacherClass.ClassId,
                    (schedule, teacherClass) => new
                    {
                        schedule.ClassId,
                        schedule.DayOfWeek,
                        schedule.StartTime,
                        schedule.EndTime,
                        teacherClass.TeacherId
                    })
                .AnyAsync(x =>
                    x.ClassId != request.ClassId &&
                    x.TeacherId == teacherId &&
                    x.DayOfWeek == request.DayOfWeek &&
                    request.StartTime < x.EndTime &&
                    request.EndTime > x.StartTime);

            if (teacherConflict)
            {
                TempData["ToastMessage"] = "Giáo viên của lớp này đang dạy lớp khác trong cùng ngày và khung giờ.";
                TempData["ToastType"] = "error";
                return RedirectToAction(nameof(ClassSchedule), new { classId = request.ClassId });
            }

            var sameClassConflict = await _context.Schedules
                .AsNoTracking()
                .AnyAsync(s =>
                    s.ClassId == request.ClassId &&
                    s.DayOfWeek == request.DayOfWeek &&
                    request.StartTime < s.EndTime &&
                    request.EndTime > s.StartTime);

            if (sameClassConflict)
            {
                TempData["ToastMessage"] = "Lớp này đã có lịch trùng trong cùng ngày và khung giờ.";
                TempData["ToastType"] = "error";
                return RedirectToAction(nameof(ClassSchedule), new { classId = request.ClassId });
            }
            var roomConflict = await _context.Schedules.AsNoTracking().AnyAsync(s =>
            s.RoomId == request.RoomId &&
            s.ClassId != request.ClassId &&
            s.DayOfWeek == request.DayOfWeek &&
            request.StartTime < s.EndTime &&
            request.EndTime > s.StartTime);

            if (roomConflict)
            {
                TempData["ToastMessage"] = "Phòng học này đã có lớp khác trong cùng ngày và khung giờ.";
                TempData["ToastType"] = "error";
                return RedirectToAction(nameof(ClassSchedule), new { classId = request.ClassId });
            }

            var schedule = new Schedules
            {
                ClassId = request.ClassId,
                RoomId = request.RoomId,
                DayOfWeek = request.DayOfWeek,
                StartTime = request.StartTime,
                EndTime = request.EndTime,
                CreatedAt = DateTime.Now,
                UpdatedAt = DateTime.Now
            };

            _context.Schedules.Add(schedule);
            selectedClass = await _context.Classes.FirstOrDefaultAsync(c => c.Id == request.ClassId);
            if (selectedClass != null)
            {
                selectedClass.Status = "Active";
                selectedClass.UpdatedAt = DateTime.Now;
            }
            await _context.SaveChangesAsync();

            TempData["ToastMessage"] = "Xếp lịch lớp học thành công.";
            TempData["ToastType"] = "success";
            return RedirectToAction(nameof(ClassSchedule), new { classId = request.ClassId });
        }


    }
}
