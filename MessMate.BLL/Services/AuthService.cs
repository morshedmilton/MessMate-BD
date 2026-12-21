using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using AutoMapper;
using MessMate.BLL.DTOs.Auth;
using MessMate.DAL.Model;
using MessMate.DAL.Repositories;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;

namespace MessMate.BLL.Services
{
    // One small result for all six flows: the controller only reads Success and Message, Data is the login payload.
    public class AuthResult
    {
        public bool Success { get; set; }

        public string Message { get; set; } = string.Empty;

        // Only LoginAsync fills this; the other five flows carry no payload.
        public AuthResponseDto? Data { get; set; }
    }

    public class AuthService : IAuthService
    {
        private readonly IUserRepository _userRepository;
        private readonly IOtpRepository _otpRepository;
        private readonly IEmailService _emailService;
        private readonly IMapper _mapper;
        private readonly string _jwtKey;
        private readonly string _jwtIssuer;
        private readonly string _jwtAudience;
        private readonly int _jwtExpiryMinutes;

        public AuthService(
            IUserRepository userRepository,
            IOtpRepository otpRepository,
            IEmailService emailService,
            IMapper mapper,
            IConfiguration configuration)
        {
            _userRepository = userRepository;
            _otpRepository = otpRepository;
            _emailService = emailService;
            _mapper = mapper;

            // Read the JWT parts once so every login signs a token with the same values.
            IConfigurationSection jwtSettings = configuration.GetSection("JwtSettings");
            _jwtKey = jwtSettings["Key"] ?? string.Empty;
            _jwtIssuer = jwtSettings["Issuer"] ?? string.Empty;
            _jwtAudience = jwtSettings["Audience"] ?? string.Empty;

            // Fail at startup with a readable message instead of a cryptic crypto error on the first login.
            if (string.IsNullOrWhiteSpace(_jwtKey))
            {
                throw new InvalidOperationException("JwtSettings:Key is missing from appsettings.json.");
            }

            // TryParse keeps us off the configuration binder package; a bad value falls back to one day.
            _jwtExpiryMinutes = 1440;
            string? expiryText = jwtSettings["ExpiryMinutes"];
            if (int.TryParse(expiryText, out int expiryMinutes) && expiryMinutes > 0)
            {
                _jwtExpiryMinutes = expiryMinutes;
            }
        }

        public async Task<AuthResult> RegisterAsync(RegisterDto dto)
        {
            string username = dto.Username.Trim();
            string email = dto.Email.Trim();

            // Check both unique columns before touching the database, so the user gets a friendly message.
            User? existingByUsername = await _userRepository.GetByUsernameAsync(username);
            if (existingByUsername != null)
            {
                return Fail("That username is already taken. Please pick another one.");
            }

            User? existingByEmail = await _userRepository.GetByEmailAsync(email);
            if (existingByEmail != null)
            {
                return Fail("An account with this email already exists. Please log in instead.");
            }

            // A register request may only ask for these two roles; anything else is rejected here.
            string role = dto.Role.Trim();
            if (string.IsNullOrEmpty(role))
            {
                role = "Boarder";
            }

            if (role != "MessManager" && role != "Boarder")
            {
                return Fail("Role must be MessManager or Boarder.");
            }

            User user = new User();
            user.FullName = dto.FullName.Trim();
            user.Username = username;
            user.Email = email;
            // Only the hash is stored; the plain password never reaches the database.
            user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(dto.Password);
            user.Role = role;
            user.IsEmailVerified = false;
            user.CreatedAt = DateTime.UtcNow;

            // AddAsync saves straight away so the OTP row gets the new user id.
            await _userRepository.AddAsync(user);

            await IssueOtpAsync(user, "Register");

            return Pass("Account created. We emailed a 6 digit code, please verify it to log in.", null);
        }

