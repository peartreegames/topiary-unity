using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using AOT;
using UnityEngine;
using UnityEngine.Scripting;

namespace PeartreeGames.Topiary.Unity
{
    public static class StoryFolder
    {
        private static readonly Dictionary<string, ByteData> Compiled = new();
        private static readonly StringBuilder Problems = new();
        private static Delegates.OutputLogDelegate _onLogCallback;
        private static IntPtr _logPtr;
        private static (int count, long newest) _stamp;

        public static string Root { get; private set; }
        public static string Errors { get; private set; } = "";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Close()
        {
            Root = null;
            Errors = "";
            Compiled.Clear();
        }

        public static void Open(string folder)
        {
            if (!Directory.Exists(folder)) throw new DirectoryNotFoundException($"no story folder '{folder}'");
            Close();
            Root = Path.GetFullPath(folder);
            _stamp = Stamp();
            Dialogue.Invalidate();
        }

        public static bool Refresh()
        {
            if (Root == null) return false;
            var stamp = Stamp();
            if (stamp == _stamp) return false;
            _stamp = stamp;
            // Any file can include any other, so one edit recompiles every script the game has asked for.
            var problems = "";
            foreach (var name in Compiled.Keys.ToArray())
            {
                if (TryCompile(name, out var data)) Compiled[name] = data;
                else problems += Problems;
            }

            Errors = problems;
            Dialogue.Invalidate();
            return true;
        }

        public static ByteData Newest(ByteData built)
        {
            if (Root == null || built == null) return built;
            var data = Named(built.name);
            return data != null ? data : built;
        }

        public static ByteData Named(string name)
        {
            if (Compiled.TryGetValue(name, out var known)) return known;
            if (!TryCompile(name, out var data)) Errors += Problems;
            return Compiled[name] = data;
        }

        public static List<(string script, string[] boughs)> Scripts()
        {
            var scripts = new List<(string, string[])>();
            foreach (var path in Directory.GetFiles(Root, "*.topi", SearchOption.AllDirectories))
            {
                var name = Path.GetFileNameWithoutExtension(path);
                if (!TryCompile(name, out var data)) continue;
                if (data.Boughs.Count > 0) scripts.Add((name, data.Boughs.ToArray()));
                UnityEngine.Object.Destroy(data);
            }

            return scripts;
        }

        private static (int, long) Stamp()
        {
            var files = Directory.GetFiles(Root, "*.topi", SearchOption.AllDirectories);
            return (files.Length, files.Length == 0 ? 0 : files.Max(file => File.GetLastWriteTimeUtc(file).Ticks));
        }

        private static bool TryCompile(string name, out ByteData data)
        {
            data = null;
            Problems.Clear();
            // ponytail: found by file name alone, so two scripts of one name in different folders would clash.
            var path = Directory.GetFiles(Root, name + ".topi", SearchOption.AllDirectories).FirstOrDefault();
            if (path == null)
            {
                Problems.AppendLine($"{name}.topi is not in {Root}");
                return false;
            }

            if (_onLogCallback == null)
            {
                _onLogCallback = OnLogCallback;
                _logPtr = Marshal.GetFunctionPointerForDelegate(_onLogCallback);
            }

            var size = Library.calculateCompileSize(path, _logPtr, Library.Severity.Error);
            var bytes = new byte[(int)size];
            if (size == UIntPtr.Zero ||
                Library.compile(path, bytes, size, _logPtr, Library.Severity.Error) == UIntPtr.Zero)
            {
                if (Problems.Length == 0) Problems.AppendLine($"{name}.topi did not compile");
                return false;
            }

            data = ScriptableObject.CreateInstance<ByteData>();
            data.name = name;
            data.bytes = bytes;
            using var reader = new BinaryReader(new MemoryStream(bytes));
            data.Parse(reader);
            return true;
        }

        [MonoPInvokeCallback(typeof(Delegates.OutputLogDelegate)), Preserve]
        private static void OnLogCallback(StringBuffer text, Library.Severity severity)
        {
            try
            {
                if (severity == Library.Severity.Error) Problems.AppendLine(text.Value);
            }
            catch (Exception e) { Debug.LogException(e); }
        }
    }
}
