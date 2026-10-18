using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AssetImporters;
using UnityEngine;
using Object = UnityEngine.Object;

namespace PeartreeGames.Topiary.Unity.Editor
{
    [ScriptedImporter(3, "topi")]
    public class TopiScriptedImporter : ScriptedImporter
    {
        private static readonly Regex IncludeRegex = new(@"^\s*include\s+""([^""]+)""", RegexOptions.Multiline);

        [SerializeField] private Library.Severity severity = Library.Severity.Error;
        public override void OnImportAsset(AssetImportContext ctx)
        {
            using var streamReader = new StreamReader(ctx.assetPath, Encoding.UTF8);
            var text = streamReader.ReadToEnd();
            // Included files compile into this one, so an edit to any of them, however deep, reimports it.
            DependOnIncludes(ctx, ctx.assetPath, text, new HashSet<string> { ctx.assetPath });
            var fileName = Path.GetFileName(ctx.assetPath);
            var icon = Resources.Load<Texture2D>("topi");
            var byteIcon = Resources.Load<Texture2D>("byte");
            if (string.IsNullOrEmpty(text))
            {
                var empty = new TextAsset(text);
                ctx.AddObjectToAsset("main", empty, icon);
                ctx.SetMainObject(empty);
                return;
            }
            
            var log = Logger(ctx, severity);
            var logPtr =  Marshal.GetFunctionPointerForDelegate(log);
            Object asset;
            try
            {
                var absPath = Application.dataPath[..^6] + ctx.assetPath;
                var size = Library.calculateCompileSize(absPath, logPtr, severity);
                if (size == UIntPtr.Zero) throw new InvalidDataException("Compilation failed, see errors above.");
                var output = new byte[(int)size];
                if (Library.compile(absPath, output, size, logPtr, severity) == UIntPtr.Zero)
                    throw new InvalidDataException("Compilation failed, see errors above.");
                 
                using var memStream = new MemoryStream(output);
                using var reader = new BinaryReader(memStream);

                var identifier = $"{fileName}.byte";
                asset = ScriptableObject.CreateInstance<ByteData>();
                asset.name = identifier;
                var bytedata = (ByteData)asset;
                bytedata.bytes = output;

                reader.BaseStream.Position = 0;
                bytedata.Parse(reader);
                bytedata.translations = Translations(ctx);
                if (bytedata.Boughs.Count == 0)
                {
                    var empty = new TextAsset(text);
                    ctx.AddObjectToAsset("main", empty, icon);
                    ctx.SetMainObject(empty);
                    return;
                }
                
                ctx.AddObjectToAsset("main", asset, byteIcon);
                ctx.SetMainObject(asset);
                
                var guid = AssetDatabase.GUIDFromAssetPath(ctx.assetPath);
                var settings = AddressableAssetSettingsDefaultObject.Settings;
                settings.AddLabel("Topiary");
                settings.AddLabel("Topi");
                var group = settings.FindGroup("Topiary") ?? settings.CreateGroup("Topiary", false,
                    false,
                    false, settings.DefaultGroup.Schemas);
                var entry = settings.FindAssetEntry(guid.ToString());
                if (entry != null && entry.parentGroup == group) return;
                
                var addressable = settings.CreateOrMoveEntry(guid.ToString(), group);
                addressable.address = fileName;
                addressable.SetLabel("Topiary", true);
                addressable.SetLabel("Topi", true);
                EditorUtility.SetDirty(settings);
            }
            catch (Exception e)
            {
                ctx.LogImportError($"Failed to import {ctx.assetPath}: {e}");
                asset = new TextAsset(text);
                icon = Resources.Load<Texture2D>("error");
                ctx.AddObjectToAsset("main", asset, icon);
                ctx.SetMainObject(asset);
            }
        }

        private static void DependOnIncludes(AssetImportContext ctx, string path, string text, HashSet<string> seen)
        {
            var folder = Path.GetDirectoryName(path)!;
            foreach (Match match in IncludeRegex.Matches(text))
            {
                var full = Path.GetFullPath(Path.Combine(folder, match.Groups[1].Value));
                var include = Path.GetRelativePath(Directory.GetCurrentDirectory(), full).Replace('\\', '/');
                if (!seen.Add(include) || !File.Exists(full)) continue;
                ctx.DependsOnSourceAsset(include);
                DependOnIncludes(ctx, include, File.ReadAllText(full), seen);
            }
        }

        // `topi loc generate <entry>.topi --folder <entry>.locales` writes <entry>.<locale>.topil files
        private static ByteData.Translation[] Translations(AssetImportContext ctx)
        {
            var folder = Path.Combine(Path.GetDirectoryName(ctx.assetPath)!,
                Path.GetFileNameWithoutExtension(ctx.assetPath) + ".locales");
            if (!Directory.Exists(folder)) return Array.Empty<ByteData.Translation>();
            return Directory.GetFiles(folder, "*.topil").Select(path =>
            {
                ctx.DependsOnSourceAsset(path.Replace('\\', '/'));
                var name = Path.GetFileNameWithoutExtension(path);
                return new ByteData.Translation { locale = name[(name.LastIndexOf('.') + 1)..], bytes = File.ReadAllBytes(path) };
            }).ToArray();
        }

        private static Delegates.OutputLogDelegate Logger(AssetImportContext ctx,
            Library.Severity ctxSeverity) =>
            (str, severity) =>
            {
                try
                {
                    var msg = str.Value;
                    switch (severity)
                    {
                        case Library.Severity.Debug when ctxSeverity <= Library.Severity.Debug:
                        case Library.Severity.Info when ctxSeverity >= Library.Severity.Info:
                            Debug.Log(msg);
                            break;
                        case Library.Severity.Warn when ctxSeverity >= Library.Severity.Warn:
                            ctx.LogImportWarning(msg);
                            break;
                        case Library.Severity.Error:
                            ctx.LogImportError(msg);
                            break;
                    }
                }
                catch (Exception e) { Debug.LogException(e); }
            };
    }
}