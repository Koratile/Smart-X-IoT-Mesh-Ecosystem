using System;
using System.IO;
using System.Security.Cryptography;
using System.Threading.Tasks;

namespace SmartX.API.Services
{
    /// <summary>
    /// Provides AES-256 encryption for uploaded device logs and configuration files.
    /// Files are encrypted at rest with a per-file random IV, and the IV is prepended to the ciphertext.
    /// </summary>
    public class FileEncryptionService
    {
        // In production, load this key from secure configuration (Azure Key Vault, env vars, etc.).
        // For this PoE we derive it deterministically from a fixed passphrase so the demo is repeatable.
        private static readonly byte[] EncryptionKey = DeriveKey("Smart-X-PoE-Encryption-Key-2026");

        private const int IvSizeBytes = 16; // AES block size

        private static byte[] DeriveKey(string passphrase)
        {
            using var sha = SHA256.Create();
            return sha.ComputeHash(System.Text.Encoding.UTF8.GetBytes(passphrase));
        }

        /// <summary>
        /// Encrypts a stream and writes the encrypted output to the destination path.
        /// Format: [16-byte IV][ciphertext]
        /// </summary>
        public async Task EncryptToFileAsync(Stream input, string destinationPath)
        {
            using var aes = Aes.Create();
            aes.Key = EncryptionKey;
            aes.GenerateIV();
            aes.Mode = CipherMode.CBC;
            aes.Padding = PaddingMode.PKCS7;

            await using var fileStream = new FileStream(destinationPath, FileMode.Create, FileAccess.Write);
            await fileStream.WriteAsync(aes.IV, 0, aes.IV.Length);

            using var cryptoStream = new CryptoStream(fileStream, aes.CreateEncryptor(), CryptoStreamMode.Write);
            await input.CopyToAsync(cryptoStream);
        }

        /// <summary>
        /// Decrypts a previously encrypted file and returns the plaintext stream.
        /// </summary>
        public async Task<byte[]> DecryptFromFileAsync(string encryptedPath)
        {
            var raw = await File.ReadAllBytesAsync(encryptedPath);
            if (raw.Length < IvSizeBytes)
                throw new InvalidDataException("Encrypted file is too short to contain an IV.");

            var iv = new byte[IvSizeBytes];
            Array.Copy(raw, 0, iv, 0, IvSizeBytes);

            using var aes = Aes.Create();
            aes.Key = EncryptionKey;
            aes.IV = iv;
            aes.Mode = CipherMode.CBC;
            aes.Padding = PaddingMode.PKCS7;

            using var input = new MemoryStream(raw, IvSizeBytes, raw.Length - IvSizeBytes);
            using var output = new MemoryStream();
            using var cryptoStream = new CryptoStream(input, aes.CreateDecryptor(), CryptoStreamMode.Read);
            await cryptoStream.CopyToAsync(output);
            return output.ToArray();
        }

        /// <summary>
        /// Returns true when the file exists and starts with our known IV-length header pattern.
        /// Not cryptographic proof, but a fast heuristic for the UI to show "encrypted" badges.
        /// </summary>
        public bool LooksEncrypted(string path)
        {
            try
            {
                if (!File.Exists(path)) return false;
                var info = new FileInfo(path);
                return info.Length >= IvSizeBytes;
            }
            catch
            {
                return false;
            }
        }
    }
}