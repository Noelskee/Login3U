using System.Diagnostics;
using Login.Models;
using Login.Data;
using Login.Helpers;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System;
using System.Threading.Tasks;

namespace Login.Controllers
{
    public class HomeController : Controller
    {
        private readonly ILogger<HomeController> _logger;
        private readonly ApplicationDbContext _context;

        public HomeController(ILogger<HomeController> logger, ApplicationDbContext context)
        {
            _logger = logger;
            _context = context;
        }

        // GET: Home/Index (Login/Register page)
        public IActionResult Index()
        {
            var viewModel = new IndexViewModel
            {
                LoginInput = new LoginInputModel(),
                RegisterInput = new RegisterInputModel()
            };

            // Load messages from TempData
            if (TempData["Message"] != null)
            {
                var messageType = TempData["MessageType"]?.ToString();
                if (messageType == "success")
                {
                    viewModel.SuccessMessage = TempData["Message"].ToString();
                }
                else
                {
                    viewModel.ErrorMessage = TempData["Message"].ToString();
                }
            }

            return View(viewModel);
        }

        // POST: Home/Logout
        [HttpPost]
        public IActionResult Logout()
        {
            // Clear all session data
            HttpContext.Session.Clear();

            // Set success message
            TempData["Message"] = "You have been successfully logged out.";
            TempData["MessageType"] = "success";

            return RedirectToAction("Index");
        }

        // POST: Home/Login
        [HttpPost]
        public async Task<IActionResult> Login(IndexViewModel model)
        {
            try
            {
                // Validate inputs
                if (string.IsNullOrWhiteSpace(model.LoginInput.Username) ||
                    string.IsNullOrWhiteSpace(model.LoginInput.Password))
                {
                    model.ErrorMessage = "Please enter both username and password";
                    return View("Index", model);
                }

                // Find user
                var user = await _context.Users
                    .FirstOrDefaultAsync(u => u.Username == model.LoginInput.Username);

                if (user == null)
                {
                    model.ErrorMessage = "Invalid username or password";
                    return View("Index", model);
                }

                // Verify password
                if (!PasswordHasher.VerifyPassword(model.LoginInput.Password, user.PasswordHash))
                {
                    model.ErrorMessage = "Invalid username or password";
                    return View("Index", model);
                }

                // Check if active
                if (!user.IsActive)
                {
                    model.ErrorMessage = "Your account has been deactivated";
                    return View("Index", model);
                }

                // Update last login
                user.LastLoginAt = DateTime.Now;
                await _context.SaveChangesAsync();

                // Create session
                HttpContext.Session.SetInt32("UserId", user.UserId);
                HttpContext.Session.SetString("Username", user.Username);
                HttpContext.Session.SetString("Email", user.Email);
                HttpContext.Session.SetString("FirstName", user.FirstName ?? "");
                HttpContext.Session.SetString("LastName", user.LastName ?? "");

                // Redirect to HomePage
                return RedirectToAction("HomePage");
            }
            catch (Exception ex)
            {
                model.ErrorMessage = "Login error: " + ex.Message;
                return View("Index", model);
            }
        }

