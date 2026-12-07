using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.SceneManagement;
using StickmanBeatEmUp.Auth;
using StickmanBeatEmUp.Characters;
using StickmanBeatEmUp.Core;
using StickmanBeatEmUp.CorePure.Entities.DTOs;
using StickmanBeatEmUp.CorePure.Exceptions;
using StickmanBeatEmUp.CorePure.Rules.Persistence;
using StickmanBeatEmUp.Economy;
using StickmanBeatEmUp.Enemies;
using StickmanBeatEmUp.Environment;
using StickmanBeatEmUp.GameModes;
using StickmanBeatEmUp.Items;
using StickmanBeatEmUp.Level;
using StickmanBeatEmUp.UI;

namespace StickmanBeatEmUp.Persistence
{
    /// <summary>
    /// Quản lý lưu và khôi phục đầy đủ trạng thái giữa trận (GameStateDTO) xuyên phiên thoát app -> mở lại.
    /// KHÔNG sửa BaseCharacter.cs / EndlessModeManager.cs / LevelManager.cs để tránh xung đột merge với TV1.
    /// Khôi phục trực tiếp HP (không gọi TakeDamage -> không trigger hurt/HitRageAmount), trạng thái biến hình,
    /// đúng Wave (Campaign & Endless) và danh sách quái/boss đang hoạt động.
    /// </summary>
    public class MidMatchSaveManager : MonoBehaviour
    {
        private const string BATTLE_SCENE_NAME = "Stickman_DemoScene";
        private const BindingFlags NON_PUBLIC_INSTANCE = BindingFlags.Instance | BindingFlags.NonPublic;
        private const BindingFlags ANY_INSTANCE = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;

        private static MidMatchSaveManager instance;
        private static bool isApplicationQuitting;

        private MidMatchSaveService saveService;
        private GameStateDTO pendingRestoreState;
        private float matchStartUnscaledTime;
        private Coroutine endlessContinuationRoutine;

        public static bool HasInstance => !isApplicationQuitting && instance != null;

        public static MidMatchSaveManager Instance
        {
            get
            {
                if (isApplicationQuitting) return null;
                if (instance == null)
                {
                    instance = FindAnyObjectByType<MidMatchSaveManager>();
                    if (instance == null)
                    {
                        GameObject go = new GameObject(nameof(MidMatchSaveManager));
                        instance = go.AddComponent<MidMatchSaveManager>();
                    }
                }
                return instance;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            instance = null;
            isApplicationQuitting = false;
        }

        private void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }

            instance = this;
            DontDestroyOnLoad(gameObject);
            EnsureService();
            SceneManager.sceneLoaded -= HandleSceneLoaded;
            SceneManager.sceneLoaded += HandleSceneLoaded;
            matchStartUnscaledTime = Time.unscaledTime;
        }

        private void OnApplicationQuit()
        {
            isApplicationQuitting = true;
        }

        private void OnDestroy()
        {
            SceneManager.sceneLoaded -= HandleSceneLoaded;
            if (endlessContinuationRoutine != null)
            {
                StopCoroutine(endlessContinuationRoutine);
                endlessContinuationRoutine = null;
            }
            if (instance == this)
            {
                instance = null;
            }
        }

        private void EnsureService()
        {
            if (saveService == null)
            {
                saveService = new MidMatchSaveService(new FileJsonSaveStorage(), new SystemGameClock());
            }
        }

        public string GetActiveSlotKey()
        {
            string user = AccountManager.HasInstance && AccountManager.Instance.HasActiveSession
                ? AccountManager.Instance.ActiveAccount.username
                : "guest";
            return "midmatch_" + user;
        }

        public bool HasSavedMatch()
        {
            EnsureService();
            return saveService.HasSave(GetActiveSlotKey());
        }

        public bool SaveCurrentMatch(out string feedbackMessage)
        {
            EnsureService();
            LevelManager levelMgr = LevelManager.Instance;
            BaseCharacter player = levelMgr != null && levelMgr.ActivePlayer != null
                ? levelMgr.ActivePlayer
                : FindAnyObjectByType<BaseCharacter>();

            if (player == null || player.IsDead)
            {
                feedbackMessage = "Không thể lưu khi nhân vật chưa sẵn sàng hoặc đã ngã xuống!";
                return false;
            }

            try
            {
                GameStateDTO dto = CaptureCurrentGameState(levelMgr, player);
                saveService.SaveState(dto, GetActiveSlotKey());
                feedbackMessage = $"Đã lưu trận đấu! (Wave {dto.currentWaveIndex}, HP {dto.playerHp:0}/{dto.playerMaxHp:0}, Xu {dto.coins})";
                return true;
            }
            catch (StickmanGameException ex)
            {
                Debug.Log($"[MidMatchSaveManager][{ex.ErrorCode}] Save failed: {ex.Message}");
                feedbackMessage = $"Lỗi lưu trận [{ex.ErrorCode}]: {ex.Message}";
                return false;
            }
        }

        public bool TryLoadSavedMatch(out string feedbackMessage)
        {
            EnsureService();
            string key = GetActiveSlotKey();
            if (!saveService.HasSave(key))
            {
                feedbackMessage = "Chưa có bản lưu trận đấu nào!";
                return false;
            }

            try
            {
                GameStateDTO loaded = saveService.LoadState(key);
                ApplyPreSceneSelectionPrefs(loaded);
                pendingRestoreState = loaded;
                Time.timeScale = 1f;
                SceneManager.LoadScene(BATTLE_SCENE_NAME);
                feedbackMessage = "Đang khôi phục trận đấu đã lưu...";
                return true;
            }
            catch (SaveCorruptedException ex)
            {
                Debug.Log($"[MidMatchSaveManager][{ex.ErrorCode}] Key='{ex.StorageKey}': {ex.Message}");
                feedbackMessage = "Tệp lưu trận bị hỏng hoặc sai định dạng!";
                return false;
            }
        }

        public GameStateDTO LoadStateOrThrow()
        {
            EnsureService();
            return saveService.LoadState(GetActiveSlotKey());
        }

        public void DeleteSavedMatch()
        {
            EnsureService();
            saveService.DeleteSave(GetActiveSlotKey());
        }

