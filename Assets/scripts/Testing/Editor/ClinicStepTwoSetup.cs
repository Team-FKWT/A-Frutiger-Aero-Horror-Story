using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

public static class ClinicStepTwoSetup
{
    private const string NoteName = "Patient Room 01 - medication transfer note";
    private const string EntryPath = "Assets/Evidence/ClinicMedicationTransfer.asset";

    [InitializeOnLoadMethod]
    private static void Prepare()
    {
        EditorApplication.delayCall += ApplyIfNeeded;
        EditorApplication.playModeStateChanged += state =>
        {
            if (state == PlayModeStateChange.EnteredEditMode) EditorApplication.delayCall += ApplyIfNeeded;
        };
    }

    private static void ApplyIfNeeded()
    {
        if (File.Exists("output/clinic-step2-result.txt") || EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().path == "Assets/Scenes/S1_Clinic.unity") Apply();
    }

    [MenuItem("Tools/Clinic/Apply step 2")]
    public static void Apply()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new Exception("Stop Play mode before setting up step 2.");
        var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        if (scene.path != "Assets/Scenes/S1_Clinic.unity") throw new Exception("Open S1_Clinic first.");
        var room = GameObject.Find("Clinic_build.Updated/patient_RoomGRP").transform;
        var cabinet = room.Find("drawer_base6").GetComponent<Renderer>();
        var log = Object.FindAnyObjectByType<EvidenceLog>();
        var reader = Object.FindAnyObjectByType<EvidenceLogUI>();
        if (log == null || reader == null) throw new Exception("The clinic evidence log and reader must be present.");
        var entry = AssetDatabase.LoadAssetAtPath<EvidenceEntry>(EntryPath);
        if (entry == null)
        {
            entry = ScriptableObject.CreateInstance<EvidenceEntry>();
            AssetDatabase.CreateAsset(entry, EntryPath);
        }
        var entryData = new SerializedObject(entry);
        entryData.FindProperty("entryId").stringValue = "clinic.medication-transfer";
        entryData.FindProperty("title").stringValue = "Patient Room 01 - Medication transfer";
        entryData.FindProperty("description").stringValue = "SLEEP CLINIC / PATIENT ROOM 01\nMEDICATION TRANSFER NOTICE\n\nHypnosom is no longer kept in the patient rooms. The remaining supply has been moved to central STORAGE, directly behind the STAFF ROOM.\n\nStorage access requires a staff keycard. The handover note in Patient Room 06 may help you find one.\n\nPlease leave this notice for the next shift.";
        entryData.ApplyModifiedPropertiesWithoutUndo();
        // Register with the shared log so the clue survives reloads and remains available on other floors.
        var audioPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/GameplayAudio.prefab");
        var logData = new SerializedObject(audioPrefab.GetComponent<EvidenceLog>());
        var entries = logData.FindProperty("collectibleEntries");
        bool registered = Enumerable.Range(0, entries.arraySize).Any(i => entries.GetArrayElementAtIndex(i).objectReferenceValue == entry);
        if (!registered)
        {
            entries.arraySize++;
            entries.GetArrayElementAtIndex(entries.arraySize - 1).objectReferenceValue = entry;
            logData.ApplyModifiedPropertiesWithoutUndo();
        }
        var note = GameObject.Find(NoteName);
        if (note == null)
        {
            note = new GameObject(NoteName);
            Undo.RegisterCreatedObjectUndo(note, "Place Room 01 clue");
            note.layer = LayerMask.NameToLayer("Interactable");
            note.transform.position = new Vector3(cabinet.bounds.center.x, cabinet.bounds.max.y + 0.015f, cabinet.bounds.max.z - 0.16f);
            var hitbox = note.AddComponent<BoxCollider>();
            hitbox.size = new Vector3(0.34f, 0.05f, 0.28f);
            var paper = GameObject.CreatePrimitive(PrimitiveType.Cube);
            paper.name = "Medication transfer paper";
            paper.transform.SetParent(note.transform, false);
            paper.transform.localScale = new Vector3(0.34f, 0.012f, 0.28f);
            Object.DestroyImmediate(paper.GetComponent<Collider>());
            const string materialPath = "Assets/Evidence/ClinicCluePaper.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                material.color = new Color(0.97f, 0.94f, 0.79f);
                AssetDatabase.CreateAsset(material, materialPath);
            }
            paper.GetComponent<Renderer>().sharedMaterial = material;
            var lettering = new GameObject("Readable clue label");
            lettering.transform.SetParent(note.transform, false);
            lettering.transform.localPosition = Vector3.up * 0.008f;
            lettering.transform.localRotation = Quaternion.Euler(90f, 90f, 0f);
            var text = lettering.AddComponent<TextMesh>();
            text.text = "SLEEP CLINIC\nMEDICATION TRANSFER\n[E] READ";
            text.anchor = TextAnchor.MiddleCenter;
            text.alignment = TextAlignment.Center;
            text.fontSize = 48;
            text.characterSize = 0.014f;
            text.color = new Color(0.04f, 0.12f, 0.16f);
            var realm = note.AddComponent<RealmDependentObject>();
            var realmData = new SerializedObject(realm);
            realmData.FindProperty("existsIn").enumValueIndex = (int)Realm.Reality;
            realmData.ApplyModifiedPropertiesWithoutUndo();
            note.AddComponent<EvidenceInteraction>();
        }
        var interaction = new SerializedObject(note.GetComponent<EvidenceInteraction>());
        interaction.FindProperty("log").objectReferenceValue = log;
        interaction.FindProperty("entry").objectReferenceValue = entry;
        interaction.FindProperty("reader").objectReferenceValue = reader;
        interaction.ApplyModifiedPropertiesWithoutUndo();

        var roomDoor = room.Find("Patient_roomDoor6").gameObject;
        var door = roomDoor.GetComponent<DoorController>();
        if (door == null) door = Undo.AddComponent<DoorController>(roomDoor);
        door.doorObject = roomDoor;
        door.isLocked = false;
        door.isOpen = false;
        roomDoor.layer = LayerMask.NameToLayer("Interactable");
        PrefabUtility.RecordPrefabInstancePropertyModifications(roomDoor);
        PrefabUtility.RecordPrefabInstancePropertyModifications(door);
        if (GameObject.Find("Patient Room 01 sign") == null)
        {
            var sign = new GameObject("Patient Room 01 sign");
            Undo.RegisterCreatedObjectUndo(sign, "Label Patient Room 01");
            sign.transform.position = roomDoor.transform.position + new Vector3(-0.17f, 1.5f, 0f);
            sign.transform.rotation = Quaternion.Euler(0f, 90f, 0f);
            var text = sign.AddComponent<TextMesh>();
            text.text = "PATIENT ROOM 01";
            text.anchor = TextAnchor.MiddleCenter;
            text.alignment = TextAlignment.Center;
            text.fontSize = 48;
            text.characterSize = 0.045f;
            text.color = new Color(0.1f, 0.65f, 0.8f);
        }
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Physics.SyncTransforms();
        var ray = new Ray(note.transform.position + new Vector3(-0.8f, 0.5f, 0.15f), new Vector3(0.8f, -0.5f, -0.15f));
        if (!Physics.Raycast(ray, out var hit, 5f, 1 << LayerMask.NameToLayer("Interactable")) || hit.collider.gameObject != note)
            throw new Exception("Room 01 note must be reachable by the E raycast.");
        var doorColliders = roomDoor.GetComponentsInChildren<Collider>(true);
        var collisionStates = doorColliders.Select(c => c.enabled).ToArray();
        foreach (var collider in doorColliders) collider.enabled = false;
        Physics.SyncTransforms();
        var blockers = new System.Collections.Generic.HashSet<string>();
        try
        {
            foreach (float offset in new[] { -0.4f, 0f, 0.4f })
            {
                Vector3 bottom = new Vector3(roomDoor.transform.position.x + offset, 0.32f, roomDoor.transform.position.z);
                foreach (var collider in Physics.OverlapCapsule(bottom, bottom + Vector3.up * 1.34f, 0.3f, ~0, QueryTriggerInteraction.Ignore))
                    if (collider.GetComponentInParent<movementController>() == null) blockers.Add(collider.name + " " + collider.GetType().Name);
            }
        }
        finally
        {
            for (int i = 0; i < doorColliders.Length; i++) doorColliders[i].enabled = collisionStates[i];
        }
        if (blockers.Count > 0)
        {
            File.WriteAllText("output/clinic-step2-blockers.txt", string.Join("\n", blockers));
            throw new Exception("Room 01 passage blocked: " + string.Join(", ", blockers));
        }
        Directory.CreateDirectory("output");
        File.WriteAllText("output/clinic-step2-result.txt", "PASS: Room 01 clue placed beside bed; E ray reaches note; reader and evidence references assigned; clue registered for persistent rereading; room door uses aimed interaction.\n" + note.transform.position);
        Debug.Log("Clinic step 2 saved. Ready for playtest.");
    }
}
