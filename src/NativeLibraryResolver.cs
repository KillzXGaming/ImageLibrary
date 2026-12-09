using System;
using System.IO;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Security.Cryptography;

namespace ImageLibrary
{
    /// <summary>
    /// Loads the native libraries of ImageLibrary (image_dds, tegra_swizzle, RG_ETC1) from copies embedded in the assembly.
    /// </summary>
    internal static class NativeLibraryResolver
    {
        [ModuleInitializer]
        internal static void Init()
        {
            NativeLibrary.SetDllImportResolver(typeof(NativeLibraryResolver).Assembly, Resolve);
        }

        private static readonly object _lock = new();

        private static IntPtr Resolve(string libraryName, Assembly assembly, DllImportSearchPath? searchPath)
        {
            string? file = EmbeddedFile(libraryName);
            if (file == null)
                return IntPtr.Zero;

            try
            {
                string? path = Extract(file);
                if (path != null && NativeLibrary.TryLoad(path, out var handle))
                    return handle;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Failed to load the embedded {file}: {ex.Message}");
            }

            string fallback = Path.GetFileNameWithoutExtension(file);
            if (NativeLibrary.TryLoad(fallback, assembly, searchPath, out var local))
                return local;
            return IntPtr.Zero;
        }

        // The embedded file of a DllImport name for this OS and CPU.
        private static string? EmbeddedFile(string libraryName)
        {
            string name = Path.GetFileNameWithoutExtension(libraryName);
            var arch = RuntimeInformation.ProcessArchitecture;
            if (OperatingSystem.IsWindows())
            {
                return name switch
                {
                    "image_dds" when arch == Architecture.X64 => "image_dds.dll",
                    "tegra_swizzle_x64" or "libtegra_swizzle" when arch == Architecture.X64 => "tegra_swizzle_x64.dll",
                    "tegra_swizzle_x86" when arch == Architecture.X86 => "tegra_swizzle_x86.dll",
                    "RG_ETC1" when arch == Architecture.X64 => "RG_ETC1.dll",
                    _ => null,
                };
            }
            if (OperatingSystem.IsLinux() && arch == Architecture.X64)
            {
                return name switch
                {
                    "image_dds" or "libimage_dds" => "libimage_dds.so",
                    "tegra_swizzle_x64" or "tegra_swizzle_x86" or "libtegra_swizzle" => "libtegra_swizzle.so",
                    "RG_ETC1" or "libRG_ETC1" => "libRG_ETC1.so",
                    _ => null,
                };
            }
            return null;
        }

        private static string? Extract(string file)
        {
            using var resource = typeof(NativeLibraryResolver).Assembly.GetManifestResourceStream("native/" + file);
            if (resource == null)
                return null;

            byte[] data = new byte[resource.Length];
            resource.ReadExactly(data);
            string hash = Convert.ToHexString(SHA256.HashData(data)).Substring(0, 16).ToLowerInvariant();
            string folder = Path.Combine(Path.GetTempPath(), "ImageLibrary.Native", hash);
            string path = Path.Combine(folder, file);

            lock (_lock)
            {
                if (File.Exists(path) && new FileInfo(path).Length == data.Length)
                    return path;

                Directory.CreateDirectory(folder);
                string temp = Path.Combine(folder, $"{file}.{Environment.ProcessId}.tmp");
                File.WriteAllBytes(temp, data);
                try
                {
                    File.Move(temp, path, false);
                }
                catch (IOException) when (File.Exists(path))
                {
                    File.Delete(temp);
                }
            }
            return path;
        }
    }
}