        private GameStateDTO CaptureCurrentGameState(LevelManager levelMgr, BaseCharacter player)
        {
            StageDataSO stageData = levelMgr != null ? levelMgr.CurrentStageData : null;
            EndlessModeManager endlessMgr = FindAnyObjectByType<EndlessModeManager>();
            PlayerItemController itemCtrl = player.GetComponent<PlayerItemController>();
            InventoryManager inv = InventoryManager.Instance;
            CurrencyManager cm = CurrencyManager.Instance;

            int worldIndex = stageData != null ? ((int)stageData.worldType + 1) : (PlayerPrefs.GetInt("SelectedWorld", 0) + 1);
            int stageIndex = stageData != null ? Mathf.Max(1, stageData.stageNumber) : 1;

            int waveIndex = 1;
            if (endlessMgr != null && endlessMgr.IsRunning)
            {
                waveIndex = Mathf.Max(1, endlessMgr.CurrentWave);
            }
            else if (levelMgr != null)
            {
                int campaignWaveZeroBased = ReadIntField(levelMgr, "currentWaveIndex", 0);
                waveIndex = Mathf.Max(1, campaignWaveZeroBased + 1);
            }

            List<ItemCountEntryDTO> extraItems = new List<ItemCountEntryDTO>();
            if (inv != null)
            {
                extraItems.Add(new ItemCountEntryDTO
                {
                    itemTypeId = (int)ConsumableItemType.RageElixir,
                    count = inv.GetOwnedCount(ConsumableItemType.RageElixir)
                });
            }

            List<EnemySnapshotDTO> enemySnapshots = new List<EnemySnapshotDTO>();
            EnemyBase[] enemies = FindObjectsByType<EnemyBase>();
            for (int i = 0; i < enemies.Length; i++)
            {
                EnemyBase e = enemies[i];
                if (e == null || e.IsDead || !e.gameObject.activeInHierarchy) continue;
                enemySnapshots.Add(new EnemySnapshotDTO
                {
                    enemyId = e.Data != null ? e.Data.enemyName : CleanObjectName(e.gameObject.name),
                    hp = e.CurrentHealth,
                    maxHp = e.MaxHealth,
                    posX = e.transform.position.x,
                    posY = e.transform.position.y,
                    phase = 1,
                    isEnraged = e.IsEndlessEnraged
                });
            }

            BossBase[] bosses = FindObjectsByType<BossBase>();
            for (int i = 0; i < bosses.Length; i++)
            {
                BossBase b = bosses[i];
                if (b == null || b.IsDead || !b.gameObject.activeInHierarchy) continue;
                enemySnapshots.Add(new EnemySnapshotDTO
                {
                    enemyId = !string.IsNullOrWhiteSpace(b.BossName) ? b.BossName : CleanObjectName(b.gameObject.name),
                    hp = b.CurrentHealth,
                    maxHp = b.MaxHealth,
                    posX = b.transform.position.x,
                    posY = b.transform.position.y,
                    phase = b.CurrentHealth <= b.MaxHealth * 0.5f ? 2 : 1,
                    isEnraged = b.IsEndlessEnraged
                });
            }

            BaseEnemy[] legacyEnemies = FindObjectsByType<BaseEnemy>();
            for (int i = 0; i < legacyEnemies.Length; i++)
            {
                BaseEnemy le = legacyEnemies[i];
                if (le == null || le.IsDead || !le.gameObject.activeInHierarchy) continue;
                int legacyPhase = 1;
                BossController legacyBoss = le as BossController;
                if (legacyBoss != null && legacyBoss.CurrentPhase == BossPhase.Phase2_Airborne)
                {
                    legacyPhase = 2;
                }
                enemySnapshots.Add(new EnemySnapshotDTO
                {
                    enemyId = CleanObjectName(le.gameObject.name),
                    hp = le.CurrentHealth,
                    maxHp = le.MaxHealth,
                    posX = le.transform.position.x,
                    posY = le.transform.position.y,
                    phase = legacyPhase,
                    isEnraged = false
                });
            }

            int coins = cm != null ? cm.CurrentCoins : 0;
            int score = (worldIndex * 1000) + (stageIndex * 250) + (waveIndex * 150) + (coins * 5);

            return new GameStateDTO
            {
                schemaVersion = 1,
                accountUsername = AccountManager.HasInstance && AccountManager.Instance.HasActiveSession
                    ? AccountManager.Instance.ActiveAccount.username
                    : "Guest",
                gameMode = (int)(levelMgr != null ? levelMgr.CurrentGameMode : StageManager.CurrentGameMode),
                worldIndex = Mathf.Max(1, worldIndex),
                stageIndex = Mathf.Max(1, stageIndex),
                currentWaveIndex = Mathf.Max(1, waveIndex),
                playerCharacterIndex = Mathf.Clamp(PlayerPrefs.GetInt("SelectedCharacter", 0), 0, 2),
                playerHp = Mathf.Clamp(player.CurrentHealth, 0f, player.MaxHealth),
                playerMaxHp = Mathf.Max(1f, player.MaxHealth),
                playerPosX = player.transform.position.x,
                playerPosY = player.transform.position.y,
                playerRage = player.RageManager != null ? player.RageManager.CurrentRageFloat : 0f,
                isTransformed = player.IsTransformed,
                virtualShieldHp = Mathf.Max(0f, player.VirtualShieldHP),
                activeEnemies = enemySnapshots,
                coins = coins,
                senzuCount = inv != null ? inv.GetOwnedCount(ConsumableItemType.SenzuBean) : 0,
                spinalFluidCount = inv != null ? inv.GetOwnedCount(ConsumableItemType.SpinalFluid) : 0,
                ultraWaterCount = inv != null ? inv.GetOwnedCount(ConsumableItemType.UltraDivineWater) : 0,
                extraItemCounts = extraItems,
                equippedSlotQ = inv != null ? (int)inv.GetEquippedItem(InventoryManager.SLOT_Q) : (int)ConsumableItemType.SenzuBean,
                equippedSlotE = inv != null ? (int)inv.GetEquippedItem(InventoryManager.SLOT_E) : (int)ConsumableItemType.SpinalFluid,
                activeBuffs = itemCtrl != null ? itemCtrl.ExportActiveBuffSnapshots() : new List<BuffSnapshotDTO>(),
                score = Mathf.Max(0, score),
                elapsedSeconds = Mathf.Max(0f, Time.unscaledTime - matchStartUnscaledTime),
                savedAtUtc = DateTime.UtcNow.ToString("o")
            };
        }

