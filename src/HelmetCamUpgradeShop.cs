#nullable enable
using System;
using System.IO;
using System.Reflection;
using HarmonyLib;
using REPOLib.Modules;
using UnityEngine;
using UnityEngine.Events;

namespace TruckHelmetCams;

[HarmonyPatch]
internal static class HelmetCamShopUpgrade
{
    public const string UpgradeId = "HelmetCam";
    public static PlayerUpgrade? Upgrade { get; private set; }
    public static Item? IndividualUpgradeItem { get; private set; }
    public static Item? TeamUpgradeItem { get; private set; }
    public static Item? UpgradeItem => Plugin.UnlockModeConfig.Value == UnlockMode.TeamShare ? TeamUpgradeItem : IndividualUpgradeItem;

    private static bool _registered;
    private static Texture2D? _boxTexture;
    private static Texture2D? _teamBoxTexture;

    [HarmonyPatch(typeof(StatsManager), nameof(StatsManager.RunStartStats))]
    [HarmonyPrefix]
    private static void RegisterUpgradePrefix()
    {
        if (_registered) return;
        _registered = true;

        try
        {
            GameObject? vanillaPrefab = Resources.Load<GameObject>("Items/Item Upgrade Map Player Count")
                ?? Resources.Load<GameObject>("Items/Item Upgrade Player Health");

            if (vanillaPrefab == null)
            {
                Plugin.Log.LogError("[ShopUpgrade] Could not find vanilla upgrade prefab in Resources/Items/.");
                return;
            }

            var holder = new GameObject("TruckHelmetCams_PrefabHolder");
            holder.SetActive(false);
            UnityEngine.Object.DontDestroyOnLoad(holder);

            bool isTeamMode = Plugin.UnlockModeConfig.Value == UnlockMode.TeamShare;
            bool isFreeMode = Plugin.UnlockModeConfig.Value == UnlockMode.Free;

            IndividualUpgradeItem = RegisterVariant(vanillaPrefab, holder.transform, isTeam: false, disabledInShop: isTeamMode || isFreeMode);
            TeamUpgradeItem = RegisterVariant(vanillaPrefab, holder.transform, isTeam: true, disabledInShop: !isTeamMode || isFreeMode);

            Item? primaryItem = isTeamMode ? TeamUpgradeItem : IndividualUpgradeItem;
            if (primaryItem != null)
            {
                Upgrade = Upgrades.RegisterUpgrade(
                    UpgradeId,
                    primaryItem,
                    startAction: (player, level) => Plugin.Log.LogInfo($"[ShopUpgrade] Loaded HelmetCam level={level} for {player?.playerName}"),
                    upgradeAction: (player, level) => Plugin.Log.LogInfo($"[ShopUpgrade] Upgraded HelmetCam level={level} for {player?.playerName}")
                );
            }

            Plugin.Log.LogInfo("[ShopUpgrade] Registered 'Helmet Cam' (teal) + 'Team Helmet Cams' (purple) with REPOLib.");
        }
        catch (Exception ex)
        {
            Plugin.Log.LogError($"[ShopUpgrade] Failed to register shop upgrade: {ex}");
        }
    }

