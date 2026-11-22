using System;
using System.Collections.Generic;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using MindVault.Data;
using MindVault.Models;


namespace MindVault.Services
{
    public class UserService
    {
        private readonly PasswordHasher<User> _passwordHasher = new();

        public async Task<(bool Success, string Error)> RegisterAsync(
            string username,
            string password)
        {
            username = username.Trim();

            if (username.Length < 3)
                return (false, "Uživatelské jméno musí mít alespoň 3 znaky.");

            if (password.Length < 6)
                return (false, "Heslo musí mít alespoň 6 znaků.");

            using var db = DbContextFactory.Create();

            bool exists = await db.Users
                .AnyAsync(u => u.Username == username);

            if (exists)
                return (false, "Toto uživatelské jméno už existuje.");

            var user = new User
            {
                Username = username,
                CreatedAt = DateTime.Now
            };

            user.PasswordHash =
                _passwordHasher.HashPassword(user, password);

            db.Users.Add(user);
            await db.SaveChangesAsync();

            return (true, "");
        }

        public async Task<User?> LoginAsync(
            string username,
            string password)
        {
            using var db = DbContextFactory.Create();

            var user = await db.Users
                .FirstOrDefaultAsync(u => u.Username == username);

            if (user == null)
                return null;

            var result = _passwordHasher.VerifyHashedPassword(
                user,
                user.PasswordHash,
                password);

            if (result == PasswordVerificationResult.Failed)
                return null;

            return user;
        }
    }
}