        private static void ApplyPreSceneSelectionPrefs(GameStateDTO dto)
        {
            GameMode mode = Enum.IsDefined(typeof(GameMode), dto.gameMode) ? (GameMode)dto.gameMode : GameMode.Campaign;
            StageManager.SetSelectedGameMode(mode);

            int worldZeroBased = Mathf.Clamp(dto.worldIndex - 1, 0, 2);
            int stageZeroBased = Mathf.Clamp(dto.stageIndex - 1, 0, 3);
            int globalStageIndex = (worldZeroBased * 4) + stageZeroBased;

            PlayerPrefs.SetInt("SelectedCharacter", Mathf.Clamp(dto.playerCharacterIndex, 0, 2));
            PlayerPrefs.SetInt("SelectedWorld", worldZeroBased);
            PlayerPrefs.SetInt("SelectedStageIndex", globalStageIndex);
            PlayerPrefs.Save();
        }

        private void HandleSceneLoaded(Scene scene, LoadSceneMode _)
        {
            matchStartUnscaledTime = Time.unscaledTime;
            if (endlessContinuationRoutine != null)
            {
                StopCoroutine(endlessContinuationRoutine);
                endlessContinuationRoutine = null;
            }
            if (pendingRestoreState == null) return;
            if (!string.Equals(scene.name, BATTLE_SCENE_NAME, StringComparison.OrdinalIgnoreCase)) return;

            GameStateDTO toRestore = pendingRestoreState;
            pendingRestoreState = null;
            StartCoroutine(ApplyRestoredStateNextFrame(toRestore));
        }

        private IEnumerator ApplyRestoredStateNextFrame(GameStateDTO dto)
        {
            yield return null;
            yield return null;

            CurrencyManager cm = CurrencyManager.Instance;
            if (cm != null)
            {
                int diff = dto.coins - cm.CurrentCoins;
                if (diff > 0) cm.AddCoins(diff);
                else if (diff < 0) cm.TrySpendCoins(-diff);
            }

            InventoryManager inv = InventoryManager.Instance;
            if (inv != null)
            {
                inv.ApplySnapshot(dto);
            }

            LevelManager levelMgr = LevelManager.Instance;
            BaseCharacter player = levelMgr != null && levelMgr.ActivePlayer != null
                ? levelMgr.ActivePlayer
                : FindAnyObjectByType<BaseCharacter>();

            if (player == null) yield break;

            // 1. Khôi phục vị trí & trạng thái biến hình trước khi gán HP/Rage chính xác
            player.transform.position = new Vector3(dto.playerPosX, dto.playerPosY, 0f);
            RestorePlayerTransformState(player, dto.isTransformed);

            // 2. Khôi phục Buff & Virtual Shield (để MaxHealth / chỉ số đã sẵn sàng)
            PlayerItemController itemCtrl = PlayerItemController.EnsureAttached(player);
            if (itemCtrl != null)
            {
                itemCtrl.RestoreActiveBuffSnapshots(dto.activeBuffs, dto.virtualShieldHp);
            }

            // 3. Khôi phục HP trực tiếp (KHÔNG dùng TakeDamage -> không trigger hiệu ứng bị đánh & không cộng nhầm HitRageAmount)
            SetPlayerHealthDirectly(player, dto.playerHp);

            // 4. Khôi phục chính xác Nộ (Rage)
            if (player.RageManager != null)
            {
                player.RageManager.RuleEngine.SetRageExact(dto.playerRage, notify: true);
            }

            // 5. Khôi phục đúng Wave (currentWaveIndex) và danh sách quái/boss đang sống (activeEnemies)
            GameMode mode = Enum.IsDefined(typeof(GameMode), dto.gameMode) ? (GameMode)dto.gameMode : GameMode.Campaign;
            EndlessModeManager endlessMgr = FindAnyObjectByType<EndlessModeManager>();
            if (mode == GameMode.Endless && endlessMgr != null)
            {
                yield return StartCoroutine(RestoreEndlessWaveAndEnemiesRoutine(endlessMgr, levelMgr, player, dto));
            }
            else if (mode == GameMode.Campaign && levelMgr != null)
            {
                yield return StartCoroutine(RestoreCampaignWaveAndEnemiesRoutine(levelMgr, dto));
            }

            Debug.Log(
                $"[MidMatchSaveManager] Restored match state (Mode={mode}, W{dto.worldIndex}-S{dto.stageIndex} Wave {dto.currentWaveIndex}, " +
                $"HP {player.CurrentHealth:0}/{player.MaxHealth:0}, Rage {dto.playerRage:0.0}, Transformed={player.IsTransformed}, " +
                $"Enemies={dto.activeEnemies?.Count ?? 0}, Coins={dto.coins}).");
        }

        private static void SetPlayerHealthDirectly(BaseCharacter player, float targetHp)
        {
            if (player == null) return;

            float maxHp = Mathf.Max(1f, player.MaxHealth);
            float clampedHp = Mathf.Clamp(targetHp, 1f, maxHp);

            FieldInfo hpField = typeof(BaseCharacter).GetField("currentHealth", NON_PUBLIC_INSTANCE);
            if (hpField != null)
            {
                hpField.SetValue(player, clampedHp);
            }

            FieldInfo healthEventField = typeof(BaseCharacter).GetField("OnHealthChanged", NON_PUBLIC_INSTANCE);
            if (healthEventField != null && healthEventField.GetValue(player) is Action<float, float> handler)
            {
                handler.Invoke(clampedHp, maxHp);
            }
        }

