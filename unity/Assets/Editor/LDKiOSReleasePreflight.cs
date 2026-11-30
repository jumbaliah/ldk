#if UNITY_EDITOR
using System;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace LDK.EditorTools
{
    // iOS test-build configuration is explicit. Does not attempt to sign or build on Windows.
    public static class LDKiOSReleasePreflight
    {
        [MenuItem("Tools/Long Drive King/Prepare iOS Development Settings")]
        public static void Prepare()
        {
            LDKProjectSetup.CreateOrOpenScene();
            // Same company/product/version as the setup menu. Changing the company name
            // would move Editor and desktop PlayerPrefs, so existing saves would seem lost.
            LDKProjectSetup.ApplyPlayerIdentity();
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.iOS,
                LDKProjectSetup.DevBundleId);
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.iOS,ScriptingImplementation.IL2CPP);
            PlayerSettings.iOS.buildNumber = "1";
            AssetDatabase.SaveAssets();
            Debug.Log("LDK iOS development settings prepared. Next run Validate iOS Candidate. " +
                "A signed iPhone app still requires Xcode on macOS or an approved cloud builder.");
        }

        [MenuItem("Tools/Long Drive King/Validate iOS Candidate")]
        public static void Validate()
        {
            int checkedItems=0;
            void Require(bool success,string description)
            {
                checkedItems++;
                if(!success)throw new Exception("LDK iOS preflight failed: "+description);
            }
            Require(AssetDatabase.LoadAssetAtPath<Shader>(
                "Assets/Resources/Shaders/LDKVertexTerrain.shader")!=null,"terrain shader");
            Require(AssetDatabase.LoadAssetAtPath<Shader>(
                "Assets/Resources/Shaders/LDKToonLit.shader")!=null,"character toon shader");
            Require(AssetDatabase.LoadAssetAtPath<Shader>(
                "Assets/Resources/Shaders/LDKSoftParticle.shader")!=null,"particle shader");
            Require(AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(
                "Assets/Scenes/LDK_Main.unity")!=null,"playable Unity scene");
            Require(EditorBuildSettings.scenes!=null && EditorBuildSettings.scenes.Length>0,
                "scene in build settings");
            Require(PlayerSettings.defaultInterfaceOrientation==UIOrientation.Portrait,
                "portrait orientation");
            Require(!string.IsNullOrWhiteSpace(
                PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.iOS)),"iOS bundle identifier");
            Require(PlayerSettings.GetScriptingBackend(NamedBuildTarget.iOS)==ScriptingImplementation.IL2CPP,
                "iOS IL2CPP backend");
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
            throw new Exception("LDK iOS preflight failed: legacy UGUI input disabled. " +
                "Use Active Input Handling=Both or Input Manager (Old).");
#endif
            LDKEditorChecks.Run();
            Debug.Log("LDK iOS SOURCE/EDITOR PREFLIGHT PASS ("+checkedItems+" configuration gates). " +
                "Not an iPhone build or runtime certification. Verify fps, crash-free replay, " +
                "safe areas, background/resume and build signing on a real device.");
        }
    }
}
#endif
