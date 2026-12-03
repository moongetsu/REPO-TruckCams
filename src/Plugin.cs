#nullable enable
using System;
using System.Collections.Generic;
using System.Reflection;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using TMPro;
using UnityEngine;

namespace TruckHelmetCams;

[BepInPlugin(PluginGuid, PluginName, PluginVersion)]
[BepInDependency("REPOLib")]
public class Plugin : BaseUnityPlugin
{
    public const string PluginGuid = "com.moongetsu.truckcams";
    public const string PluginName = "TruckCams";
    public const string PluginVersion = "1.0.1";

    internal static ManualLogSource Log = null!;
    internal static Plugin Instance = null!;

    // Config entries (REPOConfig compatible)
    internal static ConfigEntry<bool> Enabled = null!;
    internal static ConfigEntry<UnlockMode> UnlockModeConfig = null!;
    internal static ConfigEntry<float> UpgradePriceMin = null!;
    internal static ConfigEntry<float> UpgradePriceMax = null!;
    internal static ConfigEntry<float> TeamUpgradePriceMin = null!;
    internal static ConfigEntry<float> TeamUpgradePriceMax = null!;
    internal static ConfigEntry<int> ShopSpawnChance = null!;
    internal static ConfigEntry<int> MaxInShop = null!;
    internal static ConfigEntry<bool> ShowHeadCamProp = null!;
    internal static ConfigEntry<int> ResolutionWidth = null!;
    internal static ConfigEntry<int> ResolutionHeight = null!;
    internal static ConfigEntry<int> RefreshFps = null!;
    internal static ConfigEntry<float> FieldOfView = null!;
    internal static ConfigEntry<float> FarClipPlane = null!;
    internal static ConfigEntry<bool> PixelatedScreen = null!;
    internal static ConfigEntry<bool> LowLightBoost = null!;
    internal static ConfigEntry<bool> ScaleQualityWithLevel = null!;
    internal static ConfigEntry<bool> QuadViewMode = null!;
    internal static ConfigEntry<bool> StaticBurstOnSwitch = null!;
    internal static ConfigEntry<float> MaxRenderDistance = null!;
    internal static ConfigEntry<float> AutoCycleSeconds = null!;
    internal static ConfigEntry<KeyCode> NextCamKey = null!;
    internal static ConfigEntry<KeyCode> PrevCamKey = null!;
    internal static ConfigEntry<bool> EnablePlacementHotkeys = null!;
    internal static ConfigEntry<KeyCode> SnapToCrosshairKey = null!;
    internal static ConfigEntry<bool> EnableDevTestHotkeys = null!;
    internal static ConfigEntry<KeyCode> DevAddMoneyKey = null!;
    internal static ConfigEntry<KeyCode> DevCycleModeResetKey = null!;
    internal static ConfigEntry<KeyCode> DevSpawnPreviewCamKey = null!;
    internal static ConfigEntry<bool> ShowPlayerLabel = null!;

    // Placement config
    internal static ConfigEntry<float> OffsetX = null!;
    internal static ConfigEntry<float> OffsetY = null!;
    internal static ConfigEntry<float> OffsetZ = null!;
    internal static ConfigEntry<float> RotY = null!;
    internal static ConfigEntry<float> PitchX = null!;
    internal static ConfigEntry<float> MonitorScale = null!;

    private Harmony? _harmony;