        private static void RestorePlayerTransformState(BaseCharacter player, bool shouldBeTransformed)
        {
            if (player == null) return;

            GameObject aura = ReadField<GameObject>(player, typeof(BaseCharacter), "transformAuraEffect");
            MethodInfo setTransformedSimple = typeof(BaseCharacter).GetMethod(
                "SetTransformedState",
                NON_PUBLIC_INSTANCE,
                null,
                new[] { typeof(bool) },
                null);
            MethodInfo setTransformedTimed = typeof(BaseCharacter).GetMethod(
                "SetTransformedState",
                NON_PUBLIC_INSTANCE,
                null,
                new[] { typeof(bool), typeof(float) },
                null);

            if (!shouldBeTransformed)
            {
                if (aura != null) aura.SetActive(false);
                if (player.IsTransformed && setTransformedSimple != null)
                {
                    setTransformedSimple.Invoke(player, new object[] { false });
                }
                return;
            }

            if (aura != null) aura.SetActive(true);

            // Xử lý hình ảnh & trạng thái biến hình đặc thù từng nhân vật (không kích hoạt nổ sát thương/tiêu hao Nộ)
            ErenController eren = player as ErenController;
            if (eren != null)
            {
                Vector3 origScale = ReadField<Vector3>(eren, typeof(ErenController), "originalScale");
                if (Mathf.Approximately(origScale.x, 0f) || Mathf.Approximately(origScale.y, 0f))
                {
                    origScale = Vector3.one;
                }
                int facing = ReadIntField(player, "facingDirection", 1);
                if (facing == 0) facing = 1;
                eren.transform.localScale = new Vector3(
                    Mathf.Abs(origScale.x) * 2f * facing,
                    Mathf.Abs(origScale.y) * 2f,
                    origScale.z);
                if (setTransformedSimple != null)
                {
                    setTransformedSimple.Invoke(player, new object[] { true });
                }
                return;
            }

            DiendController diend = player as DiendController;
            if (diend != null)
            {
                float kivaLifetime = ReadFloatField(diend, "kivaLifetime", 15f);
                if (kivaLifetime <= 0f) kivaLifetime = 15f;

                LordKivaAI existingKiva = ReadField<LordKivaAI>(diend, typeof(DiendController), "activeLordKivaInstance");
                GameObject kivaPrefab = ReadField<GameObject>(diend, typeof(DiendController), "lordKivaPrefab");
                if (existingKiva == null && kivaPrefab != null)
                {
                    int facing = ReadIntField(player, "facingDirection", 1);
                    if (facing == 0) facing = 1;
                    GameObject kivaObj = Instantiate(
                        kivaPrefab,
                        player.transform.position + new Vector3(-facing * 1.5f, 0.25f, 0f),
                        Quaternion.identity);
                    LordKivaAI kivaAi = kivaObj.GetComponent<LordKivaAI>();
                    if (kivaAi != null)
                    {
                        kivaAi.Initialize(player.transform);
                        kivaAi.SetLifetime(kivaLifetime);
                        WriteField(diend, typeof(DiendController), "activeLordKivaInstance", kivaAi);
                    }
                }

                if (setTransformedTimed != null)
                {
                    setTransformedTimed.Invoke(player, new object[] { true, kivaLifetime });
                }
                else if (setTransformedSimple != null)
                {
                    setTransformedSimple.Invoke(player, new object[] { true });
                }
                return;
            }

            if (setTransformedSimple != null)
            {
                setTransformedSimple.Invoke(player, new object[] { true });
            }
        }

        private IEnumerator RestoreEndlessWaveAndEnemiesRoutine(
            EndlessModeManager endlessMgr,
            LevelManager levelMgr,
            BaseCharacter player,
            GameStateDTO dto)
        {
            int targetWave = Mathf.Max(1, dto.currentWaveIndex);

            // Dừng wave 1 tự chạy lúc scene vừa load và dọn sạch quái wave 1
            Coroutine existingRoutine = ReadField<Coroutine>(endlessMgr, typeof(EndlessModeManager), "waveRoutine");
            if (existingRoutine != null)
            {
                endlessMgr.StopCoroutine(existingRoutine);
                WriteField(endlessMgr, typeof(EndlessModeManager), "waveRoutine", null);
            }

            InvokePrivateMethod(endlessMgr, "ClearActiveEnemiesSilently");
            ClearAllRemainingSceneEnemiesSilently();

            endlessMgr.SetActivePlayer(player);
            endlessMgr.AutoLoadPrefabsZeroNullFallback();

            WriteField(endlessMgr, typeof(EndlessModeManager), "isRunning", true);
            WriteField(endlessMgr, typeof(EndlessModeManager), "currentWave", targetWave);
            WriteField(endlessMgr, typeof(EndlessModeManager), "pendingSpawnCount", 0);
            InvokePrivateMethod(endlessMgr, "SetRestBannerVisible", false, string.Empty);

            List<EnemySnapshotDTO> snapshots = dto.activeEnemies;
            if (snapshots == null || snapshots.Count == 0)
            {
                // Lưu lúc chuyển giữa các wave hoặc chưa còn quái -> khởi chạy trực tiếp Wave N
                MethodInfo runLoopMethod = typeof(EndlessModeManager).GetMethod("RunEndlessWaveLoop", NON_PUBLIC_INSTANCE);
                if (runLoopMethod != null && runLoopMethod.Invoke(endlessMgr, new object[] { targetWave }) is IEnumerator loopEnum)
                {
                    Coroutine newRoutine = endlessMgr.StartCoroutine(loopEnum);
                    WriteField(endlessMgr, typeof(EndlessModeManager), "waveRoutine", newRoutine);
                }
                yield break;
            }

            List<GameObject> trackedList = ReadField<List<GameObject>>(endlessMgr, typeof(EndlessModeManager), "activeEnemies");
            List<GameObject> bossPool = ReadField<List<GameObject>>(endlessMgr, typeof(EndlessModeManager), "bosses");
            List<GameObject> elitePool = ReadField<List<GameObject>>(endlessMgr, typeof(EndlessModeManager), "elites");
            List<GameObject> meleePool = ReadField<List<GameObject>>(endlessMgr, typeof(EndlessModeManager), "meleeCreeps");
            List<GameObject> rangedPool = ReadField<List<GameObject>>(endlessMgr, typeof(EndlessModeManager), "rangedCreeps");

            List<GameObject> allPrefabs = new List<GameObject>();
            AppendNonNull(allPrefabs, bossPool);
            AppendNonNull(allPrefabs, elitePool);
            AppendNonNull(allPrefabs, meleePool);
            AppendNonNull(allPrefabs, rangedPool);

            Action<EnemyBase> onEnemyDied = CreatePrivateCallback<EnemyBase>(endlessMgr, "HandleEnemyBaseDefeated");
            Action<BossBase> onBossDefeated = CreatePrivateCallback<BossBase>(endlessMgr, "HandleBossDefeated");
            Action<BaseEnemy> onLegacyDefeated = CreatePrivateCallback<BaseEnemy>(endlessMgr, "HandleLegacyEnemyDefeated");

            List<RestoredEnemyBinding> spawnedBindings = new List<RestoredEnemyBinding>(snapshots.Count);
            for (int i = 0; i < snapshots.Count; i++)
            {
                EnemySnapshotDTO snap = snapshots[i];
                if (snap == null || snap.hp <= 0f) continue;

                GameObject prefab = ResolveEnemyPrefab(snap, allPrefabs, bossPool, elitePool, meleePool, rangedPool);
                if (prefab == null) continue;

                Vector3 spawnPos = new Vector3(snap.posX, snap.posY, 0f);
                GameObject obj = Instantiate(prefab, spawnPos, Quaternion.identity);

                BossBase boss = obj.GetComponent<BossBase>();
                if (boss != null)
                {
                    endlessMgr.ApplyEndlessScaling(boss, targetWave);
                    trackedList?.Add(obj);
                    if (onBossDefeated != null) boss.OnBossDefeated += onBossDefeated;
                    levelMgr?.NotifyWorldBossSpawned(boss);
                    spawnedBindings.Add(new RestoredEnemyBinding { Boss = boss, Snapshot = snap });
                    continue;
                }

                EnemyBase enemy = obj.GetComponent<EnemyBase>();
                if (enemy != null)
                {
                    endlessMgr.ApplyEndlessScaling(enemy, targetWave);
                    trackedList?.Add(obj);
                    if (onEnemyDied != null) enemy.OnDied += onEnemyDied;
                    if (enemy.IsEliteOrBoss)
                    {
                        if (levelMgr != null) levelMgr.NotifySupportEliteSpawned(enemy);
                        else GameUIManager.Instance?.BindElite(enemy);
                    }
                    spawnedBindings.Add(new RestoredEnemyBinding { Enemy = enemy, Snapshot = snap });
                    continue;
                }

                BaseEnemy legacy = obj.GetComponent<BaseEnemy>();
                if (legacy != null)
                {
                    trackedList?.Add(obj);
                    if (onLegacyDefeated != null) legacy.OnDeathEvent += onLegacyDefeated;
                    if (obj.GetComponent<BossController>() != null)
                    {
                        levelMgr?.NotifyBossSpawned(legacy);
                    }
                    spawnedBindings.Add(new RestoredEnemyBinding { Legacy = legacy, Snapshot = snap });
                    continue;
                }

                Destroy(obj);
            }

            InvokePrivateMethod(endlessMgr, "UpdateRemainingHudCount");

            // Đợi 1 frame để Start() của EnemyBase/BossBase chạy xong, sau đó áp chính xác HP/vị trí/enraged/phase
            yield return null;

            for (int i = 0; i < spawnedBindings.Count; i++)
            {
                ApplyRestoredEnemyBinding(spawnedBindings[i]);
            }

            InvokePrivateMethod(endlessMgr, "UpdateRemainingHudCount");

            // Khi dọn hết danh sách quái đã khôi phục của Wave N -> tự động nối tiếp sang Wave N+1
            if (endlessContinuationRoutine != null)
            {
                StopCoroutine(endlessContinuationRoutine);
            }
            endlessContinuationRoutine = StartCoroutine(ContinueEndlessAfterRestoredWaveRoutine(endlessMgr, player, targetWave));
        }

