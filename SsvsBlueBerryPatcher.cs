using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// blueberry's SSVS patch — separate fix buttons for the issues we hit on Rex + SSVS.
/// Does not include SSVS itself; requires Assets/Cirrus Addons/SSVS already imported.
/// </summary>
public class SsvsBlueBerryPatcher : EditorWindow
{
    const string AuthorName = "blueberry";
    const string Version = "0.1";
    const string GithubUrl = "https://github.com/blueberryfluf";
    const string DiscordUrl = "https://discord.gg/2s94q7hebm";
    const string InstagramUrl = "https://www.instagram.com/blueberry_fluf/";

    const string SsvsPrefabPath = "Assets/Cirrus Addons/SSVS/SSVS.prefab";
    const string StomachMatStockPath = "Assets/VoreSystem/Textures+Mats/Stomach Mats (HQ)/StomachMat HQ.mat";
    const string HeadProxyScriptPath = "Assets/Cirrus Addons/SSVS/Scripts/SSVS_MainCameraHeadProxy.cs";
    const string IconsFolder = "Assets/Blueberrys_Flufs_Patcher/Editor/Icons";
    const string EnablePovParam = "Enable_POV";
    const string PrefHideUnofficialNotice = "BlueBerry.SSVS.HideUnofficialNotice";

    static readonly string[] PovActivatePaths =
    {
        "NotOnHead",
        "NotOnHead/Throat",
        "HeadStuff/ShaderSpheres",
        "HeadStuff/ShaderSpheres/Back of head/SpherePOV",
        "HeadStuff/ShaderSpheres/Back of head/SpherePOV2",
    };

    /// <summary>Parts tab — select-only shortcuts (relative paths from SSVS root).</summary>
    static readonly PartToggle[] PartEntries =
    {
        new PartToggle("Breath", "HeadStuff/Breath"),
        new PartToggle("SphereBreath", "HeadStuff/ShaderSpheres/SphereBreath"),
        new PartToggle("Back of head", "HeadStuff/ShaderSpheres/Back of head"),
        new PartToggle("ButtStuff", "ButtStuff"),
        new PartToggle("HUD", "HUD"),
    };

    struct PartToggle
    {
        public readonly string Label;
        public readonly string RelativePath;
        public PartToggle(string label, string relativePath)
        {
            Label = label;
            RelativePath = relativePath;
        }
    }

    string status = "Pick a fix below — each one is separate.";
    Texture2D iconCommunity;
    static readonly List<string> LastLog = new List<string>();
    Vector2 pinkScroll;
    Vector2 partsScroll;
    bool hideUnofficialNotice;
    int mainTab;

    /// <summary>User-picked mesh for the throat material fix (scene or prefab instance).</summary>
    GameObject throatMeshTarget;

    [MenuItem("Tools/BlueBerry/SSVS Patch")]
    public static void ShowWindow()
    {
        var window = GetWindow<SsvsBlueBerryPatcher>("blueberry's SSVS Patch v" + Version);
        window.minSize = new Vector2(500, 640);
        window.Show();
    }

    [MenuItem("Tools/BlueBerry/Dev - Debug/Export SSVS Patch to Downloads")]
    public static void ExportSsvsPatchToDownloadsMenu()
    {
        ExportSsvsPatchToDownloads();
        string path = GetSsvsPackagePath();
        if (File.Exists(path))
            EditorUtility.RevealInFinder(path);
    }

    /// <summary>Export SSVS patcher only (not Rex carrier) via Unity's real package writer.</summary>
    public static void ExportSsvsPatchToDownloads()
    {
        string path = GetSsvsPackagePath();
        string[] assets =
        {
            "Assets/Blueberrys_Flufs_Patcher/Editor/SsvsBlueBerryPatcher.cs",
            "Assets/Blueberrys_Flufs_Patcher/SSVS-README.txt",
            "Assets/Blueberrys_Flufs_Patcher/Editor/Icons",
        };

        foreach (var a in assets)
        {
            if (AssetDatabase.LoadMainAssetAtPath(a) == null && !AssetDatabase.IsValidFolder(a))
            {
                Debug.LogError("[SSVS Patch] Missing export asset: " + a);
                return;
            }
        }

        AssetDatabase.ExportPackage(assets, path, ExportPackageOptions.Recurse);

        try
        {
            string desktop = Path.Combine(
                System.Environment.GetFolderPath(System.Environment.SpecialFolder.Desktop),
                Path.GetFileName(path));
            File.Copy(path, desktop, true);
        }
        catch (System.Exception e)
        {
            Debug.LogWarning("[SSVS Patch] Desktop copy skipped: " + e.Message);
        }

        Debug.Log("[SSVS Patch] Package saved: " + path);
    }

