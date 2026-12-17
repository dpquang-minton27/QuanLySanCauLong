using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace QuanLySanCauLong.XML
{
    // QLCS1: magic (5) | salt (16) | IV (16) | AES-CBC | HMAC-SHA256 (32).
    // Khóa mã hóa và khóa MAC là hai nửa của dẫn xuất PBKDF2-SHA256.
    internal static class PackageCipher
    {
        private static readonly byte[] Magic = Encoding.ASCII.GetBytes("QLCS1");
        private const int HeaderLength = 37;
        private const int TagLength = 32;
        internal const int MaxBytes = 32 * 1024 * 1024;

        private static byte[] Keys(string password, byte[] salt)
        {
            if (password == null || password.Length < 12 || password.Length > 128)
                throw new InvalidOperationException("Mật khẩu gói cần 12–128 ký tự.");
            using (var kdf = new Rfc2898DeriveBytes(password, salt, 600000, HashAlgorithmName.SHA256))
                return kdf.GetBytes(64);
        }

        internal static byte[] Seal(byte[] value, string password)
        {
            if (value.Length > MaxBytes - 128) throw new InvalidOperationException("Gói XML quá lớn.");
            var salt = new byte[16];
            using (var random = RandomNumberGenerator.Create()) random.GetBytes(salt);
            var keys = Keys(password, salt);
            try
            {
                using (var aes = Aes.Create())
                using (var buffer = new MemoryStream())
                {
                    aes.Key = keys.Take(32).ToArray();
                    aes.GenerateIV();
                    buffer.Write(Magic, 0, Magic.Length);
                    buffer.Write(salt, 0, salt.Length);
                    buffer.Write(aes.IV, 0, 16);
                    using (var enc = aes.CreateEncryptor())
                    using (var crypto = new CryptoStream(buffer, enc, CryptoStreamMode.Write, true))
                    {
                        crypto.Write(value, 0, value.Length);
                        crypto.FlushFinalBlock();
                    }
                    using (var mac = new HMACSHA256(keys.Skip(32).ToArray()))
                    {
                        var tag = mac.ComputeHash(buffer.GetBuffer(), 0, (int)buffer.Length);
                        buffer.Write(tag, 0, tag.Length);
                    }
                    return buffer.ToArray();
                }
            }
            finally { Array.Clear(keys, 0, keys.Length); }
        }

        internal static byte[] Open(byte[] bytes, string password)
        {
            int body = bytes.Length - TagLength;
            if (bytes.Length > MaxBytes || body < HeaderLength + 16 || (body-HeaderLength)%16 != 0 ||
                !Magic.SequenceEqual(bytes.Take(Magic.Length)))
                throw new InvalidOperationException("Tệp không đúng định dạng gói QLCS1.");
            var keys = Keys(password, bytes.Skip(5).Take(16).ToArray());
            try
            {
                using (var mac = new HMACSHA256(keys.Skip(32).ToArray()))
                {
                    byte[] expected = mac.ComputeHash(bytes, 0, body);
                    int different = 0;
                    for (int i = 0; i < expected.Length; i++) different |= expected[i] ^ bytes[body + i];
                    if (different != 0) throw new InvalidOperationException("Sai mật khẩu hoặc gói đã bị thay đổi.");
                }
                using (var aes = Aes.Create())
                {
                    aes.Key = keys.Take(32).ToArray();
                    aes.IV = bytes.Skip(21).Take(16).ToArray();
                    using (var dec = aes.CreateDecryptor())
                        return dec.TransformFinalBlock(bytes, HeaderLength, body - HeaderLength);
                }
            }
            finally { Array.Clear(keys, 0, keys.Length); }
        }
    }
}
