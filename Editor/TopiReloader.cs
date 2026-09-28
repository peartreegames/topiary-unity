using System.Linq;
using UnityEditor;

namespace PeartreeGames.Topiary.Unity.Editor
{
    internal class TopiReloader : AssetPostprocessor
    {
        private static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved,
            string[] movedFrom)
        {
            if (EditorApplication.isPlaying && imported.Any(path => path.EndsWith(".topi"))) Dialogue.Invalidate();
        }
    }
}