        private IEnumerator ContinueEndlessAfterRestoredWaveRoutine(
            EndlessModeManager endlessMgr,
            BaseCharacter player,
            int restoredWave)
        {
            while (endlessMgr != null && endlessMgr.IsRunning && player != null && !player.IsDead)
            {
                InvokePrivateMethod(endlessMgr, "PruneDestroyedTrackedEnemies");
                List<GameObject> trackedList = ReadField<List<GameObject>>(endlessMgr, typeof(EndlessModeManager), "activeEnemies");
                if (trackedList == null || trackedList.Count == 0)
                {
                    break;
                }
                yield return new WaitForSeconds(0.15f);
            }

            endlessContinuationRoutine = null;
            if (endlessMgr == null || !endlessMgr.IsRunning || player == null || player.IsDead)
            {
                yield break;
            }

            float healAmount = ReadFloatField(endlessMgr, "waveHealAmount", 10f);
            if (healAmount > 0f)
            {
                player.Heal(healAmount);
            }

            float restDuration = Mathf.Max(0.1f, ReadFloatField(endlessMgr, "restDuration", 3f));
            float remainingRest = restDuration;
            while (remainingRest > 0f && endlessMgr != null && endlessMgr.IsRunning && player != null && !player.IsDead)
            {
                string msg = $"WAVE {restoredWave} HOÀN THÀNH! +{Mathf.RoundToInt(healAmount)} HP | WAVE {restoredWave + 1} SAU {remainingRest:0.0}s";
                InvokePrivateMethod(endlessMgr, "SetRestBannerVisible", true, msg);
                yield return null;
                remainingRest -= Time.deltaTime;
            }

            if (endlessMgr != null)
            {
                InvokePrivateMethod(endlessMgr, "SetRestBannerVisible", false, string.Empty);
                if (endlessMgr.IsRunning && player != null && !player.IsDead)
                {
                    WriteField(endlessMgr, typeof(EndlessModeManager), "currentWave", restoredWave);
                    endlessMgr.StartNextWave();
                }
            }
        }

