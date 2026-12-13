using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

static class PlaceAquariumPost
{
    const string Menu = "Tools/Place Aquarium Post Processing";
    const string Folder = "Assets/Final/PostProcessing/";
    const string Group = "Post Processing";

    [MenuItem(Menu, true)]
    static bool CanPlace() => !EditorApplication.isPlayingOrWillChangePlaymode &&
        SceneManager.GetActiveScene().path == "Assets/Final/AquariumWalk_Final.unity";

    [MenuItem(Menu)]
    static void Place()
    {
        var lighting = GameObject.Find("Lighting");
        var camera = Camera.main;
        if (!lighting || !camera || !camera.TryGetComponent(out UniversalAdditionalCameraData data))
        {
            EditorUtility.DisplayDialog(Group, "Check Lighting and the URP Main Camera.", "OK");
            return;
        }

        var existing = lighting.transform.Find(Group);
        if (existing)
        {
            Selection.activeGameObject = existing.gameObject;
            return;
        }

        var hall = HallProfile();
        if (!hall) return;
        var jelly = JellyProfile();
        if (!jelly) return;

        Undo.SetCurrentGroupName("Place Aquarium Post Processing");
        Undo.RecordObject(data, "Enable Aquarium Post Processing");
        data.renderPostProcessing = true;
        data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
        data.antialiasingQuality = AntialiasingQuality.High;
        data.dithering = true;

        var group = new GameObject(Group);
        group.transform.SetParent(lighting.transform, true);
        var global = group.AddComponent<Volume>();
        global.isGlobal = true;
        global.sharedProfile = hall;

        // 해파리 관람 구역을 지나 우측으로 돌아가면 복도 색감으로 돌아온다.
        var zone = new GameObject("Moon Jelly - Local Volume");
        zone.transform.SetParent(group.transform, false);
        zone.transform.position = new Vector3(-.19f, 1.68f, 6.88f);
        var box = zone.AddComponent<BoxCollider>();
        box.isTrigger = true;
        box.size = new Vector3(3.96f, 3.28f, 3f);
        var local = zone.AddComponent<Volume>();
        local.isGlobal = false;
        local.priority = 10f;
        local.blendDistance = 1.6f;
        local.sharedProfile = jelly;

        Undo.RegisterCreatedObjectUndo(group, "Place Aquarium Post Processing");
        Selection.activeGameObject = group;
        SceneView.RepaintAll();
    }

    static VolumeProfile HallProfile()
    {
        const string path = Folder + "Final_Profile.asset";
        var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
        if (profile) return profile;

        if (!AssetDatabase.CopyAsset("Assets/S28/S28_Profile.asset", path))
        {
            EditorUtility.DisplayDialog(Group, "Check Assets/S28/S28_Profile.asset.", "OK");
            return null;
        }
        profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
        profile.name = "Final_Profile";
        foreach (var effect in profile.components)
            effect.SetAllOverridesTo(false);

        // 짙은 돌바닥은 살짝 밝히고, 청록 수조와 주황 산호의 색 대비는 살린다.
        var grade = Effect<ColorAdjustments>(profile);
        grade.postExposure.Override(.38f);
        grade.contrast.Override(9f);
        grade.saturation.Override(12f);
        grade.colorFilter.Override(Color.white);
        Effect<Tonemapping>(profile).mode.Override(TonemappingMode.Neutral);
        Effect<WhiteBalance>(profile).temperature.Override(-6f);

        var edges = Effect<Vignette>(profile);
        edges.color.Override(new Color(.035f, .055f, .10f));
        edges.intensity.Override(.19f);
        edges.smoothness.Override(.4f);

        var bloom = Effect<Bloom>(profile);
        bloom.threshold.Override(.76f);
        bloom.intensity.Override(.32f);
        bloom.scatter.Override(.62f);
        bloom.highQualityFiltering.Override(true);
        Save(profile);
        return profile;
    }

    static VolumeProfile JellyProfile()
    {
        const string path = Folder + "Final_Jelly_Profile.asset";
        var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
        if (profile) return profile;

        profile = ScriptableObject.CreateInstance<VolumeProfile>();
        AssetDatabase.CreateAsset(profile, path);
        // 밝기와 대비는 복도 설정을 유지하고, 보랏빛과 밝은 부분의 빛 번짐을 더한다.
        Effect<WhiteBalance>(profile).tint.Override(8f);
        var bloom = Effect<Bloom>(profile);
        bloom.threshold.Override(.66f);
        bloom.intensity.Override(.48f);
        Save(profile);
        return profile;
    }

    static T Effect<T>(VolumeProfile profile) where T : VolumeComponent
    {
        if (!profile.TryGet<T>(out var effect))
        {
            effect = profile.Add<T>();
            AssetDatabase.AddObjectToAsset(effect, profile);
        }
        effect.active = true;
        return effect;
    }

    static void Save(VolumeProfile profile)
    {
        foreach (var effect in profile.components)
            EditorUtility.SetDirty(effect);
        EditorUtility.SetDirty(profile);
        AssetDatabase.SaveAssetIfDirty(profile);
    }
}

