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
            if (string.IsNullOrEmpty(password) || password.Length > 128 ||
                !TryDecode(stored, out int rounds, out byte[] salt, out byte[] expected))
                return false;

            var actual = Derive(password, salt, rounds);
            int difference = 0;
            for (var i = 0; i < expected.Length; i++) difference |= actual[i] ^ expected[i];
            return difference == 0;
        }

        internal static bool HasSupportedHash(string stored) => TryDecode(stored, out _, out _, out _);

        private static bool TryDecode(string stored, out int rounds, out byte[] salt, out byte[] expected)
        {
            rounds = 0;
            salt = expected = null;
            if (string.IsNullOrEmpty(stored)) return false;

            try
            {
                var parts = stored.Split(':');
                if (parts.Length != 3 || !int.TryParse(parts[0], out rounds) || rounds < 100000 || rounds > 2000000)
                    return false;
                salt = Convert.FromBase64String(parts[1]);
                expected = Convert.FromBase64String(parts[2]);
                return salt.Length == 16 && expected.Length == 32;
            }
            catch (FormatException) { return false; }
        }
    }
}