        public async Task<AuthResult> VerifyOtpAsync(VerifyOtpDto dto)
        {
            User? user = await _userRepository.GetByEmailAsync(dto.Email.Trim());
            if (user == null)
            {
                return Fail("No account found for this email.");
            }

            // Verifying twice is harmless, so answer success instead of an error.
            if (user.IsEmailVerified)
            {
                return Pass("Your email is already verified. You can log in now.", null);
            }

            List<OtpVerification> validOtps = await _otpRepository.GetValidOtpsAsync(user.Id, "Register");
            if (validOtps.Count == 0)
            {
                return Fail("The code has expired or was never sent. Please ask for a new code.");
            }

            // Strip whitespace in case copying from a spaced HTML email adds spaces inside the 6 digits.
            string submittedCode = NormalizeOtpCode(dto.OtpCode);
            OtpVerification? matchedOtp = FindMatchingOtp(validOtps, submittedCode);
            if (matchedOtp == null)
            {
                return Fail("That code is not correct. Please check the email again.");
            }

            // One-time use: burn every open registration OTP once one succeeds so none can be replayed.
            await _otpRepository.MarkAllAsUsedAsync(user.Id, "Register");

            user.IsEmailVerified = true;
            await _userRepository.UpdateAsync(user);

            return Pass("Email verified. You can log in now.", null);
        }

        public async Task<AuthResult> ResendOtpAsync(ResendOtpDto dto)
        {
            User? user = await _userRepository.GetByEmailAsync(dto.Email.Trim());
            if (user == null)
            {
                return Fail("No account found for this email.");
            }

            if (user.IsEmailVerified)
            {
                return Fail("This email is already verified, so there is no code to resend.");
            }

            // A fresh code wins because the repository always picks the newest valid row.
            await IssueOtpAsync(user, "Register");

            return Pass("A new code has been sent to your email.", null);
        }

        public async Task<AuthResult> LoginAsync(LoginDto dto)
        {
            string identity = dto.EmailOrUsername.Trim();

            // One field serves both cases, so try the email first and the username second.
            User? user = await _userRepository.GetByEmailAsync(identity);
            if (user == null)
            {
                user = await _userRepository.GetByUsernameAsync(identity);
            }

            if (user == null)
            {
                return Fail("No account found for that email or username.");
            }

            if (user.IsEmailVerified == false)
            {
                return Fail("Your email is not verified yet. Please enter the 6 digit code we emailed you.");
            }

            bool passwordMatches = BCrypt.Net.BCrypt.Verify(dto.Password, user.PasswordHash);
            if (passwordMatches == false)
            {
                return Fail("Wrong password. Please try again.");
            }

            // Reload with Include(Mess) so the response can show the mess name; the two lookups above skip it.
            User? userWithMess = await _userRepository.GetByIdAsync(user.Id);
            if (userWithMess != null)
            {
                user = userWithMess;
            }

            AuthResponseDto response = _mapper.Map<AuthResponseDto>(user);
            response.Token = BuildToken(user);
            response.ExpiresAt = DateTime.UtcNow.AddMinutes(_jwtExpiryMinutes);
            // Null while the user has not created or joined a mess yet.
            response.MessName = user.Mess?.Name;

            return Pass("Logged in.", response);
        }

        public async Task<AuthResult> ForgotPasswordAsync(ForgotPasswordDto dto)
        {
            User? user = await _userRepository.GetByEmailAsync(dto.Email.Trim());
            if (user == null)
            {
                return Fail("No account found for this email.");
            }

            await IssueOtpAsync(user, "ForgotPassword");

            return Pass("A reset code has been sent to your email.", null);
        }

