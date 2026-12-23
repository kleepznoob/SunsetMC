using System.IO;
using System.Security.Cryptography;
using UnityEditor;
using UnityEngine;
using Zurbax.Core;

namespace Zurbax.EditorTools
{
    /// <summary>ZURBAX > Set the owner password. Only a salted fingerprint of it goes into the project.</summary>
    public sealed class OwnerPassword : EditorWindow
    {
        private const string File = "Assets/Zurbax/Resources/owner.txt";
        private string _one = "", _two = "";

        [MenuItem("ZURBAX/Set the owner password", priority = 41)]
        public static void Open() { OwnerPassword w = GetWindow<OwnerPassword>(true, "Owner password", true); w.minSize = w.maxSize = new Vector2(420, 230); }

        private void OnGUI()
        {
            EditorGUILayout.HelpBox("In the lobby, touch the small button on the side of the computer and type this password to open the owner menu. Use letters, numbers, - or !. Capitals do not matter.\n\nMake it long, and one you use nowhere else. Build the game again after changing it.", MessageType.Info);
            _one = EditorGUILayout.PasswordField("Password", _one); _two = EditorGUILayout.PasswordField("Again", _two);
            string wrong = OwnerLock.Problem(_one); if (wrong == "" && _one != _two) wrong = "The two are not the same.";
            if (_one != "" && wrong != "") EditorGUILayout.HelpBox(wrong, MessageType.Warning);
            using (new EditorGUI.DisabledScope(wrong != ""))
                if (GUILayout.Button("Save", GUILayout.Height(28)))
                {
                    var salt = new byte[16]; using (var r = RandomNumberGenerator.Create()) r.GetBytes(salt);
                    System.IO.File.WriteAllText(File, OwnerLock.Make(_one, salt) + "\n"); AssetDatabase.ImportAsset(File);
                    _one = _two = ""; Debug.Log("ZURBAX: owner password set. Build the game again so it is in there."); Close(); GUIUtility.ExitGUI();
                }
            if (System.IO.File.Exists(File) && GUILayout.Button("Take the password out. Nobody can open the menu then.")) { AssetDatabase.DeleteAsset(File); Close(); GUIUtility.ExitGUI(); }
        }
    }
}
