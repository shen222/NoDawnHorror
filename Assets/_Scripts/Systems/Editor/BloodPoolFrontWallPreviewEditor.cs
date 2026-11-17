using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UIElements;

[InitializeOnLoad]
public static class BloodPoolFrontWallScenePreview
{
    private static BloodPoolFrontWallPreview active;
    private static readonly List<MeshRenderer> suppressed = new();
    private static Camera drawingCamera;

    static BloodPoolFrontWallScenePreview()
    {
        Camera.onPreCull += DrawBuiltIn;
        Camera.onPostRender += RestoreAfterCamera;
        RenderPipelineManager.beginCameraRendering += DrawSrp;
        RenderPipelineManager.endCameraRendering += RestoreAfterSrp;
        AssemblyReloadEvents.beforeAssemblyReload += Clear;
        EditorApplication.quitting += Clear;
        EditorApplication.playModeStateChanged += state => { if (state == PlayModeStateChange.ExitingEditMode) Clear(); };
        EditorSceneManager.sceneClosing += (_, __) => Clear();
        EditorSceneManager.sceneSaving += (_, __) => Clear();
        PrefabStage.prefabStageClosing += _ => Clear();
        Undo.undoRedoPerformed += Clear;
    }

    public static bool IsShowing(BloodPoolFrontWallPreview preview) => active == preview && active != null;

    public static bool Show(BloodPoolFrontWallPreview preview)
    {
        if (preview == null || EditorUtility.IsPersistent(preview) || EditorApplication.isPlayingOrWillChangePlaymode)
            return false;
        foreach (var part in preview.parts)
        {
            if (!CanPreview(part)) continue;
            active = preview;
            SceneView.RepaintAll();
            return true;
        }
        return false;
    }

    public static void Clear()
    {
        bool changed = active != null || suppressed.Count > 0;
        active = null;
        RestoreRenderers();
        if (changed) SceneView.RepaintAll();
    }

    private static bool CanPreview(BloodPoolFrontWallPreview.ViewPart part)
    {
        var renderer = part.source;
        return renderer != null && renderer.enabled && !renderer.forceRenderingOff && renderer.gameObject.activeInHierarchy &&
            !SceneVisibilityManager.instance.IsHidden(renderer.gameObject) &&
            renderer.TryGetComponent<MeshFilter>(out var filter) && filter.sharedMesh == part.fullMesh;
    }

    private static void DrawBuiltIn(Camera camera)
    {
        if (GraphicsSettings.currentRenderPipeline == null) DrawForSceneView(camera);
    }

    private static void DrawSrp(ScriptableRenderContext _, Camera camera) => DrawForSceneView(camera);
    private static void RestoreAfterSrp(ScriptableRenderContext _, Camera camera) => RestoreAfterCamera(camera);

    private static void RestoreAfterCamera(Camera camera)
    {
        if (drawingCamera == camera) RestoreRenderers();
    }

    private static void RestoreRenderers()
    {
        foreach (var renderer in suppressed)
            if (renderer != null) renderer.forceRenderingOff = false;
        suppressed.Clear();
        drawingCamera = null;
    }

    private static void DrawForSceneView(Camera camera)
    {
        RestoreRenderers();
        if (active == null || EditorApplication.isPlayingOrWillChangePlaymode || camera.cameraType != CameraType.SceneView)
            return;
        drawingCamera = camera;
        foreach (var part in active.parts)
        {
            if (!CanPreview(part)) continue;
            var renderer = part.source;
            if ((camera.cullingMask & (1 << renderer.gameObject.layer)) == 0) continue;
            renderer.forceRenderingOff = true;
            suppressed.Add(renderer);
            if (part.replacement == null) continue;
            var materials = renderer.sharedMaterials;
            for (int i = 0; i < part.replacement.subMeshCount && i < materials.Length; i++)
            {
                if (materials[i] != null)
                    Graphics.DrawMesh(part.replacement, renderer.localToWorldMatrix, materials[i],
                        renderer.gameObject.layer, camera, i, null, ShadowCastingMode.Off, false, null, LightProbeUsage.BlendProbes);
            }
        }
    }
}

[CustomEditor(typeof(BloodPoolFrontWallPreview))]
public sealed class BloodPoolFrontWallPreviewEditor : Editor
{
    public override VisualElement CreateInspectorGUI()
    {
        var root = new VisualElement();
        var preview = (BloodPoolFrontWallPreview)target;
        var button = new Button();
        void Refresh()
        {
            button.text = BloodPoolFrontWallScenePreview.IsShowing(preview)
                ? "Restore Full Map View" : "Show Front-Wall Cutaway";
            button.SetEnabled(preview != null && !EditorUtility.IsPersistent(preview) && !EditorApplication.isPlayingOrWillChangePlaymode);
        }
        button.clicked += () =>
        {
            if (BloodPoolFrontWallScenePreview.IsShowing(preview)) BloodPoolFrontWallScenePreview.Clear();
            else if (!BloodPoolFrontWallScenePreview.Show(preview))
                Debug.LogWarning("Open or select an instance of the full Blood Pool prefab to preview the cutaway.", preview);
            Refresh();
        };
        root.Add(new HelpBox("Scene view only. Play mode and builds use the full layout, doors, and elevator.", HelpBoxMessageType.Info));
        root.Add(button);
        root.schedule.Execute(Refresh).Every(300);
        Refresh();
        return root;
    }
}