    private static Item? RegisterVariant(GameObject vanillaPrefab, Transform holder, bool isTeam, bool disabledInShop)
    {
        GameObject prefab = UnityEngine.Object.Instantiate(vanillaPrefab, holder);
        var attrs = prefab.GetComponent<ItemAttributes>();
        if (attrs == null || attrs.item == null) return null;

        Item item = UnityEngine.Object.Instantiate(attrs.item);
        item.name = isTeam ? "Item Upgrade Team Helmet Cams" : "Item Upgrade Helmet Cam";
        item.itemName = isTeam ? "Team Helmet Cams" : "Helmet Cam";
        var locField = typeof(Item).GetField("itemNameLocalized", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        locField?.SetValue(item, null);
        item.description = isTeam
            ? "Unlocks live helmet cameras for the entire team on the Truck CRT monitor."
            : "Mounts a live helmet camera streamed to the Truck CRT monitor.";
        item.itemType = SemiFunc.itemType.item_upgrade;
        item.itemVolume = SemiFunc.itemVolume.upgrade;
        item.maxAmountInShop = isTeam ? 1 : Plugin.MaxInShop.Value;
        item.maxAmount = isTeam ? 5 : 20;
        item.maxPurchase = true;
        item.maxPurchaseAmount = isTeam ? 5 : 20;
        item.disabled = disabledInShop;

        if (item.value != null)
        {
            Value val = UnityEngine.Object.Instantiate(item.value);
            val.valueMin = isTeam ? Plugin.TeamUpgradePriceMin.Value : Plugin.UpgradePriceMin.Value;
            val.valueMax = isTeam ? Plugin.TeamUpgradePriceMax.Value : Plugin.UpgradePriceMax.Value;
            item.value = val;
        }

        prefab.name = item.name;
        attrs.item = item;

        foreach (var comp in prefab.GetComponents<MonoBehaviour>())
        {
            if (comp == null) continue;
            string typeName = comp.GetType().Name;
            if (typeName.StartsWith("ItemUpgrade", StringComparison.Ordinal) && typeName != nameof(ItemUpgrade))
                UnityEngine.Object.DestroyImmediate(comp);
        }

        var trigger = prefab.AddComponent<HelmetCamUpgradeTrigger>();
        trigger.isTeamUpgrade = isTeam;
        var itemUpgrade = prefab.GetComponent<ItemUpgrade>();
        if (itemUpgrade != null)
        {
            itemUpgrade.isPlayerUpgrade = true;
            itemUpgrade.upgradeEvent = new UnityEvent();
            itemUpgrade.upgradeEvent.AddListener(trigger.OnUpgradeConsumed);
        }

        ApplyCustomBoxArtwork(prefab, isTeam);
        Items.RegisterItem(attrs);
        return item;
    }

    private static void ApplyCustomBoxArtwork(GameObject prefab, bool isTeamMode)
    {
        Transform? meshTf = prefab.transform.Find("Mesh");
        if (meshTf == null) return;

        var mr = meshTf.GetComponent<MeshRenderer>();
        var mf = meshTf.GetComponent<MeshFilter>();
        if (mr == null || mf == null || mf.sharedMesh == null) return;

        Bounds b = mf.sharedMesh.bounds;
        Texture2D? frontTex = LoadEmbeddedUpgradeTexture(isTeamMode);
        if (frontTex == null) return;

        // Replace the vanilla box mesh with a clean 2-submesh box matching exact vanilla bounds:
        // Submesh 0 = Front & Back faces (edge-to-edge upgrade artwork, zero z-fighting)
        // Submesh 1 = Left/Right/Top/Bottom sides (matching distressed teal or purple cardboard)
        mf.sharedMesh = BuildUpgradeBoxMesh(b);

        Shader shader = Shader.Find("Standard") ?? Shader.Find("Unlit/Texture");
        var frontMat = new Material(shader) { name = "HelmetCamUpgrade_Front", mainTexture = frontTex };
        if (frontMat.HasProperty("_Color"))
            frontMat.SetColor("_Color", Color.white);
        if (frontMat.HasProperty("_Glossiness")) frontMat.SetFloat("_Glossiness", 0.14f);
        if (frontMat.HasProperty("_Metallic")) frontMat.SetFloat("_Metallic", 0.04f);

        var sideTex = CreateCardboardTexture(isTeamMode);
        var sideMat = new Material(shader) { name = "HelmetCamUpgrade_Side", mainTexture = sideTex };
        if (sideMat.HasProperty("_Color")) sideMat.SetColor("_Color", Color.white);
        if (sideMat.HasProperty("_Glossiness")) sideMat.SetFloat("_Glossiness", 0.14f);
        if (sideMat.HasProperty("_Metallic")) sideMat.SetFloat("_Metallic", 0.04f);

        mr.sharedMaterials = new[] { frontMat, sideMat };
    }

    private static Mesh BuildUpgradeBoxMesh(Bounds b)
    {
        Vector3 min = b.min;
        Vector3 max = b.max;

        // Determine which horizontal axis is wider (front/back) vs thinner (sides)
        bool zIsFront = (max.x - min.x) >= (max.z - min.z);

        var verts = new System.Collections.Generic.List<Vector3>(24);
        var uvs = new System.Collections.Generic.List<Vector2>(24);
        var norms = new System.Collections.Generic.List<Vector3>(24);
        var frontTris = new System.Collections.Generic.List<int>(12);
        var sideTris = new System.Collections.Generic.List<int>(24);

        void AddQuad(Vector3 bl, Vector3 br, Vector3 tr, Vector3 tl, Vector3 n, System.Collections.Generic.List<int> tris)
        {
            int idx = verts.Count;
            verts.Add(bl); verts.Add(br); verts.Add(tr); verts.Add(tl);
            uvs.Add(new Vector2(0, 0)); uvs.Add(new Vector2(1, 0)); uvs.Add(new Vector2(1, 1)); uvs.Add(new Vector2(0, 1));
            norms.Add(n); norms.Add(n); norms.Add(n); norms.Add(n);
            tris.Add(idx); tris.Add(idx + 2); tris.Add(idx + 1);
            tris.Add(idx); tris.Add(idx + 3); tris.Add(idx + 2);
        }

        // +Z face
        AddQuad(new Vector3(max.x, min.y, max.z), new Vector3(min.x, min.y, max.z), new Vector3(min.x, max.y, max.z), new Vector3(max.x, max.y, max.z), Vector3.forward, zIsFront ? frontTris : sideTris);
        // -Z face
        AddQuad(new Vector3(min.x, min.y, min.z), new Vector3(max.x, min.y, min.z), new Vector3(max.x, max.y, min.z), new Vector3(min.x, max.y, min.z), Vector3.back, zIsFront ? frontTris : sideTris);
        // +X face
        AddQuad(new Vector3(max.x, min.y, min.z), new Vector3(max.x, min.y, max.z), new Vector3(max.x, max.y, max.z), new Vector3(max.x, max.y, min.z), Vector3.right, zIsFront ? sideTris : frontTris);
        // -X face
        AddQuad(new Vector3(min.x, min.y, max.z), new Vector3(min.x, min.y, min.z), new Vector3(min.x, max.y, min.z), new Vector3(min.x, max.y, max.z), Vector3.left, zIsFront ? sideTris : frontTris);
        // +Y (top)
        AddQuad(new Vector3(min.x, max.y, min.z), new Vector3(max.x, max.y, min.z), new Vector3(max.x, max.y, max.z), new Vector3(min.x, max.y, max.z), Vector3.up, sideTris);
        // -Y (bottom)
        AddQuad(new Vector3(min.x, min.y, max.z), new Vector3(max.x, min.y, max.z), new Vector3(max.x, min.y, min.z), new Vector3(min.x, min.y, min.z), Vector3.down, sideTris);

        var mesh = new Mesh { name = "HelmetCamUpgradeBox" };
        mesh.SetVertices(verts);
        mesh.SetUVs(0, uvs);
        mesh.SetNormals(norms);
        mesh.subMeshCount = 2;
        mesh.SetTriangles(frontTris, 0);
        mesh.SetTriangles(sideTris, 1);
        mesh.RecalculateBounds();
        return mesh;
    }

    private static Texture2D CreateCardboardTexture(bool isTeamMode)
    {
        const int size = 64;
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, true)
        {
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Repeat
        };
        Color baseCol = isTeamMode ? new Color(0.40f, 0.16f, 0.56f, 1f) : new Color(0.06f, 0.44f, 0.50f, 1f);
        Color darkCol = isTeamMode ? new Color(0.20f, 0.07f, 0.30f, 1f) : new Color(0.03f, 0.22f, 0.27f, 1f);
        var px = new Color[size * size];
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float n = Mathf.PerlinNoise(x * 0.14f + 7.1f, y * 0.14f + 3.4f);
                float edge = (x < 3 || x >= size - 3 || y < 3 || y >= size - 3) ? 0.55f : 0f;
                px[y * size + x] = Color.Lerp(baseCol, darkCol, Mathf.Clamp01((n - 0.35f) * 0.9f + edge));
            }
        }
        tex.SetPixels(px);
        tex.Apply();
        return tex;
    }

    private static Texture2D? LoadEmbeddedUpgradeTexture(bool isTeamMode)
    {
        if (isTeamMode && _teamBoxTexture != null) return _teamBoxTexture;
        if (!isTeamMode && _boxTexture != null) return _boxTexture;

        string suffix = isTeamMode ? "team_helmet_cam_upgrade.png" : "helmet_cam_upgrade.jpg";
        var asm = Assembly.GetExecutingAssembly();
        foreach (var res in asm.GetManifestResourceNames())
        {
            if (!res.EndsWith(suffix, StringComparison.OrdinalIgnoreCase))
                continue;
            using var s = asm.GetManifestResourceStream(res);
            if (s == null) return null;
            using var ms = new MemoryStream();
            s.CopyTo(ms);

            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, true)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };
            if (ImageConversion.LoadImage(tex, ms.ToArray()))
            {
                if (isTeamMode) _teamBoxTexture = tex;
                else _boxTexture = tex;
                return tex;
            }
        }
        return isTeamMode ? LoadEmbeddedUpgradeTexture(false) : null;
    }

    [HarmonyPatch(typeof(ShopManager), nameof(ShopManager.GetAllItemsFromStatsManager))]
    [HarmonyPostfix]
    private static void ShopSpawnChancePostfix(ShopManager __instance)
    {
        if (__instance == null || __instance.potentialItemUpgrades == null) return;
        Item? active = UpgradeItem;
        if (active == null || active.disabled) return;

        int chance = Mathf.Clamp(Plugin.ShopSpawnChance.Value, 0, 100);
        if (chance >= 100)
        {
            // Guaranteed: ensure at least 1 copy is at the front of potentialItemUpgrades
            if (!__instance.potentialItemUpgrades.Contains(active))
                __instance.potentialItemUpgrades.Insert(0, active);
            Plugin.Log.LogInfo($"[ShopUpgrade] Shop roll: GUARANTEED '{active.itemName}' (100%).");
            return;
        }

        if (chance <= 0 || UnityEngine.Random.Range(0f, 100f) >= chance)
        {
            int removed = __instance.potentialItemUpgrades.RemoveAll(i => i == active);
            Plugin.Log.LogInfo($"[ShopUpgrade] Shop roll: skipped '{active.itemName}' (chance={chance}%, removed={removed}).");
        }
        else
        {
            Plugin.Log.LogInfo($"[ShopUpgrade] Shop roll: INCLUDED '{active.itemName}' (chance={chance}%).");
        }
    }

    public static void SyncShopItemAvailability()
    {
        bool isTeamMode = Plugin.UnlockModeConfig.Value == UnlockMode.TeamShare;
        bool isFreeMode = Plugin.UnlockModeConfig.Value == UnlockMode.Free;
        if (IndividualUpgradeItem != null) IndividualUpgradeItem.disabled = isTeamMode || isFreeMode;
        if (TeamUpgradeItem != null) TeamUpgradeItem.disabled = !isTeamMode || isFreeMode;
    }

    public static int GetPlayerLevel(PlayerAvatar? player)
    {
        if (player == null || Upgrade == null) return 0;
        try { return Upgrade.GetLevel(player); }
        catch { return 0; }
    }

    public static GameObject? SpawnUpgradeBox(Vector3 pos, Quaternion rot, bool? forceTeam = null)
    {
        Item? item = forceTeam.HasValue
            ? (forceTeam.Value ? TeamUpgradeItem : IndividualUpgradeItem)
            : UpgradeItem;
        if (item == null) return null;
        try { return Items.SpawnItem(item, pos, rot); }
        catch (Exception ex)
        {
            Plugin.Log.LogWarning($"[ShopUpgrade] SpawnItem failed: {ex.Message}");
            return null;
        }
    }
}

