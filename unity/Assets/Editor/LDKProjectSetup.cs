#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace LDK.EditorTools
{
    // v4.2.1: the automatic check runs once per Editor session (not after every script
    // reload), never replaces a scene that is open, never removes other build scenes and
    // never changes Player Settings. The menu item stays the explicit, full setup.
    [InitializeOnLoad]
    public static class LDKProjectSetup
    {
        public const string ScenePath="Assets/Scenes/LDK_Main.unity";
        // One company name everywhere. In the Editor and on desktop, PlayerPrefs (the save)
        // are stored under company + product name, so switching it hides existing progress.
        // "LDK" is the value v4.2.0 shipped in ProjectSettings and wrote on every reload.
        public const string CompanyName="LDK";
        public const string ProductName="Long Drive King";
        public const string BundleVersion="4.2.1";
        public const string DevBundleId="app.golfdock.longdriveking.unitydev";
        private const string SessionKey="LDK.ProjectSetup.AutoCheckDone";

        static LDKProjectSetup()
        {
            if(SessionState.GetBool(SessionKey,false))return;
            SessionState.SetBool(SessionKey,true);
            EditorApplication.delayCall+=AutoCheckOnFirstOpen;
        }

        [MenuItem("Tools/Long Drive King/Open Playable Scene")]
        public static void CreateOrOpenScene()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode)return;
            if(SceneManager.GetActiveScene().path!=ScenePath &&
               !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                Debug.Log("LDK: kept your open scene. Nothing was changed.");
                return;
            }
            if(!SceneAssetExists())CreateSceneAsset();
            EnsureSceneInBuildSettings();
            if(SceneManager.GetActiveScene().path!=ScenePath)
                EditorSceneManager.OpenScene(ScenePath,OpenSceneMode.Single);
            ApplyPlayerIdentity();
            Debug.Log("LDK: playable scene ready. Press the Unity Play button. No asset store imports needed.");
        }

        public static void ApplyPlayerIdentity()
        {
            PlayerSettings.companyName=CompanyName;
            PlayerSettings.productName=ProductName;
            PlayerSettings.bundleVersion=BundleVersion;
        }

        private static void AutoCheckOnFirstOpen()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode||EditorApplication.isCompiling||EditorApplication.isUpdating)
            {
                EditorApplication.delayCall+=AutoCheckOnFirstOpen;
                return;
            }
            try
            {
                Scene active=SceneManager.GetActiveScene();
                bool blankUntitled=string.IsNullOrEmpty(active.path)&&!active.isDirty&&SceneManager.sceneCount==1;
                if(!SceneAssetExists())
                {
                    if(!blankUntitled)
                    {
                        Debug.Log("LDK: the playable scene is missing. Use Tools > Long Drive King > Open Playable Scene when you are ready.");
                        return;
                    }
                    CreateSceneAsset();
                }
                EnsureSceneInBuildSettings();
                // Only replace the blank scene Unity shows on a first open; never an open user scene.
                if(blankUntitled && SceneManager.GetActiveScene().path!=ScenePath)
                    EditorSceneManager.OpenScene(ScenePath,OpenSceneMode.Single);
            }
            catch(Exception ex) { Debug.LogError("LDK auto scene check failed. Use Tools > Long Drive King > Open Playable Scene. "+ex); }
        }

        private static bool SceneAssetExists()
        {
            return AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath)!=null;
        }

        private static void CreateSceneAsset()
        {
            // No hand-written Unity scene serialization: the Editor generates a real scene.
            Scene scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            if(!EditorSceneManager.SaveScene(scene,ScenePath))
                throw new Exception("Could not save LDK scene: "+ScenePath);
            AssetDatabase.Refresh();
        }

        // Puts the LDK scene first and enabled, keeping every other build scene the user added.
        private static void EnsureSceneInBuildSettings()
        {
            EditorBuildSettingsScene[] current=EditorBuildSettings.scenes??new EditorBuildSettingsScene[0];
            if(current.Length>0&&current[0].path==ScenePath&&current[0].enabled)return;
            List<EditorBuildSettingsScene> scenes=new List<EditorBuildSettingsScene>();
            scenes.Add(new EditorBuildSettingsScene(ScenePath,true));
            foreach(EditorBuildSettingsScene existing in current)
                if(existing.path!=ScenePath)scenes.Add(existing);
            EditorBuildSettings.scenes=scenes.ToArray();
        }

        [MenuItem("Tools/Long Drive King/Configure iPhone and Android Identifiers")]
        public static void SetIdentifiers()
        {
            PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.iOS,DevBundleId);
            PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Android,DevBundleId);
            PlayerSettings.defaultInterfaceOrientation=UIOrientation.Portrait;
            PlayerSettings.bundleVersion=BundleVersion;
            Debug.Log("LDK bundle IDs set for both mobile platforms. Verify before signing or publishing.");
        }
    }
}
#endif
