// Put this file in Assets/Editor/. Needs the "2D Sprite" package. Written for Unity 2021.3 and newer.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;

public class ClipClawImporter : AssetPostprocessor
{
    [Serializable] class SpriteDef { public string name, guid; public int x, y; }
    [Serializable] class Step { public string sprite; public int ms; }
    [Serializable] class Anim { public string id, name; public bool loop; public float pivotX, pivotY; public SpriteDef[] sprites; public Step[] steps; }
    [Serializable] class Sheet { public int format; public string png, master; public int ppu, cellW, cellH; public float pivotX, pivotY; public Anim[] animations; }

    static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] movedFrom)
    {
        var sheets = imported.Where(p => p.EndsWith(".sheet.json")).ToArray();
        if (sheets.Length > 0) EditorApplication.delayCall += () => BuildAll(sheets);
    }

    [MenuItem("Tools/ClipClaw/Rebuild All")]
    static void RebuildAll()
    {
        BuildAll(AssetDatabase.GetAllAssetPaths().Where(p => p.EndsWith(".sheet.json")).ToArray());
    }

    static Sheet Read(string path) { return JsonUtility.FromJson<Sheet>(File.ReadAllText(path)); }

    // Masters first, because variants copy their clips.
    static void BuildAll(string[] paths)
    {
        foreach (var path in paths.OrderBy(p => string.IsNullOrEmpty(Read(p).master) ? 0 : 1))
            Build(path);
    }

    static void Build(string jsonPath)
    {
        var sheet = Read(jsonPath);
        if (sheet == null || sheet.format < 1 || sheet.format > 2) { Debug.LogError("ClipClaw: unsupported file " + jsonPath); return; }

        var folder = Path.GetDirectoryName(jsonPath).Replace('\\', '/');
        var pngPath = folder + "/" + sheet.png;
        AssetDatabase.ImportAsset(pngPath, ImportAssetOptions.ForceUpdate);
        if (!(AssetImporter.GetAtPath(pngPath) is TextureImporter)) { Debug.LogError("ClipClaw: missing " + pngPath); return; }

        Slice(pngPath, sheet);
        BuildClips(folder, pngPath, sheet);
        if (!string.IsNullOrEmpty(sheet.master)) BuildOverrides(folder, sheet);
        AssetDatabase.SaveAssets();
        Debug.Log("ClipClaw: updated " + sheet.png);
    }

    static void Slice(string pngPath, Sheet sheet)
    {
        var importer = (TextureImporter)AssetImporter.GetAtPath(pngPath);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Multiple;
        importer.spritePixelsPerUnit = sheet.ppu;
        importer.filterMode = FilterMode.Point;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.mipmapEnabled = false;
        importer.npotScale = TextureImporterNPOTScale.None;
        importer.maxTextureSize = 16384;
        var settings = new TextureImporterSettings();
        importer.ReadTextureSettings(settings);
        settings.spriteMeshType = SpriteMeshType.FullRect;
        importer.SetTextureSettings(settings);
        importer.SaveAndReimport();

        var factory = new SpriteDataProviderFactories();
        factory.Init();
        var data = factory.GetSpriteEditorDataProviderFromObject(importer);
        data.InitSpriteEditorDataProvider();

        var height = sheet.animations.Length * sheet.cellH;
        var rects = sheet.animations.SelectMany(a => a.sprites.Select(s => new SpriteRect
        {
            name = s.name,
            spriteID = new GUID(s.guid), // same id wherever the sprite sits, so references survive
            rect = new Rect(s.x, height - s.y - sheet.cellH, sheet.cellW, sheet.cellH),
            alignment = SpriteAlignment.Custom,
            pivot = sheet.format >= 2 ? new Vector2(a.pivotX, a.pivotY) : new Vector2(sheet.pivotX, sheet.pivotY)
        })).ToArray();

        data.SetSpriteRects(rects);
        data.GetDataProvider<ISpriteNameFileIdDataProvider>()
            .SetNameFileIdPairs(rects.Select(r => new SpriteNameFileIdPair(r.name, r.spriteID)));
        data.Apply();
        importer.SaveAndReimport();
    }

    static void BuildClips(string folder, string pngPath, Sheet sheet)
    {
        var clipFolderName = Path.GetFileNameWithoutExtension(sheet.png) + "_Clips";
        var clipFolder = folder + "/" + clipFolderName;
        if (!AssetDatabase.IsValidFolder(clipFolder)) AssetDatabase.CreateFolder(folder, clipFolderName);

        var sprites = AssetDatabase.LoadAllAssetsAtPath(pngPath).OfType<Sprite>().ToDictionary(s => s.name);

        var masterClips = string.IsNullOrEmpty(sheet.master)
            ? new Dictionary<string, AnimationClip>()
            : ClipsById(MasterClipFolder(folder, sheet.master));

        // Each clip remembers its animation id, so renaming an animation keeps the same clip asset.
        var existing = ClipsById(clipFolder).ToDictionary(p => p.Key, p => AssetDatabase.GetAssetPath(p.Value));

        RenameClips(clipFolder, sheet, existing);

        foreach (var anim in sheet.animations)
        {
            var target = clipFolder + "/" + anim.name + ".anim";
            AnimationClip clip;
            if (existing.TryGetValue(anim.id, out var path))
            {
                clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            }
            else
            {
                path = AssetDatabase.GenerateUniqueAssetPath(target);
                clip = new AnimationClip();
                AssetDatabase.CreateAsset(clip, path);
                var clipImporter = AssetImporter.GetAtPath(path);
                clipImporter.userData = anim.id;
                clipImporter.SaveAndReimport();
                clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            }

            // Variants start as a copy of the master clip, so events and other curves carry over.
            AnimationClip master;
            var events = new AnimationEvent[0];
            var masterLength = 0f;
            if (masterClips.TryGetValue(anim.id, out master))
            {
                var clipName = clip.name;
                events = AnimationUtility.GetAnimationEvents(master);
                masterLength = master.length;
                EditorUtility.CopySerialized(master, clip);
                clip.name = clipName;
            }

            clip.frameRate = 100; // 10 ms steps
            var keys = new List<ObjectReferenceKeyframe>();
            var time = 0f;
            foreach (var step in anim.steps)
            {
                keys.Add(new ObjectReferenceKeyframe { time = time, value = sprites[step.sprite] });
                time += step.ms / 1000f;
            }
            // A closing key holds the last frame for its full duration.
            keys.Add(new ObjectReferenceKeyframe { time = time - 0.01f, value = sprites[anim.steps.Last().sprite] });

            // Only the sprite curve is replaced. Your events and other curves are left alone.
            var binding = EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite");
            AnimationUtility.SetObjectReferenceCurve(clip, binding, keys.ToArray());
            var clipSettings = AnimationUtility.GetAnimationClipSettings(clip);
            clipSettings.loopTime = anim.loop;
            AnimationUtility.SetAnimationClipSettings(clip, clipSettings);
            if (master != null && masterLength > 0)
            {
                // Keep each event at the same fraction of the animation.
                foreach (var e in events) e.time *= time / masterLength;
                AnimationUtility.SetAnimationEvents(clip, events);
            }
            EditorUtility.SetDirty(clip);
        }
    }

    // The master can live in a different folder from its variants.
    static string MasterClipFolder(string folder, string master)
    {
        if (!File.Exists(folder + "/" + master + ".sheet.json"))
        {
            var found = AssetDatabase.GetAllAssetPaths().Where(p => p.EndsWith("/" + master + ".sheet.json")).ToArray();
            if (found.Length > 1) Debug.LogWarning("ClipClaw: several exports of " + master + ". Using " + found[0]);
            if (found.Length > 0) folder = Path.GetDirectoryName(found[0]).Replace('\\', '/');
        }
        return folder + "/" + master + "_Clips";
    }

    // Two passes through temporary names, so animations can swap names.
    static void RenameClips(string clipFolder, Sheet sheet, Dictionary<string, string> existing)
    {
        var waiting = new List<KeyValuePair<Anim, string>>(); // animation, old clip name
        foreach (var anim in sheet.animations)
        {
            if (!existing.TryGetValue(anim.id, out var path) || path == clipFolder + "/" + anim.name + ".anim") continue;
            var oldName = Path.GetFileNameWithoutExtension(path);
            var temp = "claw-renaming-" + anim.id;
            var error = AssetDatabase.RenameAsset(path, temp);
            if (!string.IsNullOrEmpty(error)) { Debug.LogWarning("ClipClaw: " + error); continue; }
            existing[anim.id] = clipFolder + "/" + temp + ".anim";
            waiting.Add(new KeyValuePair<Anim, string>(anim, oldName));
        }
        foreach (var pair in waiting)
        {
            var anim = pair.Key;
            var error = AssetDatabase.RenameAsset(existing[anim.id], anim.name);
            var name = anim.name;
            if (!string.IsNullOrEmpty(error))
            {
                Debug.LogWarning("ClipClaw: " + error);
                name = pair.Value; // keep the old name rather than the temporary one
                if (!string.IsNullOrEmpty(AssetDatabase.RenameAsset(existing[anim.id], name))) continue;
            }
            existing[anim.id] = clipFolder + "/" + name + ".anim";
        }
    }

    static Dictionary<string, AnimationClip> ClipsById(string clipFolder)
    {
        var result = new Dictionary<string, AnimationClip>();
        if (!AssetDatabase.IsValidFolder(clipFolder)) return result;
        foreach (var guid in AssetDatabase.FindAssets("t:AnimationClip", new[] { clipFolder }))
        {
            var path = AssetDatabase.GUIDToAssetPath(guid);
            var id = AssetImporter.GetAtPath(path).userData;
            if (!string.IsNullOrEmpty(id)) result[id] = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
        }
        return result;
    }

    static void BuildOverrides(string folder, Sheet sheet)
    {
        var name = Path.GetFileNameWithoutExtension(sheet.png);
        var masterClips = ClipsById(MasterClipFolder(folder, sheet.master));
        var variantClips = ClipsById(folder + "/" + name + "_Clips");
        var path = folder + "/" + name + ".overrideController";
        var controller = AssetDatabase.LoadAssetAtPath<AnimatorOverrideController>(path);
        var baseController = controller != null ? controller.runtimeAnimatorController : null;

        if (baseController == null)
        {
            // Find the Animator Controller that uses the master's clips.
            var found = AssetDatabase.FindAssets("t:AnimatorController")
                .Select(g => AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(AssetDatabase.GUIDToAssetPath(g)))
                .Where(c => c != null && c.animationClips.Any(clip => masterClips.ContainsValue(clip)))
                .ToArray();
            if (found.Length == 0)
            {
                Debug.LogWarning("ClipClaw: put " + sheet.master + "'s clips in an Animator Controller, then run Tools/ClipClaw/Rebuild All.");
                return;
            }
            if (found.Length > 1) Debug.LogWarning("ClipClaw: several controllers use " + sheet.master + "'s clips. Using " + found[0].name + ".");
            baseController = found[0];
        }

        if (controller == null)
        {
            controller = new AnimatorOverrideController(baseController);
            AssetDatabase.CreateAsset(controller, path);
        }
        else controller.runtimeAnimatorController = baseController;
        controller.name = name; // keeps Unity happy after a rename

        var overrides = new List<KeyValuePair<AnimationClip, AnimationClip>>();
        foreach (var pair in masterClips)
        {
            AnimationClip variant;
            if (variantClips.TryGetValue(pair.Key, out variant))
                overrides.Add(new KeyValuePair<AnimationClip, AnimationClip>(pair.Value, variant));
        }
        controller.ApplyOverrides(overrides);
        EditorUtility.SetDirty(controller);
    }
}