    private void Awake()
    {
        Instance = this;
        Log = Logger;

        // [General]
        Enabled = Config.Bind("General", "EnableMod", true, "Master switch for TruckHelmetCams.");
        ShowHeadCamProp = Config.Bind("General", "ShowHeadCamProp", true, "Mount a 3D strapped GoPro-style helmet camera on top of unlocked players' heads.");
        MaxRenderDistance = Config.Bind("General", "MaxRenderDistance", 12f, new ConfigDescription("Only render the helmet cam when you are within this distance of the truck monitor.", new AcceptableValueRange<float>(4f, 30f)));

        // [Shop]
        UnlockModeConfig = Config.Bind("Shop", "UnlockMode", UnlockMode.AnyMemberUnlocked, "AnyMemberUnlocked = TV activates when any player buys the Helmet Cam shop upgrade; AllMembersUnlocked = requires everyone to buy it; TeamShare = 1 upgrade unlocks all teammates; Free = always unlocked.");
        UpgradePriceMin = Config.Bind("Shop", "UpgradePriceMin", 4000f, new ConfigDescription("Minimum base price of the Individual Helmet Cam Upgrade in the Shop.", new AcceptableValueRange<float>(1000f, 50000f)));
        UpgradePriceMax = Config.Bind("Shop", "UpgradePriceMax", 6000f, new ConfigDescription("Maximum base price of the Individual Helmet Cam Upgrade in the Shop.", new AcceptableValueRange<float>(1000f, 50000f)));
        TeamUpgradePriceMin = Config.Bind("Shop", "TeamUpgradePriceMin", 8000f, new ConfigDescription("Minimum base price of the Team Helmet Cams Upgrade (TeamShare mode) in the Shop.", new AcceptableValueRange<float>(1000f, 100000f)));
        TeamUpgradePriceMax = Config.Bind("Shop", "TeamUpgradePriceMax", 12000f, new ConfigDescription("Maximum base price of the Team Helmet Cams Upgrade (TeamShare mode) in the Shop.", new AcceptableValueRange<float>(1000f, 100000f)));
        ShopSpawnChance = Config.Bind("Shop", "ShopSpawnChance", 50, new ConfigDescription("Percent chance (0-100) for the Helmet Cam Upgrade to appear in the Service Station shop each visit. 100 = guaranteed.", new AcceptableValueRange<int>(0, 100)));
        MaxInShop = Config.Bind("Shop", "MaxInShop", 1, new ConfigDescription("Maximum number of Helmet Cam Upgrades that can appear in a single shop visit.", new AcceptableValueRange<int>(1, 4)));

        // [Display]
        ResolutionWidth = Config.Bind("Display", "ResolutionWidth", 320, new ConfigDescription("Horizontal resolution of the helmet cam feed.", new AcceptableValueRange<int>(128, 640)));
        ResolutionHeight = Config.Bind("Display", "ResolutionHeight", 180, new ConfigDescription("Vertical resolution of the helmet cam feed.", new AcceptableValueRange<int>(72, 360)));
        RefreshFps = Config.Bind("Display", "RefreshFps", 15, new ConfigDescription("Helmet cam render framerate (lower = better performance).", new AcceptableValueRange<int>(5, 60)));
        FieldOfView = Config.Bind("Display", "FieldOfView", 80f, new ConfigDescription("Wide-angle helmet cam FOV.", new AcceptableValueRange<float>(50f, 110f)));
        FarClipPlane = Config.Bind("Display", "FarClipPlane", 45f, new ConfigDescription("Helmet cam draw distance.", new AcceptableValueRange<float>(15f, 120f)));
        PixelatedScreen = Config.Bind("Display", "PixelatedScreen", true, "Use crisp pixelated Point filtering for the retro CRT look.");
        LowLightBoost = Config.Bind("Display", "LowLightBoost", true, "Subtle short-range low-light visibility boost on the helmet cam feed (does not affect actual gameplay lighting).");
        ScaleQualityWithLevel = Config.Bind("Display", "ScaleQualityWithLevel", true, "Higher Helmet Cam upgrade levels (up to Level 5) improve FPS, draw distance, night-vision brightness, and FOV.");
        QuadViewMode = Config.Bind("Display", "QuadViewMode", false, "Split the CRT screen into a 2x2 quad view showing up to 4 unlocked teammates at once.");
        StaticBurstOnSwitch = Config.Bind("Display", "StaticBurstOnSwitch", true, "Play a brief 0.25s CRT static glitch burst when switching camera channels.");
        ShowPlayerLabel = Config.Bind("Display", "ShowPlayerLabel", true, "Show camera index and player name overlay on the CRT screen.");
        AutoCycleSeconds = Config.Bind("Display", "AutoCycleSeconds", 0f, new ConfigDescription("Automatically switch to the next teammate every N seconds (0 = manual only).", new AcceptableValueRange<float>(0f, 60f)));

        // [Placement]
        OffsetX = Config.Bind("Placement", "OffsetX", -1.9539f, new ConfigDescription("Monitor X offset relative to TruckSafetySpawnPoint.", new AcceptableValueRange<float>(-4f, 4f)));
        OffsetY = Config.Bind("Placement", "OffsetY", -0.5845f, new ConfigDescription("Monitor Y offset relative to TruckSafetySpawnPoint.", new AcceptableValueRange<float>(-3f, 3f)));
        OffsetZ = Config.Bind("Placement", "OffsetZ", 1.8132f, new ConfigDescription("Monitor Z offset relative to TruckSafetySpawnPoint.", new AcceptableValueRange<float>(-5f, 5f)));
        RotY = Config.Bind("Placement", "RotY", 180f, new ConfigDescription("Monitor yaw rotation relative to TruckSafetySpawnPoint.", new AcceptableValueRange<float>(-180f, 180f)));
        PitchX = Config.Bind("Placement", "PitchX", 0f, new ConfigDescription("Monitor tilt.", new AcceptableValueRange<float>(-45f, 45f)));
        MonitorScale = Config.Bind("Placement", "MonitorScale", 1.0f, new ConfigDescription("Overall scale of the CRT workstation.", new AcceptableValueRange<float>(0.4f, 2.0f)));

        // [Hotkeys]
        NextCamKey = Config.Bind("Hotkeys", "NextCamKey", KeyCode.RightBracket, "Key to switch to the next teammate's helmet cam when near the monitor.");
        PrevCamKey = Config.Bind("Hotkeys", "PrevCamKey", KeyCode.LeftBracket, "Key to switch to the previous teammate's helmet cam when near the monitor.");
        EnablePlacementHotkeys = Config.Bind("Hotkeys", "EnablePlacementHotkeys", false, "Enable F8 crosshair-snap placement hotkey.");
        SnapToCrosshairKey = Config.Bind("Hotkeys", "SnapToCrosshairKey", KeyCode.F8, "Aim at a surface in the truck and press this key to snap the CRT workstation there and save coordinates.");
        EnableDevTestHotkeys = Config.Bind("Hotkeys", "EnableDevTestHotkeys", false, "Enable developer test hotkeys (F6 add money, F7/Shift+F7 spawn upgrade box, F9 head cam preview).");
        DevAddMoneyKey = Config.Bind("Hotkeys", "DevAddMoneyKey", KeyCode.F6, "Dev hotkey: add +$10K run currency to test purchasing.");
        DevCycleModeResetKey = Config.Bind("Hotkeys", "DevSpawnUpgradeKey", KeyCode.F7, "Dev hotkey: spawn a physical Helmet Cam Upgrade Box (Shift+F7 for Team box).");
        DevSpawnPreviewCamKey = Config.Bind("Hotkeys", "DevSpawnPreviewCamKey", KeyCode.F9, "Dev hotkey: spawn/move a 3D strapped helmet cam preview right in front of you to inspect it.");

        UnlockModeConfig.SettingChanged += (_, _) => HelmetCamShopUpgrade.SyncShopItemAvailability();
        OffsetX.SettingChanged += (_, _) => HelmetCamManager.ApplyPlacement();
        OffsetY.SettingChanged += (_, _) => HelmetCamManager.ApplyPlacement();
        OffsetZ.SettingChanged += (_, _) => HelmetCamManager.ApplyPlacement();
        RotY.SettingChanged += (_, _) => HelmetCamManager.ApplyPlacement();
        PitchX.SettingChanged += (_, _) => HelmetCamManager.ApplyPlacement();
        MonitorScale.SettingChanged += (_, _) => HelmetCamManager.ApplyPlacement();
        ResolutionWidth.SettingChanged += (_, _) => HelmetCamManager.RebuildRenderTexture();
        ResolutionHeight.SettingChanged += (_, _) => HelmetCamManager.RebuildRenderTexture();
        PixelatedScreen.SettingChanged += (_, _) => HelmetCamManager.RebuildRenderTexture();

        _harmony = new Harmony(PluginGuid);
        _harmony.PatchAll();

        var mgrGo = new GameObject("TruckHelmetCams_Manager");
        DontDestroyOnLoad(mgrGo);
        mgrGo.AddComponent<HelmetCamManager>();

        Log.LogInfo($"{PluginName} v{PluginVersion} loaded!");
    }

    private void OnDestroy()
    {
        _harmony?.UnpatchSelf();
    }
}

