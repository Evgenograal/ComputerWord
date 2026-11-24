using System.Text;
using Data;
using Microsoft.EntityFrameworkCore;
using Models;
using BCrypt.Net;

namespace Website.Services
{
    public class AuthService
    {
        private readonly AppDbContext _context;
        private readonly EmailService _emailService;

        public AuthService(AppDbContext context, EmailService emailService)
        {
            _context = context;
            _emailService = emailService;
        }

        public async Task UpdateUserAsync(User user)
        {
            _context.Users.Update(user);
            await _context.SaveChangesAsync();
        }

        public string HashPassword(string password)
        {
            return BCrypt.Net.BCrypt.HashPassword(password, 12);
        }

        public bool VerifyPassword(string password, string passwordHash)
        {
            return BCrypt.Net.BCrypt.Verify(password, passwordHash);
        }

        public string GenerateCode()
        {
            return new Random().Next(100000, 999999).ToString();
        }

        public async Task CreateAndSendCodeAsync(string email)
        {
            var oldCodes = await _context.VerificationCodes
                .Where(c => c.Email == email && !c.IsUsed)
                .ToListAsync();

            _context.VerificationCodes.RemoveRange(oldCodes);
            await _context.SaveChangesAsync();

            var code = GenerateCode();
            var verificationCode = new VerificationCode
            {
                Email = email,
                Code = code,
                CreatedAt = DateTime.Now,
                ExpiresAt = DateTime.Now.AddMinutes(10)
            };

            _context.VerificationCodes.Add(verificationCode);
            await _context.SaveChangesAsync();

            try
            {
                await _emailService.SendVerificationCodeAsync(email, code);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"\n\n📧 EMAIL НЕ ОТПРАВЛЕН: {ex.Message}");
                System.Diagnostics.Debug.WriteLine($"📧 КОД ДЛЯ {email}: {code}\n");
            }
        }

        public async Task<bool> VerifyCodeAsync(string email, string code)
        {
            var verificationCode = await _context.VerificationCodes
                .FirstOrDefaultAsync(c => c.Email == email &&
                                         c.Code == code &&
                                         !c.IsUsed &&
                                         c.ExpiresAt > DateTime.Now);

            if (verificationCode != null)
            {
                verificationCode.IsUsed = true;
                await _context.SaveChangesAsync();
                return true;
            }

            return false;
        }

        public async Task<User> GetUserByEmailAsync(string email)
        {
            return await _context.Users
                .Include(u => u.Role)
                .Include(u => u.Branch)
                .FirstOrDefaultAsync(u => u.Email == email);
        }

        public async Task<User> CreateUserAsync(string email, string username, string password, string firstName, string lastName)
        {
            var user = new User
            {
                Email = email,
                Username = username,
                FirstName = firstName,
                LastName = lastName,
                PasswordHash = HashPassword(password),
                RoleId = 4
            };

            _context.Users.Add(user);
            await _context.SaveChangesAsync();

            return user;
        }
    }
}