using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace CaptureMado;

internal sealed class ConsentRecord(string directory)
{
    // Change this revision when the acceptance wording or scope changes.
    const string Revision = "CaptureMado-component-terms-v3";
    internal const string LibraryNotice = "licenses/dotnet/Library-Notice.txt";
    internal static readonly string[] Documents = {
        "COMPONENT-TERMS.txt", LibraryNotice, "licenses/WindowsAppSDK/license.txt",
        "licenses/WindowsML-Runtime/license.txt", "licenses/WindowsAppSDK-ML/license.txt",
        "licenses/WindowsSDK-BuildTools-MSIX/sdk_license.txt", "licenses/WebView2/LICENSE.txt"
    };
    string PathName => Path.Combine(directory, "terms.accepted");

    internal static string Fingerprint(string root, string[] documents)
    {
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        hash.AppendData(Encoding.UTF8.GetBytes(Revision));
        foreach (string file in documents)
        {
            var bytes = File.ReadAllBytes(Path.Combine(root, file));
            if (bytes.Length == 0) throw new InvalidDataException(file);
            hash.AppendData(SHA256.HashData(bytes));
        }
        return Convert.ToHexString(hash.GetHashAndReset());
    }

    internal bool Matches(string fingerprint) =>
        fingerprint.Length > 0 && File.Exists(PathName) && File.ReadAllText(PathName) == fingerprint;

    internal void Save(string fingerprint)
    {
        if (fingerprint.Length == 0) throw new ArgumentException(nameof(fingerprint));
        Directory.CreateDirectory(directory);
        var temp = Path.Combine(directory, Path.GetRandomFileName());
        try
        {
            File.WriteAllText(temp, fingerprint);
            File.Move(temp, PathName, true);
        }
        finally { File.Delete(temp); }
    }
}