[HarmonyPatch]
internal static class LifecyclePatches
{
    [HarmonyPatch(typeof(SemiFunc), nameof(SemiFunc.OnLevelGenDone))]
    [HarmonyPostfix]
    private static void OnLevelGenDonePostfix()
    {
        HelmetCamManager.OnLevelReady();
    }

    [HarmonyPatch(typeof(RunManager), nameof(RunManager.LeaveToMainMenu))]
    [HarmonyPostfix]
    private static void OnLeaveToMainMenuPostfix()
    {
        HelmetCamManager.CleanupMonitor();
    }
}

internal class HelmetCamManager : MonoBehaviour
{
    private static HelmetCamManager? _instance;

    private GameObject? _monitorRoot;
    private Transform? _anchorTransform;
    private Collider? _interactCollider;
    private MeshRenderer? _screenRenderer;
    private Material? _screenMaterial;
    private Material? _offlineMaterial;
    private Material? _staticMaterial;
    private Texture2D? _staticTexture;
    private readonly List<Material> _runtimeMaterials = new();
    private TextMeshPro? _labelText;
    private TextMeshPro? _recText;
    private TextMeshPro? _centerStatusText;

    private Camera? _helmetCam;
    private Light? _lowLight;
    private RenderTexture? _renderTexture;
    private readonly Dictionary<int, GameObject> _headCamProps = new();
    private GameObject? _previewCamProp;

    private int _currentIndex;
    private float _renderTimer;
    private float _cycleTimer;
    private float _blinkTimer;
    private float _propSyncTimer;
    private float _staticTimer;
    private string _toastMessage = "";
    private float _toastTimer;

    private void Awake()
    {
        _instance = this;
    }

    private void OnDestroy()
    {
        CleanupMonitor();
        if (_instance == this) _instance = null;
    }

    public static bool IsAllowedTruckScene()
    {
        try
        {
            return !SemiFunc.RunIsLobby() && !SemiFunc.RunIsArena();
        }
        catch
        {
            return true;
        }
    }

    public static void OnLevelReady()
    {
        if (_instance == null) return;
        _instance.SpawnMonitorIfNeeded();
    }

    public static void CleanupMonitor()
    {
        if (_instance == null) return;
        _instance.DestroyMonitorInternal();
    }

    public static void ApplyPlacement()
    {
        if (_instance == null || _instance._monitorRoot == null || _instance._anchorTransform == null)
            return;

        var t = _instance._monitorRoot.transform;
        t.localPosition = new Vector3(Plugin.OffsetX.Value, Plugin.OffsetY.Value, Plugin.OffsetZ.Value);
        t.localRotation = Quaternion.Euler(Plugin.PitchX.Value, Plugin.RotY.Value, 0f);
        t.localScale = Vector3.one * Plugin.MonitorScale.Value;
    }

    public static void RebuildRenderTexture()
    {
        if (_instance == null || _instance._helmetCam == null) return;
        _instance.CreateOrReplaceRenderTexture();
    }

    private void DestroyMonitorInternal()
    {
        if (_helmetCam != null)
        {
            _helmetCam.targetTexture = null;
            Destroy(_helmetCam.gameObject);
            _helmetCam = null;
            _lowLight = null;
        }
        if (_renderTexture != null)
        {
            _renderTexture.Release();
            Destroy(_renderTexture);
            _renderTexture = null;
        }
        if (_screenMaterial != null) { Destroy(_screenMaterial); _screenMaterial = null; }
        if (_offlineMaterial != null) { Destroy(_offlineMaterial); _offlineMaterial = null; }
        if (_staticMaterial != null) { Destroy(_staticMaterial); _staticMaterial = null; }
        if (_staticTexture != null) { Destroy(_staticTexture); _staticTexture = null; }
        foreach (var m in _runtimeMaterials)
            if (m != null) Destroy(m);
        _runtimeMaterials.Clear();
        if (_monitorRoot != null)
        {
            Destroy(_monitorRoot);
            _monitorRoot = null;
        }
        if (_previewCamProp != null)
        {
            Destroy(_previewCamProp);
            _previewCamProp = null;
        }
        foreach (var kv in _headCamProps)
        {
            if (kv.Value != null) Destroy(kv.Value);
        }
        _headCamProps.Clear();
        _anchorTransform = null;
        _interactCollider = null;
        _screenRenderer = null;
        _screenMaterial = null;
        _labelText = null;
        _recText = null;
        _centerStatusText = null;
    }

