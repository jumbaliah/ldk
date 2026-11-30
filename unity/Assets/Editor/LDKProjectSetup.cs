#if UNITY_EDITOR
using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace LDK.EditorTools
{
    [InitializeOnLoad]
    public static class LDKProjectSetup
    {
        private const string ScenePath="Assets/Scenes/LDK_Main.unity";
        static LDKProjectSetup() { EditorApplication.delayCall+=EnsureScene; }

        [MenuItem("Tools/Long Drive King/Open Playable Scene")]
        public static void CreateOrOpenScene()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)return;
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath)==null)
            {
                // No broken hand-written Unity scene serialization: the editor generates a real scene.
                Scene scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
                if(!EditorSceneManager.SaveScene(scene,ScenePath))
                    throw new Exception("Could not save LDK scene: "+ScenePath);
                AssetDatabase.Refresh();
            }
            EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(ScenePath,true)};
            if (SceneManager.GetActiveScene().path!=ScenePath)
                EditorSceneManager.OpenScene(ScenePath,OpenSceneMode.Single);
            PlayerSettings.companyName="LDK";
            PlayerSettings.productName="Long Drive King";
            PlayerSettings.bundleVersion="4.2.0";
            Debug.Log("LDK: playable scene ready. Press the Unity Play button. No asset store imports needed.");
        }
        private static void EnsureScene()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode||EditorApplication.isCompiling||EditorApplication.isUpdating)
            {
                EditorApplication.delayCall+=EnsureScene;
                return;
            }
            try { CreateOrOpenScene(); }
            catch(Exception ex) { Debug.LogError("LDK auto scene setup failed. Use Tools > Long Drive King > Open Playable Scene. "+ex); }
        }
        [MenuItem("Tools/Long Drive King/Configure iPhone and Android Identifiers")]
        public static void SetIdentifiers()
        {
            PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.iOS,"app.golfdock.longdriveking.unitydev");
            PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Android,"app.golfdock.longdriveking.unitydev");
            PlayerSettings.defaultInterfaceOrientation=UIOrientation.Portrait;
            PlayerSettings.bundleVersion="4.2.0";
            Debug.Log("LDK bundle IDs set for both mobile platforms. Verify before signing or publishing.");
        }
    }
}
#endif
