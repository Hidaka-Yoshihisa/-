using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;

namespace RedHoodSurvivor.Editor
{
    public static class BuildRedHoodScene
    {
        public static string BuildAndSave()
        {
            string baseline = VisualBaselineSetup.ApplyAndVerify();

            // Remove old gameplay roots if rebuilding
            string[] oldNames = { "GameManagers", "RedHood", "ForestArena", "RedHoodVCam", "GameShellCanvas", "EventSystem" };
            foreach (var n in oldNames)
            {
                var existing = GameObject.Find(n);
                if (existing != null) Object.DestroyImmediate(existing);
            }

            // 1. GameManagers root
            var managers = new GameObject("GameManagers");
            managers.AddComponent<GameLoop>();
            managers.AddComponent<LiveServicesBootstrap>();
            managers.AddComponent<EnemyManager>();
            managers.AddComponent<PickupManager>();
            managers.AddComponent<FeelAndVfxManager>();
            managers.AddComponent<SynthAudioManager>();
            managers.AddComponent<AwakeningSystem>();

            // 2. RedHood player
            var playerGo = new GameObject("RedHood");
            playerGo.transform.position = Vector3.zero;
            var controller = playerGo.AddComponent<RedHoodController>();
            var anim = playerGo.AddComponent<RedHoodAnimator>();
            var rig = RedHoodBuilder.BuildVisual(playerGo.transform);
            anim.BindRig(rig);
            playerGo.AddComponent<AutoAttackController>();
            playerGo.AddComponent<GrazeCounterSystem>();

            // 3. Forest Arena
            var arenaGo = new GameObject("ForestArena");
            arenaGo.AddComponent<ArenaBootstrap>();
            ForestArenaBuilder.BuildArena(arenaGo.transform);

            // 4. Cinemachine 3.x Camera Rig
            ForestArenaBuilder.SetupCameraRig(playerGo.transform);

            // 5. GameShell UI Canvas + EventSystem
            var uiGo = new GameObject("GameShellCanvas");
            uiGo.AddComponent<GameShellUI>();

            var esGo = new GameObject("EventSystem");
            esGo.AddComponent<EventSystem>();
            esGo.AddComponent<InputSystemUIInputModule>();

            var scene = EditorSceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, VisualBaselineSetup.ScenePath);
            AssetDatabase.SaveAssets();

            return $"Scene Built & Saved ({VisualBaselineSetup.ScenePath}) | {baseline} | Player={controller.name}";
        }
    }
}