        private IEnumerator RestoreCampaignWaveAndEnemiesRoutine(LevelManager levelMgr, GameStateDTO dto)
        {
            StageDataSO stageData = levelMgr.CurrentStageData;
            if (stageData == null) yield break;

            // Dừng các coroutine spawn mặc định của LevelManager và dọn sạch quái spawn tự động (nếu có)
            levelMgr.StopAllCoroutines();
            ClearAllRemainingSceneEnemiesSilently();

            int waveCount = stageData.waves != null ? stageData.waves.Count : 0;
            int totalWaves = Mathf.Max(1, waveCount + (stageData.isBossStage ? 1 : 0));
            int targetZeroBased = Mathf.Clamp(Mathf.Max(1, dto.currentWaveIndex) - 1, 0, totalWaves - 1);

            WriteField(levelMgr, typeof(LevelManager), "currentWaveIndex", targetZeroBased);

            List<EnemySnapshotDTO> snapshots = dto.activeEnemies;
            bool hasActiveSnapshots = snapshots != null && snapshots.Count > 0;
            bool shouldLockArena = targetZeroBased > 0 || hasActiveSnapshots || dto.playerPosX >= stageData.lockTriggerX;

            if (!shouldLockArena)
            {
                WriteField(levelMgr, typeof(LevelManager), "isCombatLocked", false);
                WriteField(levelMgr, typeof(LevelManager), "remainingEnemiesInWave", 0);
                levelMgr.NotifyWaveChanged(1, totalWaves);
                levelMgr.NotifyEnemiesRemainingChanged(0);
                yield break;
            }

            WriteField(levelMgr, typeof(LevelManager), "isCombatLocked", true);

            CameraFollowBeatEmUp cameraFollow = ReadField<CameraFollowBeatEmUp>(levelMgr, typeof(LevelManager), "cameraFollow");
            if (cameraFollow != null)
            {
                cameraFollow.LockCamera(stageData.lockedCameraMinX, stageData.lockedCameraMaxX);
            }

            CampaignHazardSpawner hazardSpawner = FindAnyObjectByType<CampaignHazardSpawner>();
            if (hazardSpawner != null)
            {
                float camHalfWidth = Camera.main != null ? Camera.main.orthographicSize * Camera.main.aspect : 8.88f;
                float arenaMinX = stageData.lockedCameraMinX - camHalfWidth + 0.5f;
                float arenaMaxX = stageData.lockedCameraMaxX + camHalfWidth - 0.5f;
                hazardSpawner.SpawnHazardsForStage(stageData.worldType, stageData.stageNumber, arenaMinX, arenaMaxX);
            }

            levelMgr.NotifyWaveChanged(targetZeroBased + 1, totalWaves);

            if (!hasActiveSnapshots)
            {
                // Arena đã khóa nhưng chưa còn quái trong snapshot -> chạy đúng coroutine Wave hiện tại (hoặc Boss)
                MethodInfo startWaveMethod = typeof(LevelManager).GetMethod("StartNextWaveRoutine", NON_PUBLIC_INSTANCE);
                if (startWaveMethod != null && startWaveMethod.Invoke(levelMgr, null) is IEnumerator waveEnum)
                {
                    levelMgr.StartCoroutine(waveEnum);
                }
                yield break;
            }

            // Thu thập prefab từ StageDataSO (ưu tiên đúng Wave hiện tại & Boss prefab)
            List<GameObject> preferredPrefabs = new List<GameObject>();
            List<GameObject> bossPrefabs = new List<GameObject>();
            List<GameObject> fallbackPrefabs = new List<GameObject>();

            if (stageData.bossPrefab != null)
            {
                bossPrefabs.Add(stageData.bossPrefab);
                preferredPrefabs.Add(stageData.bossPrefab);
            }

            if (stageData.waves != null)
            {
                if (targetZeroBased < stageData.waves.Count && stageData.waves[targetZeroBased] != null && stageData.waves[targetZeroBased].enemies != null)
                {
                    foreach (EnemySpawnEntry entry in stageData.waves[targetZeroBased].enemies)
                    {
                        if (entry != null && entry.enemyPrefab != null && !preferredPrefabs.Contains(entry.enemyPrefab))
                        {
                            preferredPrefabs.Add(entry.enemyPrefab);
                        }
                    }
                }

                for (int w = 0; w < stageData.waves.Count; w++)
                {
                    WaveData wd = stageData.waves[w];
                    if (wd == null || wd.enemies == null) continue;
                    foreach (EnemySpawnEntry entry in wd.enemies)
                    {
                        if (entry != null && entry.enemyPrefab != null && !fallbackPrefabs.Contains(entry.enemyPrefab))
                        {
                            fallbackPrefabs.Add(entry.enemyPrefab);
                        }
                    }
                }
            }

            List<GameObject> allCampaignPrefabs = new List<GameObject>(preferredPrefabs);
            AppendNonNull(allCampaignPrefabs, fallbackPrefabs);

            ResolveCampaignStageMultipliers(levelMgr, out float stageHpMult, out float stageDmgMult);

            Action<EnemyBase> onEnemyDied = CreatePrivateCallback<EnemyBase>(levelMgr, "HandleEnemyBaseDefeated");
            Action<BossBase> onBossDefeated = CreatePrivateCallback<BossBase>(levelMgr, "HandleBossBaseDefeated");
            Action<BaseEnemy> onLegacyDefeated = CreatePrivateCallback<BaseEnemy>(levelMgr, "HandleEnemyDefeated");
            List<BaseEnemy> legacyList = ReadField<List<BaseEnemy>>(levelMgr, typeof(LevelManager), "activeEnemies");
            legacyList?.Clear();

            List<RestoredEnemyBinding> spawnedBindings = new List<RestoredEnemyBinding>(snapshots.Count);
            int spawnedCount = 0;

            for (int i = 0; i < snapshots.Count; i++)
            {
                EnemySnapshotDTO snap = snapshots[i];
                if (snap == null || snap.hp <= 0f) continue;

                GameObject prefab = ResolveEnemyPrefab(snap, allCampaignPrefabs, bossPrefabs, preferredPrefabs, fallbackPrefabs, null);
                if (prefab == null) continue;

                Vector3 spawnPos = new Vector3(snap.posX, snap.posY, 0f);
                GameObject obj = Instantiate(prefab, spawnPos, Quaternion.identity);

                BossBase boss = obj.GetComponent<BossBase>();
                if (boss != null)
                {
                    boss.ApplyCampaignScaling(stageHpMult, stageDmgMult);
                    if (onBossDefeated != null) boss.OnBossDefeated += onBossDefeated;
                    levelMgr.NotifyWorldBossSpawned(boss);
                    spawnedBindings.Add(new RestoredEnemyBinding { Boss = boss, Snapshot = snap });
                    spawnedCount++;
                    continue;
                }

                EnemyBase enemy = obj.GetComponent<EnemyBase>();
                if (enemy != null)
                {
                    enemy.ApplyCampaignScaling(stageHpMult, stageDmgMult);
                    if (snap.maxHp > 0f)
                    {
                        enemy.SetMaxHealthOverride(snap.maxHp);
                    }
                    if (onEnemyDied != null) enemy.OnDied += onEnemyDied;
                    if (enemy is EliteEnemy || (enemy.Data != null && enemy.Data.isElite))
                    {
                        levelMgr.NotifySupportEliteSpawned(enemy);
                    }
                    spawnedBindings.Add(new RestoredEnemyBinding { Enemy = enemy, Snapshot = snap });
                    spawnedCount++;
                    continue;
                }

                BaseEnemy legacy = obj.GetComponent<BaseEnemy>();
                if (legacy != null)
                {
                    legacyList?.Add(legacy);
                    if (onLegacyDefeated != null) legacy.OnDeathEvent += onLegacyDefeated;
                    if (obj.GetComponent<BossController>() != null)
                    {
                        levelMgr.NotifyBossSpawned(legacy);
                    }
                    spawnedBindings.Add(new RestoredEnemyBinding { Legacy = legacy, Snapshot = snap });
                    spawnedCount++;
                    continue;
                }

                Destroy(obj);
            }

            WriteField(levelMgr, typeof(LevelManager), "remainingEnemiesInWave", spawnedCount);
            levelMgr.NotifyEnemiesRemainingChanged(spawnedCount);

            // Đợi 1 frame để Start() của các quái mới chạy xong, sau đó áp chính xác HP, tọa độ, enraged, phase
            yield return null;

            for (int i = 0; i < spawnedBindings.Count; i++)
            {
                ApplyRestoredEnemyBinding(spawnedBindings[i]);
            }

            levelMgr.NotifyEnemiesRemainingChanged(spawnedCount);
        }