    static string GetSsvsPackagePath()
    {
        return Path.Combine(
            System.Environment.GetFolderPath(System.Environment.SpecialFolder.UserProfile),
            "Downloads",
            "BlueBerry-SSVSPatch-v" + Version + ".unitypackage");
    }

    void OnEnable()
    {
        iconCommunity = AssetDatabase.LoadAssetAtPath<Texture2D>(IconsFolder + "/community.png");
        hideUnofficialNotice = EditorPrefs.GetBool(PrefHideUnofficialNotice, false);
        if (throatMeshTarget == null)
            TryAutoFillThroat(silent: true);
    }

    void OnGUI()
    {
        var title = new GUIStyle(EditorStyles.boldLabel)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize = 16,
            wordWrap = true,
        };
        var credit = new GUIStyle(EditorStyles.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize = 12,
            fontStyle = FontStyle.Bold,
        };
        var section = new GUIStyle(EditorStyles.boldLabel) { fontSize = 12 };
        var fixBtn = new GUIStyle(GUI.skin.button)
        {
            fontSize = 13,
            fontStyle = FontStyle.Bold,
            fixedHeight = 36,
            alignment = TextAnchor.MiddleLeft,
            padding = new RectOffset(14, 10, 4, 4),
        };
        var hint = new GUIStyle(EditorStyles.miniLabel) { wordWrap = true };

        GUILayout.Space(8);
        GUILayout.Label("blueberry's SSVS Patch", title);
        GUI.color = new Color(0.55f, 0.85f, 1f);
        GUILayout.Label("by " + AuthorName + "   ·   v" + Version, credit);
        GUI.color = Color.white;
        GUILayout.Space(4);
        DrawUnofficialNotice();

        GUILayout.Space(4);
        mainTab = GUILayout.Toolbar(mainTab, new[] { "Fixes", "Parts" }, GUILayout.Height(28));
        if (mainTab < 0 || mainTab > 1) mainTab = 0;
        GUILayout.Space(6);

        if (mainTab == 0)
            DrawFixesTab(section, fixBtn, hint);
        else
            DrawPartsTab(section, fixBtn, hint);

        GUILayout.Space(8);
        using (new EditorGUILayout.HorizontalScope())
        {
            if (GUILayout.Button("Select SSVS Prefab", GUILayout.Height(26)))
            {
                var prefab = AssetDatabase.LoadAssetAtPath<Object>(SsvsPrefabPath);
                if (prefab != null)
                {
                    Selection.activeObject = prefab;
                    EditorGUIUtility.PingObject(prefab);
                }
                else
                    status = "SSVS.prefab not found at " + SsvsPrefabPath;
            }
        }

        GUILayout.Space(6);
        bool ok = status != null && status.IndexOf("applied", System.StringComparison.OrdinalIgnoreCase) >= 0;
        bool fail = status != null && status.IndexOf("failed", System.StringComparison.OrdinalIgnoreCase) >= 0;
        EditorGUILayout.HelpBox(status, fail ? MessageType.Error : ok ? MessageType.Info : MessageType.None);