        public async Task<AuthResult> ResetPasswordAsync(ResetPasswordDto dto)
        {
            User? user = await _userRepository.GetByEmailAsync(dto.Email.Trim());
            if (user == null)
            {
                return Fail("No account found for this email.");
            }

            // Same purpose string as ForgotPassword, so only a reset code can be used here.
            List<OtpVerification> validOtps = await _otpRepository.GetValidOtpsAsync(user.Id, "ForgotPassword");
            if (validOtps.Count == 0)
            {
                return Fail("The reset code has expired or was never sent. Please ask for a new one.");
            }

            string submittedCode = NormalizeOtpCode(dto.OtpCode);
            OtpVerification? matchedOtp = FindMatchingOtp(validOtps, submittedCode);
            if (matchedOtp == null)
            {
                return Fail("That reset code is not correct. Please check the email again.");
            }

            await _otpRepository.MarkAllAsUsedAsync(user.Id, "ForgotPassword");

            // A new hash replaces the old one, so the previous password stops working.
            user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(dto.NewPassword);
            await _userRepository.UpdateAsync(user);

            return Pass("Password changed. You can log in with the new password.", null);
        }

        private async Task IssueOtpAsync(User user, string purpose)
        {
            // RandomNumberGenerator is the crypto-safe generator; plain Random can be predicted.
            int otpNumber = RandomNumberGenerator.GetInt32(0, 1000000);
            string otpCode = otpNumber.ToString("D6");

            OtpVerification otp = new OtpVerification();
            otp.UserId = user.Id;
            otp.Email = user.Email;
            otp.OtpCode = otpCode;
            otp.Purpose = purpose;
            // Ten minutes is short enough to be safe and long enough to read the mail.
            otp.ExpiresAt = DateTime.UtcNow.AddMinutes(10);
            otp.IsUsed = false;
            otp.CreatedAt = DateTime.UtcNow;

            await _otpRepository.AddAsync(otp);
            await _emailService.SendOtpEmailAsync(user.Email, otpCode, purpose);
        }

        private string BuildToken(User user)
        {
            List<Claim> claims = new List<Claim>();
            claims.Add(new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()));
            claims.Add(new Claim(ClaimTypes.Name, user.Username));
            claims.Add(new Claim(ClaimTypes.Role, user.Role));
            // MessId is a custom claim; empty string when the user has no mess yet, so the key always exists.
            string messIdText = string.Empty;
            if (user.MessId.HasValue)
            {
                messIdText = user.MessId.Value.ToString();
            }

            claims.Add(new Claim("MessId", messIdText));

            // The same key the API validates with in Program.cs, so signature checks line up.
            SymmetricSecurityKey securityKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_jwtKey));
            SigningCredentials credentials = new SigningCredentials(securityKey, SecurityAlgorithms.HmacSha256);

            JwtSecurityToken token = new JwtSecurityToken(
                issuer: _jwtIssuer,
                audience: _jwtAudience,
                claims: claims,
                expires: DateTime.UtcNow.AddMinutes(_jwtExpiryMinutes),
                signingCredentials: credentials);

            JwtSecurityTokenHandler handler = new JwtSecurityTokenHandler();
            return handler.WriteToken(token);
        }

        private static string NormalizeOtpCode(string rawCode)
        {
            if (string.IsNullOrEmpty(rawCode))
            {
                return string.Empty;
            }

            StringBuilder clean = new StringBuilder(rawCode.Length);
            foreach (char ch in rawCode)
            {
                if (char.IsWhiteSpace(ch) == false)
                {
                    clean.Append(ch);
                }
            }

            return clean.ToString();
        }

        private static OtpVerification? FindMatchingOtp(List<OtpVerification> validOtps, string submittedCode)
        {
            foreach (OtpVerification candidate in validOtps)
            {
                if (candidate.OtpCode == submittedCode)
                {
                    return candidate;
                }
            }

            return null;
        }

        private AuthResult Fail(string message)
        {
            AuthResult result = new AuthResult();
            result.Success = false;
            result.Message = message;
            return result;
        }

        private AuthResult Pass(string message, AuthResponseDto? data)
        {
            AuthResult result = new AuthResult();
            result.Success = true;
            result.Message = message;
            result.Data = data;
            return result;
        }
    }
}
