using System;
using System.Globalization;
using System.Security.Cryptography;

namespace QuanLySanCauLong.Helpers
{
    internal static class PasswordHelper
    {
        private const int Iterations = 600000;

        internal static string Hash(string password)
        {
            if (password == null || password.Length < 10 || password.Length > 128)
                throw new InvalidOperationException("Mật khẩu cần từ 10 đến 128 ký tự.");
            var salt = new byte[16];
            using (var random = RandomNumberGenerator.Create()) random.GetBytes(salt);
            return Iterations.ToString(CultureInfo.InvariantCulture) + ":" + Convert.ToBase64String(salt) + ":" +
                Convert.ToBase64String(Derive(password, salt, Iterations));
        }

        private static byte[] Derive(string password, byte[] salt, int rounds)
        {
            using (var generator = new Rfc2898DeriveBytes(password, salt, rounds, HashAlgorithmName.SHA256))
                return generator.GetBytes(32);
        }

        internal static bool Verify(string password, string stored)
        {
            if (string.IsNullOrEmpty(password) || password.Length > 128 || string.IsNullOrEmpty(stored)) return false;
            try
            {
                var parts = stored.Split(':');
                int rounds;
                if (parts.Length != 3 || !int.TryParse(parts[0], out rounds) || rounds < 100000 || rounds > 2000000)
                    return false;
                var salt = Convert.FromBase64String(parts[1]);
                var expected = Convert.FromBase64String(parts[2]);
                if (salt.Length != 16 || expected.Length != 32) return false;
                var actual = Derive(password, salt, rounds);
                int difference = 0;
                for (var i = 0; i < expected.Length; i++) difference |= actual[i] ^ expected[i];
                return difference == 0;
            }
            catch (FormatException) { return false; }
        }
    }
}