        private static void ApplyRestoredEnemyBinding(RestoredEnemyBinding binding)
        {
            EnemySnapshotDTO snap = binding.Snapshot;
            if (snap == null) return;

            if (binding.Enemy != null && !binding.Enemy.IsDead)
            {
                EnemyBase e = binding.Enemy;
                e.transform.position = new Vector3(snap.posX, snap.posY, 0f);
                if (snap.maxHp > 0f && Mathf.Abs(e.MaxHealth - snap.maxHp) > 0.5f)
                {
                    e.SetMaxHealthOverride(snap.maxHp);
                }

                float maxHp = Mathf.Max(1f, e.MaxHealth);
                float clampedHp = Mathf.Clamp(snap.hp, 1f, maxHp);
                SetPropertyNonPublic(e, typeof(EnemyBase), "CurrentHealth", clampedHp);
                e.ignoreNormalAttackStun = snap.isEnraged;

                FieldInfo hpEventField = typeof(EnemyBase).GetField("OnHealthChanged", NON_PUBLIC_INSTANCE);
                if (hpEventField != null && hpEventField.GetValue(e) is Action<float, float> handler)
                {
                    handler.Invoke(clampedHp, maxHp);
                }
                return;
            }

            if (binding.Boss != null && !binding.Boss.IsDead)
            {
                BossBase b = binding.Boss;
                b.transform.position = new Vector3(snap.posX, snap.posY, 0f);
                if (snap.maxHp > 0f)
                {
                    WriteField(b, typeof(BossBase), "currentMaxHealth", snap.maxHp);
                }

                float maxHp = Mathf.Max(1f, b.MaxHealth);
                float clampedHp = Mathf.Clamp(snap.hp, 1f, maxHp);
                SetPropertyNonPublic(b, typeof(BossBase), "CurrentHealth", clampedHp);

                if (snap.isEnraged != b.IsEndlessEnraged)
                {
                    WriteField(b, typeof(BossBase), "isEndlessEnraged", snap.isEnraged);
                    InvokePrivateMethod(b, "UpdateEndlessEnragedVisual");
                }

                InvokePrivateMethod(b, "NotifyHealthChanged");
                return;
            }

            if (binding.Legacy != null && !binding.Legacy.IsDead)
            {
                BaseEnemy le = binding.Legacy;
                le.transform.position = new Vector3(snap.posX, snap.posY, 0f);
                float maxHp = Mathf.Max(1f, le.MaxHealth);
                float clampedHp = Mathf.Clamp(snap.hp, 1f, maxHp);
                WriteField(le, typeof(BaseEnemy), "currentHealth", clampedHp);

                FieldInfo hpEventField = typeof(BaseEnemy).GetField("OnHealthChangedEvent", NON_PUBLIC_INSTANCE);
                if (hpEventField != null && hpEventField.GetValue(le) is Action<float, float> handler)
                {
                    handler.Invoke(clampedHp, maxHp);
                }

                BossController legacyBoss = le as BossController;
                if (legacyBoss != null && snap.phase >= 2)
                {
                    WriteField(legacyBoss, typeof(BossController), "hasTriggeredPhase2", true);
                    WriteField(legacyBoss, typeof(BossController), "currentPhase", BossPhase.Phase2_Airborne);
                    GameObject auraVfx = ReadField<GameObject>(legacyBoss, typeof(BossController), "phase2AuraVfx");
                    if (auraVfx != null) auraVfx.SetActive(true);
                }
            }
        }

        private static GameObject ResolveEnemyPrefab(
            EnemySnapshotDTO snap,
            List<GameObject> allPrefabs,
            List<GameObject> bossPool,
            List<GameObject> primaryPool,
            List<GameObject> secondaryPool,
            List<GameObject> tertiaryPool)
        {
            string targetId = snap != null && !string.IsNullOrWhiteSpace(snap.enemyId)
                ? snap.enemyId.Trim()
                : string.Empty;

            // 1. Khớp chính xác theo enemyName / BossName / prefab name
            if (!string.IsNullOrEmpty(targetId) && allPrefabs != null)
            {
                for (int i = 0; i < allPrefabs.Count; i++)
                {
                    if (MatchesPrefabName(allPrefabs[i], targetId, exact: true))
                    {
                        return allPrefabs[i];
                    }
                }

                // 2. Khớp chứa chuỗi (contains)
                for (int i = 0; i < allPrefabs.Count; i++)
                {
                    if (MatchesPrefabName(allPrefabs[i], targetId, exact: false))
                    {
                        return allPrefabs[i];
                    }
                }
            }

            // 3. Fallback an toàn: nếu snapshot có phase >= 2 hoặc maxHp cao -> ưu tiên bossPool
            if (snap != null && (snap.phase >= 2 || snap.maxHp >= 300f) && bossPool != null && bossPool.Count > 0)
            {
                return bossPool[0];
            }
            if (primaryPool != null && primaryPool.Count > 0) return primaryPool[0];
            if (secondaryPool != null && secondaryPool.Count > 0) return secondaryPool[0];
            if (tertiaryPool != null && tertiaryPool.Count > 0) return tertiaryPool[0];
            if (allPrefabs != null && allPrefabs.Count > 0) return allPrefabs[0];
            return null;
        }