        // POST: Home/Register
        [HttpPost]
        public async Task<IActionResult> Register(IndexViewModel model)
        {
            try
            {
                // Clear any previous messages
                TempData.Remove("Message");
                TempData.Remove("MessageType");

                // Validate username
                if (string.IsNullOrWhiteSpace(model.RegisterInput.Username))
                {
                    TempData["ShowRegister"] = "true";
                    model.ErrorMessage = "Username is required";
                    return View("Index", model);
                }

                if (model.RegisterInput.Username.Length < 3)
                {
                    TempData["ShowRegister"] = "true";
                    model.ErrorMessage = "Username must be at least 3 characters";
                    return View("Index", model);
                }

                if (model.RegisterInput.Username.Length > 50)
                {
                    TempData["ShowRegister"] = "true";
                    model.ErrorMessage = "Username must be less than 50 characters";
                    return View("Index", model);
                }

                // Validate email
                if (string.IsNullOrWhiteSpace(model.RegisterInput.Email))
                {
                    TempData["ShowRegister"] = "true";
                    model.ErrorMessage = "Email is required";
                    return View("Index", model);
                }

                // Basic email validation
                if (!model.RegisterInput.Email.Contains("@") || !model.RegisterInput.Email.Contains("."))
                {
                    TempData["ShowRegister"] = "true";
                    model.ErrorMessage = "Please enter a valid email address";
                    return View("Index", model);
                }

                // Validate password
                if (string.IsNullOrWhiteSpace(model.RegisterInput.Password))
                {
                    TempData["ShowRegister"] = "true";
                    model.ErrorMessage = "Password is required";
                    return View("Index", model);
                }

                if (model.RegisterInput.Password.Length < 6)
                {
                    TempData["ShowRegister"] = "true";
                    model.ErrorMessage = "Password must be at least 6 characters";
                    return View("Index", model);
                }

                // Check password strength
                bool hasUppercase = false;
                bool hasLowercase = false;
                bool hasNumber = false;
                bool hasSpecial = false;

                foreach (char c in model.RegisterInput.Password)
                {
                    if (char.IsUpper(c)) hasUppercase = true;
                    if (char.IsLower(c)) hasLowercase = true;
                    if (char.IsDigit(c)) hasNumber = true;
                    if ("@$!%*?&".Contains(c)) hasSpecial = true;
                }

                if (!hasUppercase || !hasLowercase || !hasNumber || !hasSpecial)
                {
                    TempData["ShowRegister"] = "true";
                    model.ErrorMessage = "Password must contain uppercase, lowercase, number, and special character (@$!%*?&)";
                    return View("Index", model);
                }

                // Validate confirm password
                if (string.IsNullOrWhiteSpace(model.RegisterInput.ConfirmPassword))
                {
                    TempData["ShowRegister"] = "true";
                    model.ErrorMessage = "Please confirm your password";
                    return View("Index", model);
                }

                if (model.RegisterInput.Password != model.RegisterInput.ConfirmPassword)
                {
                    TempData["ShowRegister"] = "true";
                    model.ErrorMessage = "Passwords do not match";
                    return View("Index", model);
                }

                // Check if username already exists
                var existingUser = await _context.Users
                    .AnyAsync(u => u.Username == model.RegisterInput.Username);

                if (existingUser)
                {
                    TempData["ShowRegister"] = "true";
                    model.ErrorMessage = "Username already exists. Please choose a different username.";
                    return View("Index", model);
                }

                // Check if email already exists
                var existingEmail = await _context.Users
                    .AnyAsync(u => u.Email == model.RegisterInput.Email);

                if (existingEmail)
                {
                    TempData["ShowRegister"] = "true";
                    model.ErrorMessage = "Email already registered. Please use a different email.";
                    return View("Index", model);
                }

                // Create new user
                var newUser = new User
                {
                    Username = model.RegisterInput.Username.Trim(),
                    Email = model.RegisterInput.Email.Trim(),
                    FirstName = string.IsNullOrWhiteSpace(model.RegisterInput.FirstName) ? null : model.RegisterInput.FirstName.Trim(),
                    LastName = string.IsNullOrWhiteSpace(model.RegisterInput.LastName) ? null : model.RegisterInput.LastName.Trim(),
                    PasswordHash = PasswordHasher.HashPassword(model.RegisterInput.Password),
                    CreatedAt = DateTime.Now,
                    IsActive = true
                };

                // Add to database
                _context.Users.Add(newUser);

                // Save changes
                int result = await _context.SaveChangesAsync();

                if (result > 0)
                {
                    // Success - clear the ShowRegister flag
                    TempData.Remove("ShowRegister");

                    // Set success message
                    TempData["Message"] = "Account created successfully! Please login with your credentials.";
                    TempData["MessageType"] = "success";

                    return RedirectToAction("Index");
                }
                else
                {
                    TempData["ShowRegister"] = "true";
                    model.ErrorMessage = "Failed to save user to database. Please try again.";
                    return View("Index", model);
                }
            }
            catch (DbUpdateException dbEx)
            {
                TempData["ShowRegister"] = "true";
                model.ErrorMessage = "Database error: " + (dbEx.InnerException?.Message ?? dbEx.Message);
                return View("Index", model);
            }
            catch (Exception ex)
            {
                TempData["ShowRegister"] = "true";
                model.ErrorMessage = "Error: " + ex.Message;
                return View("Index", model);
            }
        }

        // GET: Home/HomePage (Dashboard - After successful login)
        public IActionResult HomePage()
        {
            // Get username from session
            var username = HttpContext.Session.GetString("Username");

            // Check if user is logged in
            if (string.IsNullOrEmpty(username))
            {
                TempData["Message"] = "Please login to access this page.";
                TempData["MessageType"] = "error";
                return RedirectToAction("Index");
            }

            // Create view model with username
            var viewModel = new HomePageViewModel
            {
                Username = username
            };

            return View(viewModel);
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}