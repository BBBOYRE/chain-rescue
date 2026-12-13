using System;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Web.Script.Serialization;

namespace ChainRescue
{
    internal sealed class MergeResult
    {
        public int count { get; set; }
        public string text { get; set; }
        public int duplicates { get; set; }
        public Conflict[] conflicts { get; set; }
    }

    internal sealed class Conflict
    {
        public string name { get; set; }
        public bool isTitle { get; set; }
        public Option[] options { get; set; }
    }

    internal sealed class Option
    {
        public string text { get; set; }
        public string[] sources { get; set; }
    }

    // Run the same bundled merge.js as the web app, using Windows' JS runtime.
    // Each call owns its context. Clipboard text is data, never script source.
    internal static class MergeEngine
    {
        private const string Engine = "Chakra.dll";
        private static readonly string Script = ReadResource("merge.js") + "\n" + ReadResource("merge-request.js");

        public static string ReadResource(string name)
        {
            using (var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(name))
            using (var reader = new StreamReader(stream)) return reader.ReadToEnd();
        }

        public static MergeResult Run(string[] lists, object[] choices = null)
        {
            var json = new JavaScriptSerializer();
            string payload = json.Serialize(new { lists, choices });
            IntPtr runtime, context, function, argument, result, buffer;
            UIntPtr length;
            Check(JsCreateRuntime(0, IntPtr.Zero, out runtime));
            try
            {
                Check(JsCreateContext(runtime, out context));
                Check(JsSetCurrentContext(context));
                Check(JsRunScript(Script, UIntPtr.Zero, "merge.js", out function));
                Check(JsPointerToString(payload, (UIntPtr)payload.Length, out argument));
                Check(JsCallFunction(function, new[] { function, argument }, 2, out result));
                Check(JsStringToPointer(result, out buffer, out length));
                return json.Deserialize<MergeResult>(Marshal.PtrToStringUni(buffer, (int)length));
            }
            finally
            {
                JsSetCurrentContext(IntPtr.Zero);
                JsDisposeRuntime(runtime);
            }
        }

        private static void Check(int code)
        {
            if (code == 0) return;
            IntPtr exception, message, buffer;
            UIntPtr length;
            if (JsGetAndClearException(out exception) == 0 &&
                JsConvertValueToString(exception, out message) == 0 &&
                JsStringToPointer(message, out buffer, out length) == 0)
            {
                throw new InvalidOperationException(Marshal.PtrToStringUni(buffer, (int)length));
            }
            throw new InvalidOperationException("Windows JS error " + code);
        }

        [DllImport(Engine)] private static extern int JsCreateRuntime(int attributes, IntPtr callback, out IntPtr runtime);
        [DllImport(Engine)] private static extern int JsCreateContext(IntPtr runtime, out IntPtr context);
        [DllImport(Engine)] private static extern int JsSetCurrentContext(IntPtr context);
        [DllImport(Engine, CharSet = CharSet.Unicode, ExactSpelling = true)]
        private static extern int JsRunScript(string script, UIntPtr source, string url, out IntPtr result);
        [DllImport(Engine, CharSet = CharSet.Unicode, ExactSpelling = true)]
        private static extern int JsPointerToString(string text, UIntPtr length, out IntPtr result);
        [DllImport(Engine)] private static extern int JsCallFunction(IntPtr function, IntPtr[] args, ushort count, out IntPtr result);
        [DllImport(Engine)] private static extern int JsStringToPointer(IntPtr value, out IntPtr buffer, out UIntPtr length);
        [DllImport(Engine)] private static extern int JsGetAndClearException(out IntPtr exception);
        [DllImport(Engine)] private static extern int JsConvertValueToString(IntPtr value, out IntPtr text);
        [DllImport(Engine)] private static extern int JsDisposeRuntime(IntPtr runtime);
    }
}
