namespace Login.Models
{
    // ViewModel for the Index page (Login/Register)
    public class IndexViewModel
    {
        public LoginInputModel LoginInput { get; set; }
        public RegisterInputModel RegisterInput { get; set; }
        public string SuccessMessage { get; set; }
        public string ErrorMessage { get; set; }
    }

    // Login Input Model
    public class LoginInputModel
    {
        public string Username { get; set; }
        public string Password { get; set; }
    }

    // Register Input Model
    public class RegisterInputModel
    {
        public string Username { get; set; }
        public string Email { get; set; }
        public string FirstName { get; set; }
        public string LastName { get; set; }
        public string Password { get; set; }
        public string ConfirmPassword { get; set; }
    }

    // ViewModel for HomePage (Dashboard)
    public class HomePageViewModel
    {
        public string Username { get; set; }
    }
}
