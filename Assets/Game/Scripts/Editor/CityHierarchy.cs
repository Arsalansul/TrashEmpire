using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TrashEmpire
{
    internal static class CityHierarchy
    {
        [MenuItem("Trash Empire/Organize City")]
        static void Organize()
        {
            var scene = SceneManager.GetActiveScene();
            if (Application.isPlaying || scene.path != "Assets/Game/Scenes/City.unity")
                throw new InvalidOperationException("Open City in Edit Mode.");
            Undo.IncrementCurrentGroup();
            var index = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Organize City");
            try
            {
                Apply(scene, true);
                EditorSceneManager.MarkSceneDirty(scene);
            }
            catch
            {
                Undo.RevertAllDownToGroup(index);
                throw;
            }
            Undo.CollapseUndoOperations(index);
        }

        public static void Apply(Scene scene, bool recordUndo = false)
        {
            var roots = scene.GetRootGameObjects();
            if (roots.Any(go => go.name == "Environment")) return;
            var original = roots.SelectMany(go => go.GetComponentsInChildren<Transform>(true))
                .ToDictionary(t => t, t => t.localToWorldMatrix);
            var shift = roots.Select(go => go.GetComponent<CityShift>()).Single(s => s);
            var folders = new Dictionary<string, Transform>();

            Transform Folder(string path)
            {
                if (folders.TryGetValue(path, out var existing)) return existing;
                int slash = path.LastIndexOf('/');
                var parent = slash < 0 ? null : Folder(path.Substring(0, slash));
                var folder = new GameObject(path.Substring(slash + 1));
                SceneManager.MoveGameObjectToScene(folder, scene);
                folder.transform.SetParent(parent, false);
                if (recordUndo) Undo.RegisterCreatedObjectUndo(folder, "Create group");
                folders.Add(path, folder.transform);
                return folder.transform;
            }

            void Move(Transform child, string path)
            {
                var parent = Folder(path);
                if (recordUndo) Undo.SetTransformParent(child, parent, "Group object");
                else child.SetParent(parent, true);
            }

            void Rename(GameObject go, string name)
            {
                if (recordUndo) Undo.RecordObject(go, "Label object");
                go.name = name;
            }

            Folder("Environment");
            Folder("Gameplay");
            Folder("Characters");
            Folder("Vehicles");
            Folder("Systems");
            Folder("Lighting");
            foreach (var root in roots)
            {
                switch (root.name)
                {
                    case "Main Camera":
                    case "City Shift": Move(root.transform, "Systems"); break;
                    case "Afternoon": Move(root.transform, "Lighting"); break;
                    case "01 Residential loop":
                    case "02 Market square":
                    case "03 Industrial estate":
                    case "04 Airport":
                    case "Green belt":
                        Move(root.transform, "Environment");
                        foreach (var child in root.transform.Cast<Transform>().ToArray())
                        {
                            var path = Category(child.name);
                            if (path != null) Move(child, path);
                            else if (IsScenery(child.name) && child.TryGetComponent<MeshRenderer>(out _))
                            {
                                if (recordUndo) Undo.RecordObject(child.gameObject, "Static scenery");
                                child.gameObject.isStatic = true;
                            }
                            if (child.name == "Build pads") Rename(child.gameObject, "Recycling yard");
                        }
                        break;
                }
            }
            for (int i = 0; i < shift.piles.Length; i++)
                Rename(shift.piles[i], $"Pile {i + 1:00}");
            foreach (var pair in original)
            {
                var current = pair.Key.localToWorldMatrix;
                for (int i = 0; i < 16; i++)
                    if (Mathf.Abs(current[i] - pair.Value[i]) > .0001f)
                        throw new InvalidOperationException("Transform changed: " + pair.Key.name);
            }
        }

        // Unknown additions stay dynamic until explicitly classified.
        internal static bool IsScenery(string name) => name is
            "Ring street" or "North cottages" or "West villas" or "East villas" or "Garden" or
            "Corner services" or "Build pads" or "Plant shell" or "Supply bin" or "Street furniture" or
            "Market lanes" or "Market pallet storage" or "Supermarket facade" or "Shopping carts" or "Sorting works" or
            "Sorting yard" or "Terminal" or "Airfield equipment" or "Canal" or
            "Orchard 00" or "Orchard 00(Clone)" or "Orchard 10" or "Orchard 10(Clone)";

        static string Category(string name) => name switch
        {
            "Collector" or "Assistant" => "Characters",
            "Delivery van" or "Hauler" or "Airport service" => "Vehicles",
            "First five" or "Discarded bags" => "Gameplay/Pickups/Plastic",
            "Cardboard" => "Gameplay/Pickups/Cardboard",
            "Glass" => "Gameplay/Pickups/Glass",
            "Open gates" or "Locked gates" => "Gameplay/Park gates",
            "Recycling kiosk" => "Gameplay/Production",
            "Airliner" => "Gameplay/Dismantling",
            _ when name.StartsWith("Supply ", StringComparison.Ordinal) && name != "Supply bin"
                => "Gameplay/Restock points",
            _ => null
        };
    }
}
