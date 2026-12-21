using System;
using System.Collections.Generic;
using NordicPlatformer.Audio;
using NordicPlatformer.CameraSystem;
using NordicPlatformer.Combat;
using NordicPlatformer.Core;
using NordicPlatformer.Items;
using NordicPlatformer.Levels.StyleLock;
using NordicPlatformer.Player;
using NordicPlatformer.UI;
using NordicPlatformer.World;
using NordicPlatformer.World.Checkpoints;
using NordicPlatformer.World.Map1;
using NordicPlatformer.World.Mechanisms;
using NordicPlatformer.World.Midgard;
using NordicPlatformer.World.Platforms;
using NordicPlatformer.World.Puzzles;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace NordicPlatformer.EditorTools
{
    /// <summary>
    /// Deterministic scene builder that reconstructs LV_RuneSummit_05 ("Đỉnh Ấn Cổ") into a 5-zone
    /// Nordic storm-summit campaign finale culminating in the 3-phase SummitDragonBoss2D encounter.
    /// </summary>
    public static class RuneSummit05Builder
    {
        public const string ScenePath = "Assets/_Game/Scenes/Levels/Ruins/LV_RuneSummit_05.unity";

        private const int LayerPlayer = 8;
        private const int LayerGround = 9;
        private const int LayerHazard = 10;
        private const int LayerTrigger = 12;

        [MenuItem("Tools/Nordic Platformer/Levels/Rebuild LV_RuneSummit_05", false, 30)]
        public static void RebuildFromMenu()
        {
            RebuildScene();
            Debug.Log("[RuneSummit05Builder] Successfully rebuilt LV_RuneSummit_05.unity.");
        }

        public static void RebuildBatch()
        {
            try
            {
                RebuildScene();
                Debug.Log("[RuneSummit05Builder] Batch rebuild completed successfully.");
                EditorApplication.Exit(0);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[RuneSummit05Builder] Batch rebuild failed: {ex}");
                EditorApplication.Exit(1);
            }
        }

        public static void RebuildScene()
        {
            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            if (!scene.IsValid())
                throw new InvalidOperationException($"Could not open scene at {ScenePath}");

            // 1. Locate preserved roots & core actors
            GameObject systemsRoot = FindRoot(scene, "Systems");
            GameObject camerasRoot = FindRoot(scene, "Cameras");
            GameObject uiRoot = FindRoot(scene, "UI");
            GameObject gameplayRoot = FindRoot(scene, "Gameplay");

            if (systemsRoot == null || camerasRoot == null || uiRoot == null || gameplayRoot == null)
                throw new InvalidOperationException("Scene is missing required root objects (Systems, Cameras, UI, Gameplay).");

            // Destroy every stale template root (e.g. Environment, FlyingEnemies) before rebuilding
            var preservedRoots = new HashSet<string> { "Systems", "Cameras", "UI", "Gameplay", "EventSystem" };
            var staleRoots = new List<GameObject>();
            foreach (GameObject rootGo in scene.GetRootGameObjects())
            {
                if (!preservedRoots.Contains(rootGo.name))
                    staleRoots.Add(rootGo);
            }

            var session = systemsRoot.GetComponentInChildren<GameSession>(true);
            var midgardRun = systemsRoot.GetComponentInChildren<MidgardRun>(true);
            var sharedAudio = systemsRoot.GetComponentInChildren<SharedGameplayAudio>(true);
            var cameraFollow = camerasRoot.GetComponentInChildren<CameraFollow2D>(true);
            var hudController = uiRoot.GetComponentInChildren<HUDController>(true);
            var playerMovement = gameplayRoot.GetComponentInChildren<PlayerMovement>(true);

            if (playerMovement == null)
            {
                var heroPrefab = LoadRequired<GameObject>("Assets/_Game/Prefabs/Player/PF_Hero.prefab");
                var heroInst = (GameObject)PrefabUtility.InstantiatePrefab(heroPrefab, gameplayRoot.transform);
                heroInst.name = "Player";
                playerMovement = heroInst.GetComponent<PlayerMovement>();
            }

            GameObject playerGo = playerMovement.gameObject;
            var respawnController = playerGo.GetComponent<RespawnController>();
            if (playerGo.GetComponent<PlayerSurfaceForces2D>() == null)
                playerGo.AddComponent<PlayerSurfaceForces2D>();

            // Clean old Gameplay children except Player
            var toDelete = new List<GameObject>();
            for (int i = 0; i < gameplayRoot.transform.childCount; i++)
            {
                GameObject child = gameplayRoot.transform.GetChild(i).gameObject;
                if (child != playerGo) toDelete.Add(child);
            }
            foreach (GameObject dead in toDelete)
                UnityEngine.Object.DestroyImmediate(dead);

            foreach (GameObject deadRoot in staleRoots)
                UnityEngine.Object.DestroyImmediate(deadRoot);

            // Remove any leftover SummitBossHudUI before adding clean one
            foreach (var oldBossHud in uiRoot.GetComponentsInChildren<SummitBossHudUI>(true))
                UnityEngine.Object.DestroyImmediate(oldBossHud);

            // 2. Load art, materials, audio, and prefabs
            var panoMesh = LoadRequired<Mesh>("Assets/_Game/Art/Environments/CampaignPainted/Generated/Stage05_AncientSealSummit_PanoramaMesh.asset");
            var panoMat = LoadRequired<Material>("Assets/_Game/Art/Environments/CampaignPainted/Generated/Stage05_AncientSealSummit.mat");
            var groundStripSprite = LoadFirstSprite("Assets/_Game/Art/Backgrounds/CampaignPainted/Stage05_AncientSealSummit/GroundStrip.png");
            var snowPlatformSprite = LoadFirstSprite("Assets/_Game/Art/Environments/Snow/SnowPlatform.png");
            var groundBricksSprite = LoadFirstSprite("Assets/_Game/Art/Environments/Ruins/Terrain/GroundBricks.jpg");
            var whiteSprite = LoadFirstSprite("Assets/_Game/Art/Effects/SPR_Placeholder_White.png");
            var circleSprite = LoadFirstSprite("Assets/_Game/Art/Effects/SPR_Placeholder_Circle.png");
            var warehousePillarSprite = LoadFirstSprite("Assets/_Game/Art/Environments/Map1/Map1_Art1_20261123/ScaffoldRoom/WarehousePillar.png");
            var pennantSprite = LoadFirstSprite("Assets/_Game/Art/Environments/Map1/VikingKit/Highlands/RedPennant.png");
            var poleSprite = LoadFirstSprite("Assets/_Game/Art/Environments/Map1/VikingKit/Shipyard/PilingTall.png");
            var runeSlabSprite = LoadFirstSprite("Assets/_Game/Art/Environments/Map1/VikingKit/CaveMine/RuneSlab.png");
            Sprite[] runeShieldFrames = LoadNamedSpritePrefix("Assets/_Game/Art/Environments/Map1/Map1_Art1_20261123/Animation/ReferencePickups.png", "RuneShield_");
            var dragonBodySprite = LoadFirstSprite("Assets/_Game/Art/ARGame/Characters/AR_FireDragon.png");
            var dragonOrbSprite = LoadFirstSprite("Assets/_Game/Art/World/DragonEnergyOrb.png");
            var lightningBoltSprite = LoadFirstSprite("Assets/_Game/Art/UI/WorldMap/WorldMap_PurpleLightningBolt.png");
            Sprite[] allFlightFrames = LoadAllSprites("Assets/_Game/Art/UI/WorldMap/WorldMap_FireDragonFlight.png");
            var flightRightFrames = new Sprite[Mathf.Min(8, allFlightFrames.Length)];
            for (int i = 0; i < flightRightFrames.Length; i++) flightRightFrames[i] = allFlightFrames[i];
            int leftCount = Mathf.Max(0, allFlightFrames.Length - 8);
            var flightLeftFrames = new Sprite[leftCount];
            for (int i = 0; i < leftCount; i++) flightLeftFrames[i] = allFlightFrames[8 + i];
            Sprite[] breathFrames = LoadAllSprites("Assets/_Game/Art/UI/WorldMap/WorldMap_FireDragonBreath.png");
            Sprite[] fireballFrames = LoadAllSprites("Assets/_Game/Art/Characters/Enemies/Flying/Fireball_8.png");

            var roarClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Game/Audio/SFX/Map1/GoalRune.wav");
            var fireballClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Game/Audio/SFX/Map1/FirePillarShot.wav");
            var slamClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Game/Audio/SFX/Map1/CaveDrop.wav");
            var defeatClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Game/Audio/SFX/Resources/SFX_Map1_EnterStage.wav");

            var pfCheckpoint = LoadRequired<GameObject>("Assets/_Game/Prefabs/World/Checkpoints/PF_Checkpoint.prefab");
            var pfOrderDoor = LoadRequired<GameObject>("Assets/_Game/Prefabs/World/Puzzles/PF_OrderDoor.prefab");
            var pfOrderSwitch = LoadRequired<GameObject>("Assets/_Game/Prefabs/World/Puzzles/PF_OrderSwitch.prefab");
            var pfRune = LoadRequired<GameObject>("Assets/_Game/Prefabs/Levels/Ruins/Props/Rune.prefab");
            var pfEmblem1 = LoadRequired<GameObject>("Assets/_Game/Prefabs/Levels/Ruins/Props/Emblem_1.prefab");
            var pfEmblem2 = LoadRequired<GameObject>("Assets/_Game/Prefabs/Levels/Ruins/Props/Emblem_2.prefab");
            var pfEmblem3 = LoadRequired<GameObject>("Assets/_Game/Prefabs/Levels/Ruins/Props/Emblem_3.prefab");
            var pfMovingPlatform = LoadRequired<GameObject>("Assets/_Game/Prefabs/World/Platforms/PF_MovingPlatform.prefab");
            var pfFallingPlatform = LoadRequired<GameObject>("Assets/_Game/Prefabs/World/Platforms/PF_FallingPlatform.prefab");
            var pfKillZone = LoadRequired<GameObject>("Assets/_Game/Prefabs/World/Traps/PF_KillZone.prefab");
            var pfThorn = LoadRequired<GameObject>("Assets/_Game/Prefabs/World/Traps/PF_ThornBush.prefab");
            var pfCoin = LoadRequired<GameObject>("Assets/_Game/Prefabs/Items/PF_Coin.prefab");
            var pfSecretCoin = LoadRequired<GameObject>("Assets/_Game/Prefabs/Items/PF_SecretCoin.prefab");
            var pfSkeleton = LoadRequired<GameObject>("Assets/_Game/Prefabs/Enemies/PF_Skeleton.prefab");
            var pfFlyingSmall = LoadRequired<GameObject>("Assets/_Game/Prefabs/Enemies/PF_FlyingWingedSmall.prefab");
            var pfLevelGoal = LoadRequired<GameObject>("Assets/_Game/Prefabs/World/PF_LevelGoal.prefab");

            // 3. Build Environment Root & Stage05 Painted Panoramas (ground horizon meshY=0 aligned to +1.05f)
            panoMat.SetColor("_ChasmColor", new Color(0.11f, 0.14f, 0.22f, 1f));
            panoMat.SetVector("_RouteGap0", new Vector4(11.6f, 17.1f, 1.00f, 1f));
            panoMat.SetVector("_RouteGap1", new Vector4(51.2f, 55.6f, 1.00f, 1f));
            panoMat.SetVector("_RouteGap2", new Vector4(80.6f, 123.9f, 1.18f, 1f));
            panoMat.SetVector("_RouteGap3", Vector4.zero);
            panoMat.SetVector("_RouteGap4", Vector4.zero);
            EditorUtility.SetDirty(panoMat);

            var envRoot = new GameObject("Environment");
            var panoGo = new GameObject("CampaignPaintedPanorama", typeof(MeshFilter), typeof(MeshRenderer));
            panoGo.transform.SetParent(envRoot.transform, false);
            panoGo.transform.localPosition = new Vector3(-20f, 1.05f, 10f);
            panoGo.transform.localScale = new Vector3(2.22f, 1.75f, 1f);
            panoGo.GetComponent<MeshFilter>().sharedMesh = panoMesh;
            var panoRenderer = panoGo.GetComponent<MeshRenderer>();
            panoRenderer.sharedMaterial = panoMat;

            // Deep midnight mist seal below panorama bottom edge during downward pans / boss zoom-out
            var abyssBg = new GameObject("AbyssFogBackdrop", typeof(SpriteRenderer));
            abyssBg.transform.SetParent(envRoot.transform, false);
            abyssBg.transform.localPosition = new Vector3(92f, -9.5f, 11f);
            abyssBg.transform.localScale = new Vector3(240f, 12f, 1f);
            var abyssSr = abyssBg.GetComponent<SpriteRenderer>();
            abyssSr.sprite = whiteSprite;
            abyssSr.sortingLayerName = "BackgroundFar";
            abyssSr.sortingOrder = -10;
            abyssSr.color = new Color(0.032f, 0.038f, 0.072f, 1f);

            // Distant Storm Dragon Sky Foreshadowing (Zones 1 & 3 — directional right-facing frames only)
            var skyRoot = new GameObject("StormSkyForeshadowing");
            skyRoot.transform.SetParent(envRoot.transform, false);
            CreateSkyForeshadow(skyRoot.transform, "DragonSky_StormPass", flightRightFrames, new Vector2(10f, 7.6f), new Vector2(14f, 0.9f), 0.25f, 0.48f);
            CreateSkyForeshadow(skyRoot.transform, "DragonSky_ThunderChasm", flightRightFrames, new Vector2(99f, 8.8f), new Vector2(18f, 1.2f), 0.30f, 0.54f);

            // World Boundaries
            CreateBoundaryWall(envRoot.transform, "LeftBoundary", -13.5f, 6f, 1.2f, 24f, whiteSprite);
            CreateBoundaryWall(envRoot.transform, "RightBoundary", 195.5f, 6f, 1.2f, 24f, whiteSprite);

            // Organised Gameplay Containers
            Transform terrainRoot = CreateChild(gameplayRoot.transform, "Terrain");
            Transform mechanismsRoot = CreateChild(gameplayRoot.transform, "Mechanisms");
            Transform checkpointsRoot = CreateChild(gameplayRoot.transform, "Checkpoints");
            Transform enemiesRoot = CreateChild(gameplayRoot.transform, "Enemies");
            Transform collectiblesRoot = CreateChild(gameplayRoot.transform, "Collectibles");
            Transform bossArenaRoot = CreateChild(gameplayRoot.transform, "DragonBossArena");

            var checkpoints = new List<Checkpoint>();

            // Spawn point & Player placement
            var spawnGo = new GameObject("SummitSpawn");
            spawnGo.transform.SetParent(gameplayRoot.transform, false);
            spawnGo.transform.position = new Vector3(-6.5f, 1.95f, 0f);
            playerGo.transform.position = spawnGo.transform.position;

            // =========================================================================
            // ZONE 1: ĐÈO GIÓ BÃO (X: -12 -> 34, 01_StormPass & 02_WatchtowerRidge)
            // =========================================================================
            CreateStoneGround(terrainRoot, "Z1_StartTerrace", -13f, 11.5f, 1.0f, 3.2f, whiteSprite, groundStripSprite);
            CreateStonePlatform(terrainRoot, "Z1_CragStep_A", 14.2f, 2.4f, 4.4f, 0.65f, snowPlatformSprite);
            CreateStoneGround(terrainRoot, "Z1_WatchtowerRidge", 17.2f, 34.0f, 1.8f, 3.6f, whiteSprite, groundStripSprite);

            // Windbreak pillars (solid Ground + shelter triggers)
            Collider2D shelterTrigger1 = CreateWindbreak(terrainRoot, "Z1_Windbreak_01", 6.2f, 1.0f, 1.3f, 2.5f, runeSlabSprite, whiteSprite);
            Collider2D shelterTrigger2 = CreateWindbreak(terrainRoot, "Z1_Windbreak_02", 24.0f, 1.8f, 1.3f, 2.6f, runeSlabSprite, whiteSprite);

            CreateWindZone(mechanismsRoot, "Z1_WindGust_WestPass", new Rect(0.5f, 0.8f, 12.5f, 6.0f),
                Vector2.left, 1.05f, new Vector3(1.8f, 1.0f, 0f), poleSprite, pennantSprite, new[] { shelterTrigger1 }, respawnController);
            CreateWindZone(mechanismsRoot, "Z1_WindGust_Watchtower", new Rect(18.0f, 1.6f, 14.0f, 6.5f),
                Vector2.left, 1.18f, new Vector3(22.0f, 1.8f, 0f), poleSprite, pennantSprite, new[] { shelterTrigger2 }, respawnController);

            // Watchtower Wall-Jump / Step Ascent to Secret #1 (Norse carved stone pillar planted onto CragStep_A)
            CreateStonePlatform(terrainRoot, "Z1_TowerStep_Low", 19.6f, 4.1f, 2.6f, 0.45f, snowPlatformSprite);
            CreateStoneWallColumn(terrainRoot, "Z1_WatchtowerWall_Left", 15.2f, 2.15f, 1.15f, 4.7f, warehousePillarSprite);
            CreateStonePlatform(terrainRoot, "Z1_WatchtowerLookout", 17.6f, 6.4f, 3.4f, 0.50f, snowPlatformSprite);

            checkpoints.Add(PlaceCheckpoint(checkpointsRoot, pfCheckpoint, "Checkpoint_Start", new Vector3(-4.5f, 1.85f, 0f)));
            PlaceSkeleton(enemiesRoot, pfSkeleton, "Z1_Skeleton_Pass", new Vector3(9.1f, 1.66f, 0f), playerMovement, 1.45f);
            PlaceSecretCoin(collectiblesRoot, pfSecretCoin, "SecretMedallion_1", new Vector3(17.6f, 7.25f, 0f), 0, midgardRun);

            // =========================================================================
            // ZONE 2: CỔ TỰ ĐỈNH ĐÁ (X: 34 -> 74, 03_FracturedMonoliths)
            // =========================================================================
            CreateStoneGround(terrainRoot, "Z2_MonolithWestCourt", 34.0f, 51.2f, 1.8f, 2.4f, whiteSprite, groundStripSprite);
            CreateStoneGround(terrainRoot, "Z2_MonolithEastCourt", 55.6f, 74.0f, 1.8f, 2.4f, whiteSprite, groundStripSprite);

            // Upper monolith tiers for Order Puzzle
            CreateStonePlatform(terrainRoot, "Z2_MonolithTier_Mid", 42.8f, 3.7f, 3.2f, 0.48f, snowPlatformSprite);
            CreateStonePlatform(terrainRoot, "Z2_MonolithTier_High", 47.2f, 5.5f, 3.8f, 0.48f, snowPlatformSprite);

            // Under-bridge secret chamber (Secret #2) + Moving Lift back up
            CreateStoneGround(terrainRoot, "Z2_UnderBridgeChamber", 49.6f, 58.2f, -1.6f, 2.0f, whiteSprite, groundStripSprite, deepSkirt: false);
            PlaceMovingPlatform(mechanismsRoot, pfMovingPlatform, "Z2_SecretReturnLift", new Vector3(53.4f, -1.2f, 0f), new Vector2(0f, 3.1f), 0.25f, snowPlatformSprite);
            PlaceSecretCoin(collectiblesRoot, pfSecretCoin, "SecretMedallion_2", new Vector3(51.4f, -0.75f, 0f), 1, midgardRun);

            checkpoints.Add(PlaceCheckpoint(checkpointsRoot, pfCheckpoint, "Checkpoint_Monoliths", new Vector3(36.2f, 2.65f, 0f)));

            // Clue Frieze (Orders 1 -> 2 -> 3)
            PlaceScaledEmblem(mechanismsRoot, pfEmblem1, "Z2_Clue_Order1", new Vector3(63.6f, 5.4f, 0f), 0.28f, 4);
            PlaceScaledEmblem(mechanismsRoot, pfEmblem2, "Z2_Clue_Order2", new Vector3(65.4f, 5.4f, 0f), 0.28f, 4);
            PlaceScaledEmblem(mechanismsRoot, pfEmblem3, "Z2_Clue_Order3", new Vector3(67.2f, 5.4f, 0f), 0.28f, 4);

            // OrderDoor + overhead snowy stone gatehouse arch + skyward LayerGround collider (blocks jump-over bypass)
            CreateOrderGatehouseArch(terrainRoot, "Z2_OrderGatehouseWall", 70.5f, 4.65f, 14.2f, 4.0f, snowPlatformSprite, warehousePillarSprite);
            CreateDecorativeColumn(terrainRoot, "Z2_OrderGatehousePillar_Left", 68.85f, 1.80f, 0.72f, 3.15f, warehousePillarSprite);
            CreateDecorativeColumn(terrainRoot, "Z2_OrderGatehousePillar_Right", 72.15f, 1.80f, 0.72f, 3.15f, warehousePillarSprite);

            var orderDoorGo = PlacePrefab(mechanismsRoot, pfOrderDoor, "Z2_MonolithOrderDoor", new Vector3(70.5f, 3.22f, 0f));
            orderDoorGo.transform.localScale = new Vector3(1.15f, 1.35f, 1f);
            var orderDoor = orderDoorGo.GetComponent<OrderDoor>();

            var rune1 = PlaceScaledRune(mechanismsRoot, pfRune, "Z2_DoorRune_1", new Vector3(69.5f, 5.15f, 0f), 0.34f);
            var rune2 = PlaceScaledRune(mechanismsRoot, pfRune, "Z2_DoorRune_2", new Vector3(70.5f, 5.55f, 0f), 0.34f);
            var rune3 = PlaceScaledRune(mechanismsRoot, pfRune, "Z2_DoorRune_3", new Vector3(71.5f, 5.15f, 0f), 0.34f);

            // Switch 1 (High Tier), Switch 2 (West Court), Switch 3 (East Court guarded by Skeleton)
            PlaceScaledEmblem(mechanismsRoot, pfEmblem1, "Z2_Mark_Switch1", new Vector3(47.2f, 8.2f, 0f), 0.24f, 5);
            PlaceScaledEmblem(mechanismsRoot, pfEmblem2, "Z2_Mark_Switch2", new Vector3(40.2f, 4.5f, 0f), 0.24f, 5);
            PlaceScaledEmblem(mechanismsRoot, pfEmblem3, "Z2_Mark_Switch3", new Vector3(62.2f, 4.5f, 0f), 0.24f, 5);

            var sw1 = PlaceOrderSwitch(mechanismsRoot, pfOrderSwitch, "Z2_OrderSwitch_1", new Vector3(47.2f, 5.5f, 0f), orderDoor, 1, rune1);
            var sw2 = PlaceOrderSwitch(mechanismsRoot, pfOrderSwitch, "Z2_OrderSwitch_2", new Vector3(40.2f, 1.8f, 0f), orderDoor, 2, rune2);
            var sw3 = PlaceOrderSwitch(mechanismsRoot, pfOrderSwitch, "Z2_OrderSwitch_3", new Vector3(62.2f, 1.8f, 0f), orderDoor, 3, rune3);
            WireOrderDoorSwitches(orderDoor, new List<OrderSwitch> { sw1, sw2, sw3 });

            PlaceSkeleton(enemiesRoot, pfSkeleton, "Z2_MonolithSkeleton", new Vector3(59.5f, 2.46f, 0f), playerMovement, 1.80f);

            // =========================================================================
            // ZONE 3: CẦU VỰC SẤM SÉT (X: 74 -> 124, 04_ThunderChasm)
            // =========================================================================
            CreateStoneGround(terrainRoot, "Z3_ChasmWestCliff", 74.0f, 80.5f, 2.0f, 3.8f, whiteSprite, groundStripSprite);
            checkpoints.Add(PlaceCheckpoint(checkpointsRoot, pfCheckpoint, "Checkpoint_ThunderChasm", new Vector3(76.5f, 2.85f, 0f)));

            // Chasm KillZone covering under-bridge drop & thunder abyss
            var killZoneGo = PlacePrefab(mechanismsRoot, pfKillZone, "ChasmKillZone", new Vector3(88f, -6.8f, 0f));
            var kzCol = killZoneGo.GetComponent<BoxCollider2D>();
            if (kzCol != null) kzCol.size = new Vector2(96f, 2.0f);

            // Chasm sequence: Falling -> Shelter #1 -> Moving -> Shelter #2 (Secret #3 on roof!) -> Falling -> Moving -> Shelter #3 -> Falling
            PlaceFallingPlatform(mechanismsRoot, pfFallingPlatform, "Z3_FallingStone_01", new Vector3(83.3f, 2.2f, 0f), snowPlatformSprite);
            BuildLightningShelterArch(terrainRoot, "Z3_ShelterArch_01", 88.2f, 2.4f, 4.0f, 5.5f, groundBricksSprite, snowPlatformSprite, warehousePillarSprite);

            PlaceMovingPlatform(mechanismsRoot, pfMovingPlatform, "Z3_MovingSpan_01", new Vector3(92.6f, 2.6f, 0f), new Vector2(3.2f, 0.3f), 0.24f, snowPlatformSprite);
            BuildLightningShelterArch(terrainRoot, "Z3_ShelterArch_02", 101.2f, 3.0f, 4.4f, 6.2f, groundBricksSprite, snowPlatformSprite, warehousePillarSprite);
            CreateStonePlatform(terrainRoot, "Z3_RoofClimbStep", 97.6f, 4.6f, 2.1f, 0.42f, snowPlatformSprite);
            PlaceSecretCoin(collectiblesRoot, pfSecretCoin, "SecretMedallion_3", new Vector3(101.2f, 7.05f, 0f), 2, midgardRun);

            PlaceFallingPlatform(mechanismsRoot, pfFallingPlatform, "Z3_FallingStone_02", new Vector3(106.4f, 2.8f, 0f), snowPlatformSprite);
            PlaceMovingPlatform(mechanismsRoot, pfMovingPlatform, "Z3_MovingSpan_02", new Vector3(109.8f, 2.4f, 0f), new Vector2(3.2f, -0.3f), 0.24f, snowPlatformSprite);
            BuildLightningShelterArch(terrainRoot, "Z3_ShelterArch_03", 118.2f, 2.0f, 3.8f, 5.2f, groundBricksSprite, snowPlatformSprite, warehousePillarSprite);
            PlaceFallingPlatform(mechanismsRoot, pfFallingPlatform, "Z3_FallingStone_03", new Vector3(122.0f, 1.5f, 0f), snowPlatformSprite);

            CreateShelteredLightningZone(mechanismsRoot, "Z3_ThunderChasmLightning", new Rect(81.5f, -1.0f, 40.5f, 11.5f),
                14.5f, playerMovement, respawnController, whiteSprite);

            PlacePrefab(enemiesRoot, pfFlyingSmall, "Z3_StormBat_01", new Vector3(95.5f, 5.2f, 0f));
            PlacePrefab(mechanismsRoot, pfThorn, "Z2_ThornAccent", new Vector3(45.5f, 1.9f, 0f));

            // =========================================================================
            // ZONE 4: SÂN ĐẤU HỎA LONG ĐA TẦNG (X: 124 -> 172, 05_GuardianForecourt)
            // =========================================================================
            CreateStoneGround(terrainRoot, "Z4_Z5_SummitContinuousFoundation", 124.0f, 195.5f, 1.0f, 4.2f, whiteSprite, groundStripSprite);
            checkpoints.Add(PlaceCheckpoint(checkpointsRoot, pfCheckpoint, "Checkpoint_BossForecourt", new Vector3(127.0f, 1.85f, 0f)));

            // Respawnable Shield Pickup outside Boss Arena (matching Stage 1 ReferencePickups RuneShield)
            Vector3 shieldPos = new Vector3(130.5f, 1.55f, 0f);
            MidgardInteractable shieldShrine = CreateForecourtRuneShield(bossArenaRoot, "ForecourtShieldShrine", shieldPos, runeShieldFrames);

            // Arena Lock Gates (violet storm energy barriers when Boss locks the arena)
            BoxCollider2D leftGate = CreateArenaGate(bossArenaRoot, "LeftArenaGate", 135.5f, 1.0f, whiteSprite);
            BoxCollider2D rightGate = CreateArenaGate(bossArenaRoot, "RightArenaGate", 168.5f, 1.0f, whiteSprite);

            // 4 Multi-Tier Stone Platforms (all vertical steps = 2.4m <= 2.7m, horizontal span = 4.5m <= 5.0m)
            CreateStonePlatform(bossArenaRoot, "ArenaPlatform_T1_Left", 141.5f, 3.4f, 4.2f, 0.48f, snowPlatformSprite);
            CreateStonePlatform(bossArenaRoot, "ArenaPlatform_T2_Left", 146.0f, 5.8f, 3.6f, 0.48f, snowPlatformSprite);
            CreateStonePlatform(bossArenaRoot, "ArenaPlatform_T2_Right", 158.0f, 5.8f, 3.6f, 0.48f, snowPlatformSprite);
            CreateStonePlatform(bossArenaRoot, "ArenaPlatform_T1_Right", 162.5f, 3.4f, 4.2f, 0.48f, snowPlatformSprite);

            // Colossal Animated Storm-Fire Dragon Boss
            SummitDragonBoss2D boss = CreateSummitDragonBoss(
                bossArenaRoot,
                playerMovement,
                respawnController,
                cameraFollow,
                session,
                midgardRun,
                leftGate,
                rightGate,
                new[] { shieldShrine },
                new[] { shieldPos },
                flightLeftFrames.Length > 0 ? flightLeftFrames[0] : dragonBodySprite,
                flightRightFrames,
                flightLeftFrames,
                dragonOrbSprite,
                breathFrames,
                fireballFrames,
                lightningBoltSprite,
                whiteSprite,
                circleSprite,
                roarClip,
                fireballClip,
                slamClip,
                defeatClip);

            // Boss Health Bar on HUD Canvas
            if (hudController != null)
            {
                var bossHud = hudController.gameObject.AddComponent<SummitBossHudUI>();
                var coinTxt = hudController.CoinText;
                bossHud.Bind(boss, session, coinTxt != null ? coinTxt.font : null, coinTxt != null ? coinTxt.fontSharedMaterial : null);
                EditorUtility.SetDirty(bossHud);
            }

            // =========================================================================
            // ZONE 5: ĐIỆN PHONG ẤN CỔ & CỘT RỒNG ĐÍCH (X: 172 -> 194, 06_AncientSeal)
            // =========================================================================
            CreateStoneMasonrySlab(terrainRoot, "Z5_SealDais_Step1", 181.5f, 1.65f, 13.0f, 0.65f, groundBricksSprite, new Color(0.58f, 0.60f, 0.74f, 1f));
            CreateStoneMasonrySlab(terrainRoot, "Z5_SealDais_Step2", 183.5f, 2.30f, 8.2f, 0.65f, groundBricksSprite, new Color(0.62f, 0.64f, 0.78f, 1f));

            var goalGo = PlacePrefab(gameplayRoot.transform, pfLevelGoal, "AncientSealGoal", new Vector3(184.8f, 3.12f, 0f));
            var levelGoal = goalGo.GetComponent<LevelGoal>();
            levelGoal.requireSecrets = false;
            levelGoal.completionConditions = new MonoBehaviour[] { boss };
            EditorUtility.SetDirty(levelGoal);

            // =========================================================================
            // COINS (34 Regular Coins >= 30 Target)
            // =========================================================================
            Vector2[] coinCoords =
            {
                // Zone 1 (8)
                new Vector2(-1.5f, 1.7f), new Vector2(0.2f, 1.7f), new Vector2(4.2f, 2.2f), new Vector2(14.2f, 3.2f),
                new Vector2(19.6f, 4.9f), new Vector2(22.0f, 2.5f), new Vector2(26.0f, 2.5f), new Vector2(31.0f, 2.5f),
                // Zone 2 (8)
                new Vector2(38.5f, 2.5f), new Vector2(42.8f, 4.5f), new Vector2(45.0f, 5.4f), new Vector2(49.2f, 6.2f),
                new Vector2(53.4f, 1.2f), new Vector2(57.5f, 2.5f), new Vector2(64.5f, 2.5f), new Vector2(66.5f, 2.5f),
                // Zone 3 (10)
                new Vector2(78.8f, 2.7f), new Vector2(83.3f, 3.0f), new Vector2(88.2f, 3.2f), new Vector2(94.2f, 3.6f),
                new Vector2(97.6f, 5.4f), new Vector2(101.2f, 3.8f), new Vector2(106.4f, 3.6f), new Vector2(111.4f, 3.3f),
                new Vector2(118.2f, 2.8f), new Vector2(122.0f, 2.3f),
                // Zone 4 & Zone 5 Victory Path (8 -> Total = 34)
                new Vector2(128.8f, 1.7f), new Vector2(171.5f, 1.8f), new Vector2(173.2f, 1.8f), new Vector2(175.8f, 2.4f),
                new Vector2(177.5f, 2.4f), new Vector2(179.8f, 3.0f), new Vector2(181.2f, 3.0f), new Vector2(182.4f, 3.0f)
            };
            for (int i = 0; i < coinCoords.Length; i++)
            {
                PlaceRegularCoin(collectiblesRoot, pfCoin, $"SummitCoin_{i + 1:00}", coinCoords[i], midgardRun);
            }

            // =========================================================================
            // FINAL SYSTEM WIRING (MidgardRun, CameraFollow2D, RespawnController, Audio)
            // =========================================================================
            if (midgardRun != null)
            {
                midgardRun.session = session;
                midgardRun.health = playerGo.GetComponent<Health>();
                midgardRun.coinTarget = 30;
                midgardRun.speedTarget = 240f;
                midgardRun.levelTitle = "ĐỈNH ẤN CỔ";
                midgardRun.queueNotices = true;
                EditorUtility.SetDirty(midgardRun);
            }

            if (cameraFollow != null)
            {
                var camSo = new SerializedObject(cameraFollow);
                camSo.FindProperty("target").objectReferenceValue = playerGo.transform;
                camSo.FindProperty("minBounds").vector2Value = new Vector2(-13.0f, -3.2f);
                camSo.FindProperty("maxBounds").vector2Value = new Vector2(195.0f, 13.8f);
                camSo.FindProperty("orthographicSize").floatValue = 5.8f;
                camSo.ApplyModifiedPropertiesWithoutUndo();
                cameraFollow.OrthographicSize = 5.8f;
                cameraFollow.transform.position = new Vector3(-2.0f, 2.8f, -10f);
                EditorUtility.SetDirty(cameraFollow);
            }

            if (respawnController != null)
            {
                var respSo = new SerializedObject(respawnController);
                respSo.FindProperty("spawnPoint").objectReferenceValue = spawnGo.transform;
                respSo.FindProperty("followCamera").objectReferenceValue = cameraFollow;
                respSo.FindProperty("session").objectReferenceValue = session;
                respSo.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(respawnController);
            }

            if (sharedAudio != null)
            {
                sharedAudio.Hero = playerMovement;
                sharedAudio.Checkpoints = checkpoints.ToArray();
                EditorUtility.SetDirty(sharedAudio);
            }

            if (hudController != null && midgardRun != null)
            {
                hudController.BindSecretRun(midgardRun);
                var hudSo = new SerializedObject(hudController);
                hudSo.FindProperty("secretRun").objectReferenceValue = midgardRun;
                hudSo.FindProperty("session").objectReferenceValue = session;
                hudSo.FindProperty("health").objectReferenceValue = playerGo.GetComponent<Health>();
                hudSo.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(hudController);
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
        }

        // =====================================================================
        // BUILDER HELPERS
        // =====================================================================

        private static GameObject FindRoot(Scene scene, string name)
        {
            foreach (GameObject go in scene.GetRootGameObjects())
                if (go.name == name) return go;
            return null;
        }

        private static Transform CreateChild(Transform parent, string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            return go.transform;
        }

        private static T LoadRequired<T>(string assetPath) where T : UnityEngine.Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(assetPath);
            if (asset == null)
                throw new InvalidOperationException($"Missing required asset at path: {assetPath}");
            return asset;
        }

        private static Sprite LoadFirstSprite(string assetPath)
        {
            var direct = AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
            if (direct != null) return direct;
            foreach (UnityEngine.Object sub in AssetDatabase.LoadAllAssetsAtPath(assetPath))
                if (sub is Sprite sp) return sp;
            throw new InvalidOperationException($"Missing sprite at path: {assetPath}");
        }

        private static Sprite LoadNamedSprite(string assetPath, string spriteName)
        {
            foreach (UnityEngine.Object sub in AssetDatabase.LoadAllAssetsAtPath(assetPath))
                if (sub is Sprite sp && string.Equals(sp.name, spriteName, StringComparison.Ordinal))
                    return sp;
            throw new InvalidOperationException($"Missing sprite '{spriteName}' at path: {assetPath}");
        }

        private static Sprite[] LoadNamedSpritePrefix(string assetPath, string prefix)
        {
            var list = new List<Sprite>();
            foreach (UnityEngine.Object sub in AssetDatabase.LoadAllAssetsAtPath(assetPath))
                if (sub is Sprite sp && sp.name.StartsWith(prefix, StringComparison.Ordinal))
                    list.Add(sp);
            if (list.Count == 0)
                throw new InvalidOperationException($"Missing sprites with prefix '{prefix}' at path: {assetPath}");
            list.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
            return list.ToArray();
        }

        private static void PlaceSkeleton(Transform parent, GameObject prefab, string name, Vector3 worldPos,
            PlayerMovement player, float patrolDistance)
        {
            GameObject go = PlacePrefab(parent, prefab, name, worldPos);
            var enemy = go.GetComponent<Map1Enemy>();
            if (enemy != null)
            {
                var so = new SerializedObject(enemy);
                so.FindProperty("player").objectReferenceValue = player;
                so.FindProperty("patrolDistance").floatValue = patrolDistance;
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(enemy);
            }
        }

        private static Sprite[] LoadAllSprites(string assetPath)
        {
            var list = new List<Sprite>();
            foreach (UnityEngine.Object sub in AssetDatabase.LoadAllAssetsAtPath(assetPath))
                if (sub is Sprite sp) list.Add(sp);
            list.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
            return list.ToArray();
        }

        private static GameObject PlacePrefab(Transform parent, GameObject prefab, string name, Vector3 worldPos)
        {
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            inst.name = name;
            inst.transform.position = worldPos;
            return inst;
        }

        private static Checkpoint PlaceCheckpoint(Transform parent, GameObject prefab, string name, Vector3 worldPos)
        {
            GameObject go = PlacePrefab(parent, prefab, name, worldPos);
            return go.GetComponent<Checkpoint>();
        }

        private static void PlaceRegularCoin(Transform parent, GameObject prefab, string name, Vector2 pos, MidgardRun run)
        {
            GameObject go = PlacePrefab(parent, prefab, name, new Vector3(pos.x, pos.y, 0f));
            var coin = go.GetComponent<CoinPickup>();
            var so = new SerializedObject(coin);
            so.FindProperty("secret").boolValue = false;
            so.FindProperty("run").objectReferenceValue = run;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void PlaceSecretCoin(Transform parent, GameObject prefab, string name, Vector3 pos, int secretIndex, MidgardRun run)
        {
            GameObject go = PlacePrefab(parent, prefab, name, pos);
            var coin = go.GetComponent<CoinPickup>();
            var so = new SerializedObject(coin);
            so.FindProperty("secret").boolValue = true;
            so.FindProperty("secretIndex").intValue = secretIndex;
            so.FindProperty("run").objectReferenceValue = run;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void CreateStoneGround(Transform parent, string name, float leftX, float rightX, float topY, float thickness,
            Sprite fillSprite, Sprite paintedCapSprite, bool deepSkirt = true)
        {
            float width = rightX - leftX;
            float centerX = (leftX + rightX) * 0.5f;

            var root = new GameObject(name);
            root.layer = LayerGround;
            root.transform.SetParent(parent, false);
            root.transform.position = new Vector3(centerX, topY, 0f);

            var col = root.AddComponent<BoxCollider2D>();
            col.offset = new Vector2(0f, -thickness * 0.5f);
            col.size = new Vector2(width, thickness);

            // Tuck cliff fill strictly below the opaque GroundStrip rock body (-1.90f) so no flat bar peeks above or below
            float skirtTop = -1.90f;
            float skirtBottom = deepSkirt ? -9.50f : -4.50f;
            var baseVis = new GameObject("StoneBody", typeof(SpriteRenderer));
            baseVis.transform.SetParent(root.transform, false);
            baseVis.transform.localPosition = new Vector3(0f, (skirtTop + skirtBottom) * 0.5f, 0f);
            baseVis.transform.localScale = new Vector3(width, skirtTop - skirtBottom, 1f);
            var baseSr = baseVis.GetComponent<SpriteRenderer>();
            baseSr.sprite = fillSprite;
            baseSr.sortingLayerName = "Ground";
            baseSr.sortingOrder = -2;
            baseSr.color = new Color(0.042f, 0.048f, 0.082f, 1f);

            if (paintedCapSprite != null)
            {
                float capW = Mathf.Max(1f, paintedCapSprite.bounds.size.x);
                int tiles = Mathf.Max(1, Mathf.CeilToInt(width / capW));
                float step = width / tiles;
                for (int i = 0; i < tiles; i++)
                {
                    var cap = new GameObject("PaintedSurface_" + i, typeof(SpriteRenderer));
                    cap.transform.SetParent(root.transform, false);
                    float localX = -width * 0.5f + step * (i + 0.5f);
                    // GroundStrip pivot.y = 0.88 puts stone floor right at localY = 0 with grass/snow rising above
                    cap.transform.localPosition = new Vector3(localX, 0f, 0f);
                    cap.transform.localScale = new Vector3(step / capW * 1.02f, 1.0f, 1f);
                    var capSr = cap.GetComponent<SpriteRenderer>();
                    capSr.sprite = paintedCapSprite;
                    capSr.sortingLayerName = "Ground";
                    capSr.sortingOrder = 2;
                }
            }
        }

        private static GameObject CreateStonePlatform(Transform parent, string name, float centerX, float topY, float width, float thickness,
            Sprite snowPlatformSprite)
        {
            var root = new GameObject(name);
            root.layer = LayerGround;
            root.transform.SetParent(parent, false);
            root.transform.position = new Vector3(centerX, topY, 0f);

            var col = root.AddComponent<BoxCollider2D>();
            col.offset = new Vector2(0f, -thickness * 0.5f);
            col.size = new Vector2(width, thickness);

            var vis = new GameObject("SnowPlatformVisual", typeof(SpriteRenderer));
            vis.transform.SetParent(root.transform, false);
            Vector2 spSize = snowPlatformSprite != null ? (Vector2)snowPlatformSprite.bounds.size : new Vector2(20.3f, 3.5f);
            float visualH = Mathf.Clamp(width * 0.24f, 0.90f, 1.35f);
            float visualW = width * 1.06f;
            vis.transform.localPosition = new Vector3(0f, -0.28f * visualH, 0f);
            vis.transform.localScale = new Vector3(visualW / Mathf.Max(1f, spSize.x), visualH / Mathf.Max(0.1f, spSize.y), 1f);

            var sr = vis.GetComponent<SpriteRenderer>();
            sr.sprite = snowPlatformSprite;
            sr.sortingLayerName = "Ground";
            sr.sortingOrder = 3;
            sr.color = new Color(0.84f, 0.86f, 0.96f, 1f);

            return root;
        }

        private static GameObject CreateStoneMasonrySlab(Transform parent, string name, float centerX, float topY, float width, float thickness,
            Sprite brickSprite, Color tint, int sortingOrder = 3)
        {
            var root = new GameObject(name);
            root.layer = LayerGround;
            root.transform.SetParent(parent, false);
            root.transform.position = new Vector3(centerX, topY, 0f);

            var col = root.AddComponent<BoxCollider2D>();
            col.offset = new Vector2(0f, -thickness * 0.5f);
            col.size = new Vector2(width, thickness);

            if (brickSprite != null)
            {
                Vector2 spSize = brickSprite.bounds.size;
                int cols = Mathf.Max(1, Mathf.CeilToInt(width / 3.2f));
                int rows = Mathf.Max(1, Mathf.CeilToInt(thickness / 3.2f));
                float segW = width / cols;
                float segH = thickness / rows;
                for (int r = 0; r < rows; r++)
                {
                    float localY = -segH * (r + 0.5f);
                    for (int c = 0; c < cols; c++)
                    {
                        var seg = new GameObject($"MasonryBlock_{r}_{c}", typeof(SpriteRenderer));
                        seg.transform.SetParent(root.transform, false);
                        float localX = -width * 0.5f + segW * (c + 0.5f);
                        seg.transform.localPosition = new Vector3(localX, localY, 0f);
                        seg.transform.localScale = new Vector3(segW / Mathf.Max(0.1f, spSize.x) * 1.02f, segH / Mathf.Max(0.1f, spSize.y) * 1.02f, 1f);
                        var sr = seg.GetComponent<SpriteRenderer>();
                        sr.sprite = brickSprite;
                        sr.sortingLayerName = "Ground";
                        sr.sortingOrder = sortingOrder;
                        sr.color = tint;
                    }
                }
            }

            return root;
        }

        private static void CreateDecorativeColumn(Transform parent, string name, float centerX, float bottomY, float width, float height, Sprite pillarSprite)
        {
            var go = new GameObject(name, typeof(SpriteRenderer));
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(centerX, bottomY + height * 0.5f, 0f);
            var sr = go.GetComponent<SpriteRenderer>();
            sr.sprite = pillarSprite;
            sr.sortingLayerName = "Ground";
            sr.sortingOrder = 0;
            sr.color = new Color(0.76f, 0.80f, 0.92f, 1f);
            Vector2 spSize = pillarSprite != null ? (Vector2)pillarSprite.bounds.size : Vector2.one;
            go.transform.localScale = new Vector3(width / Mathf.Max(0.1f, spSize.x), height / Mathf.Max(0.1f, spSize.y), 1f);
        }

        private static void CreateOrderGatehouseArch(Transform parent, string name, float centerX, float lintelBottomY,
            float blockerTopY, float width, Sprite snowPlatformSprite, Sprite pillarSprite)
        {
            float blockerHeight = blockerTopY - lintelBottomY;
            var root = new GameObject(name, typeof(BoxCollider2D));
            root.layer = LayerGround;
            root.transform.SetParent(parent, false);
            root.transform.position = new Vector3(centerX, blockerTopY, 0f);

            var col = root.GetComponent<BoxCollider2D>();
            col.offset = new Vector2(0f, -blockerHeight * 0.5f);
            col.size = new Vector2(width, blockerHeight);

            // Natural stone lintel beam resting cleanly across the flanking columns (rendered behind OrderDoor & Runes)
            float archBeamH = 1.15f;
            float roofTopLocalY = -blockerHeight + archBeamH;
            var roofVis = new GameObject("GatehouseRoofVisual", typeof(SpriteRenderer));
            roofVis.transform.SetParent(root.transform, false);
            Vector2 spSize = snowPlatformSprite != null ? (Vector2)snowPlatformSprite.bounds.size : new Vector2(20.3f, 3.5f);
            roofVis.transform.localPosition = new Vector3(0f, roofTopLocalY - 0.30f * archBeamH, 0f);
            roofVis.transform.localScale = new Vector3((width * 1.08f) / Mathf.Max(1f, spSize.x), archBeamH / Mathf.Max(0.1f, spSize.y), 1f);
            var sr = roofVis.GetComponent<SpriteRenderer>();
            sr.sprite = snowPlatformSprite;
            sr.sortingLayerName = "Ground";
            sr.sortingOrder = -1;
            sr.color = new Color(0.84f, 0.86f, 0.96f, 1f);
        }

        private static void CreateStoneWallColumn(Transform parent, string name, float centerX, float bottomY, float width, float height, Sprite pillarSprite)
        {
            var go = new GameObject(name, typeof(BoxCollider2D), typeof(SpriteRenderer));
            go.layer = LayerGround;
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(centerX, bottomY + height * 0.5f, 0f);

            var col = go.GetComponent<BoxCollider2D>();
            var sr = go.GetComponent<SpriteRenderer>();
            sr.sprite = pillarSprite;
            sr.sortingLayerName = "Ground";
            sr.sortingOrder = 1;
            Vector2 spSize = pillarSprite != null ? (Vector2)pillarSprite.bounds.size : Vector2.one;
            go.transform.localScale = new Vector3(width / Mathf.Max(0.1f, spSize.x), height / Mathf.Max(0.1f, spSize.y), 1f);
            col.size = spSize;
        }

        private static void CreateBoundaryWall(Transform parent, string name, float x, float centerY, float width, float height, Sprite sprite)
        {
            var go = new GameObject(name, typeof(BoxCollider2D));
            go.layer = LayerGround;
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(x, centerY, 0f);
            go.GetComponent<BoxCollider2D>().size = new Vector2(width, height);
        }

        private static Collider2D CreateWindbreak(Transform parent, string name, float x, float floorY, float width, float height,
            Sprite stoneSprite, Sprite fillSprite)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.position = new Vector3(x, floorY, 0f);

            // Plant slab base (-0.12f) neatly behind GroundStrip grass tufts
            CreateStoneWallColumn(root.transform, "WindbreakWall", x, floorY - 0.12f, width * 1.15f, height * 0.68f, stoneSprite);

            var shelterGo = new GameObject("WindShelterPocket", typeof(BoxCollider2D));
            shelterGo.layer = LayerTrigger;
            shelterGo.transform.SetParent(root.transform, false);
            shelterGo.transform.localPosition = new Vector3(-1.3f, height * 0.45f, 0f);
            var shelterCol = shelterGo.GetComponent<BoxCollider2D>();
            shelterCol.isTrigger = true;
            shelterCol.size = new Vector2(2.4f, height + 0.8f);
            return shelterCol;
        }

        private static void CreateWindZone(Transform parent, string name, Rect area, Vector2 direction, float maxSpeed,
            Vector3 flagBasePos, Sprite poleSprite, Sprite flagSprite, Collider2D[] shelters, RespawnController respawn)
        {
            var go = new GameObject(name, typeof(BoxCollider2D), typeof(WindCycleZone2D));
            go.layer = LayerTrigger;
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(area.center.x, area.center.y, 0f);

            var zoneCol = go.GetComponent<BoxCollider2D>();
            zoneCol.isTrigger = true;
            zoneCol.size = area.size;

            var poleGo = new GameObject(name + "_Post", typeof(SpriteRenderer));
            poleGo.transform.SetParent(parent, false);
            poleGo.transform.position = flagBasePos + new Vector3(0f, 1.1f, 0f);
            poleGo.transform.localScale = new Vector3(0.45f, 0.55f, 1f);
            var poleSr = poleGo.GetComponent<SpriteRenderer>();
            poleSr.sprite = poleSprite;
            poleSr.sortingLayerName = "Deco";
            poleSr.sortingOrder = 4;

            var flagPivot = new GameObject("StormPennantPivot");
            flagPivot.transform.SetParent(poleGo.transform, false);
            flagPivot.transform.localPosition = new Vector3(0f, 1.4f, 0f);
            var flagVis = new GameObject("Pennant", typeof(SpriteRenderer));
            flagVis.transform.SetParent(flagPivot.transform, false);
            flagVis.transform.localPosition = new Vector3(-0.4f, 0f, 0f);
            var flagSr = flagVis.GetComponent<SpriteRenderer>();
            flagSr.sprite = flagSprite;
            flagSr.sortingLayerName = "Deco";
            flagSr.sortingOrder = 5;

            var wind = go.GetComponent<WindCycleZone2D>();
            var so = new SerializedObject(wind);
            so.FindProperty("zone").objectReferenceValue = zoneCol;
            so.FindProperty("direction").vector2Value = direction.normalized;
            so.FindProperty("maxSpeed").floatValue = maxSpeed;
            so.FindProperty("flag").objectReferenceValue = flagPivot.transform;
            so.FindProperty("respawn").objectReferenceValue = respawn;
            SerializedProperty shProp = so.FindProperty("shelters");
            shProp.arraySize = shelters != null ? shelters.Length : 0;
            if (shelters != null)
                for (int i = 0; i < shelters.Length; i++)
                    shProp.GetArrayElementAtIndex(i).objectReferenceValue = shelters[i];
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static Rune PlaceScaledRune(Transform parent, GameObject prefab, string name, Vector3 pos, float scale)
        {
            GameObject go = PlacePrefab(parent, prefab, name, pos);
            go.transform.localScale = Vector3.one * scale;
            return go.GetComponent<Rune>();
        }

        private static void PlaceScaledEmblem(Transform parent, GameObject prefab, string name, Vector3 pos, float scale, int sortingOrder)
        {
            GameObject go = PlacePrefab(parent, prefab, name, pos);
            go.transform.localScale = Vector3.one * scale;
            var sr = go.GetComponentInChildren<SpriteRenderer>(true);
            if (sr != null)
            {
                sr.sortingLayerName = "Deco";
                sr.sortingOrder = sortingOrder;
            }
        }

        private static OrderSwitch PlaceOrderSwitch(Transform parent, GameObject prefab, string name, Vector3 pos,
            OrderDoor door, int order, Rune rune)
        {
            GameObject go = PlacePrefab(parent, prefab, name, pos);
            var sw = go.GetComponent<OrderSwitch>();
            var so = new SerializedObject(sw);
            so.FindProperty("orderDoor").objectReferenceValue = door;
            so.FindProperty("order").intValue = order;
            so.FindProperty("rune").objectReferenceValue = rune;
            so.ApplyModifiedPropertiesWithoutUndo();
            return sw;
        }

        private static void WireOrderDoorSwitches(OrderDoor door, List<OrderSwitch> switches)
        {
            var so = new SerializedObject(door);
            SerializedProperty listProp = so.FindProperty("switches");
            listProp.arraySize = switches.Count;
            for (int i = 0; i < switches.Count; i++)
                listProp.GetArrayElementAtIndex(i).objectReferenceValue = switches[i];
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void PlaceMovingPlatform(Transform parent, GameObject prefab, string name, Vector3 pos, Vector2 travel, float cps,
            Sprite snowPlatformSprite)
        {
            GameObject go = PlacePrefab(parent, prefab, name, pos);
            const float sx = 2.6f;
            const float sy = 0.45f;
            go.transform.localScale = new Vector3(sx, sy, 1f);
            ApplyDynamicPlatformArt(go, sx, sy, snowPlatformSprite, new Color(0.84f, 0.88f, 0.96f, 1f));
            var mp = go.GetComponent<MovingPlatform2D>();
            var so = new SerializedObject(mp);
            so.FindProperty("travel").vector2Value = travel;
            so.FindProperty("cyclesPerSecond").floatValue = cps;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void PlaceFallingPlatform(Transform parent, GameObject prefab, string name, Vector3 pos, Sprite snowPlatformSprite)
        {
            GameObject go = PlacePrefab(parent, prefab, name, pos);
            const float sx = 2.3f;
            const float sy = 0.42f;
            go.transform.localScale = new Vector3(sx, sy, 1f);
            ApplyDynamicPlatformArt(go, sx, sy, snowPlatformSprite, new Color(0.92f, 0.78f, 0.72f, 1f));
            var rb = go.GetComponent<Rigidbody2D>();
            if (rb != null) rb.constraints = RigidbodyConstraints2D.FreezeRotation;
            var fp = go.GetComponent<FallingPlatform2D>();
            var so = new SerializedObject(fp);
            so.FindProperty("warningDelay").floatValue = 0.62f;
            so.FindProperty("restoreDelay").floatValue = 3.6f;
            so.FindProperty("warningShake").floatValue = 0.04f;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void ApplyDynamicPlatformArt(GameObject go, float sx, float sy, Sprite snowPlatformSprite, Color tint)
        {
            var sr = go.GetComponentInChildren<SpriteRenderer>(true);
            if (sr == null || snowPlatformSprite == null) return;
            Vector2 spSize = snowPlatformSprite.bounds.size;
            float visualW = sx * 1.08f;
            float visualH = 0.92f;
            sr.sprite = snowPlatformSprite;
            sr.color = tint;
            sr.transform.localScale = new Vector3((visualW / Mathf.Max(1f, spSize.x)) / sx, (visualH / Mathf.Max(0.1f, spSize.y)) / sy, 1f);
            sr.transform.localPosition = new Vector3(0f, (0.5f * sy - 0.28f * visualH) / sy, 0f);
        }

        private static void BuildLightningShelterArch(Transform parent, string name, float centerX, float floorTopY,
            float width, float roofTopY, Sprite brickSprite, Sprite snowPlatformSprite, Sprite pillarSprite)
        {
            var arch = new GameObject(name);
            arch.transform.SetParent(parent, false);

            CreateStonePlatform(arch.transform, name + "_Floor", centerX, floorTopY, width, 0.65f, snowPlatformSprite);
            CreateStoneMasonrySlab(arch.transform, name + "_Roof", centerX, roofTopY, width + 0.5f, 0.55f, brickSprite, new Color(0.56f, 0.58f, 0.72f, 1f));

            float pillarH = roofTopY - 0.55f - floorTopY + 0.32f;
            foreach (float side in new[] { -1f, 1f })
            {
                var post = new GameObject(name + (side < 0 ? "_WestPost" : "_EastPost"), typeof(SpriteRenderer));
                post.transform.SetParent(arch.transform, false);
                post.transform.position = new Vector3(centerX + side * (width * 0.41f), floorTopY - 0.18f + pillarH * 0.5f, 0f);
                var sr = post.GetComponent<SpriteRenderer>();
                sr.sprite = pillarSprite;
                sr.sortingLayerName = "Deco";
                sr.sortingOrder = 1;
                sr.color = new Color(0.76f, 0.80f, 0.92f, 1f);
                Vector2 spSize = pillarSprite != null ? (Vector2)pillarSprite.bounds.size : Vector2.one;
                post.transform.localScale = new Vector3(0.86f / Mathf.Max(0.1f, spSize.x), pillarH / Mathf.Max(0.1f, spSize.y), 1f);
            }
        }

        private static void CreateShelteredLightningZone(Transform parent, string name, Rect area, float skyY,
            PlayerMovement hero, RespawnController respawn, Sprite warningSprite)
        {
            var go = new GameObject(name, typeof(BoxCollider2D), typeof(ShelteredLightning2D));
            go.layer = LayerTrigger;
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(area.center.x, area.center.y, 0f);

            var col = go.GetComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = area.size;

            var originGo = new GameObject("SkyLightningOrigin");
            originGo.transform.SetParent(go.transform, false);
            originGo.transform.position = new Vector3(area.center.x, skyY, 0f);

            var warnGo = new GameObject("ChasmLightningBeam", typeof(SpriteRenderer));
            warnGo.transform.SetParent(go.transform, false);
            warnGo.transform.position = new Vector3(area.center.x, area.center.y, 0f);
            warnGo.transform.localScale = new Vector3(0.65f, area.height, 1f);
            var warnSr = warnGo.GetComponent<SpriteRenderer>();
            warnSr.sprite = warningSprite;
            warnSr.sortingLayerName = "Effects";
            warnSr.sortingOrder = 11;
            warnSr.enabled = false;

            var sl = go.GetComponent<ShelteredLightning2D>();
            var so = new SerializedObject(sl);
            so.FindProperty("hero").objectReferenceValue = hero;
            so.FindProperty("strikeArea").objectReferenceValue = col;
            so.FindProperty("skyOrigin").objectReferenceValue = originGo.transform;
            so.FindProperty("shelterMask").intValue = 1 << LayerGround;
            so.FindProperty("warning").objectReferenceValue = warnSr;
            so.FindProperty("respawn").objectReferenceValue = respawn;
            so.FindProperty("warningSeconds").floatValue = 1.25f;
            so.FindProperty("strikeSeconds").floatValue = 0.20f;
            so.FindProperty("cooldownSeconds").floatValue = 3.3f;
            so.FindProperty("strikeHalfWidth").floatValue = 0.85f;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static MidgardInteractable CreateForecourtRuneShield(Transform parent, string name, Vector3 pos, Sprite[] shieldFrames)
        {
            var go = new GameObject(name, typeof(CircleCollider2D), typeof(SpriteRenderer), typeof(MidgardInteractable), typeof(Map1Flipbook));
            go.layer = LayerTrigger;
            go.transform.SetParent(parent, false);
            go.transform.position = pos;

            var col = go.GetComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = 0.5f;

            var sr = go.GetComponent<SpriteRenderer>();
            sr.sprite = shieldFrames != null && shieldFrames.Length > 0 ? shieldFrames[0] : null;
            sr.sortingLayerName = "Actors";
            sr.sortingOrder = 18;

            var interactable = go.GetComponent<MidgardInteractable>();
            interactable.kind = MidgardObject.Shield;

            var flipbook = go.GetComponent<Map1Flipbook>();
            flipbook.visual = sr;
            flipbook.frames = shieldFrames;
            flipbook.framesPerSecond = 8f;
            flipbook.playback = Map1Flipbook.Playback.Loop;

            return interactable;
        }

        private static BoxCollider2D CreateArenaGate(Transform parent, string name, float x, float floorY, Sprite energySprite)
        {
            var go = new GameObject(name, typeof(BoxCollider2D), typeof(SpriteRenderer));
            go.layer = LayerGround;
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(x, floorY + 5.2f, 0f);

            var sr = go.GetComponent<SpriteRenderer>();
            sr.sprite = energySprite;
            sr.sortingLayerName = "Effects";
            sr.sortingOrder = 6;
            sr.color = new Color(0.62f, 0.38f, 1.0f, 0.45f);
            sr.enabled = false; // Shimmering rune barrier rises only when Boss locks the arena

            Vector2 spSize = energySprite != null ? (Vector2)energySprite.bounds.size : Vector2.one;
            go.transform.localScale = new Vector3(0.45f / Mathf.Max(0.1f, spSize.x), 10.4f / Mathf.Max(0.1f, spSize.y), 1f);

            var col = go.GetComponent<BoxCollider2D>();
            col.size = spSize;
            col.enabled = false;
            return col;
        }

        private static void CreateSkyForeshadow(Transform parent, string name, Sprite[] frames, Vector2 center, Vector2 radius, float speed, float scale)
        {
            var go = new GameObject(name, typeof(SpriteRenderer), typeof(DragonSkyForeshadow2D));
            go.transform.SetParent(parent, false);
            go.transform.localPosition = center;
            go.transform.localScale = Vector3.one * scale;

            var sr = go.GetComponent<SpriteRenderer>();
            sr.sprite = frames != null && frames.Length > 0 ? frames[0] : null;
            sr.sortingLayerName = "BackgroundMid";
            sr.sortingOrder = 6;
            sr.color = new Color(1f, 0.86f, 0.76f, 0.86f);

            var foreshadow = go.GetComponent<DragonSkyForeshadow2D>();
            foreshadow.visual = sr;
            foreshadow.flightFrames = frames;
            foreshadow.center = center;
            foreshadow.radius = radius;
            foreshadow.speed = speed;
            foreshadow.baseScale = scale;
        }

        private static SummitDragonBoss2D CreateSummitDragonBoss(
            Transform parent,
            PlayerMovement player,
            RespawnController respawn,
            CameraFollow2D cameraFollow,
            GameSession session,
            MidgardRun midgardRun,
            Collider2D leftGate,
            Collider2D rightGate,
            MidgardInteractable[] pickups,
            Vector3[] pickupPositions,
            Sprite dragonBodySprite,
            Sprite[] flightRightFrames,
            Sprite[] flightLeftFrames,
            Sprite orbSprite,
            Sprite[] breathFrames,
            Sprite[] fireballFrames,
            Sprite lightningBoltSprite,
            Sprite warningSprite,
            Sprite shadowSprite,
            AudioClip roarClip,
            AudioClip fireballClip,
            AudioClip slamClip,
            AudioClip defeatClip)
        {
            var bossGo = new GameObject("SummitDragonBoss", typeof(BoxCollider2D), typeof(AudioSource), typeof(SummitDragonBoss2D));
            bossGo.layer = LayerHazard;
            bossGo.transform.SetParent(parent, false);
            bossGo.transform.position = new Vector3(161.5f, 8.2f, 0f);

            var weakCol = bossGo.GetComponent<BoxCollider2D>();
            weakCol.isTrigger = true;
            weakCol.size = new Vector2(6.4f, 4.8f);

            var bodyGo = new GameObject("DragonBodyVisual", typeof(SpriteRenderer));
            bodyGo.transform.SetParent(bossGo.transform, false);
            bodyGo.transform.localScale = Vector3.one * 4.0f;
            var bodySr = bodyGo.GetComponent<SpriteRenderer>();
            bodySr.sprite = dragonBodySprite;
            bodySr.sortingLayerName = "Actors";
            bodySr.sortingOrder = 10;

            var coreGo = new GameObject("WeakCoreRune", typeof(SpriteRenderer));
            coreGo.transform.SetParent(bossGo.transform, false);
            var coreSr = coreGo.GetComponent<SpriteRenderer>();
            coreSr.sprite = orbSprite;
            coreSr.sortingLayerName = "Effects";
            coreSr.sortingOrder = 12;
            coreSr.enabled = false;

            var breathGo = new GameObject("DragonBreathPlume", typeof(SpriteRenderer));
            breathGo.transform.SetParent(bossGo.transform, false);
            var breathSr = breathGo.GetComponent<SpriteRenderer>();
            breathSr.sortingLayerName = "Effects";
            breathSr.sortingOrder = 14;
            breathSr.enabled = false;

            var shadowGo = new GameObject("DragonArenaShadow", typeof(SpriteRenderer));
            shadowGo.transform.SetParent(parent, false);
            var shadowSr = shadowGo.GetComponent<SpriteRenderer>();
            shadowSr.sprite = shadowSprite;
            shadowSr.sortingLayerName = "Deco";
            shadowSr.sortingOrder = 2;
            shadowSr.color = new Color(0.04f, 0.03f, 0.08f, 0.45f);

            var boss = bossGo.GetComponent<SummitDragonBoss2D>();
            boss.player = player;
            boss.respawn = respawn;
            boss.arenaCamera = cameraFollow;
            boss.session = session;
            boss.midgardRun = midgardRun;
            boss.leftArenaGate = leftGate;
            boss.rightArenaGate = rightGate;
            boss.respawnablePickups = pickups;
            boss.shrinePositions = pickupPositions;
            boss.bodyRenderer = bodySr;
            boss.weakCoreRenderer = coreSr;
            boss.breathRenderer = breathSr;
            boss.shadowRenderer = shadowSr;
            boss.weakPointCollider = weakCol;
            boss.dragonBodySprite = dragonBodySprite;
            boss.flightRightFrames = flightRightFrames;
            boss.flightLeftFrames = flightLeftFrames;
            boss.orbSprite = orbSprite;
            boss.breathFrames = breathFrames;
            boss.fireballFrames = fireballFrames;
            boss.lightningBoltSprite = lightningBoltSprite;
            boss.warningSprite = warningSprite;
            boss.roarClip = roarClip;
            boss.fireballClip = fireballClip;
            boss.slamClip = slamClip;
            boss.defeatClip = defeatClip;
            boss.arenaLeft = 136f;
            boss.arenaRight = 168f;
            boss.floorY = 1.0f;
            boss.leftHighPerch = new Vector2(146.0f, 5.8f);
            boss.rightHighPerch = new Vector2(158.0f, 5.8f);
            boss.baseDragonScale = 4.0f;
            boss.encounterCameraSize = 9.6f;
            boss.maximumHealth = 24;
            boss.maxDamagePerOpening = 6;
            EditorUtility.SetDirty(boss);
            return boss;
        }
    }
}