    private void SpawnMonitorIfNeeded()
    {
        DestroyMonitorInternal();

        if (!Plugin.Enabled.Value || !IsAllowedTruckScene())
            return;

        Transform? anchor = null;
        if (TruckSafetySpawnPoint.instance != null)
            anchor = TruckSafetySpawnPoint.instance.transform;
        else if (TruckHealer.instance != null)
            anchor = TruckHealer.instance.transform;
        else if (TruckScreenText.instance != null)
            anchor = TruckScreenText.instance.transform;

        if (anchor == null)
        {
            Plugin.Log.LogWarning("Could not find truck anchor for HelmetCam CRT monitor.");
            return;
        }

        _anchorTransform = anchor;

        GameObject? crt = ObjModelLoader.LoadEmbeddedMonitor("TruckHelmetCamCRT");
        if (crt == null)
        {
            Plugin.Log.LogError("Failed to load embedded truck_crt_monitor.obj.");
            return;
        }

        _monitorRoot = crt;
        _monitorRoot.transform.SetParent(anchor, false);
        ApplyPlacement();

        // Add collider for looking/clicking at the monitor to switch cams
        var col = _monitorRoot.AddComponent<BoxCollider>();
        col.center = new Vector3(0f, 0.32f, 0.05f);
        col.size = new Vector3(0.68f, 0.64f, 0.52f);
        _interactCollider = col;

        // Add pressable physical CRT buttons on the front control strip (Blender Y=-0.168 -> Unity Z=+0.168, Y=0.215)
        CreatePressableButton(
            "CRT_NextCamButton",
            new Vector3(-0.16f, 0.215f, 0.172f),
            new Vector3(0.095f, 0.044f, 0.024f),
            new Color(0.92f, 0.70f, 0.08f, 1f),
            () => OnMonitorAction(1)
        );
        CreatePressableButton(
            "CRT_PrevCamButton",
            new Vector3(-0.03f, 0.215f, 0.172f),
            new Vector3(0.045f, 0.040f, 0.024f),
            new Color(0.32f, 0.36f, 0.39f, 1f),
            () => OnMonitorAction(-1)
        );

        // Dark CRT glass backing quad (so TV OFFLINE / NO HELMET CAM pops cleanly instead of showing rusty metal)
        var offlineQuad = GameObject.CreatePrimitive(PrimitiveType.Quad);
        offlineQuad.name = "HelmetCamOfflineGlass";
        Destroy(offlineQuad.GetComponent<Collider>());
        offlineQuad.transform.SetParent(_monitorRoot.transform, false);
        offlineQuad.transform.localPosition = new Vector3(0f, 0.41f, 0.1285f);
        offlineQuad.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
        offlineQuad.transform.localScale = new Vector3(0.495f, 0.275f, 1f);
        _offlineMaterial = new Material(Shader.Find("Unlit/Color") ?? Shader.Find("Standard"));
        if (_offlineMaterial.HasProperty("_Color"))
            _offlineMaterial.SetColor("_Color", new Color(0.03f, 0.045f, 0.06f, 1f));
        offlineQuad.GetComponent<MeshRenderer>().sharedMaterial = _offlineMaterial;

        // Create screen quad inside the front bezel (Blender Y=-0.122 -> Unity Z=+0.122, place at Z=+0.130, Y=0.41)
        var screenQuad = GameObject.CreatePrimitive(PrimitiveType.Quad);
        screenQuad.name = "HelmetCamScreen";
        Destroy(screenQuad.GetComponent<Collider>());
        screenQuad.transform.SetParent(_monitorRoot.transform, false);
        screenQuad.transform.localPosition = new Vector3(0f, 0.41f, 0.130f);
        screenQuad.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
        screenQuad.transform.localScale = new Vector3(0.49f, 0.27f, 1f);

        _screenRenderer = screenQuad.GetComponent<MeshRenderer>();
        Shader unlit = Shader.Find("Unlit/Texture") ?? Shader.Find("Standard");
        _screenMaterial = new Material(unlit);
        if (_screenMaterial.HasProperty("_Color"))
            _screenMaterial.SetColor("_Color", Color.white);
        _screenRenderer.sharedMaterial = _screenMaterial;

        // Procedural CRT static noise material for 0.25s channel-switch burst
        _staticTexture = CreateStaticNoiseTexture();
        _staticMaterial = new Material(unlit) { mainTexture = _staticTexture };
        if (_staticMaterial.HasProperty("_Color"))
            _staticMaterial.SetColor("_Color", Color.white);

        // Create subtle 3D TMP overlay on the screen (top-left player name, top-right REC, center status)
        _labelText = CreateScreenLabel("CamLabel", new Vector3(0.230f, 0.520f, 0.135f), new Vector2(0f, 1f), TextAlignmentOptions.TopLeft, Color.white);
        _recText = CreateScreenLabel("RecLabel", new Vector3(-0.230f, 0.520f, 0.135f), new Vector2(1f, 1f), TextAlignmentOptions.TopRight, new Color(1f, 0.22f, 0.18f, 1f));
        _recText.text = "● REC";
        _recText.enabled = false;
        _centerStatusText = CreateScreenLabel("CenterStatus", new Vector3(0f, 0.41f, 0.136f), new Vector2(0.5f, 0.5f), TextAlignmentOptions.Center, new Color(0.98f, 0.80f, 0.18f, 1f));
        _centerStatusText.fontSize = 0.42f;
        _centerStatusText.enableWordWrapping = true;
        _centerStatusText.rectTransform.sizeDelta = new Vector2(0.46f, 0.25f);
        _centerStatusText.enabled = false;

        // Create dedicated offscreen helmet camera + optional low-light headlamp boost
        var camGo = new GameObject("TruckHelmetCam_Camera");
        DontDestroyOnLoad(camGo);
        _helmetCam = camGo.AddComponent<Camera>();
        _helmetCam.enabled = false; // Manual Render() only!
        _lowLight = camGo.AddComponent<Light>();
        _lowLight.type = LightType.Point;
        _lowLight.color = new Color(0.85f, 0.95f, 1.0f, 1f);
        _lowLight.range = 7.5f;
        _lowLight.intensity = 0.65f;
        _lowLight.enabled = false;

        CreateOrReplaceRenderTexture();
        _currentIndex = 0;
        _renderTimer = 0f;
        _cycleTimer = 0f;

        Plugin.Log.LogInfo($"Spawned TruckHelmetCam CRT monitor anchored to '{anchor.name}'.");
    }

    private void CreatePressableButton(string btnName, Vector3 localPos, Vector3 size, Color color, Action onPressed)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = btnName;
        go.transform.SetParent(_monitorRoot!.transform, false);
        go.transform.localPosition = localPos;
        go.transform.localScale = size;

        var mr = go.GetComponent<MeshRenderer>();
        var mat = new Material(Shader.Find("Standard") ?? Shader.Find("Sprites/Default"));
        if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
        if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", 0.25f);
        if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", 0.30f);
        mr.sharedMaterial = mat;
        _runtimeMaterials.Add(mat);

