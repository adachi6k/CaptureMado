using System;
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Security.Principal;
using System.Text;

namespace CaptureMado;

internal static class MonitorEndpoint
{
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
    static extern int GetCurrentPackageFamilyName(ref uint length, StringBuilder family);

    static string? ReadFamily()
    {
        const int AppModelErrorNoPackage = 15700;
        uint length = 65; // PACKAGE_FAMILY_NAME_MAX_LENGTH plus terminator
        var family = new StringBuilder((int)length);
        int error = GetCurrentPackageFamilyName(ref length, family);
        if (error == AppModelErrorNoPackage) return null;
        if (error != 0) throw new Win32Exception(error);
        return family.ToString();
    }

    // Keep the original portable endpoint. Never fall back to it on a package API error.
    static readonly string? Family = ReadFamily();
    internal static bool Packaged => Family != null;
    internal static string PipeName
    {
        get
        {
            using var identity = WindowsIdentity.GetCurrent();
            string portable = "CaptureMado.v1." + identity.User!.Value;
            return Packaged ? portable + "." + Family : portable;
        }
    }
}
