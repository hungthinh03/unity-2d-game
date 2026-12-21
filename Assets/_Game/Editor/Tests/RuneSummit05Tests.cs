using System;
using System.Collections.Generic;
using System.Reflection;
using NordicPlatformer.CameraSystem;
using NordicPlatformer.Core;
using NordicPlatformer.Enemies;
using NordicPlatformer.Levels.StyleLock;
using NordicPlatformer.Items;
using NordicPlatformer.Progression;
using NordicPlatformer.UI;
using NordicPlatformer.World;
using NordicPlatformer.World.Checkpoints;
using NordicPlatformer.World.Map1;
using NordicPlatformer.World.Mechanisms;
using NordicPlatformer.World.Midgard;
using NordicPlatformer.World.Platforms;
using NordicPlatformer.World.Puzzles;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Build.Player;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace NordicPlatformer.EditorTools.Tests
{
    public sealed class RuneSummit05Tests
    {
        [Test]
        public void StageCatalog_Stage5_DescribesStormSummitAndDragonBoss()
        {
            StageDefinition stage5 = StageCatalog.Get(5);
            Assert.AreEqual("L05", stage5.Id);
            Assert.AreEqual("Đỉnh Ấn Cổ", stage5.Name);
            Assert.AreEqual("Assets/_Game/Scenes/Levels/Ruins/LV_RuneSummit_05.unity", stage5.ScenePath);
            StringAssert.Contains("sấm", stage5.Objective.ToLowerInvariant());
            StringAssert.Contains("rồng", stage5.ClearCondition.ToLowerInvariant());
            StringAssert.Contains("hỏa long", stage5.ClearCondition.ToLowerInvariant());
        }

        [Test]
        public void PhysicalGift_ResetGift_ReenablesCollectedShieldAtSpawnPosition()
        {
            var go = new GameObject("TestShieldGift", typeof(BoxCollider2D), typeof(Rigidbody2D), typeof(SpriteRenderer), typeof(PhysicalGift));
            try
            {
                var gift = go.GetComponent<PhysicalGift>();
                gift.shield = true;
                var startPos = new Vector3(129.5f, 1.8f, 0f);
                go.transform.position = new Vector3(140f, -5f, 0f);
                go.SetActive(false);

                gift.ResetGift(startPos);

                Assert.IsTrue(go.activeSelf, "Gift GameObject should be active after ResetGift.");
                Assert.IsFalse(gift.Collected, "Gift Collected flag should be reset to false.");
                Assert.IsTrue(gift.Landed, "Gift Landed flag should be true so player can collect immediately.");
                Assert.AreEqual(startPos.x, go.transform.position.x, 0.01f);
                Assert.AreEqual(startPos.y, go.transform.position.y, 0.01f);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void Boss_IgnoresHitsWhileCruising_AndCapsDamageAt6PerOpening()
        {
            var root = new GameObject("BossTestRoot");
            try
            {
                var leftGate = new GameObject("LeftGate", typeof(BoxCollider2D)).GetComponent<BoxCollider2D>();
                var rightGate = new GameObject("RightGate", typeof(BoxCollider2D)).GetComponent<BoxCollider2D>();
                leftGate.transform.SetParent(root.transform);
                rightGate.transform.SetParent(root.transform);

                var bossGo = new GameObject("DragonBoss", typeof(SummitDragonBoss2D));
                bossGo.transform.SetParent(root.transform);
                var boss = bossGo.GetComponent<SummitDragonBoss2D>();
                boss.leftArenaGate = leftGate;
                boss.rightArenaGate = rightGate;
                boss.ResetEncounter();

                Assert.AreEqual(24, boss.Health);
                Assert.AreEqual(1, boss.Phase);
                Assert.IsFalse(boss.ActiveEncounter);
                Assert.IsFalse(leftGate.enabled);

                boss.ActivateEncounter();
                Assert.IsTrue(boss.ActiveEncounter);
                Assert.IsTrue(leftGate.enabled);
                Assert.IsTrue(rightGate.enabled);
                Assert.IsFalse(boss.Vulnerable);

                boss.Hit(4);
                Assert.AreEqual(24, boss.Health, "Boss must ignore melee hits while cruising above arena.");

                boss.ForceEnterVulnerableForTest(0);
                Assert.IsTrue(boss.Vulnerable);

                float savedScale = Time.timeScale;
                Time.timeScale = 0f;
                boss.Hit(2);
                Time.timeScale = savedScale;
                Assert.AreEqual(24, boss.Health, "Boss must ignore hits while game is paused (timeScale == 0).");

                boss.Hit(2);
                boss.Hit(2);
                boss.Hit(4);
                Assert.AreEqual(18, boss.Health, "Damage within a single vulnerable opening must cap at 6 HP.");

                boss.Hit(2);
                Assert.AreEqual(18, boss.Health, "Additional hits after reaching 6 HP opening cap must deal 0.");
            }
            finally
            {
                Time.timeScale = 1f;
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void Boss_TransitionsAcrossPhases_24To16To8ToDefeated()
        {
            var bossGo = new GameObject("DragonBossPhaseTest", typeof(SummitDragonBoss2D));
            try
            {
                var boss = bossGo.GetComponent<SummitDragonBoss2D>();
                boss.ResetEncounter();
                boss.ActivateEncounter();

                Assert.AreEqual(1, boss.Phase);

                boss.ForceEnterVulnerableForTest(0);
                boss.Hit(6); // 24 -> 18
                Assert.AreEqual(18, boss.Health);
                Assert.AreEqual(1, boss.Phase);

                boss.ForceEnterVulnerableForTest(0);
                boss.Hit(2); // 18 -> 16 (Phase 2 threshold)
                Assert.AreEqual(16, boss.Health);
                Assert.AreEqual(2, boss.Phase);

                boss.ForceEnterVulnerableForTest(1);
                boss.Hit(6); // 16 -> 10
                Assert.AreEqual(10, boss.Health);
                Assert.AreEqual(2, boss.Phase);

                boss.ForceEnterVulnerableForTest(2);
                boss.Hit(2); // 10 -> 8 (Phase 3 threshold)
                Assert.AreEqual(8, boss.Health);
                Assert.AreEqual(3, boss.Phase);

                boss.ForceEnterVulnerableForTest(0);
                boss.Hit(6); // 8 -> 2
                Assert.AreEqual(2, boss.Health);
                Assert.IsFalse(boss.IsDefeated);
                Assert.IsFalse(boss.IsSatisfied);
                StringAssert.Contains("Hỏa Long", boss.Hint);

                boss.ForceEnterVulnerableForTest(0);
                boss.Hit(4); // 2 -> 0
                Assert.AreEqual(0, boss.Health);
                Assert.IsTrue(boss.IsDefeated);
                Assert.IsTrue(boss.IsSatisfied);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(bossGo);
            }
        }

        [Test]
        public void Boss_DefeatPurgesHazardsUnlocksRightGateAndSatisfiesGoalCondition()
        {
            var root = new GameObject("BossDefeatTest");
            try
            {
                var leftGate = new GameObject("LeftGate", typeof(BoxCollider2D)).GetComponent<BoxCollider2D>();
                var rightGate = new GameObject("RightGate", typeof(BoxCollider2D)).GetComponent<BoxCollider2D>();
                leftGate.transform.SetParent(root.transform);
                rightGate.transform.SetParent(root.transform);

                var bossGo = new GameObject("DragonBoss", typeof(SummitDragonBoss2D));
                bossGo.transform.SetParent(root.transform);
                var boss = bossGo.GetComponent<SummitDragonBoss2D>();
                boss.maximumHealth = 4;
                boss.leftArenaGate = leftGate;
                boss.rightArenaGate = rightGate;
                boss.ResetEncounter();
                boss.ActivateEncounter();
                boss.SpawnHazardForTest();

                Assert.Greater(boss.ActiveHazardCount, 0);
                Assert.IsTrue(rightGate.enabled);

                boss.ForceEnterVulnerableForTest(0);
                boss.Hit(4);

                Assert.IsTrue(boss.IsDefeated);
                Assert.AreEqual(0, boss.ActiveHazardCount, "All in-flight hazards must be purged immediately upon boss defeat.");
                Assert.IsFalse(leftGate.enabled);
                Assert.IsFalse(rightGate.enabled);
                Assert.IsTrue(boss.IsSatisfied);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void Boss_RespawnResetRestoresHealthCameraGatesAndShieldGift()
        {
            var root = new GameObject("BossRespawnTest");
            try
            {
                var camGo = new GameObject("MainCam", typeof(Camera), typeof(CameraFollow2D));
                camGo.transform.SetParent(root.transform);
                var cam = camGo.GetComponent<Camera>();
                cam.orthographic = true;
                var follow = camGo.GetComponent<CameraFollow2D>();
                follow.OrthographicSize = 5.8f;

                var shrineGo = new GameObject("ForecourtShield", typeof(BoxCollider2D), typeof(Rigidbody2D), typeof(SpriteRenderer), typeof(PhysicalGift));
                shrineGo.transform.SetParent(root.transform);
                var shrine = shrineGo.GetComponent<PhysicalGift>();
                shrine.shield = true;
                Vector3 shrinePos = new Vector3(129.5f, 1.8f, 0f);
                shrineGo.SetActive(false);

                var leftGate = new GameObject("LeftGate", typeof(BoxCollider2D)).GetComponent<BoxCollider2D>();
                leftGate.transform.SetParent(root.transform);

                var bossGo = new GameObject("DragonBoss", typeof(SummitDragonBoss2D));
                bossGo.transform.SetParent(root.transform);
                var boss = bossGo.GetComponent<SummitDragonBoss2D>();
                boss.arenaCamera = follow;
                boss.leftArenaGate = leftGate;
                boss.respawnableShrines = new[] { shrine };
                boss.shrinePositions = new[] { shrinePos };
                boss.ResetEncounter();
                boss.ActivateEncounter();
                boss.SpawnHazardForTest();
                boss.ForceEnterVulnerableForTest(0);
                boss.Hit(5);

                Assert.AreEqual(19, boss.Health);
                Assert.Greater(cam.orthographicSize, 8.0f, "Camera should zoom out during active dragon encounter.");

                boss.ResetEncounter();

                Assert.AreEqual(24, boss.Health);
                Assert.IsFalse(boss.ActiveEncounter);
                Assert.AreEqual(0, boss.ActiveHazardCount);
                Assert.IsFalse(leftGate.enabled);
                Assert.AreEqual(5.8f, cam.orthographicSize, 0.05f, "Camera orthographicSize must reset to 5.8 on respawn.");
                Assert.IsTrue(shrineGo.activeSelf, "Shield shrine must reactivate on respawn.");
                Assert.IsFalse(shrine.Collected);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void BossHud_ShowsOnlyDuringActiveEncounter_AndHidesOnResetOrCompletion()
        {
            var root = new GameObject("HudTestRoot");
            try
            {
                var canvasGo = new GameObject("HUDCanvas", typeof(RectTransform), typeof(Canvas), typeof(SummitBossHudUI));
                canvasGo.transform.SetParent(root.transform);
                var hud = canvasGo.GetComponent<SummitBossHudUI>();

                var sessionGo = new GameObject("Session", typeof(GameSession));
                sessionGo.transform.SetParent(root.transform);
                var session = sessionGo.GetComponent<GameSession>();

                var bossGo = new GameObject("DragonBoss", typeof(SummitDragonBoss2D));
                bossGo.transform.SetParent(root.transform);
                var boss = bossGo.GetComponent<SummitDragonBoss2D>();
                boss.ResetEncounter();

                hud.Bind(boss, session);
                hud.RefreshImmediate();
                Assert.IsFalse(hud.IsBarVisible, "Boss HUD must remain hidden while boss is asleep.");

                boss.ActivateEncounter();
                hud.RefreshImmediate();
                Assert.IsTrue(hud.IsBarVisible, "Boss HUD must become visible once encounter starts.");
                Assert.AreEqual(1f, hud.PrimaryFill, 0.01f);
                StringAssert.Contains("HỎA LONG ĐỈNH BÃO", hud.DisplayedTitle);

                boss.ForceEnterVulnerableForTest(0);
                boss.Hit(6);
                boss.ForceEnterVulnerableForTest(0);
                boss.Hit(6); // 24 -> 12 (Phase 2)
                hud.RefreshImmediate();
                Assert.AreEqual(0.5f, hud.PrimaryFill, 0.01f);
                StringAssert.Contains("II", hud.DisplayedPhase);

                boss.ResetEncounter();
                hud.RefreshImmediate();
                Assert.IsFalse(hud.IsBarVisible, "Boss HUD must hide when encounter resets on respawn.");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void Scene_HasAllFiveZonesThreeUniqueSecretsValidOrderDoorAndWiredDragonBossGoal()
        {
            var scene = EditorSceneManager.OpenScene("Assets/_Game/Scenes/Levels/Ruins/LV_RuneSummit_05.unity", OpenSceneMode.Single);
            Assert.IsTrue(scene.IsValid(), "LV_RuneSummit_05 scene must open cleanly.");

            Assert.IsNull(GameObject.Find("RuneDoor_09"), "Old Forest clone RuneDoor_09 spam must be removed.");

            var windZones = UnityEngine.Object.FindObjectsByType<WindCycleZone2D>(FindObjectsSortMode.None);
            Assert.GreaterOrEqual(windZones.Length, 2, "Zone 1 must have at least 2 WindCycleZone2D gusts.");

            var skyDragon = UnityEngine.Object.FindFirstObjectByType<DragonSkyForeshadow2D>();
            Assert.IsNotNull(skyDragon, "Early summit sky must feature DragonSkyForeshadow2D.");

            var orderDoor = UnityEngine.Object.FindFirstObjectByType<OrderDoor>();
            Assert.IsNotNull(orderDoor, "Zone 2 must feature an OrderDoor puzzle.");
            var orderSwitches = UnityEngine.Object.FindObjectsByType<OrderSwitch>(FindObjectsSortMode.None);
            Assert.AreEqual(3, orderSwitches.Length, "Zone 2 OrderDoor puzzle must have 3 OrderSwitches.");

            var z2Skeleton = GameObject.Find("Z2_MonolithSkeleton");
            Assert.IsNotNull(z2Skeleton, "Zone 2 must include an unshielded Z2_MonolithSkeleton guardian.");
            Assert.IsNotNull(z2Skeleton.GetComponent<Map1Enemy>()?.player, "Zone 2 Skeleton must be wired to PlayerMovement.");
            Assert.IsNull(UnityEngine.Object.FindFirstObjectByType<ShieldWarden2D>(), "Shielded skeleton enemy must be removed.");

            var lightning = UnityEngine.Object.FindFirstObjectByType<ShelteredLightning2D>();
            Assert.IsNotNull(lightning, "Zone 3 Thunder Chasm must feature ShelteredLightning2D.");
            Assert.GreaterOrEqual(UnityEngine.Object.FindObjectsByType<MovingPlatform2D>(FindObjectsSortMode.None).Length, 2);
            Assert.GreaterOrEqual(UnityEngine.Object.FindObjectsByType<FallingPlatform2D>(FindObjectsSortMode.None).Length, 2);

            var forecourtCp = GameObject.Find("Checkpoint_BossForecourt");
            Assert.IsNotNull(forecourtCp, "Zone 4 must place Checkpoint_BossForecourt right outside the boss arena.");

            var boss = UnityEngine.Object.FindFirstObjectByType<SummitDragonBoss2D>();
            Assert.IsNotNull(boss, "Zone 4 must contain SummitDragonBoss2D.");
            Assert.IsNotNull(boss.player, "Boss must be wired to PlayerMovement.");
            Assert.IsNotNull(boss.respawn, "Boss must be wired to RespawnController.");
            Assert.IsNotNull(boss.arenaCamera, "Boss must be wired to CameraFollow2D.");
            Assert.IsNotNull(boss.leftArenaGate, "Boss must be wired to LeftArenaGate.");
            Assert.IsNotNull(boss.rightArenaGate, "Boss must be wired to RightArenaGate.");
            Assert.IsNotNull(boss.dragonBodySprite, "Boss must have high-res dragonBodySprite assigned.");
            Assert.Greater(boss.respawnablePickups.Length + boss.respawnableShrines.Length, 0, "Boss must reference forecourt pickups for respawn reset.");

            var bossHud = UnityEngine.Object.FindFirstObjectByType<SummitBossHudUI>();
            Assert.IsNotNull(bossHud, "HUD Canvas must include SummitBossHudUI.");

            var goal = UnityEngine.Object.FindFirstObjectByType<LevelGoal>();
            Assert.IsNotNull(goal, "Zone 5 must contain PF_LevelGoal.");
            CollectionAssert.Contains(goal.completionConditions, boss, "LevelGoal must require SummitDragonBoss2D defeat.");

            var run = UnityEngine.Object.FindFirstObjectByType<MidgardRun>();
            Assert.IsNotNull(run, "Scene must contain MidgardRun.");
            Assert.AreEqual(30, run.coinTarget);
            Assert.AreEqual(240f, run.speedTarget, 0.1f);

            var coins = UnityEngine.Object.FindObjectsByType<CoinPickup>(FindObjectsSortMode.None);
            int regularCount = 0;
            int secretMask = 0;
            int secretCount = 0;
            foreach (var c in coins)
            {
                if (c.IsSecret)
                {
                    secretCount++;
                    secretMask |= 1 << c.SecretIndex;
                }
                else
                {
                    regularCount++;
                }
            }
            Assert.AreEqual(3, secretCount, "Stage 5 must have exactly 3 secret medallions.");
            Assert.AreEqual(7, secretMask, "Secret medallions must have unique indices 0, 1, and 2.");
            Assert.GreaterOrEqual(regularCount, 30, "Stage 5 must have at least 30 regular coins.");
        }

        [Test]
        public void Scene_MainRouteAndArenaPlatformsRespectPlayerJumpLimits()
        {
            EditorSceneManager.OpenScene("Assets/_Game/Scenes/Levels/Ruins/LV_RuneSummit_05.unity", OpenSceneMode.Single);

            var boss = UnityEngine.Object.FindFirstObjectByType<SummitDragonBoss2D>();
            Assert.IsNotNull(boss);

            var t1Left = GameObject.Find("ArenaPlatform_T1_Left");
            var t1Right = GameObject.Find("ArenaPlatform_T1_Right");
            var t2Left = GameObject.Find("ArenaPlatform_T2_Left");
            var t2Right = GameObject.Find("ArenaPlatform_T2_Right");
            Assert.IsNotNull(t1Left, "Arena Tier-1 Left platform must exist.");
            Assert.IsNotNull(t1Right, "Arena Tier-1 Right platform must exist.");
            Assert.IsNotNull(t2Left, "Arena Tier-2 Left platform must exist.");
            Assert.IsNotNull(t2Right, "Arena Tier-2 Right platform must exist.");

            float step1Left = t1Left.transform.position.y - boss.floorY;
            float step2Left = t2Left.transform.position.y - t1Left.transform.position.y;
            float step1Right = t1Right.transform.position.y - boss.floorY;
            float step2Right = t2Right.transform.position.y - t1Right.transform.position.y;

            Assert.LessOrEqual(step1Left, 2.7f, "Tier 1 Left vertical step from floor must be <= 2.7u.");
            Assert.LessOrEqual(step2Left, 2.7f, "Tier 2 Left vertical step from Tier 1 must be <= 2.7u.");
            Assert.LessOrEqual(step1Right, 2.7f, "Tier 1 Right vertical step from floor must be <= 2.7u.");
            Assert.LessOrEqual(step2Right, 2.7f, "Tier 2 Right vertical step from Tier 1 must be <= 2.7u.");
            Assert.LessOrEqual(Mathf.Abs(t2Left.transform.position.x - t1Left.transform.position.x), 5.0f);
            Assert.LessOrEqual(Mathf.Abs(t2Right.transform.position.x - t1Right.transform.position.x), 5.0f);

            var chasmFalling = GameObject.Find("Z3_FallingStone_01");
            Assert.IsNotNull(chasmFalling);
            Assert.GreaterOrEqual(chasmFalling.transform.localScale.x, 2.0f, "Chasm falling platforms must be scaled wide (>= 2.0m), not 1x1 cubes.");

            var chasmMoving = GameObject.Find("Z3_MovingSpan_01");
            Assert.IsNotNull(chasmMoving);
            Assert.GreaterOrEqual(chasmMoving.transform.localScale.x, 2.2f, "Chasm moving platforms must be scaled wide (>= 2.2m), not 1x1 cubes.");
        }

        [Test]
        public void Boss_VulnerablePerchLocksPositionWhenPlayerMoves()
        {
            var root = new GameObject("PerchLockTest");
            try
            {
                var heroGo = new GameObject("Hero", typeof(Rigidbody2D), typeof(CapsuleCollider2D), typeof(NordicPlatformer.Input.PlayerInputReader), typeof(NordicPlatformer.Player.PlayerMovement));
                heroGo.transform.SetParent(root.transform);
                heroGo.transform.position = new Vector3(148f, 1.9f, 0f);
                var heroMove = heroGo.GetComponent<NordicPlatformer.Player.PlayerMovement>();

                var bossGo = new GameObject("DragonBoss", typeof(SummitDragonBoss2D));
                bossGo.transform.SetParent(root.transform);
                var boss = bossGo.GetComponent<SummitDragonBoss2D>();
                boss.player = heroMove;
                boss.ResetEncounter();
                boss.ActivateEncounter();
                boss.ForceEnterVulnerableForTest(0);

                float initialPerchX = boss.transform.position.x;
                heroGo.transform.position = new Vector3(160f, 1.9f, 0f);

                MethodInfo stepMethod = typeof(SummitDragonBoss2D).GetMethod("StepBossState", BindingFlags.Instance | BindingFlags.NonPublic);
                Assert.IsNotNull(stepMethod);
                stepMethod.Invoke(boss, new object[] { 0.25f });

                Assert.AreEqual(initialPerchX, boss.transform.position.x, 0.05f,
                    "Boss must hold its locked ground perch instead of sliding horizontally with player movement.");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void Scene_HasZeroMissingScriptsAndValidActiveRenderers()
        {
            var scene = EditorSceneManager.OpenScene("Assets/_Game/Scenes/Levels/Ruins/LV_RuneSummit_05.unity", OpenSceneMode.Single);
            int missingScripts = 0;
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                {
                    missingScripts += GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject);
                }
            }
            Assert.AreEqual(0, missingScripts, "LV_RuneSummit_05 must have zero missing script references.");
        }

        [Test]
        public void Scene_WindSheltersAndLightningRoofsProtectPlayerAccurately()
        {
            EditorSceneManager.OpenScene("Assets/_Game/Scenes/Levels/Ruins/LV_RuneSummit_05.unity", OpenSceneMode.Single);
            Physics2D.SyncTransforms();

            // Advance WindZone_WestPass into gust window (t = 5.0s in 7s cycle -> full gust)
            var westWindGo = GameObject.Find("Z1_WindGust_WestPass");
            Assert.IsNotNull(westWindGo);
            var westWind = westWindGo.GetComponent<WindCycleZone2D>();
            FieldInfo elapsedField = typeof(WindCycleZone2D).GetField("elapsed", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(elapsedField);
            elapsedField.SetValue(westWind, 5.0f);

            float openGust = westWind.SampleHorizontal(new Vector2(3.0f, 2.0f));
            float shelteredGust = westWind.SampleHorizontal(new Vector2(4.9f, 2.0f));
            Assert.Less(openGust, -0.5f, "Open West Pass must push player backward during gust.");
            Assert.AreEqual(0f, shelteredGust, 0.001f, "Windbreak shelter pocket must block wind force completely.");

            // Check Zone 3 ShelteredLightning2D raycast against all 3 stone roofs vs open chasm
            var lightning = UnityEngine.Object.FindFirstObjectByType<ShelteredLightning2D>();
            Assert.IsNotNull(lightning);
            Assert.IsTrue(lightning.IsSheltered(new Vector2(88.2f, 3.3f)), "Shelter Arch #1 must block sky lightning.");
            Assert.IsTrue(lightning.IsSheltered(new Vector2(101.2f, 3.9f)), "Shelter Arch #2 must block sky lightning.");
            Assert.IsTrue(lightning.IsSheltered(new Vector2(118.2f, 2.9f)), "Shelter Arch #3 must block sky lightning.");
            Assert.IsFalse(lightning.IsSheltered(new Vector2(83.3f, 3.1f)), "Open falling stone #1 must be exposed to lightning.");
            Assert.IsFalse(lightning.IsSheltered(new Vector2(101.2f, 7.1f)), "Top of Roof #2 (Secret #3) must be exposed to lightning.");
        }

        [Test]
        public void Scene_OrderDoorRejectsWrongOrderAndOpensOn123Sequence()
        {
            EditorSceneManager.OpenScene("Assets/_Game/Scenes/Levels/Ruins/LV_RuneSummit_05.unity", OpenSceneMode.Single);

            var door = UnityEngine.Object.FindFirstObjectByType<OrderDoor>();
            Assert.IsNotNull(door);
            var sw1 = GameObject.Find("Z2_OrderSwitch_1").GetComponent<OrderSwitch>();
            var sw2 = GameObject.Find("Z2_OrderSwitch_2").GetComponent<OrderSwitch>();
            var sw3 = GameObject.Find("Z2_OrderSwitch_3").GetComponent<OrderSwitch>();

            MethodInfo awakeDoor = typeof(OrderDoor).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic);
            awakeDoor?.Invoke(door, null);

            // Wrong sequence: 2 -> 1 -> 3
            door.RegisterActivation(sw2);
            door.RegisterActivation(sw1);
            door.RegisterActivation(sw3);
            Assert.IsFalse(door.IsOpen, "OrderDoor must stay closed when switches are pressed in wrong order (2-1-3).");

            // Reset and enter correct sequence: 1 -> 2 -> 3
            door.ResetPuzzle();
            door.RegisterActivation(sw1);
            door.RegisterActivation(sw2);
            door.RegisterActivation(sw3);
            Assert.IsTrue(door.IsOpen, "OrderDoor must open immediately upon pressing switches in order 1-2-3.");
        }

        [Test]
        public void Scene_PlayerMeleeOverlapHitsDragonBossOnFloorAndBothUpperTiers()
        {
            EditorSceneManager.OpenScene("Assets/_Game/Scenes/Levels/Ruins/LV_RuneSummit_05.unity", OpenSceneMode.Single);

            var boss = UnityEngine.Object.FindFirstObjectByType<SummitDragonBoss2D>();
            Assert.IsNotNull(boss);
            boss.ResetEncounter();
            boss.ActivateEncounter();

            Vector2 meleeSize = new Vector2(1.25f, 0.90f);

            // 1. Floor Perch (perchIndex = 0)
            boss.player.transform.position = new Vector3(150f, 1.9f, 0f);
            boss.ForceEnterVulnerableForTest(0);
            Physics2D.SyncTransforms();
            Vector2 floorHitCenter = new Vector2(150f + 0.8f, 1.98f);
            Assert.IsTrue(OverlapHitsBoss(floorHitCenter, meleeSize, boss),
                "Hero melee hitbox must overlap Dragon weakPointCollider during Floor Perch.");

            // 2. Left Tier-2 Ledge Perch (perchIndex = 1, T2 Left at X=146.0, topY=5.8 -> Hero faces Left -1 at X=144.6)
            boss.player.transform.position = new Vector3(144.6f, 6.7f, 0f);
            boss.ForceEnterVulnerableForTest(1);
            Physics2D.SyncTransforms();
            Vector2 leftTierHitCenter = new Vector2(144.6f - 0.8f, 6.78f);
            Assert.IsTrue(OverlapHitsBoss(leftTierHitCenter, meleeSize, boss),
                "Hero melee hitbox on Left Tier-2 must overlap Dragon weakPointCollider during Left Ledge Perch.");

            // 3. Right Tier-2 Ledge Perch (perchIndex = 2, T2 Right at X=158.0, topY=5.8 -> Hero faces Right +1 at X=159.4)
            boss.player.transform.position = new Vector3(159.4f, 6.7f, 0f);
            boss.ForceEnterVulnerableForTest(2);
            Physics2D.SyncTransforms();
            Vector2 rightTierHitCenter = new Vector2(159.4f + 0.8f, 6.78f);
            Assert.IsTrue(OverlapHitsBoss(rightTierHitCenter, meleeSize, boss),
                "Hero melee hitbox on Right Tier-2 must overlap Dragon weakPointCollider during Right Ledge Perch.");
        }

        [Test]
        public void StandalonePlayerScripts_CompileCleanlyWithoutEditorLeaks()
        {
            string tempOutput = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "NordicSummitPlayerCheck");
            if (System.IO.Directory.Exists(tempOutput))
                System.IO.Directory.Delete(tempOutput, true);

            try
            {
                var input = new ScriptCompilationSettings
                {
                    target = BuildTarget.StandaloneWindows64,
                    group = BuildTargetGroup.Standalone,
                    options = ScriptCompilationOptions.None
                };
                ScriptCompilationResult result = PlayerBuildInterface.CompilePlayerScripts(input, tempOutput);
                Assert.IsNotNull(result.assemblies);
                CollectionAssert.Contains(result.assemblies, "Assembly-CSharp.dll",
                    "Standalone Windows64 player scripts must compile Assembly-CSharp.dll cleanly with zero Editor-only leaks.");
            }
            finally
            {
                if (System.IO.Directory.Exists(tempOutput))
                    System.IO.Directory.Delete(tempOutput, true);
            }
        }

        [Test]
        public void Scene_HasReasonableEnemyCountAndNoLeftoverFlyingEnemies()
        {
            var scene = EditorSceneManager.OpenScene("Assets/_Game/Scenes/Levels/Ruins/LV_RuneSummit_05.unity", OpenSceneMode.Single);
            Assert.IsNull(GameObject.Find("FlyingEnemies"), "Leftover /FlyingEnemies root must be deleted on rebuild.");

            var allowedRoots = new HashSet<string> { "Systems", "Gameplay", "Cameras", "UI", "EventSystem", "Environment" };
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                Assert.IsTrue(allowedRoots.Contains(root.name), $"Unexpected root object left in scene: {root.name}");
            }

            int enemyHealthCount = UnityEngine.Object.FindObjectsByType<EnemyHealth>(FindObjectsSortMode.None).Length;
            int shieldWardenCount = UnityEngine.Object.FindObjectsByType<ShieldWarden2D>(FindObjectsSortMode.None).Length;
            int totalRegularEnemies = enemyHealthCount + shieldWardenCount;
            Assert.GreaterOrEqual(totalRegularEnemies, 2, "Stage 5 should retain a small curated set of regular encounters.");
            Assert.LessOrEqual(totalRegularEnemies, 4, $"Stage 5 has too many regular enemies ({totalRegularEnemies}); keep <= 4.");
        }

        [Test]
        public void Scene_TerrainArtAlignedWithZeroPlaceholderLedgesAndMaskedChasmPanorama()
        {
            EditorSceneManager.OpenScene("Assets/_Game/Scenes/Levels/Ruins/LV_RuneSummit_05.unity", OpenSceneMode.Single);

            var pano = GameObject.Find("CampaignPaintedPanorama");
            Assert.IsNotNull(pano, "CampaignPaintedPanorama must exist.");
            Assert.GreaterOrEqual(pano.transform.localPosition.y, 0.8f, "Panorama horizon must align up with walkable ground topY.");
            Assert.LessOrEqual(pano.transform.localScale.y, 1.9f, "Panorama vertical scale must not balloon a giant second ground strip below terraces.");

            var panoMat = pano.GetComponent<MeshRenderer>()?.sharedMaterial;
            Assert.IsNotNull(panoMat);
            Vector4 chasmGap = panoMat.GetVector("_RouteGap2");
            Assert.Greater(chasmGap.w, 0.5f, "Thunder Chasm panorama floor must be masked via _RouteGap2.");
            Assert.LessOrEqual(chasmGap.x, 81f);
            Assert.GreaterOrEqual(chasmGap.y, 123f);

            int paintedSurfaceCount = 0;
            foreach (var sr in UnityEngine.Object.FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None))
            {
                Assert.AreNotEqual("LedgeBody", sr.gameObject.name, $"Flat placeholder LedgeBody found on {sr.transform.parent?.name}");
                Assert.AreNotEqual("SnowRuneRim", sr.gameObject.name, $"Flat placeholder SnowRuneRim found on {sr.transform.parent?.name}");

                if (sr.gameObject.name.StartsWith("PaintedSurface_", StringComparison.Ordinal))
                {
                    paintedSurfaceCount++;
                    Assert.AreEqual(0f, sr.transform.localPosition.y, 0.02f, "PaintedSurface must sit at pivot localY=0 so grass/stone align with collider.");
                    Assert.AreEqual(1f, sr.transform.localScale.y, 0.02f, "PaintedSurface must keep native vertical scale=1.");
                    Assert.IsNotNull(sr.sprite);
                }
                else if (sr.gameObject.name == "StoneBody")
                {
                    float skirtTop = sr.transform.localPosition.y + Mathf.Abs(sr.transform.localScale.y) * 0.5f;
                    Assert.LessOrEqual(skirtTop, -1.75f, "StoneBody deep cliff skirt must tuck strictly behind opaque GroundStrip rocks.");
                }
            }
            Assert.Greater(paintedSurfaceCount, 0, "Ground terraces must render GroundStrip PaintedSurface tiles.");

            var crag = GameObject.Find("Z1_CragStep_A");
            Assert.IsNotNull(crag);
            var cragSr = crag.GetComponentInChildren<SpriteRenderer>();
            Assert.IsNotNull(cragSr);
            Assert.IsNotNull(cragSr.sprite);
            StringAssert.Contains("SnowPlatform", cragSr.sprite.name);
        }

        [Test]
        public void Scene_ForecourtShieldAndPotionMatchEarlierStages()
        {
            EditorSceneManager.OpenScene("Assets/_Game/Scenes/Levels/Ruins/LV_RuneSummit_05.unity", OpenSceneMode.Single);

            var shieldShrine = GameObject.Find("ForecourtShieldShrine");
            Assert.IsNotNull(shieldShrine);
            var shieldInteract = shieldShrine.GetComponent<MidgardInteractable>();
            Assert.IsNotNull(shieldInteract, "Forecourt Shield must use MidgardInteractable matching Stage 1.");
            Assert.AreEqual(MidgardObject.Shield, shieldInteract.kind);
            var flipbook = shieldShrine.GetComponent<Map1Flipbook>();
            Assert.IsNotNull(flipbook, "Forecourt Shield must use Map1Flipbook animated RuneShield matching Stage 1.");
            Assert.IsNotNull(flipbook.frames);
            Assert.AreEqual(8, flipbook.frames.Length, "Forecourt Shield must animate across all 8 RuneShield frames from ReferencePickups.");
            StringAssert.StartsWith("RuneShield_", flipbook.frames[0].name);
            var shieldSr = shieldShrine.GetComponent<SpriteRenderer>();
            Assert.IsNotNull(shieldSr);
            StringAssert.StartsWith("RuneShield_", shieldSr.sprite.name);

            Assert.IsNull(GameObject.Find("ForecourtHealShrine"), "Forecourt potion pickup must be removed.");

            Assert.IsNull(GameObject.Find("Z2_MonolithShieldWarden"), "Shielded skeleton enemy must be removed.");
            var z2SkelGo = GameObject.Find("Z2_MonolithSkeleton");
            Assert.IsNotNull(z2SkelGo, "Zone 2 must spawn standard PF_Skeleton Z2_MonolithSkeleton.");
            Assert.IsNull(z2SkelGo.transform.Find("RuneShield"), "Zone 2 Skeleton must not carry any shield.");
            var z2Enemy = z2SkelGo.GetComponent<Map1Enemy>();
            Assert.IsNotNull(z2Enemy);
            Assert.IsNotNull(z2Enemy.player, "Z2_MonolithSkeleton Map1Enemy.player must be wired.");
        }

        [Test]
        public void Scene_SkeletonIsWiredToPlayerAndPatrolsActively()
        {
            EditorSceneManager.OpenScene("Assets/_Game/Scenes/Levels/Ruins/LV_RuneSummit_05.unity", OpenSceneMode.Single);

            var skelGo = GameObject.Find("Z1_Skeleton_Pass");
            Assert.IsNotNull(skelGo, "Zone 1 Skeleton must exist.");
            var enemy = skelGo.GetComponent<Map1Enemy>();
            Assert.IsNotNull(enemy, "Z1_Skeleton_Pass must have Map1Enemy.");
            var expectedPlayer = UnityEngine.Object.FindFirstObjectByType<NordicPlatformer.Player.PlayerMovement>();
            Assert.IsNotNull(expectedPlayer);
            Assert.AreSame(expectedPlayer, enemy.player, "Z1_Skeleton_Pass Map1Enemy.player must be wired so it never freezes.");

            var windbreakCol = GameObject.Find("Z1_Windbreak_01/WindbreakWall")?.GetComponent<BoxCollider2D>();
            Assert.IsNotNull(windbreakCol);
            float patrolLeft = skelGo.transform.position.x - enemy.patrolDistance;
            float patrolRight = skelGo.transform.position.x + enemy.patrolDistance;
            Assert.Greater(patrolLeft, windbreakCol.bounds.max.x + 0.15f, "Skeleton patrol left bound must not clip into Z1_Windbreak_01.");
            Assert.Less(patrolRight, 11.2f, "Skeleton patrol right bound must stay safely inside Z1_StartTerrace.");

            // Verify Map1Enemy FixedUpdate actively sets non-zero horizontal patrol velocity when wired
            MethodInfo awakeEnemy = typeof(Map1Enemy).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic);
            MethodInfo stepEnemy = typeof(Map1Enemy).GetMethod("FixedUpdate", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(awakeEnemy);
            Assert.IsNotNull(stepEnemy);
            awakeEnemy.Invoke(enemy, null);
            stepEnemy.Invoke(enemy, null);
            var rb = skelGo.GetComponent<Rigidbody2D>();
            Assert.Greater(Mathf.Abs(rb.linearVelocity.x), 0.1f, "Skeleton must actively patrol when FixedUpdate runs.");
        }

        [Test]
        public void Scene_OrderDoorCannotBeBypassedOrJumpedOverBeforeSolving()
        {
            EditorSceneManager.OpenScene("Assets/_Game/Scenes/Levels/Ruins/LV_RuneSummit_05.unity", OpenSceneMode.Single);
            Physics2D.SyncTransforms();

            var door = UnityEngine.Object.FindFirstObjectByType<OrderDoor>();
            Assert.IsNotNull(door);
            Assert.IsNotNull(door.Blocker);

            MethodInfo awakeDoor = typeof(OrderDoor).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic);
            awakeDoor?.Invoke(door, null);
            Assert.IsTrue(door.Blocker.enabled, "OrderDoor blocker must be enabled when puzzle starts unsolved.");

            var gateWall = GameObject.Find("Z2_OrderGatehouseWall");
            Assert.IsNotNull(gateWall, "OrderDoor must be topped by a solid Z2_OrderGatehouseWall archway so player cannot jump over.");
            Assert.AreEqual(9, gateWall.layer, "Gatehouse wall must be on Ground layer (9).");
            var wallCol = gateWall.GetComponent<BoxCollider2D>();
            Assert.IsNotNull(wallCol);

            // Closed state must seal continuously from court floor (1.8f) up beyond max camera top (13.5f)
            Assert.LessOrEqual(door.Blocker.bounds.min.y, 1.85f, "Closed OrderDoor blocker must meet Z2_MonolithEastCourt floor.");
            Assert.LessOrEqual(wallCol.bounds.min.y, door.Blocker.bounds.max.y + 0.02f, "Zero vertical gap allowed between closed OrderDoor and overhead gatehouse lintel.");
            Assert.GreaterOrEqual(wallCol.bounds.max.y, 13.5f, "Overhead gatehouse wall must block any jump bypass (>= 13.5m high).");
            Assert.GreaterOrEqual(wallCol.bounds.size.x, 3.2f, "Overhead gatehouse must be wide enough to prevent corner-clipping over the door.");

            // Solved state must leave enough vertical clearance (>= 2.2m) for Hero (height 1.6m) to walk cleanly under
            door.SetOpen(true, immediate: true);
            Physics2D.SyncTransforms();
            Assert.IsFalse(door.Blocker.enabled);
            float clearance = wallCol.bounds.min.y - 1.80f;
            Assert.GreaterOrEqual(clearance, 2.2f, "Solved doorway beneath gatehouse lintel must leave >= 2.2m walk clearance.");
        }

        [Test]
        public void Scene_ColossalDragonBossUsesAnimatedSpritesAndConsistentPillars()
        {
            EditorSceneManager.OpenScene("Assets/_Game/Scenes/Levels/Ruins/LV_RuneSummit_05.unity", OpenSceneMode.Single);

            var boss = UnityEngine.Object.FindFirstObjectByType<SummitDragonBoss2D>();
            Assert.IsNotNull(boss);
            Assert.GreaterOrEqual(boss.baseDragonScale, 3.8f, "Dragon Boss must be colossal (scale >= 3.8 on WorldMap sprites).");
            Assert.AreEqual(8, boss.flightRightFrames.Length, "Boss must wire all 8 right-facing flight frames.");
            Assert.AreEqual(8, boss.flightLeftFrames.Length, "Boss must wire all 8 left-facing flight frames.");
            Assert.AreEqual(8, boss.breathFrames.Length, "Boss must wire all 8 animated dragon breath frames.");
            Assert.AreEqual(8, boss.fireballFrames.Length, "Boss must wire all 8 fireball flight + explosion frames.");

            foreach (var sr in UnityEngine.Object.FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None))
            {
                if (sr.sprite == null) continue;
                if (sr.sprite.name.Contains("SPR_RunePillar"))
                {
                    Vector3 s = sr.transform.lossyScale;
                    float ratio = Mathf.Max(Mathf.Abs(s.x) / Mathf.Max(0.01f, Mathf.Abs(s.y)), Mathf.Abs(s.y) / Mathf.Max(0.01f, Mathf.Abs(s.x)));
                    Assert.LessOrEqual(ratio, 1.8f, $"SPR_RunePillar on {sr.gameObject.name} is heavily squashed/stretched (ratio {ratio:F2}).");
                }
            }

            var watchtowerWall = GameObject.Find("Z1_WatchtowerWall_Left");
            Assert.IsNotNull(watchtowerWall);
            var wallCol = watchtowerWall.GetComponent<BoxCollider2D>();
            Assert.IsNotNull(wallCol);
            Assert.LessOrEqual(wallCol.bounds.min.y, 2.41f, "Watchtower column must sit solidly on Z1_CragStep_A without floating.");
        }

        [Test]
        public void Boss_SweepAndFlightNeverDuplicateDragonOrUseExplosionMidFlight()
        {
            var root = new GameObject("BossAnimTestRoot");
            try
            {
                Sprite[] right = CreateDummySprites("FireDragon_Flight_", 0, 8);
                Sprite[] left = CreateDummySprites("FireDragon_Flight_", 8, 8);
                Sprite[] breath = CreateDummySprites("FireDragon_Breath_", 0, 8);
                Sprite[] fireball = CreateDummySprites("Flame_", 0, 8);

                var bossGo = new GameObject("DragonBossAnimTest", typeof(SummitDragonBoss2D));
                bossGo.transform.SetParent(root.transform);
                var bodyGo = new GameObject("Body", typeof(SpriteRenderer));
                bodyGo.transform.SetParent(bossGo.transform);
                var breathGo = new GameObject("Breath", typeof(SpriteRenderer));
                breathGo.transform.SetParent(bossGo.transform);

                var boss = bossGo.GetComponent<SummitDragonBoss2D>();
                boss.bodyRenderer = bodyGo.GetComponent<SpriteRenderer>();
                boss.breathRenderer = breathGo.GetComponent<SpriteRenderer>();
                boss.dragonBodySprite = left[0];
                boss.flightRightFrames = right;
                boss.flightLeftFrames = left;
                boss.breathFrames = breath;
                boss.fireballFrames = fireball;
                boss.ResetEncounter();
                boss.ActivateEncounter();

                // Enter SweepActive and update breath visual
                MethodInfo enterMethod = typeof(SummitDragonBoss2D).GetMethod("EnterState", BindingFlags.Instance | BindingFlags.NonPublic);
                MethodInfo stepMethod = typeof(SummitDragonBoss2D).GetMethod("StepBossState", BindingFlags.Instance | BindingFlags.NonPublic);
                MethodInfo poseMethod = typeof(SummitDragonBoss2D).GetMethod("ApplyDragonVisualPose", BindingFlags.Instance | BindingFlags.NonPublic);
                var poolObj = GameObject.Find("DragonHazardPool");
                Assert.IsNotNull(poolObj);
                Assert.AreNotSame(boss.transform, poolObj.transform.parent, "DragonHazardPool must live in arena space rather than moving under boss transform.");

                var windupState = Enum.Parse(typeof(SummitDragonBoss2D).GetNestedType("BossState", BindingFlags.NonPublic), "SweepWindup");
                enterMethod.Invoke(boss, new[] { windupState });
                stepMethod.Invoke(boss, new object[] { 0.1f });

                var sweepState = Enum.Parse(typeof(SummitDragonBoss2D).GetNestedType("BossState", BindingFlags.NonPublic), "SweepActive");
                enterMethod.Invoke(boss, new[] { sweepState });
                FieldInfo stripField = typeof(SummitDragonBoss2D).GetField("sweepWarningStrip", BindingFlags.Instance | BindingFlags.NonPublic);
                var stripSr = (SpriteRenderer)stripField.GetValue(boss);
                Assert.IsFalse(stripSr.enabled, "sweepWarningStrip must disable immediately upon leaving SweepWindup.");

                stepMethod.Invoke(boss, new object[] { 0.05f });
                poseMethod.Invoke(boss, new object[] { 0.2f, false });

                StringAssert.StartsWith("FireDragon_Breath_", boss.bodyRenderer.sprite.name, "During breath sweep, bodyRenderer itself must swap to animated FireDragon_Breath frame.");
                Assert.AreNotEqual("FireDragon_Breath_00", boss.bodyRenderer.sprite.name, "During active sweep, bodyRenderer must hold active flame cone frames 02..05.");
                Assert.AreNotEqual("FireDragon_Breath_01", boss.bodyRenderer.sprite.name, "During active sweep, bodyRenderer must hold active flame cone frames 02..05.");
                if (boss.breathRenderer.enabled && boss.breathRenderer.sprite != null)
                {
                    Assert.IsFalse(boss.breathRenderer.sprite.name.StartsWith("FireDragon_", StringComparison.Ordinal),
                        "breathRenderer must NEVER draw a duplicate dragon sprite in front of bodyRenderer.");
                }
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        private static Sprite[] CreateDummySprites(string prefix, int startIndex, int count)
        {
            var tex = new Texture2D(8, 8);
            var arr = new Sprite[count];
            for (int i = 0; i < count; i++)
            {
                arr[i] = Sprite.Create(tex, new Rect(0, 0, 8, 8), new Vector2(0.5f, 0.5f), 100f);
                arr[i].name = $"{prefix}{startIndex + i:00}";
            }
            return arr;
        }

        private static bool OverlapHitsBoss(Vector2 center, Vector2 size, SummitDragonBoss2D boss)
        {
            foreach (Collider2D hit in Physics2D.OverlapBoxAll(center, size, 0f))
            {
                if (hit.GetComponentInParent<SummitDragonBoss2D>() == boss)
                    return true;
            }
            return false;
        }
    }

    public static class RuneSummit05TestRunner
    {
        public static void RunAllBatch()
        {
            int passed = 0;
            int failed = 0;
            var suite = new RuneSummit05Tests();
            foreach (MethodInfo method in typeof(RuneSummit05Tests).GetMethods(BindingFlags.Instance | BindingFlags.Public))
            {
                if (method.GetCustomAttribute<TestAttribute>() == null) continue;
                try
                {
                    method.Invoke(suite, null);
                    passed++;
                    Debug.Log($"[RuneSummit05Tests] PASS: {method.Name}");
                }
                catch (TargetInvocationException ex)
                {
                    failed++;
                    Exception inner = ex.InnerException ?? ex;
                    Debug.LogError($"[RuneSummit05Tests] FAIL: {method.Name} -> {inner.GetType().Name}: {inner.Message}");
                }
                catch (Exception ex)
                {
                    failed++;
                    Debug.LogError($"[RuneSummit05Tests] FAIL: {method.Name} -> {ex}");
                }
            }

            Debug.Log($"[RuneSummit05Tests] SUMMARY: Passed={passed}, Failed={failed}");
            EditorApplication.Exit(failed > 0 ? 1 : 0);
        }
    }
}
