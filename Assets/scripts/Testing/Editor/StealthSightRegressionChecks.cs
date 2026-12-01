using System;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Run from Tools/Checks/Stealth line of sight, or Unity -executeMethod StealthSightRegressionChecks.Run.
public static class StealthSightRegressionChecks
{
    [MenuItem("Tools/Checks/Stealth line of sight")]
    public static void Run()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
        bool oldBackfaces = Physics.queriesHitBackfaces;
        Mesh mesh = null;
        try
        {
            Physics.queriesHitBackfaces = false;
            var guard = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            var player = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            foreach (var item in new[] { guard, player, wall })
                UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(item, scene);
            // Keep the fixture away from geometry in any currently loaded scene.
            Vector3 offset = new Vector3(10000f, 10000f, 10000f);
            guard.transform.position = offset;
            player.transform.position = offset + Vector3.forward * 10f;
            wall.transform.position = offset + Vector3.forward * 5f;
            wall.transform.localScale = new Vector3(4f, 4f, 0.2f);
            var detector = guard.AddComponent<stealth_detector>();
            detector.player = player;
            var sight = typeof(stealth_detector).GetMethod("HasLineOfSight", BindingFlags.Instance | BindingFlags.NonPublic);
            Action<bool, string> check = (expected, name) =>
            {
                Physics.SyncTransforms();
                bool actual = (bool)sight.Invoke(detector, null);
                if (actual != expected) throw new Exception("Stealth sight regression failed: " + name);
                Debug.Log("Stealth sight PASS: " + name);
            };
            check(false, "solid wall hides player");
            wall.layer = 2;
            check(false, "Ignore Raycast wall still hides player");
            wall.GetComponent<BoxCollider>().isTrigger = true;
            check(true, "trigger does not hide player; own colliders ignored");
            UnityEngine.Object.DestroyImmediate(wall.GetComponent<BoxCollider>());
            mesh = new Mesh();
            mesh.vertices = new[] { new Vector3(-2,-2,0), new Vector3(2,-2,0), new Vector3(2,2,0), new Vector3(-2,2,0) };
            mesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            mesh.RecalculateNormals();
            wall.AddComponent<MeshCollider>().sharedMesh = mesh;
            check(false, "single-sided mesh blocks from back");
            wall.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
            check(false, "single-sided mesh blocks from front");
            wall.SetActive(false);
            check(true, "disabled realm wall does not block");
            wall.SetActive(true);
            wall.transform.position = offset + Vector3.forward * 15f;
            check(true, "wall beyond player does not block");
            Debug.Log("Stealth sight regression checks: ALL PASSED");
        }
        finally
        {
            Physics.queriesHitBackfaces = oldBackfaces;
            EditorSceneManager.CloseScene(scene, true);
            if (mesh != null) UnityEngine.Object.DestroyImmediate(mesh);
        }
    }
}