internal class HelmetCamUpgradeTrigger : MonoBehaviour
{
    public bool isTeamUpgrade;
    private ItemToggle? _toggle;

    private void Awake()
    {
        _toggle = GetComponent<ItemToggle>();
        var itemUpgrade = GetComponent<ItemUpgrade>();
        if (itemUpgrade != null)
        {
            itemUpgrade.isPlayerUpgrade = true;
            itemUpgrade.upgradeEvent ??= new UnityEvent();
            itemUpgrade.upgradeEvent.RemoveListener(OnUpgradeConsumed);
            itemUpgrade.upgradeEvent.AddListener(OnUpgradeConsumed);
        }
    }

    public void OnUpgradeConsumed()
    {
        if (_toggle == null) _toggle = GetComponent<ItemToggle>();
        if (_toggle == null) return;

        PlayerAvatar? avatar = SemiFunc.PlayerAvatarGetFromPhotonID(_toggle.playerTogglePhotonID);
        if (avatar == null && !SemiFunc.IsMultiplayer())
            avatar = PlayerAvatar.instance;

        if (avatar == null || !avatar.isLocal || HelmetCamShopUpgrade.Upgrade == null)
            return;

        if (isTeamUpgrade && GameDirector.instance != null && GameDirector.instance.PlayerList != null && GameDirector.instance.PlayerList.Count > 0)
        {
            int granted = 0;
            foreach (var p in GameDirector.instance.PlayerList)
            {
                if (p == null) continue;
                HelmetCamShopUpgrade.Upgrade.AddLevel(p, 1);
                granted++;
            }
            Plugin.Log.LogInfo($"[ShopUpgrade] {avatar.playerName} consumed Team Helmet Cams! Granted +1 Helmet Cam level to all {granted} players.");
        }
        else
        {
            HelmetCamShopUpgrade.Upgrade.AddLevel(avatar, 1);
            Plugin.Log.LogInfo($"[ShopUpgrade] {avatar.playerName} consumed Helmet Cam Upgrade! Level={HelmetCamShopUpgrade.Upgrade.GetLevel(avatar)}");
        }
    }
}