        var btn = go.AddComponent<CrtButton>();
        btn.OnPressed = onPressed;
    }

    private void OnMonitorAction(int delta)
    {
        var players = GameDirector.instance?.PlayerList;
        if (players == null || players.Count == 0) return;
        CyclePlayer(delta, players.Count);
    }

    private static TMP_FontAsset? FindGameFont()
    {
        if (TruckScreenText.instance != null)
        {
            var t = TruckScreenText.instance.GetComponentInChildren<TMP_Text>(true);
            if (t != null && t.font != null) return t.font;
        }
        var anyWorld = FindObjectOfType<TextMeshPro>();
        if (anyWorld != null && anyWorld.font != null) return anyWorld.font;
        var anyUi = FindObjectOfType<TextMeshProUGUI>();
        if (anyUi != null && anyUi.font != null) return anyUi.font;
        return null;
    }

    private TextMeshPro CreateScreenLabel(string objName, Vector3 localPos, Vector2 pivot, TextAlignmentOptions align, Color color)
    {
        var go = new GameObject(objName);
        go.transform.SetParent(_monitorRoot!.transform, false);
        go.transform.localPosition = localPos;
        go.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);

        var tmp = go.AddComponent<TextMeshPro>();
        var gameFont = FindGameFont();
        if (gameFont != null)
            tmp.font = gameFont;
        tmp.alignment = align;
        tmp.fontSize = 0.30f;
        tmp.fontStyle = FontStyles.Bold;
        tmp.color = color;
        tmp.enableWordWrapping = false;
        tmp.rectTransform.pivot = pivot;
        tmp.rectTransform.sizeDelta = new Vector2(0.36f, 0.08f);
        return tmp;
    }

    private void CreateOrReplaceRenderTexture()
    {
        if (_helmetCam == null) return;

        if (_renderTexture != null)
        {
            _helmetCam.targetTexture = null;
            _renderTexture.Release();
            Destroy(_renderTexture);
        }

        int w = Mathf.Clamp(Plugin.ResolutionWidth.Value, 128, 640);
        int h = Mathf.Clamp(Plugin.ResolutionHeight.Value, 72, 360);
        _renderTexture = new RenderTexture(w, h, 16, RenderTextureFormat.ARGB32)
        {
            filterMode = Plugin.PixelatedScreen.Value ? FilterMode.Point : FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp
        };
        _renderTexture.Create();

        _helmetCam.targetTexture = _renderTexture;
        if (_screenMaterial != null)
            _screenMaterial.mainTexture = _renderTexture;
    }

    private void Update()
    {
        if (!Plugin.Enabled.Value)
            return;

        var players = GameDirector.instance?.PlayerList;
        if (players == null || players.Count == 0)
            return;

        SyncHeadCamProps(players);

        if (_monitorRoot == null || _helmetCam == null)
            return;

        var mainCam = GameDirector.instance?.MainCamera ?? Camera.main;
        if (mainCam == null)
            return;

        // Dev placement hotkey: aim at any surface in truck and press F8 to snap CRT there
        if (Plugin.EnablePlacementHotkeys.Value && Plugin.SnapToCrosshairKey.Value != KeyCode.None && Input.GetKeyDown(Plugin.SnapToCrosshairKey.Value) && _anchorTransform != null)
        {
            SnapMonitorToCrosshair(mainCam);
        }

        // Dev hotkey F6: add +$10K run currency
        if (Plugin.EnableDevTestHotkeys.Value && Plugin.DevAddMoneyKey.Value != KeyCode.None && Input.GetKeyDown(Plugin.DevAddMoneyKey.Value))
        {
            try
            {
                int cur = SemiFunc.StatGetRunCurrency();
                SemiFunc.StatSetRunCurrency(cur + 10);
                _toastMessage = $"DEV: +$10K (NOW ${cur + 10}K)";
                _toastTimer = 2.5f;
                Plugin.Log.LogInfo($"[DEV F6] Added +$10K -> ${cur + 10}K");
            }
            catch (Exception ex) { Plugin.Log.LogWarning($"[DEV F6] Failed: {ex.Message}"); }
        }

        // Dev hotkey F7: spawn Individual (teal) or Shift+F7: spawn Team (purple) Helmet Cam Upgrade Box
        if (Plugin.EnableDevTestHotkeys.Value && Plugin.DevCycleModeResetKey.Value != KeyCode.None && Input.GetKeyDown(Plugin.DevCycleModeResetKey.Value))
        {
            bool spawnTeam = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
            Vector3 spawnPos = mainCam.transform.position + mainCam.transform.forward * 1.1f;
            Quaternion spawnRot = Quaternion.LookRotation(-mainCam.transform.forward, Vector3.up);
            var spawned = HelmetCamShopUpgrade.SpawnUpgradeBox(spawnPos, spawnRot, forceTeam: spawnTeam);
            _toastMessage = spawned != null
                ? (spawnTeam ? "DEV: SPAWNED\nTEAM HELMET CAMS" : "DEV: SPAWNED\nHELMET CAM")
                : "DEV: SPAWN FAILED\n(CHECK LOG)";
            _toastTimer = 2.5f;
            Plugin.Log.LogInfo($"[DEV F7] SpawnUpgradeBox(team={spawnTeam}) -> {(spawned != null ? spawned.name : "null")}");
        }

        // Dev hotkey F9: spawn/move a 3D strapped helmet cam preview right in front of you
        if (Plugin.EnableDevTestHotkeys.Value && Plugin.DevSpawnPreviewCamKey.Value != KeyCode.None && Input.GetKeyDown(Plugin.DevSpawnPreviewCamKey.Value))
        {
            if (_previewCamProp == null)
                _previewCamProp = ObjModelLoader.LoadEmbeddedHeadCam("HelmetCamDevPreview");
            if (_previewCamProp != null)
            {
                Vector3 pos = mainCam.transform.position + mainCam.transform.forward * 0.65f;
                Quaternion rot = Quaternion.LookRotation(-mainCam.transform.forward, Vector3.up);
                _previewCamProp.transform.SetPositionAndRotation(pos, rot);
                _previewCamProp.SetActive(true);
                Plugin.Log.LogInfo($"[DEV F9] Spawned 3D head cam preview at {pos}");
            }
        }

        // Periodically sync 3D strapped head-cam props on all unlocked players
        _propSyncTimer += Time.deltaTime;
        if (_propSyncTimer >= 1.0f)
        {
            _propSyncTimer = 0f;
            SyncHeadCamProps(players);
        }

        if (_toastTimer > 0f)
            _toastTimer -= Time.deltaTime;

        // Only active when local player is near the truck monitor
        float dist = Vector3.Distance(mainCam.transform.position, _monitorRoot.transform.position);
        bool nearMonitor = dist <= Plugin.MaxRenderDistance.Value;
        if (!nearMonitor)
            return;

        // Handle switching teammates via keyboard shortcuts (physical CRT buttons handle click/E directly)
        if (dist <= 6.5f)
        {
            if (Input.GetKeyDown(Plugin.NextCamKey.Value))
                CyclePlayer(1, players.Count);
            else if (Input.GetKeyDown(Plugin.PrevCamKey.Value))
                CyclePlayer(-1, players.Count);
        }

        // Static burst animation on channel switch
        if (_staticTimer > 0f)
        {
            _staticTimer -= Time.deltaTime;
            if (_screenRenderer != null && _staticMaterial != null)
            {
                _screenRenderer.enabled = true;
                _screenRenderer.sharedMaterial = _staticMaterial;
                _staticMaterial.mainTextureOffset = new Vector2(UnityEngine.Random.value, UnityEngine.Random.value);
            }
            return;
        }
        else if (_screenRenderer != null && _screenMaterial != null && _screenRenderer.sharedMaterial != _screenMaterial)
        {
            _screenRenderer.sharedMaterial = _screenMaterial;
        }

        // Optional auto-cycle
        if (Plugin.AutoCycleSeconds.Value > 0.5f && players.Count > 1)
        {
            _cycleTimer += Time.deltaTime;
            if (_cycleTimer >= Plugin.AutoCycleSeconds.Value)
            {
                _cycleTimer = 0f;
                CyclePlayer(1, players.Count);
            }
        }

        // Blink REC indicator only when current channel is live
        _blinkTimer += Time.deltaTime;
        if (_recText != null)
        {
            bool liveNow = _screenRenderer != null && _screenRenderer.enabled;
            _recText.enabled = liveNow && Plugin.ShowPlayerLabel.Value && (Mathf.FloorToInt(_blinkTimer * 2f) % 2 == 0);
        }

        // Throttled manual camera render (scales FPS with upgrade level 1-5 when ScaleQualityWithLevel is enabled)
        int currentTargetLvl = 1;
        if (_currentIndex >= 0 && _currentIndex < players.Count && players[_currentIndex] != null)
            currentTargetLvl = UnlockState.GetEffectiveCamLevel(players[_currentIndex], players);
        int effectiveFps = Plugin.ScaleQualityWithLevel.Value && Plugin.UnlockModeConfig.Value != UnlockMode.Free
            ? (5 + currentTargetLvl * 5) // Lvl 1=10, 2=15, 3=20, 4=25, 5=30 FPS
            : Mathf.Clamp(Plugin.RefreshFps.Value, 5, 60);

        float interval = 1f / Mathf.Clamp(effectiveFps, 5, 60);
        _renderTimer += Time.deltaTime;
        if (_renderTimer < interval)
            return;
        _renderTimer = 0f;

        if (_currentIndex < 0 || _currentIndex >= players.Count)
            _currentIndex = 0;

        PlayerAvatar? target = players[_currentIndex];
        if (target == null)
            return;

        bool tvUnlocked = UnlockState.IsTvUnlocked(players);
        bool targetUnlocked = tvUnlocked && UnlockState.HasHelmetCam(target, players);
        if (_screenRenderer != null)
            _screenRenderer.enabled = targetUnlocked;

        if (_centerStatusText != null)
        {
            if (_toastTimer > 0f)
            {
                _centerStatusText.enabled = true;
                _centerStatusText.text = _toastMessage;
            }
            else if (!tvUnlocked)
            {
                _centerStatusText.enabled = true;
                _centerStatusText.text = Plugin.UnlockModeConfig.Value == UnlockMode.AllMembersUnlocked
                    ? "TV OFFLINE\nALL MEMBERS NEED HELMET CAM UPGRADE"
                    : "TV OFFLINE\nBUY HELMET CAM UPGRADE IN SHOP";
            }
            else if (!targetUnlocked)
            {
                _centerStatusText.enabled = true;
                string pName = string.IsNullOrEmpty(target.playerName) ? $"PLAYER {_currentIndex + 1}" : target.playerName;
                _centerStatusText.text = $"{pName}\nNO HELMET CAM";
            }
            else
            {
                _centerStatusText.enabled = false;
            }
        }

        if (_labelText != null)
        {
            _labelText.enabled = Plugin.ShowPlayerLabel.Value && targetUnlocked;
            if (_labelText.enabled)
            {
                string pName = string.IsNullOrEmpty(target.playerName) ? $"PLAYER {_currentIndex + 1}" : target.playerName;
                string lvlTag = Plugin.ScaleQualityWithLevel.Value && Plugin.UnlockModeConfig.Value != UnlockMode.Free
                    ? (currentTargetLvl >= 5 ? " [MAX]" : $" [L{currentTargetLvl}]")
                    : "";
                _labelText.text = $"CAM {_currentIndex + 1}/{players.Count} {pName}{lvlTag}";
            }
        }

        if (_recText != null && !targetUnlocked)
            _recText.enabled = false;

        if (targetUnlocked)
        {
            if (Plugin.QuadViewMode.Value)
                RenderQuadView(players, mainCam);
            else
                RenderHelmetView(target, mainCam, new Rect(0f, 0f, 1f, 1f), clearTarget: true);
        }
    }

    private static Texture2D CreateStaticNoiseTexture()
    {
        const int size = 64;
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Repeat
        };
        var px = new Color[size * size];
        for (int i = 0; i < px.Length; i++)
        {
            float v = UnityEngine.Random.Range(0.08f, 0.72f);
            px[i] = new Color(v, v, v * 1.05f, 1f);
        }
        tex.SetPixels(px);
        tex.Apply();
        return tex;
    }

    private void RenderQuadView(List<PlayerAvatar> players, Camera mainCam)
    {
        var unlocked = new List<PlayerAvatar>(4);
        foreach (var p in players)
        {
            if (p != null && UnlockState.HasHelmetCam(p, players))
            {
                unlocked.Add(p);
                if (unlocked.Count == 4) break;
            }
        }
        if (unlocked.Count == 0) return;

        if (_labelText != null && _labelText.enabled)
            _labelText.text = $"QUAD VIEW ({unlocked.Count}/4)";

        Rect[] rects =
        {
            new Rect(0f,   0.5f, 0.5f, 0.5f),
            new Rect(0.5f, 0.5f, 0.5f, 0.5f),
            new Rect(0f,   0f,   0.5f, 0.5f),
            new Rect(0.5f, 0f,   0.5f, 0.5f)
        };

        for (int i = 0; i < unlocked.Count; i++)
            RenderHelmetView(unlocked[i], mainCam, rects[i], clearTarget: i == 0);
    }

    private const string HeadTopRigPath =
        "[RIG]/code_lean/code_tilt/ANIM BOT/_____________________________________/ANIM BODY BOT/_____________________________________/ANIM BODY TOP/code_body_top_up/code_body_top_side/_____________________________________/ANIM HEAD BOT/code_head_bot_up/code_head_bot_side/_____________________________________/ANIM HEAD TOP/code_head_top";

    private void SyncHeadCamProps(List<PlayerAvatar> players)
    {
        var activeIds = new HashSet<int>();
        foreach (var p in players)
        {
            if (p == null) continue;
            int id = p.GetInstanceID();
            activeIds.Add(id);
            bool shouldShow = Plugin.ShowHeadCamProp.Value && UnlockState.HasHelmetCam(p, players);

            if (!shouldShow)
            {
                if (_headCamProps.TryGetValue(id, out var existing) && existing != null)
                    existing.SetActive(false);
                continue;
            }

            Transform? mount = p.playerAvatarVisuals?.transform.Find(HeadTopRigPath)
                ?? p.playerAvatarVisuals?.attachPointTopHeadMiddle;
            if (mount == null) continue;

            if (_headCamProps.TryGetValue(id, out var prop) && prop != null)
            {
                if (prop.transform.parent != mount)
                    prop.transform.SetParent(mount, false);
                if (!prop.activeSelf) prop.SetActive(true);
                continue;
            }

            var camProp = ObjModelLoader.LoadEmbeddedHeadCam($"HelmetCamProp_{id}");
            if (camProp == null) continue;

            bool isRigBone = mount.name == "code_head_top";
            camProp.transform.SetParent(mount, false);
            camProp.transform.localPosition = isRigBone ? new Vector3(0f, 0.22f, 0.02f) : new Vector3(0f, 0.01f, 0.02f);
            camProp.transform.localRotation = Quaternion.identity;

            // Safe positive scale compensation so mirrored/animated bones never invert triangle winding
            Vector3 ps = mount.lossyScale;
            float sx = 0.85f / Mathf.Clamp(Mathf.Abs(ps.x), 0.25f, 4f);
            float sy = 0.85f / Mathf.Clamp(Mathf.Abs(ps.y), 0.25f, 4f);
            float sz = 0.85f / Mathf.Clamp(Mathf.Abs(ps.z), 0.25f, 4f);
            camProp.transform.localScale = new Vector3(sx, sy, sz);

            // Hide from local player's first-person MainCamera, keep visible on remote players
            bool isLocalPlayer = p == PlayerAvatar.instance || p.isLocal;
            if (isLocalPlayer)
            {
                int localLayer = LayerMask.NameToLayer("PlayerVisualsLocal");
                foreach (var r in camProp.GetComponentsInChildren<Renderer>(true))
                {
                    if (localLayer >= 0) r.gameObject.layer = localLayer;
                    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly;
                }
            }
            else
            {
                int remoteLayer = mount.gameObject.layer;
                foreach (var r in camProp.GetComponentsInChildren<Renderer>(true))
                {
                    r.gameObject.layer = remoteLayer;
                    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                }
            }

            _headCamProps[id] = camProp;
            Plugin.Log.LogInfo($"[HeadCamProp] Attached GoPro to '{p.playerName}' (isLocal={isLocalPlayer}, mount={mount.name}, lossyScale={ps}).");
        }

        // Prune disconnected players' props
        List<int>? stale = null;
        foreach (var kv in _headCamProps)
        {
            if (!activeIds.Contains(kv.Key))
            {
                if (kv.Value != null) Destroy(kv.Value);
                stale ??= new List<int>();
                stale.Add(kv.Key);
            }
        }
        if (stale != null)
        {
            foreach (int k in stale) _headCamProps.Remove(k);
        }
    }

    private void SnapMonitorToCrosshair(Camera mainCam)
    {
        if (_anchorTransform == null || _monitorRoot == null) return;

        bool prevCol = _interactCollider != null && _interactCollider.enabled;
        if (_interactCollider != null) _interactCollider.enabled = false;
        try
        {
            var hits = Physics.RaycastAll(mainCam.transform.position, mainCam.transform.forward, 8f, ~0, QueryTriggerInteraction.Ignore);
            Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
            foreach (var h in hits)
            {
                if (h.collider == null || h.collider.transform.IsChildOf(_monitorRoot.transform))
                    continue;
                if (PlayerAvatar.instance != null && h.collider.transform.IsChildOf(PlayerAvatar.instance.transform))
                    continue;

                Vector3 localPos = _anchorTransform.InverseTransformPoint(h.point);
                Vector3 toPlayer = mainCam.transform.position - h.point;
                toPlayer.y = 0f;
                float worldYaw = toPlayer.sqrMagnitude > 0.001f
                    ? Quaternion.LookRotation(toPlayer.normalized, Vector3.up).eulerAngles.y
                    : 0f;
                float localYaw = Mathf.DeltaAngle(_anchorTransform.eulerAngles.y, worldYaw);

                Plugin.OffsetX.Value = (float)Math.Round(localPos.x, 4);
                Plugin.OffsetY.Value = (float)Math.Round(localPos.y, 4);
                Plugin.OffsetZ.Value = (float)Math.Round(localPos.z, 4);
                Plugin.RotY.Value    = (float)Math.Round(localYaw, 1);
                Plugin.PitchX.Value  = 0f;
                Plugin.Instance.Config.Save();
                ApplyPlacement();

                Plugin.Log.LogInfo($"[F8 SNAP] Anchor='{_anchorTransform.name}' LocalPos=({Plugin.OffsetX.Value}, {Plugin.OffsetY.Value}, {Plugin.OffsetZ.Value}) RotY={Plugin.RotY.Value}");
                return;
            }
            Plugin.Log.LogWarning("[F8 SNAP] No surface hit within 8m.");
        }
        finally
        {
            if (_interactCollider != null) _interactCollider.enabled = prevCol;
        }
    }

    private void CyclePlayer(int delta, int count)
    {
        if (count <= 0) return;
        _currentIndex = (_currentIndex + delta + count) % count;
        _cycleTimer = 0f;
        if (Plugin.StaticBurstOnSwitch.Value)
            _staticTimer = 0.25f;
    }

    private static readonly FieldInfo? ClientCamValidField = typeof(PlayerAvatar).GetField("clientCameraStateValid", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
    private static readonly FieldInfo? ClientCamPosField   = typeof(PlayerAvatar).GetField("clientCameraPosition", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
    private static readonly FieldInfo? ClientCamRotField   = typeof(PlayerAvatar).GetField("clientCameraRotation", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);

    private static bool TryGetClientCamera(PlayerAvatar target, out Vector3 pos, out Quaternion rot)
    {
        pos = Vector3.zero;
        rot = Quaternion.identity;
        if (ClientCamValidField == null || ClientCamPosField == null || ClientCamRotField == null)
            return false;
        if (ClientCamValidField.GetValue(target) is not bool valid || !valid)
            return false;
        if (ClientCamPosField.GetValue(target) is Vector3 p && ClientCamRotField.GetValue(target) is Quaternion r)
        {
            pos = p;
            rot = r;
            return true;
        }
        return false;
    }

    private void RenderHelmetView(PlayerAvatar target, Camera mainCam, Rect viewportRect, bool clearTarget)
    {
        if (_helmetCam == null || _renderTexture == null) return;

        // Sync camera settings from MainCamera (scale FOV, draw distance & low-light boost with level 1-5)
        int lvl = UnlockState.GetEffectiveCamLevel(target, GameDirector.instance?.PlayerList ?? new List<PlayerAvatar>());
        bool scale = Plugin.ScaleQualityWithLevel.Value && Plugin.UnlockModeConfig.Value != UnlockMode.Free;
        float fov = scale ? (69f + lvl * 5f) : Plugin.FieldOfView.Value; // L1=74, L2=79, L3=84, L4=89, L5=94
        float far = scale ? (lvl switch { 1 => 30f, 2 => 45f, 3 => 60f, 4 => 80f, _ => 110f }) : Plugin.FarClipPlane.Value;

        _helmetCam.cullingMask = mainCam.cullingMask;
        _helmetCam.clearFlags = clearTarget ? mainCam.clearFlags : CameraClearFlags.Depth;
        _helmetCam.backgroundColor = mainCam.backgroundColor;
        _helmetCam.fieldOfView = fov;
        _helmetCam.nearClipPlane = 0.10f;
        _helmetCam.farClipPlane = far;
        _helmetCam.rect = viewportRect;
        _helmetCam.targetTexture = _renderTexture;

        if (_lowLight != null)
        {
            _lowLight.intensity = scale ? (lvl switch { 1 => 0.35f, 2 => 0.65f, 3 => 1.00f, 4 => 1.35f, _ => 1.75f }) : 0.65f;
            _lowLight.range = scale ? (5f + lvl * 2.5f) : 7.5f;
        }

        bool isDead = target.deadSet || target.isDisabled;
        Vector3 camPos;
        Quaternion camRot;

        if (isDead && target.playerDeathHead != null)
        {
            // Live severed-head cam (no spoilers!)
            Transform headTf = target.playerDeathHead.transform;
            camRot = headTf.rotation;
            camPos = headTf.position + camRot * Vector3.forward * 0.08f;
        }
        else if (target == PlayerAvatar.instance)
        {
            // Local player (great for solo testing!)
            camRot = mainCam.transform.rotation;
            camPos = mainCam.transform.position + camRot * Vector3.forward * 0.12f;
        }
        else if (TryGetClientCamera(target, out Vector3 syncedPos, out Quaternion syncedRot))
        {
            camRot = syncedRot;
            camPos = syncedPos + camRot * Vector3.forward * 0.12f;
        }
        else if (target.playerAvatarVisuals != null && target.playerAvatarVisuals.attachPointTopHeadMiddle != null)
        {
            Transform headTf = target.playerAvatarVisuals.attachPointTopHeadMiddle;
            camRot = target.playerAvatarVisuals.headUpTransform != null
                ? target.playerAvatarVisuals.headUpTransform.rotation
                : headTf.rotation;
            camPos = headTf.position + camRot * Vector3.forward * 0.12f;
        }
        else
        {
            camRot = target.transform.rotation;
            camPos = target.transform.position + Vector3.up * 1.3f;
        }

        _helmetCam.transform.SetPositionAndRotation(camPos, camRot);

        // Temporarily hide target's own mesh so camera never clips inside their head
        GameObject? meshParent = (!isDead && target.playerAvatarVisuals != null)
            ? target.playerAvatarVisuals.meshParent
            : null;
        bool prevMeshActive = meshParent != null && meshParent.activeSelf;

        List<Renderer>? hiddenDeathRenderers = null;
        try
        {
            if (meshParent != null && prevMeshActive)
                meshParent.SetActive(false);

            if (isDead && target.playerDeathHead != null)
            {
                hiddenDeathRenderers = new List<Renderer>();
                foreach (var r in target.playerDeathHead.GetComponentsInChildren<Renderer>(false))
                {
                    if (r.enabled)
                    {
                        r.enabled = false;
                        hiddenDeathRenderers.Add(r);
                    }
                }
            }

            if (_lowLight != null && Plugin.LowLightBoost.Value)
                _lowLight.enabled = true;

            _helmetCam.Render();
        }
        finally
        {
            if (_lowLight != null)
                _lowLight.enabled = false;

            if (meshParent != null && prevMeshActive)
                meshParent.SetActive(true);

            if (hiddenDeathRenderers != null)
            {
                foreach (var r in hiddenDeathRenderers)
                {
                    if (r != null) r.enabled = true;
                }
            }
        }
    }
}

internal class CrtButton : MonoBehaviour
{
    public Action? OnPressed;
    public Vector3 pressLocalOffset = new Vector3(0f, 0f, -0.014f);
    public float pressDuration = 0.14f;
    public float maxInteractDistance = 3.5f;

    private Vector3 _restLocalPos;
    private float _pressTimer;
    private Collider? _col;

    private void Awake()
    {
        _restLocalPos = transform.localPosition;
        _col = GetComponent<Collider>() ?? gameObject.AddComponent<BoxCollider>();
        int layer = LayerMask.NameToLayer("StaticGrabObject");
        if (layer >= 0) gameObject.layer = layer;
        gameObject.tag = "Phys Grab Object";
    }

    private void Update()
    {
        if (_pressTimer > 0f)
        {
            _pressTimer = Mathf.Max(0f, _pressTimer - Time.deltaTime);
            float t = Mathf.Sin((_pressTimer / pressDuration) * Mathf.PI);
            transform.localPosition = _restLocalPos + pressLocalOffset * t;
            if (_pressTimer <= 0f)
                transform.localPosition = _restLocalPos;
        }

        bool clicked = Input.GetKeyDown(KeyCode.E) || Input.GetMouseButtonDown(0);
        if (!clicked || _col == null)
            return;

        var cam = GameDirector.instance?.MainCamera ?? Camera.main;
        if (cam == null) return;

        Ray ray = new Ray(cam.transform.position, cam.transform.forward);
        if (_col.Raycast(ray, out _, maxInteractDistance))
        {
            Press();
        }
    }

    public void Press()
    {
        _pressTimer = pressDuration;
        MenuManager.instance?.soundTick?.Play(transform.position, 1f, 1f, 1f, 1f);
        OnPressed?.Invoke();
    }
}