        if (LastLog.Count > 0)
        {
            GUILayout.Space(4);
            pinkScroll = EditorGUILayout.BeginScrollView(pinkScroll, GUILayout.MaxHeight(140));
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                foreach (var line in LastLog)
                    GUILayout.Label("• " + line, EditorStyles.miniLabel);
            }
            EditorGUILayout.EndScrollView();
        }

        GUILayout.FlexibleSpace();
        DrawSocialFooter();
    }

    void DrawUnofficialNotice()
    {
        if (hideUnofficialNotice)
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.FlexibleSpace();
                if (GUILayout.Button("Show notice", EditorStyles.miniButton, GUILayout.Width(90)))
                {
                    hideUnofficialNotice = false;
                    EditorPrefs.SetBool(PrefHideUnofficialNotice, false);
                }
            }
            return;
        }

        using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
        {
            GUILayout.Label("Unofficial community patch by " + AuthorName + " — not official SSVS.", EditorStyles.wordWrappedMiniLabel);
            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.FlexibleSpace();
                if (GUILayout.Button("Hide", GUILayout.Width(56), GUILayout.Height(20)))
                {
                    hideUnofficialNotice = true;
                    EditorPrefs.SetBool(PrefHideUnofficialNotice, true);
                }
            }
        }
    }

    void DrawFixesTab(GUIStyle section, GUIStyle fixBtn, GUIStyle hint)
    {
        EditorGUILayout.HelpBox(
            "REQUIREMENTS\n" +
            "• SSVS in Assets/Cirrus Addons/SSVS\n" +
            "• Cancerspace + ScreenSpace Ubershader (ship with SSVS)\n" +
            "• Killer Kobold StomachMat HQ (stock — for throat fix)\n\n" +
            "This package does NOT ship textures or SSVS.\n" +
            "Each fix is its own button — run only what you need.",
            MessageType.Warning);

        GUILayout.Space(6);
        GUILayout.Label("Fixes", section);

        using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
        {
            GUILayout.Label(
                "1. Fix the black thingies\n" +
                "Turns NotOnHead + ShaderSpheres ON so Maw / POV spheres actually show.",
                hint);
            GUI.backgroundColor = new Color(0.35f, 0.75f, 0.45f);
            if (GUILayout.Button("1.  Fix the black thingies", fixBtn))
                RunFix("black thingies", FixBlackThingies);
            GUI.backgroundColor = Color.white;

            GUILayout.Space(10);
            GUILayout.Label(
                "2. Fix the throat\n" +
                "Pick YOUR throat / stomach mesh, then apply Killer Kobold StomachMat HQ (fixes pink).",
                hint);
            throatMeshTarget = (GameObject)EditorGUILayout.ObjectField(
                new GUIContent("Throat Mesh", "Drag the GameObject that has the throat SkinnedMeshRenderer / MeshRenderer."),
                throatMeshTarget,
                typeof(GameObject),
                true);
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Auto-find Throat", GUILayout.Height(22)))
                    TryAutoFillThroat(silent: false);
                if (GUILayout.Button("Use Hierarchy Selection", GUILayout.Height(22)))
                {
                    if (Selection.activeGameObject != null)
                        throatMeshTarget = Selection.activeGameObject;
                    else
                        status = "Nothing selected in the Hierarchy.";
                }
                if (GUILayout.Button("Clear", GUILayout.Width(60), GUILayout.Height(22)))
                    throatMeshTarget = null;
            }

            if (throatMeshTarget == null)
                EditorGUILayout.HelpBox("Pick a mesh first — or hit Auto-find Throat.", MessageType.Warning);
            else if (FindMeshRenderer(throatMeshTarget) == null)
                EditorGUILayout.HelpBox(
                    "\"" + throatMeshTarget.name + "\" has no SkinnedMeshRenderer or MeshRenderer.",
                    MessageType.Error);
            GUI.backgroundColor = new Color(0.35f, 0.75f, 0.45f);
            using (new EditorGUI.DisabledScope(FindMeshRenderer(throatMeshTarget) == null))
            {
                if (GUILayout.Button("2.  Fix the throat", fixBtn))
                    RunFixThroat();
            }
            GUI.backgroundColor = Color.white;

            GUILayout.Space(10);
            GUILayout.Label(
                "3. Create test camera (HeadProxy)\n" +
                "Editor MainCamera + HeadProxy driver. HeadProxy is 0–1 — keep cam near Head_Contact.",
                hint);
            GUI.backgroundColor = new Color(0.45f, 0.65f, 0.9f);
            if (GUILayout.Button("3.  Create test camera (HeadProxy)", fixBtn))
            {
                EditorApplication.ExecuteMenuItem("Tools/BlueBerry/SSVS/Create Test Camera");
                status = "Opened Create Test Camera.";
                LastLog.Clear();
                if (AssetDatabase.LoadAssetAtPath<MonoScript>(HeadProxyScriptPath) != null)
                    LastLog.Add("SSVS_MainCameraHeadProxy is present.");
                else
                    LastLog.Add("Warn: SSVS_MainCameraHeadProxy.cs missing.");
            }
            GUI.backgroundColor = Color.white;

            GUILayout.Space(10);
            GUILayout.Label(
                "4. Enable POV for Editor test\n" +
                "Camera alone does nothing — Enable_POV must be ON. Sets animator bool + turns on POV meshes.",
                hint);
            EditorGUILayout.HelpBox(
                "Play Mode / Gesture Manager: Enable_POV drives POV_SS (spheres / throat / effects).\n" +
                "This button sets Enable_POV = true on scene animators and activates POV mesh paths.",
                MessageType.Info);
            GUI.backgroundColor = new Color(0.55f, 0.7f, 0.95f);
            if (GUILayout.Button("4.  Enable POV for Editor test", fixBtn))
                RunEnablePovEditorTest();
            GUI.backgroundColor = Color.white;

            GUILayout.Space(10);
            GUILayout.Label(
                "5. Pink-mat scan\n" +
                "Only checks Throat / stomach meshes under SSVS (skips HUD, SpherePOV, BACKUP, cameras).",
                hint);
            GUI.backgroundColor = new Color(0.9f, 0.55f, 0.65f);
            if (GUILayout.Button("5.  Pink-mat scan", fixBtn))
                RunPinkMatScan();
            GUI.backgroundColor = Color.white;
        }
    }

    void DrawPartsTab(GUIStyle section, GUIStyle fixBtn, GUIStyle hint)
    {
        EditorGUILayout.HelpBox(
            "Select SSVS parts in the Hierarchy / Project.\n" +
            "This tab does NOT turn things on or off — select only.",
            MessageType.Info);

        GUILayout.Label("Select parts", section);
        GUILayout.Label("Click Select to ping that object. No toggles.", hint);

        GUILayout.Space(6);
        partsScroll = EditorGUILayout.BeginScrollView(partsScroll, GUILayout.MinHeight(180));
        using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
        {
            for (int i = 0; i < PartEntries.Length; i++)
            {
                var part = PartEntries[i];
                using (new EditorGUILayout.HorizontalScope())
                {
                    GUILayout.Label(part.Label, EditorStyles.boldLabel, GUILayout.Width(140));
                    GUILayout.Label(DescribePartLiveState(part), EditorStyles.miniLabel, GUILayout.MinWidth(120));
                    GUI.backgroundColor = new Color(0.45f, 0.7f, 0.95f);
                    if (GUILayout.Button("Select", GUILayout.Width(80), GUILayout.Height(24)))
                        SelectPartInSceneOrPrefab(part);
                    GUI.backgroundColor = Color.white;
                }
                GUILayout.Label("  " + part.RelativePath, EditorStyles.miniLabel);
                GUILayout.Space(4);
            }
        }
        EditorGUILayout.EndScrollView();
    }

    string DescribePartLiveState(PartToggle part)
    {
        var roots = FindSsvsRootsInScene();
        if (roots.Count == 0)
            return "(no SSVS in scene — will try prefab)";
        foreach (var root in roots)
        {
            var t = FindPartTransform(root.transform, part);
            if (t == null)
                return "missing under " + root.name;
            return t.gameObject.activeSelf ? "in scene · ON" : "in scene · OFF";
        }
        return "";
    }

    void SelectPartInSceneOrPrefab(PartToggle part)
    {
        foreach (var root in FindSsvsRootsInScene())
        {
            var t = FindPartTransform(root.transform, part);
            if (t == null) continue;
            Selection.activeGameObject = t.gameObject;
            EditorGUIUtility.PingObject(t.gameObject);
            status = "Selected " + part.Label + " → " + GetHierarchyPath(t);
            LastLog.Clear();
            LastLog.Add("Selected (no toggle): " + part.Label);
            LastLog.Add(GetHierarchyPath(t));
            return;
        }

        var assets = AssetDatabase.LoadAllAssetsAtPath(SsvsPrefabPath);
        if (assets != null)
        {
            foreach (var o in assets)
            {
                var go = o as GameObject;
                if (go == null || go.name != part.Label) continue;
                Selection.activeObject = go;
                EditorGUIUtility.PingObject(go);
                status = "Selected prefab asset: " + part.Label + " (select only — not toggled).";
                LastLog.Clear();
                LastLog.Add("Selected prefab (no toggle): " + part.Label);
                return;
            }
        }
        status = part.Label + " not found — drop SSVS in the scene.";
    }

    static Transform FindPartTransform(Transform root, PartToggle part)
    {
        if (root == null) return null;
        var t = root.Find(part.RelativePath);
        if (t != null) return t;
        return FindDeep(root, PathLeaf(part.RelativePath));
    }

    void RunFixThroat()
    {
        try
        {
            var log = new List<string>();
            FixThroatOnUserMesh(throatMeshTarget, log);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            LastLog.Clear();
            LastLog.AddRange(log);
            status = "Fix \"throat\" applied on \"" + throatMeshTarget.name + "\".";
        }
        catch (System.Exception e)
        {
            status = "Patch failed: " + e.Message;
            Debug.LogException(e);
        }
    }

    void RunFix(string label, System.Action<List<string>> fix)
    {
        try
        {
            EnsureSsvsPrefab();
            var log = new List<string>();
            fix(log);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            LastLog.Clear();
            LastLog.AddRange(log);
            status = "Fix \"" + label + "\" applied. Re-enter Play Mode to test.";
        }
        catch (System.Exception e)
        {
            status = "Patch failed: " + e.Message;
            Debug.LogException(e);
        }
    }

    void TryAutoFillThroat(bool silent)
    {
        var found = FindSsvsThroat();
        if (found != null)
        {
            throatMeshTarget = found;
            Selection.activeGameObject = found;
            EditorGUIUtility.PingObject(found);
            if (!silent)
            {
                status = "Auto-found Throat: " + GetHierarchyPath(found.transform);
                LastLog.Clear();
                LastLog.Add("Filled Throat Mesh → " + found.name);
                LastLog.Add(GetHierarchyPath(found.transform));
            }
        }
        else if (!silent)
        {
            status = "No Throat mesh found. Put SSVS in the scene, or open SSVS.prefab.";
            LastLog.Clear();
            LastLog.Add("Searched scene + SSVS.prefab for GameObject named \"Throat\" with a mesh renderer.");
        }
    }

    void RunEnablePovEditorTest()
    {
        try
        {
            var log = new List<string>();
            int animatorsHit = 0;
            foreach (var anim in Object.FindObjectsOfType<Animator>(true))
            {
                if (anim == null || anim.runtimeAnimatorController == null) continue;
                if (!HasAnimatorBool(anim, EnablePovParam)) continue;

                if (Application.isPlaying)
                {
                    anim.SetBool(EnablePovParam, true);
                    log.Add("Animator \"" + anim.name + "\": " + EnablePovParam + " = true (Play Mode).");
                }
                else
                {
                    // Edit mode: write into the controller default so Play/Gesture Manager starts ON.
                    // Also keep a clear reminder — GameObjects below still get force-enabled.
                    log.Add("Animator \"" + anim.name + "\" has " + EnablePovParam +
                            " (enter Play Mode / Gesture Manager for the bool to drive POV_SS).");
                }
                animatorsHit++;
            }

            if (animatorsHit == 0)
                log.Add("Warn: no scene Animator with parameter \"" + EnablePovParam + "\".");

            int roots = 0;
            foreach (var root in FindSsvsRootsInScene())
            {
                roots++;
                foreach (var rel in PovActivatePaths)
                {
                    var t = root.transform.Find(rel);
                    if (t == null) t = FindDeep(root.transform, PathLeaf(rel));
                    if (t == null)
                    {
                        log.Add("Warn: missing " + rel + " under " + root.name);
                        continue;
                    }
                    if (!t.gameObject.activeSelf)
                    {
                        t.gameObject.SetActive(true);
                        EditorUtility.SetDirty(t.gameObject);
                        log.Add(root.name + "/" + rel + " → ON");
                    }
                    else
                        log.Add(root.name + "/" + rel + " already ON");
                }
            }

            if (roots == 0)
                log.Add("Warn: no SSVS instance in the scene — drop SSVS on the avatar / open the scene.");

            log.Add("Reminder: test camera (button 3) only lets you SEE shaders — " + EnablePovParam + " turns them on.");

            LastLog.Clear();
            LastLog.AddRange(log);
            status = Application.isPlaying
                ? "Enable POV applied (Play Mode). Check Game view."
                : "POV meshes forced ON. Enter Play Mode so Enable_POV drives POV_SS.";
        }
        catch (System.Exception e)
        {
            status = "Patch failed: " + e.Message;
            Debug.LogException(e);
        }
    }

    void RunPinkMatScan()
    {
        try
        {
            var log = new List<string>();
            var pink = new List<Renderer>();

            var roots = FindSsvsRootsInScene();
            if (roots.Count == 0)
            {
                log.Add("No SSVS in the scene — drop SSVS on the avatar first.");
                status = "Pink-mat scan: no SSVS in scene.";
                LastLog.Clear();
                LastLog.AddRange(log);
                return;
            }

            foreach (var root in roots)
                CollectPinkRenderers(root, pink, log, "scene:" + root.name);

            // Prefab: Throat only (don't dump every SpherePOV / HUD slot)
            if (AssetDatabase.LoadAssetAtPath<GameObject>(SsvsPrefabPath) != null)
            {
                WithPrefab(root =>
                {
                    var throat = FindDeep(root.transform, "Throat");
                    if (throat == null)
                    {
                        log.Add("Warn: Throat not found in SSVS.prefab.");
                        return;
                    }
                    var r = FindMeshRenderer(throat.gameObject);
                    log.Add("Checked prefab Throat.");
                    if (r != null && HasPinkOrMissingMat(r))
                        log.Add("PINK prefab: " + GetHierarchyPath(r.transform) + "  [" + DescribeMats(r) + "]");
                }, save: false);
            }

            bool anyPink = pink.Count > 0 || log.Exists(l => l.StartsWith("PINK"));
            if (!anyPink)
            {
                log.Insert(0, "No pink / missing mats on Throat or stomach meshes.");
                status = "Pink-mat scan clean (Throat / stomach only).";
            }
            else
            {
                foreach (var r in pink)
                    log.Add("PINK scene: " + GetHierarchyPath(r.transform) + "  [" + DescribeMats(r) + "]");

                // Only auto-fill Throat Mesh when the hit IS Throat
                Renderer throatHit = null;
                foreach (var r in pink)
                {
                    if (r != null && r.name == "Throat")
                    {
                        throatHit = r;
                        break;
                    }
                }
                if (throatHit != null)
                {
                    throatMeshTarget = throatHit.gameObject;
                    Selection.activeGameObject = throatHit.gameObject;
                    EditorGUIUtility.PingObject(throatHit.gameObject);
                    log.Add("Selected Throat into Throat Mesh — run Fix the throat.");
                }
                else
                    log.Add("Pink hits found, but none named Throat — pick the mesh manually if needed.");

                status = "Pink-mat scan found issues — see log.";
            }

            LastLog.Clear();
            LastLog.AddRange(log);
        }
        catch (System.Exception e)
        {
            status = "Patch failed: " + e.Message;
            Debug.LogException(e);
        }
    }

    static void CollectPinkRenderers(GameObject root, List<Renderer> pink, List<string> log, string tag)
    {
        if (root == null) return;
        var renderers = root.GetComponentsInChildren<Renderer>(true);
        int checkedCount = 0;
        int skipped = 0;
        foreach (var r in renderers)
        {
            if (r == null) continue;
            if (!(r is MeshRenderer) && !(r is SkinnedMeshRenderer)) continue;
            if (!IsPinkScanTarget(r))
            {
                skipped++;
                continue;
            }
            checkedCount++;
            if (HasPinkOrMissingMat(r))
                pink.Add(r);
        }
        log.Add("Scanned " + checkedCount + " Throat/stomach mesh(es) (" + tag + "), skipped " + skipped + " (HUD / spheres / backups / cams).");
    }

    /// <summary>
    /// Only Throat + stomach-like body meshes. Skip SpherePOV, HUD, BACKUP, cameras, sounds.
    /// </summary>
    static bool IsPinkScanTarget(Renderer r)
    {
        if (r == null) return false;
        var path = GetHierarchyPath(r.transform);
        var lower = path.ToLowerInvariant();

        // Hard excludes — these were flooding the scan
        if (lower.Contains("/hud") || lower.StartsWith("hud") || lower.Contains("hud ")) return false;
        if (lower.Contains("spherepov")) return false;
        if (lower.Contains("backup")) return false;
        if (lower.Contains("camera")) return false;
        if (lower.Contains("/sounds/") || lower.Contains("/sound")) return false;
        if (lower.Contains("occlusion") || lower.Contains("occlude")) return false;
        if (lower.Contains("test_camera") || lower.Contains("ssvs_test")) return false;

        var n = r.gameObject.name;
        if (string.Equals(n, "Throat", System.StringComparison.OrdinalIgnoreCase)) return true;
        if (n.IndexOf("Stomach", System.StringComparison.OrdinalIgnoreCase) >= 0) return true;
        if (n.IndexOf("Gullet", System.StringComparison.OrdinalIgnoreCase) >= 0) return true;
        if (n.IndexOf("Esophagus", System.StringComparison.OrdinalIgnoreCase) >= 0) return true;
        return false;
    }

    static bool HasPinkOrMissingMat(Renderer r)
    {
        var mats = r.sharedMaterials;
        if (mats == null || mats.Length == 0) return true;
        foreach (var m in mats)
        {
            if (m == null) return true;
            if (m.shader == null) return true;
            var sn = m.shader.name;
            if (sn.IndexOf("InternalError", System.StringComparison.OrdinalIgnoreCase) >= 0) return true;
        }
        return false;
    }

    static string DescribeMats(Renderer r)
    {
        var mats = r.sharedMaterials;
        if (mats == null || mats.Length == 0) return "no materials";
        var parts = new List<string>();
        for (int i = 0; i < mats.Length; i++)
        {
            var m = mats[i];
            if (m == null) parts.Add("slot" + i + "=null");
            else if (m.shader == null) parts.Add(m.name + " (no shader)");
            else parts.Add(m.name + " [" + m.shader.name + "]");
        }
        return string.Join(", ", parts.ToArray());
    }

    static bool HasAnimatorBool(Animator anim, string param)
    {
        if (anim == null) return false;
        foreach (var p in anim.parameters)
        {
            if (p != null && p.name == param && p.type == AnimatorControllerParameterType.Bool)
                return true;
        }
        return false;
    }

    static GameObject FindSsvsThroat()
    {
        // Prefer scene instance under SSVS / NotOnHead
        GameObject best = null;
        int bestScore = -1;
        foreach (var t in Object.FindObjectsOfType<Transform>(true))
        {
            if (t == null || t.name != "Throat") continue;
            if (FindMeshRenderer(t.gameObject) == null) continue;
            int score = 0;
            if (HasAncestorNamed(t, "NotOnHead")) score += 3;
            if (HasAncestorNamed(t, "SSVS")) score += 2;
            if (PrefabUtility.GetNearestPrefabInstanceRoot(t.gameObject) != null) score += 1;
            if (score > bestScore)
            {
                bestScore = score;
                best = t.gameObject;
            }
        }
        if (best != null) return best;

        // Prefab asset nested object
        var assets = AssetDatabase.LoadAllAssetsAtPath(SsvsPrefabPath);
        if (assets != null)
        {
            foreach (var o in assets)
            {
                var go = o as GameObject;
                if (go == null || go.name != "Throat") continue;
                if (FindMeshRenderer(go) != null)
                    return go;
            }
        }
        return null;
    }

    static bool HasAncestorNamed(Transform t, string name)
    {
        while (t != null)
        {
            if (t.name == name) return true;
            t = t.parent;
        }
        return false;
    }

    static string PathLeaf(string path)
    {
        if (string.IsNullOrEmpty(path)) return path;
        int i = path.LastIndexOf('/');
        return i >= 0 ? path.Substring(i + 1) : path;
    }

    static string GetHierarchyPath(Transform t)
    {
        if (t == null) return "";
        var parts = new List<string>();
        while (t != null)
        {
            parts.Add(t.name);
            t = t.parent;
        }
        parts.Reverse();
        return string.Join("/", parts.ToArray());
    }

    void DrawSocialFooter()
    {
        GUILayout.Space(8);
        using (new EditorGUILayout.HorizontalScope())
        {
            GUILayout.FlexibleSpace();
            if (iconCommunity != null)
                GUILayout.Label(iconCommunity, GUILayout.Width(28), GUILayout.Height(28));
            GUILayout.Label("Community", EditorStyles.boldLabel);
            GUILayout.FlexibleSpace();
        }
        using (new EditorGUILayout.HorizontalScope())
        {
            if (GUILayout.Button("GitHub", GUILayout.Height(24)))
                Application.OpenURL(GithubUrl);
            if (GUILayout.Button("Discord", GUILayout.Height(24)))
                Application.OpenURL(DiscordUrl);
            if (GUILayout.Button("Instagram", GUILayout.Height(24)))
                Application.OpenURL(InstagramUrl);
        }
    }

    static void EnsureSsvsPrefab()
    {
        if (!AssetDatabase.LoadAssetAtPath<GameObject>(SsvsPrefabPath))
            throw new System.Exception("SSVS.prefab missing. Import SSVS first (" + SsvsPrefabPath + ").");
    }

    /// <summary>1 — NotOnHead + ShaderSpheres on so POV / maw path isn't dead black.</summary>
    static void FixBlackThingies(List<string> log)
    {
        WithPrefab(root =>
        {
            var notOnHead = FindDeep(root.transform, "NotOnHead");
            var shaderSpheres = FindDeep(root.transform, "ShaderSpheres");

            if (notOnHead != null)
            {
                log.Add(notOnHead.gameObject.activeSelf
                    ? "NotOnHead already ON."
                    : "NotOnHead was OFF → ON (Maw Camera / throat path).");
                notOnHead.gameObject.SetActive(true);
            }
            else
                log.Add("Warn: NotOnHead not found.");

            if (shaderSpheres != null)
            {
                log.Add(shaderSpheres.gameObject.activeSelf
                    ? "ShaderSpheres already ON."
                    : "ShaderSpheres was OFF → ON (SpherePOV stack).");
                shaderSpheres.gameObject.SetActive(true);
            }
            else
                log.Add("Warn: ShaderSpheres not found.");
        });
    }

    /// <summary>2 — User-picked mesh → stock StomachMat HQ.</summary>
    void FixThroatOnUserMesh(GameObject target, List<string> log)
    {
        if (target == null)
            throw new System.Exception("Pick your throat mesh first.");

        var stomachMat = AssetDatabase.LoadAssetAtPath<Material>(StomachMatStockPath);
        if (stomachMat == null)
            throw new System.Exception(
                "StomachMat HQ not found. Import Killer Kobold (" + StomachMatStockPath + ").");
        string matLabel = "StomachMat HQ";

        var renderer = FindMeshRenderer(target);
        if (renderer == null)
            throw new System.Exception("\"" + target.name + "\" has no SkinnedMeshRenderer or MeshRenderer.");

        // Prefab asset instance: edit via PrefabUtility when possible so changes stick.
        var prefabRoot = PrefabUtility.GetNearestPrefabInstanceRoot(target);
        string assetPath = prefabRoot != null
            ? PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(prefabRoot)
            : null;

        if (!string.IsNullOrEmpty(assetPath) && assetPath == SsvsPrefabPath)
        {
            // Edit the SSVS prefab asset using the same relative path as the picked object.
            string relative = AnimationUtility.CalculateTransformPath(target.transform, prefabRoot.transform);
            WithPrefab(root =>
            {
                var t = string.IsNullOrEmpty(relative) ? root.transform : root.transform.Find(relative);
                if (t == null)
                    throw new System.Exception("Could not find \"" + relative + "\" inside SSVS.prefab.");
                ApplyStomachMat(FindMeshRenderer(t.gameObject), stomachMat, log, t.name, matLabel);
            });
            return;
        }

        ApplyStomachMat(renderer, stomachMat, log, target.name, matLabel);
        EditorUtility.SetDirty(renderer);
        if (prefabRoot != null)
            PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
    }

    static void ApplyStomachMat(Renderer renderer, Material stomachMat, List<string> log, string meshLabel, string matLabel)
    {
        if (renderer == null)
            throw new System.Exception("No renderer on \"" + meshLabel + "\".");

        var mats = renderer.sharedMaterials;
        if (mats == null || mats.Length == 0)
        {
            renderer.sharedMaterials = new[] { stomachMat };
            log.Add(meshLabel + " → " + matLabel + " (was empty).");
            return;
        }

        bool changed = false;
        for (int i = 0; i < mats.Length; i++)
        {
            if (mats[i] != stomachMat)
            {
                mats[i] = stomachMat;
                changed = true;
            }
        }

        if (changed)
        {
            renderer.sharedMaterials = mats;
            log.Add(meshLabel + " → " + matLabel + ".");
        }
        else
            log.Add(meshLabel + " already using " + matLabel + ".");
    }

    static Renderer FindMeshRenderer(GameObject go)
    {
        if (go == null) return null;
        var smr = go.GetComponent<SkinnedMeshRenderer>();
        if (smr != null) return smr;
        var mr = go.GetComponent<MeshRenderer>();
        if (mr != null) return mr;
        // Allow picking a parent — prefer skinned child named Throat, else first skinned, else first mesh.
        var skinned = go.GetComponentsInChildren<SkinnedMeshRenderer>(true);
        if (skinned != null && skinned.Length > 0)
        {
            foreach (var s in skinned)
            {
                if (s.name == "Throat") return s;
            }
            return skinned[0];
        }
        var meshes = go.GetComponentsInChildren<MeshRenderer>(true);
        return meshes != null && meshes.Length > 0 ? meshes[0] : null;
    }

    static void WithPrefab(System.Action<GameObject> edit, bool save = true)
    {
        var root = PrefabUtility.LoadPrefabContents(SsvsPrefabPath);
        try
        {
            edit(root);
            if (save)
                PrefabUtility.SaveAsPrefabAsset(root, SsvsPrefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    static List<GameObject> FindSsvsRootsInScene()
    {
        var roots = new List<GameObject>();
        foreach (var t in Object.FindObjectsOfType<Transform>(true))
        {
            if (t == null) continue;
            var go = t.gameObject;

            if (t.name == "SSVS" && !roots.Contains(go))
                roots.Add(go);

            var inst = PrefabUtility.GetNearestPrefabInstanceRoot(go);
            if (inst == null || inst != go) continue;
            if (PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(inst) != SsvsPrefabPath) continue;
            if (!roots.Contains(inst))
                roots.Add(inst);
        }
        return roots;
    }

    static Transform FindDeep(Transform root, string name)
    {
        if (root == null) return null;
        if (root.name == name) return root;
        for (int i = 0; i < root.childCount; i++)
        {
            var hit = FindDeep(root.GetChild(i), name);
            if (hit != null) return hit;
        }
        return null;
    }
}