        private static bool MatchesPrefabName(GameObject prefab, string targetId, bool exact)
        {
            if (prefab == null || string.IsNullOrEmpty(targetId)) return false;

            string prefabName = CleanObjectName(prefab.name);
            if (CompareId(prefabName, targetId, exact)) return true;

            EnemyBase eb = prefab.GetComponent<EnemyBase>();
            if (eb != null && eb.Data != null && CompareId(eb.Data.enemyName, targetId, exact))
            {
                return true;
            }

            BossBase bb = prefab.GetComponent<BossBase>();
            if (bb != null && CompareId(bb.BossName, targetId, exact))
            {
                return true;
            }

            return false;
        }

        private static bool CompareId(string candidate, string targetId, bool exact)
        {
            if (string.IsNullOrWhiteSpace(candidate)) return false;
            string clean = candidate.Trim();
            if (exact)
            {
                return string.Equals(clean, targetId, StringComparison.OrdinalIgnoreCase);
            }
            return clean.IndexOf(targetId, StringComparison.OrdinalIgnoreCase) >= 0 ||
                   targetId.IndexOf(clean, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static void ClearAllRemainingSceneEnemiesSilently()
        {
            EnemyBase[] enemies = FindObjectsByType<EnemyBase>();
            for (int i = 0; i < enemies.Length; i++)
            {
                if (enemies[i] != null)
                {
                    enemies[i].DestroySilentlyWithoutReward();
                }
            }

            BossBase[] bosses = FindObjectsByType<BossBase>();
            for (int i = 0; i < bosses.Length; i++)
            {
                if (bosses[i] != null)
                {
                    bosses[i].DestroySilentlyWithoutReward();
                }
            }

            BaseEnemy[] legacy = FindObjectsByType<BaseEnemy>();
            for (int i = 0; i < legacy.Length; i++)
            {
                if (legacy[i] != null)
                {
                    legacy[i].DestroySilentlyWithoutReward();
                }
            }
        }

        private static void ResolveCampaignStageMultipliers(LevelManager levelMgr, out float hpMult, out float dmgMult)
        {
            hpMult = 1f;
            dmgMult = 1f;
            if (levelMgr == null) return;

            MethodInfo method = typeof(LevelManager).GetMethod("ResolveCurrentStageMultipliers", NON_PUBLIC_INSTANCE);
            if (method == null) return;

            object[] args = new object[] { 1f, 1f };
            method.Invoke(levelMgr, args);
            if (args[0] is float h && h > 0f) hpMult = h;
            if (args[1] is float d && d > 0f) dmgMult = d;
        }

        private static void AppendNonNull(List<GameObject> dest, List<GameObject> src)
        {
            if (dest == null || src == null) return;
            for (int i = 0; i < src.Count; i++)
            {
                GameObject go = src[i];
                if (go != null && !dest.Contains(go))
                {
                    dest.Add(go);
                }
            }
        }

        private static string CleanObjectName(string rawName)
        {
            if (string.IsNullOrWhiteSpace(rawName)) return "Enemy";
            return rawName.Replace("(Clone)", string.Empty).Trim();
        }

        private static Action<T> CreatePrivateCallback<T>(object target, string methodName)
        {
            if (target == null) return null;
            MethodInfo mi = target.GetType().GetMethod(methodName, NON_PUBLIC_INSTANCE);
            if (mi == null) return null;
            return (Action<T>)Delegate.CreateDelegate(typeof(Action<T>), target, mi, throwOnBindFailure: false);
        }

        private static void InvokePrivateMethod(object target, string methodName, params object[] args)
        {
            if (target == null) return;
            MethodInfo mi = target.GetType().GetMethod(methodName, NON_PUBLIC_INSTANCE);
            if (mi != null)
            {
                mi.Invoke(target, args);
            }
        }

        private static T ReadField<T>(object target, Type declaringType, string fieldName)
        {
            if (target == null || declaringType == null) return default(T);
            FieldInfo fi = declaringType.GetField(fieldName, ANY_INSTANCE);
            if (fi == null) return default(T);
            object val = fi.GetValue(target);
            return val is T typed ? typed : default(T);
        }

        private static int ReadIntField(object target, string fieldName, int fallback)
        {
            if (target == null) return fallback;
            Type t = target.GetType();
            while (t != null)
            {
                FieldInfo fi = t.GetField(fieldName, ANY_INSTANCE);
                if (fi != null && fi.GetValue(target) is int v) return v;
                t = t.BaseType;
            }
            return fallback;
        }

        private static float ReadFloatField(object target, string fieldName, float fallback)
        {
            if (target == null) return fallback;
            Type t = target.GetType();
            while (t != null)
            {
                FieldInfo fi = t.GetField(fieldName, ANY_INSTANCE);
                if (fi != null && fi.GetValue(target) is float v) return v;
                t = t.BaseType;
            }
            return fallback;
        }

        private static void WriteField(object target, Type declaringType, string fieldName, object value)
        {
            if (target == null || declaringType == null) return;
            FieldInfo fi = declaringType.GetField(fieldName, ANY_INSTANCE);
            if (fi != null)
            {
                fi.SetValue(target, value);
            }
        }

        private static void SetPropertyNonPublic(object target, Type declaringType, string propName, object value)
        {
            if (target == null || declaringType == null) return;
            PropertyInfo pi = declaringType.GetProperty(propName, ANY_INSTANCE);
            MethodInfo setter = pi?.GetSetMethod(nonPublic: true);
            if (setter != null)
            {
                setter.Invoke(target, new[] { value });
            }
        }

        private sealed class RestoredEnemyBinding
        {
            public EnemyBase Enemy;
            public BossBase Boss;
            public BaseEnemy Legacy;
            public EnemySnapshotDTO Snapshot;
        }
    }
}
