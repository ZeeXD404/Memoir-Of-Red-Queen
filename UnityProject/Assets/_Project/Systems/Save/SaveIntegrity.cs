using System;
using System.Security.Cryptography;
using System.Text;

namespace RedQueen.Systems.Save
{
    public static class SaveIntegrity
    {
        public const int CurrentSchemaVersion = 1;

        public static string ComputeSha256Hex(string payload)
        {
            if (payload == null)
            {
                return string.Empty;
            }

            using (var sha = SHA256.Create())
            {
                byte[] bytes = Encoding.UTF8.GetBytes(payload);
                byte[] hash = sha.ComputeHash(bytes);
                var sb = new StringBuilder(hash.Length * 2);
                for (int i = 0; i < hash.Length; i++)
                {
                    sb.Append(hash[i].ToString("x2"));
                }
                return sb.ToString();
            }
        }

        public static bool ValidateEnvelope(SaveEnvelope envelope, out string error)
        {
            if (envelope == null)
            {
                error = "Save envelope is null.";
                return false;
            }

            if (envelope.schemaVersion <= 0 || envelope.schemaVersion > CurrentSchemaVersion)
            {
                error = $"Unsupported save schema version: {envelope.schemaVersion}.";
                return false;
            }

            if (string.IsNullOrWhiteSpace(envelope.payloadJson))
            {
                error = "Save payload is empty.";
                return false;
            }

            string computed = ComputeSha256Hex(envelope.payloadJson);
            if (!string.Equals(computed, envelope.sha256, StringComparison.OrdinalIgnoreCase))
            {
                error = "Save checksum mismatch (corrupted or tampered file).";
                return false;
            }

            error = null;
            return true;
        }
    }
}
