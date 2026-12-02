using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Runtime.CompilerServices;
using Microsoft.Web.WebView2.Core;

namespace DualSenseStudio
{
    internal static class WebView2Bootstrap
    {
        private const string CoreName = "Microsoft.Web.WebView2.Core.dll";
        private const string WinFormsName = "Microsoft.Web.WebView2.WinForms.dll";
        private const string LoaderName = "WebView2Loader.dll";

        public const string RuntimeDownloadUrl = "https://go.microsoft.com/fwlink/p/?LinkId=2124703";

        private static bool initialized;
        private static bool ready;
        private static string libraryDir;

        public static bool Initialize()
        {
            if (initialized) return ready;
            initialized = true;

            try
            {
                libraryDir = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "PS5KBM",
                    "WebView2",
                    "lib");
                Directory.CreateDirectory(libraryDir);

                Extract("PS5KBM.WebView2.Core.dll", CoreName);
                Extract("PS5KBM.WebView2.WinForms.dll", WinFormsName);
                Extract("PS5KBM.WebView2Loader.dll", LoaderName);

                AppDomain.CurrentDomain.AssemblyResolve += ResolveAssembly;
                ConfigureNativeLoader(libraryDir);
                ready = true;
            }
            catch
            {
                ready = false;
            }

            return ready;
        }

        public static bool IsRuntimeAvailable()
        {
            if (!ready) return false;
            if (StudioApp.FindWebView2RuntimeFolder() != null) return true;

            try
            {
                string version = CoreWebView2Environment.GetAvailableBrowserVersionString(null);
                return !string.IsNullOrEmpty(version);
            }
            catch
            {
                return false;
            }
        }

        public static void OpenRuntimeDownload()
        {
            try
            {
                var info = new ProcessStartInfo(RuntimeDownloadUrl);
                info.UseShellExecute = true;
                Process.Start(info);
            }
            catch { }
        }

        private static void Extract(string resourceName, string fileName)
        {
            string path = Path.Combine(libraryDir, fileName);
            using (Stream source = Assembly.GetExecutingAssembly().GetManifestResourceStream(resourceName))
            {
                if (source == null)
                    throw new InvalidOperationException("Missing embedded WebView2 resource: " + resourceName);

                using (FileStream target = File.Create(path))
                    source.CopyTo(target);
            }
        }

        private static Assembly ResolveAssembly(object sender, ResolveEventArgs args)
        {
            string name = new AssemblyName(args.Name).Name;
            string file = null;
            if (name == "Microsoft.Web.WebView2.Core") file = CoreName;
            else if (name == "Microsoft.Web.WebView2.WinForms") file = WinFormsName;
            if (file == null) return null;

            string path = Path.Combine(libraryDir, file);
            return File.Exists(path) ? Assembly.LoadFrom(path) : null;
        }

        // The Core assembly must be resolved before this method is JIT-compiled.
        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void ConfigureNativeLoader(string directory)
        {
            CoreWebView2Environment.SetLoaderDllFolderPath(directory);
        }
    }
}
