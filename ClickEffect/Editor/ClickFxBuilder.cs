using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

/// 選單 Tools ▸ Click FX ▸ Build Prefabs:建立材質與 ClickFx.prefab、DragFx.prefab
/// 所有長度以「設計像素」× U 換算;prefab 以 100px = 1 unit 製作,執行時由 ClickFxController 依相機縮放。
public static class ClickFxBuilder
{
    const string Root = "Assets/ClickFx";
    const float U = 0.005f;            // 整體 ×0.5,100px = 1 unit
    const float SPEED = 1.5f;          // 效果速度 ×1.5(Main ▸ Simulation Speed)
    const float RECT_EXTRA = 0.75f;    // RectangleStar 額外縮小 0.25
    static readonly Color Gold = new Color(1f, 0.83f, 0.35f, 1f);

    [MenuItem("Tools/Click FX/Build Prefabs")]
    public static void Build()
    {
        AssetDatabase.Refresh();
        Directory.CreateDirectory(Root + "/Prefabs");
        Directory.CreateDirectory(Root + "/Materials");
        BuildClick();
        BuildDrag();
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("Click FX prefabs 已建立於 " + Root + "/Prefabs");
    }

    [MenuItem("Tools/Click FX/Add Controller To Scene")]
    public static void AddController()
    {
        var go = new GameObject("ClickFxController");
        var c = go.AddComponent<ClickFxController>();
        c.clickFxPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "/Prefabs/ClickFx.prefab");
        c.dragFxPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "/Prefabs/DragFx.prefab");
        c.clickSound = AssetDatabase.LoadAssetAtPath<AudioClip>(Root + "/Audio/Click.wav");
        Undo.RegisterCreatedObjectUndo(go, "Add ClickFxController");
        Selection.activeGameObject = go;
    }

    // ───────── Click ─────────
    static void BuildClick()
    {
        var root = new GameObject("ClickFx");

        // Glow01:疊加,金色,0.35s,大小 30→115 (ease-out,已再縮小一半),透明度 0.9→0
        var glow = Make("Glow01", root.transform, Mat("Glow01", true), 0, .35f, .35f);
        Size(glow, K(115 * U)); Tint(glow, new Color(Gold.r, Gold.g, Gold.b, .9f)); Burst(glow, 1);
        SizeLife(glow, C(0, .26f, .1f, .46f, .25f, .69f, .5f, .91f, .75f, .99f, 1, 1));
        AlphaLife(glow, 0, 1, 1, 0);

        // Pulse01:疊加,4×3 共 12 格(每格 64×85.3,畫在正方形上即還原成圓),正向
        var pulse = Make("Pulse01", root.transform, Mat("Pulse01", true), 1, .5f, .5f);
        Size(pulse, K(100 * U)); Burst(pulse, 1); Sheet(pulse, 4, 3, false);

        // Spin01Tile01:一般透明,4×2 共 8 格,反向,旋轉 1.6rad/0.55s
        var spin = Make("Spin01", root.transform, Mat("Spin01Tile01", false), 2, .55f, .55f);
        Size(spin, K(115 * U)); StartRot(spin, -.4f, .4f); RotLife(spin, K(1.6f / .55f)); Burst(spin, 1); Sheet(spin, 4, 2, true);

        // RectangleStar:疊加,4×2 共 8 格,反向,額外 ×0.75
        var rect = Make("RectangleStar", root.transform, Mat("RectangleStar", true), 3, .55f, .55f);
        Size(rect, K(125 * U * RECT_EXTRA)); Burst(rect, 1); Sheet(rect, 4, 2, true);

        // GlowRectangle 碎片:疊加,12 片,ease-out 飛散 + 下墜
        var bits = Make("GlowRectangle", root.transform, Mat("GlowRectangle", true), 4, .45f, .8f);
        Size(bits, R(8 * U, 16 * U)); Burst(bits, 12); Radial(bits, false);
        Speed(bits, R(1.1f, 5.0f)); EaseOut(bits); Gravity(bits, .157f);
        StartRot(bits, 0f, 6.283f); RotLife(bits, K(6.4f)); SizeLife(bits, C(0, 1, 1, .5f));
        AlphaLife(bits, 0, 1, .5f, .75f, .8f, .36f, 1, 0);

        // CuteStarGoldTile:一般透明,4×4 共 16 格,反向,6 顆均分方向飛散
        var stars = Make("CuteStarGold", root.transform, Mat("CuteStarGoldTile", false), 5, .6f, .85f);
        Size(stars, R(17 * U, 30 * U)); Burst(stars, 6); Radial(stars, true);
        Speed(stars, R(1.2f, 3.3f)); EaseOut(stars); Gravity(stars, .05f);
        StartRot(stars, -.6f, .6f); RotLife(stars, R(-1.67f, 1.67f)); SizeLife(stars, C(0, 1.15f, 1, .85f));
        AlphaLife(stars, 0, 1, .5f, .94f, .8f, .59f, .9f, .34f, 1, 0);
        Sheet(stars, 4, 4, true);

        Save(root, "ClickFx");
    }

    // ───────── Drag ─────────
    static void BuildDrag()
    {
        var root = new GameObject("DragFx");

        // TrailerGold:由 ClickFxController 以 Emit(EmitParams) 沿移動方向放置、旋轉、拉伸
        var trail = Make("TrailerGold", root.transform, Mat("TrailerGold", true), 0, .35f, .35f, true);
        var m = trail.main;
        m.startSize3D = true; m.startSizeX = K(.6f); m.startSizeY = K(46 * U); m.startSizeZ = K(1f);
        m.simulationSpace = ParticleSystemSimulationSpace.World; m.scalingMode = ParticleSystemScalingMode.Local;
        var s = trail.sizeOverLifetime; s.enabled = true; s.separateAxes = true;
        s.x = Cv(C(0, 1, 1, .5f)); s.y = Cv(C(0, 1, 1, .6f)); s.z = Cv(C(0, 1, 1, 1));
        AlphaLife(trail, 0, 1, 1, 0);

        // 拖曳時額外出現的 CuteStarGold(反向,較小)
        var ds = Make("CuteStarGold_Drag", root.transform, Mat("CuteStarGoldTile", false), 1, .45f, .7f, true);
        Size(ds, R(13 * U, 22 * U)); Radial(ds, false);
        var dm = ds.main; dm.simulationSpace = ParticleSystemSimulationSpace.World;
        Speed(ds, R(.2f, 1.1f)); EaseOut(ds); Gravity(ds, .105f);
        StartRot(ds, -.6f, .6f); RotLife(ds, R(-1.5f, 1.5f)); SizeLife(ds, C(0, 1.1f, 1, .7f));
        AlphaLife(ds, 0, 1, .5f, .875f, .8f, .49f, 1, 0);
        Sheet(ds, 4, 4, true);

        Save(root, "DragFx");
    }

    // ───────── helpers ─────────
    static ParticleSystem Make(string name, Transform parent, Material mat, int order, float l0, float l1, bool loop = false)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var r = go.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = mat; r.renderMode = ParticleSystemRenderMode.Billboard; r.sortingOrder = order;
        var m = ps.main;
        m.duration = loop ? 5f : 1f; m.loop = loop; m.playOnAwake = true;
        m.startLifetime = R(l0, l1); m.startSpeed = K(0f); m.startColor = Color.white;
        m.simulationSpeed = SPEED; m.scalingMode = ParticleSystemScalingMode.Hierarchy; m.maxParticles = 64;
        var e = ps.emission; e.rateOverTime = 0f;
        var sh = ps.shape; sh.enabled = false;
        return ps;
    }

    static ParticleSystem.MinMaxCurve K(float a) { return new ParticleSystem.MinMaxCurve(a); }
    static ParticleSystem.MinMaxCurve R(float a, float b) { return new ParticleSystem.MinMaxCurve(a, b); }
    static ParticleSystem.MinMaxCurve Cv(AnimationCurve c) { return new ParticleSystem.MinMaxCurve(1f, c); }
    static AnimationCurve C(params float[] kv)
    {
        var c = new AnimationCurve();
        for (int i = 0; i < kv.Length; i += 2) c.AddKey(kv[i], kv[i + 1]);
        for (int i = 0; i < c.length; i++) c.SmoothTangents(i, 0f);
        return c;
    }
    static void Size(ParticleSystem ps, ParticleSystem.MinMaxCurve v) { var m = ps.main; m.startSize = v; }
    static void Tint(ParticleSystem ps, Color c) { var m = ps.main; m.startColor = c; }
    static void Speed(ParticleSystem ps, ParticleSystem.MinMaxCurve v) { var m = ps.main; m.startSpeed = v; }
    static void Gravity(ParticleSystem ps, float g) { var m = ps.main; m.gravityModifier = K(g); }
    static void StartRot(ParticleSystem ps, float a, float b) { var m = ps.main; m.startRotation = R(a, b); }   // 弧度
    static void RotLife(ParticleSystem ps, ParticleSystem.MinMaxCurve v) { var r = ps.rotationOverLifetime; r.enabled = true; r.z = v; } // 弧度/秒
    static void SizeLife(ParticleSystem ps, AnimationCurve c) { var s = ps.sizeOverLifetime; s.enabled = true; s.size = Cv(c); }
    static void Burst(ParticleSystem ps, int n) { var e = ps.emission; e.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)n) }); }

    // (時間, alpha) 成對
    static void AlphaLife(ParticleSystem ps, params float[] ta)
    {
        var ak = new GradientAlphaKey[ta.Length / 2];
        for (int i = 0; i < ak.Length; i++) ak[i] = new GradientAlphaKey(ta[i * 2 + 1], ta[i * 2]);
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) }, ak);
        var c = ps.colorOverLifetime; c.enabled = true; c.color = new ParticleSystem.MinMaxGradient(g);
    }

    // Texture Sheet Animation:整張圖由上到下、左到右播放;reverse 為 1→0
    static void Sheet(ParticleSystem ps, int x, int y, bool reverse)
    {
        var t = ps.textureSheetAnimation;
        t.enabled = true; t.mode = ParticleSystemAnimationMode.Grid;
        t.numTilesX = x; t.numTilesY = y; t.animation = ParticleSystemAnimationType.WholeSheet;
        t.frameOverTime = new ParticleSystem.MinMaxCurve(1f, reverse ? AnimationCurve.Linear(0, 1, 1, 0) : AnimationCurve.Linear(0, 0, 1, 1));
        t.cycleCount = 1; t.startFrame = 0f;
    }

    // 由中心向外發射(even = 依爆發數量均分角度)
    static void Radial(ParticleSystem ps, bool even)
    {
        var sh = ps.shape;
        sh.enabled = true; sh.shapeType = ParticleSystemShapeType.Circle; sh.radius = .001f; sh.arc = 360f;
        sh.arcMode = even ? ParticleSystemShapeMultiModeValue.BurstSpread : ParticleSystemShapeMultiModeValue.Random;
        sh.arcSpread = 0f;
    }

    // ease-out cubic 位移:速度 ∝ (1-q)²,起始速度 = 3×位移/生命週期
    static void EaseOut(ParticleSystem ps)
    {
        var v = ps.velocityOverLifetime;
        v.enabled = true; v.space = ParticleSystemSimulationSpace.Local;
        v.x = K(0f); v.y = K(0f); v.z = K(0f);
        v.speedModifier = Cv(C(0, 1, .25f, .5625f, .5f, .25f, .75f, .0625f, 1, 0));
    }

    static Texture2D Tex(string n)
    {
        string p = Root + "/Textures/" + n + ".png";
        var imp = AssetImporter.GetAtPath(p) as TextureImporter;
        if (imp == null) { Debug.LogError("找不到貼圖:" + p); return null; }
        imp.textureType = TextureImporterType.Default; imp.alphaIsTransparency = true;
        imp.mipmapEnabled = false; imp.wrapMode = TextureWrapMode.Clamp; imp.sRGBTexture = true;
        imp.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(p);
    }

    // 原遊戲用自製 shader Rhaon/Particles/Particle(不在包內),此處以內建粒子 shader 替代:疊加 / 一般透明
    static Material Mat(string tex, bool additive)
    {
        var t = Tex(tex);
        bool urp = GraphicsSettings.currentRenderPipeline != null;
        Shader sh = urp ? Shader.Find("Universal Render Pipeline/Particles/Unlit")
                        : Shader.Find(additive ? "Legacy Shaders/Particles/Additive" : "Legacy Shaders/Particles/Alpha Blended");
        if (sh == null) sh = Shader.Find("Sprites/Default");
        var m = new Material(sh);
        if (urp)
        {
            m.SetTexture("_BaseMap", t); m.SetColor("_BaseColor", Color.white);
            m.SetFloat("_Surface", 1f); m.SetFloat("_Blend", additive ? 2f : 0f);
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)(additive ? BlendMode.One : BlendMode.OneMinusSrcAlpha));
            m.SetFloat("_ZWrite", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.SetOverrideTag("RenderType", "Transparent");
            m.renderQueue = 3000;
        }
        else
        {
            m.mainTexture = t;
            if (m.HasProperty("_TintColor")) m.SetColor("_TintColor", new Color(.5f, .5f, .5f, .5f)); // 內建 shader 會把顏色 ×2
        }
        string path = Root + "/Materials/" + tex + (additive ? "_Add" : "_Alpha") + ".mat";
        AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(m, path);
        return m;
    }

    static void Save(GameObject root, string name)
    {
        PrefabUtility.SaveAsPrefabAsset(root, Root + "/Prefabs/" + name + ".prefab");
        Object.DestroyImmediate(root);
    }
}
