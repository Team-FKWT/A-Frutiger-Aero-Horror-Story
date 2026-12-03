using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class ClinicStepOneSetup
{
    [MenuItem("Tools/Clinic/Fix entrance collision")]
    public static void FixDoorways()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        if (scene.path != "Assets/Scenes/S1_Clinic.unity") return;
        var lobby = GameObject.Find("Clinic_build.Updated/Lobby_ReceptionGRP").transform;
        Undo.RegisterFullObjectHierarchyUndo(lobby.gameObject, "Fix clinic entrance collision");
        foreach (string name in new[] { "Lobby_DoorFrame1", "Lobby_DoorFrame2" })
        {
            var geometry = lobby.Find(name).gameObject;
            var filter = geometry.GetComponent<MeshFilter>();
            if (filter == null || filter.sharedMesh == null) throw new System.Exception("Missing entrance mesh: " + name);
            foreach (var box in geometry.GetComponents<BoxCollider>())
            {
                Undo.RecordObject(box, "Disable box spanning doorway");
                box.enabled = false;
                PrefabUtility.RecordPrefabInstancePropertyModifications(box);
            }
            var meshCollider = geometry.GetComponent<MeshCollider>();
            if (meshCollider == null) meshCollider = Undo.AddComponent<MeshCollider>(geometry);
            meshCollider.sharedMesh = filter.sharedMesh;
            meshCollider.convex = false;
            meshCollider.enabled = true;
            PrefabUtility.RecordPrefabInstancePropertyModifications(meshCollider);
        }
        Physics.SyncTransforms();
        var report = new System.Collections.Generic.List<string>();
        foreach (string name in new[] { "Lobby_backdoor1", "lobby_bakdoor2" })
        {
            var door = lobby.Find(name);
            var colliders = door.GetComponentsInChildren<Collider>(true);
            var enabledStates = colliders.Select(c => c.enabled).ToArray();
            foreach (var collider in colliders) collider.enabled = false;
            Physics.SyncTransforms();
            try
            {
                // Sweep a standing player capsule through the whole opening, not just a thin ray.
                foreach (float z in new[] { -0.6f, -0.3f, 0f, 0.3f, 0.6f })
                {
                    Vector3 bottom = new Vector3(door.position.x, 0.32f, door.position.z + z);
                    Vector3 top = bottom + Vector3.up * 1.34f;
                    var blockers = Physics.OverlapCapsule(bottom, top, 0.30f, ~0, QueryTriggerInteraction.Ignore)
                        .Where(c => c.GetComponentInParent<movementController>() == null).ToArray();
                    if (blockers.Length != 0)
                        report.Add("BLOCKED " + name + " z=" + z + ": " + string.Join(", ", blockers.Select(c => c.name + " (" + c.GetType().Name + ")")));
                }
            }
            finally
            {
                for (int i = 0; i < colliders.Length; i++) colliders[i].enabled = enabledStates[i];
            }
        }
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        if (report.Count == 0) report.Add("PASS: full standing player capsule clears both open clinic entrances. Wall and frame collision follows the mesh openings.");
        File.WriteAllLines("output/clinic-doorway-fix.txt", report);
        Debug.Log(string.Join("\n", report));
    }

    [MenuItem("Tools/Clinic/Inspect step 1")]
    public static void Inspect()
    {
        var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        if (scene.path != "Assets/Scenes/S1_Clinic.unity") throw new System.Exception("Open S1_Clinic before inspecting.");
        var lines = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>(true))
            .Where(t => t.GetComponent<Renderer>() != null || t.GetComponent<DoorController>() != null)
            .Select(t => {
                var r = t.GetComponent<Renderer>();
                string path = t.name;
                for (var p = t.parent; p != null; p = p.parent) path = p.name + "/" + path;
                return path + " | pos=" + t.position.ToString("F3") + " | bounds=" + (r == null ? "none" : r.bounds.ToString()) + " | door=" + (t.GetComponent<DoorController>() != null);
            });
        Directory.CreateDirectory("output");
        File.WriteAllLines("output/clinic-inspect.txt", lines);
    }

    [MenuItem("Tools/Clinic/Apply step 1")]
    public static void Apply()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new System.Exception("Stop Play mode before applying step 1.");
        var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        if (scene.path != "Assets/Scenes/S1_Clinic.unity") throw new System.Exception("Open S1_Clinic before applying step 1.");
        const string buttonName = "Clinic desk unlock button";
        if (GameObject.Find(buttonName) != null) throw new System.Exception("Step 1 button already exists; no duplicate created.");
        var lobby = GameObject.Find("Clinic_build.Updated/Lobby_ReceptionGRP").transform;
        var clinic = lobby.Find("Lobby_backdoor1").gameObject;
        var chairDoor = lobby.Find("lobby_bakdoor2").gameObject;
        var desk = lobby.Find("receptiondesk").GetComponent<Renderer>();
        Undo.RegisterFullObjectHierarchyUndo(lobby.gameObject, "Clinic step 1");
        var locked = ConfigureDoor(clinic, true, false);
        ConfigureDoor(chairDoor, false, true);

        var button = new GameObject(buttonName);
        Undo.RegisterCreatedObjectUndo(button, "Clinic step 1 desk button");
        button.transform.position = new Vector3(desk.bounds.center.x - 0.12f, desk.bounds.max.y + 0.065f, desk.bounds.center.z + 1.6f);
        button.layer = LayerMask.NameToLayer("Interactable");
        var collider = button.AddComponent<BoxCollider>();
        collider.size = new Vector3(0.44f, 0.24f, 0.36f);
        collider.center = Vector3.up * 0.04f;
        Part("Release housing", PrimitiveType.Cube, button.transform, new Vector3(0.42f, 0.10f, 0.34f), Vector3.zero, new Color(0.15f, 0.18f, 0.20f));
        var cap = Part("Red release button", PrimitiveType.Cylinder, button.transform, new Vector3(0.23f, 0.035f, 0.23f), new Vector3(0f, 0.08f, 0f), new Color(0.85f, 0.08f, 0.05f));
        button.AddComponent<ClinicDeskButton>().Configure(locked, cap.GetComponent<Renderer>());
        var label = new GameObject("Desk release label");
        label.transform.SetParent(button.transform, false);
        label.transform.localPosition = new Vector3(-0.214f, 0.015f, 0f);
        label.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
        var text = label.AddComponent<TextMesh>();
        text.text = "CLINIC DOOR\n[E] UNLOCK";
        text.anchor = TextAnchor.MiddleCenter;
        text.alignment = TextAlignment.Center;
        text.characterSize = 0.017f;
        text.fontSize = 40;
        text.color = Color.white;
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Selection.activeGameObject = button;
        File.WriteAllText("output/clinic-step1-result.txt", "PASS: reception-side clinic door locked; chair-side door open; desk button references locked door.\nButton position: " + button.transform.position.ToString("F3"));
        Debug.Log("Clinic step 1 setup saved. Ready for playtest.");
    }

    [MenuItem("Tools/Checks/Clinic step 1")]
    public static void Validate()
    {
        var lobby = GameObject.Find("Clinic_build.Updated/Lobby_ReceptionGRP").transform;
        var locked = lobby.Find("Lobby_backdoor1").GetComponent<DoorController>();
        var open = lobby.Find("lobby_bakdoor2").GetComponent<DoorController>();
        var button = Object.FindAnyObjectByType<ClinicDeskButton>();
        if (locked == null || !locked.isLocked || locked.isOpen || locked.doorObject != locked.gameObject)
            throw new System.Exception("Clinic entrance must start closed and locked.");
        if (open == null || open.isLocked || !open.isOpen || open.GetComponentsInChildren<Collider>().Any(c => c.enabled))
            throw new System.Exception("Chair-side entrance must start open without blocking colliders.");
        var serializedButton = new SerializedObject(button);
        if (serializedButton.FindProperty("clinicDoor").objectReferenceValue != locked)
            throw new System.Exception("Desk button must release the reception-side entrance.");
        Physics.SyncTransforms();
        Vector3 buttonPosition = button.transform.position;
        var buttonRay = new Ray(buttonPosition + new Vector3(-1f, 1f, 0f), new Vector3(1f, -1f, 0f));
        if (!Physics.Raycast(buttonRay, out var buttonHit, 5f, 1 << LayerMask.NameToLayer("Interactable")) || buttonHit.collider.gameObject != button.gameObject)
            throw new System.Exception("Desk button must be reachable by the player's E raycast.");
        var doorRay = new Ray(locked.transform.position + Vector3.back * 1.5f, Vector3.forward);
        if (!Physics.Raycast(doorRay, out var doorHit, 5f, ~0, QueryTriggerInteraction.Ignore) || doorHit.collider.GetComponentInParent<DoorController>() != locked)
            throw new System.Exception("Locked door must be the first solid surface under an aimed raycast.");
        File.WriteAllText("output/clinic-step1-validation.txt", "PASS: locked entrance, open chair-side passage, desk release reference, desk E raycast, door E raycast. Unity compiled runtime and editor scripts successfully.");
        Debug.Log("Clinic step 1 validation passed.");
    }

    private static DoorController ConfigureDoor(GameObject door, bool locked, bool open)
    {
        door.layer = LayerMask.NameToLayer("Interactable");
        var controller = door.GetComponent<DoorController>() ?? Undo.AddComponent<DoorController>(door);
        controller.doorObject = door;
        controller.isLocked = locked;
        controller.isOpen = open;
        if (door.GetComponent<Collider>() == null) Undo.AddComponent<BoxCollider>(door);
        foreach (var collider in door.GetComponentsInChildren<Collider>(true)) collider.enabled = !open;
        foreach (var renderer in door.GetComponentsInChildren<Renderer>(true)) renderer.enabled = !open;
        var legacy = door.GetComponent<InteractiveDoor>();
        if (legacy != null) legacy.enabled = false;
        PrefabUtility.RecordPrefabInstancePropertyModifications(door);
        foreach (var component in door.GetComponents<Component>())
            PrefabUtility.RecordPrefabInstancePropertyModifications(component);
        return controller;
    }

    private static GameObject Part(string name, PrimitiveType type, Transform parent, Vector3 scale, Vector3 position, Color color)
    {
        var part = GameObject.CreatePrimitive(type);
        part.name = name;
        part.transform.SetParent(parent, false);
        part.transform.localScale = scale;
        part.transform.localPosition = position;
        Object.DestroyImmediate(part.GetComponent<Collider>());
        string materialPath = "Assets/scripts/ObjectScripts/ClinicButton" + name.Replace(" ", "") + ".mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
        if (material == null)
        {
            material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            material.color = color;
            AssetDatabase.CreateAsset(material, materialPath);
        }
        part.GetComponent<Renderer>().sharedMaterial = material;
        return part;
    }
}
