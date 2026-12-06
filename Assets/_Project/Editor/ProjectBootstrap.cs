using System.Linq;
using ProjectX.Core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ProjectX.EditorTools
{
    /// <summary>
    /// Generates the whole greybox project from code: materials, meshes, prefabs, data assets and scenes.
    /// Safe to run again at any time. It overwrites what it generated, so move hand-edited scenes or prefabs
    /// out of the generated paths (or stop calling the matching step) once you start editing them by hand.
    /// Batch mode: -executeMethod ProjectX.EditorTools.ProjectBootstrap.RebuildAll
    /// </summary>
    public static class ProjectBootstrap
    {
        [MenuItem("ProjectX/Rebuild Everything")]
        public static void RebuildAll()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            ConfigureLayers();
            Gen.EnsureFolder(Gen.DataDir);
            Gen.EnsureFolder(Gen.SceneDir);

            ArtFactory.BuildMaterials();
            ArtFactory.BuildMeshes();
            DataFactory.BuildCombatData();

            // Prefabs are assembled in an empty scratch scene and saved from there.
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            PrefabFactory.BuildPlayer(DataFactory.Abhimanyu);
            DataFactory.BuildEnemyPrefabs();
            PrefabFactory.BuildArrow();
            PrefabFactory.BuildChariot();
            PrefabFactory.BuildCameraRig();
            PrefabFactory.BuildFateProps();

            DataFactory.BuildConfig();
            AssetDatabase.SaveAssets();

            SceneFactory.BuildAll();
            EditorBuildSettings.scenes = SceneFactory.SceneNames
                .Select(name => new EditorBuildSettingsScene(SceneFactory.PathOf(name), true)).ToArray();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            EditorSceneManager.OpenScene(SceneFactory.PathOf("Boot"));
            Debug.Log("[ProjectX] Rebuild finished: materials, meshes, prefabs, data and 6 scenes.");
        }

        /// <summary>Names physics layers 6 and 7 to match <see cref="Layers"/> and lets them collide.</summary>
        static void ConfigureLayers()
        {
            var assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset");
            if (assets == null || assets.Length == 0)
            {
                Debug.LogError("[ProjectX] TagManager.asset could not be loaded. Layers were not set.");
                return;
            }
            var tagManager = new SerializedObject(assets[0]);
            var layers = tagManager.FindProperty("layers");
            layers.GetArrayElementAtIndex(Layers.Player).stringValue = "Player";
            layers.GetArrayElementAtIndex(Layers.Enemy).stringValue = "Enemy";
            tagManager.ApplyModifiedPropertiesWithoutUndo();
            Physics.IgnoreLayerCollision(Layers.Player, Layers.Enemy, false);
            Physics.IgnoreLayerCollision(Layers.Player, Layers.Player, false);
            Physics.IgnoreLayerCollision(Layers.Enemy, Layers.Enemy, false);
        }
    }
}
