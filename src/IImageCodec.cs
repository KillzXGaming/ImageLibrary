using ImageLibrary;
using ImageLibrary.Interfaces;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;

namespace ImageLibrary
{
    /// <summary>
    /// Optional encoders and decoders (ie astcenc for ASTC). Codec assemblies are loaded from the "codecs" folder.
    /// </summary>
    public class ImageCodecs
    {
        public static List<IImageCodec> Codecs = new();

        public static List<string> CodecFolders = new() { Path.Combine(AppContext.BaseDirectory, "codecs") };

        private static readonly object _lock = new();
        private static bool _loaded;

        public static void Subscribe(IImageCodec codec)
        {
            lock (_lock)
            {
                if (!Codecs.Any(x => x.GetType() == codec.GetType()))
                    Codecs.Add(codec);
            }
        }

        public static bool TryGetCodec(ImageEncoder imageFormat, [System.Diagnostics.CodeAnalysis.NotNullWhen(true)] out IImageCodec? codec)
        {
            LoadExternalCodecs();

            codec = null;
            foreach (var c in Codecs)
            {
                if (c.CanUse(imageFormat))
                {
                    codec = c;
                    return true;
                }
            }
            return false;
        }

        /// <summary>
        /// Loads the codecs assemblies from the codec folders.
        /// </summary>
        public static void LoadExternalCodecs()
        {
            lock (_lock)
            {
                if (_loaded)
                    return;

                foreach (var folder in CodecFolders.Where(Directory.Exists))
                {
                    AppDomain.CurrentDomain.AssemblyResolve += (s, e) => Resolve(folder, e);

                    var loaded = AppDomain.CurrentDomain.GetAssemblies().Select(x => x.GetName().Name).ToHashSet(StringComparer.OrdinalIgnoreCase);
                    foreach (var file in Directory.GetFiles(folder, "*.dll"))
                    {
                        try
                        {
                            if (loaded.Contains(AssemblyName.GetAssemblyName(file).Name))
                                continue;
                            var assembly = Assembly.LoadFrom(file);
                            foreach (var type in GetTypes(assembly))
                            {
                                if (!type.IsAbstract && !type.IsInterface && typeof(IImageCodec).IsAssignableFrom(type)
                                    && Activator.CreateInstance(type) is IImageCodec codec)
                                    Subscribe(codec);
                            }
                        }
                        catch (Exception ex)
                        {
                            System.Diagnostics.Trace.TraceWarning($"Failed to load codec {Path.GetFileName(file)}: {ex.Message}");
                        }
                    }
                }
                _loaded = true;
            }
        }

        static IEnumerable<Type> GetTypes(Assembly assembly)
        {
            try { return assembly.GetTypes(); }
            catch (ReflectionTypeLoadException ex) { return ex.Types.OfType<Type>(); }
        }

        static Assembly? Resolve(string folder, ResolveEventArgs e)
        {
            var path = Path.Combine(folder, new AssemblyName(e.Name).Name + ".dll");
            return File.Exists(path) ? Assembly.LoadFrom(path) : null;
        }
    }

    public interface IImageCodec
    {
        bool CanUse(ImageEncoder encoder);
        byte[] Decode(ImageEncoder encoder, byte[] input, uint width, uint height);
        byte[] Encode(ImageEncoder encoder, byte[] input, uint width, uint height);
    }
}
