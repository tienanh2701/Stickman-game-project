using System.Collections.Generic;
using NUnit.Framework;
using StickmanBeatEmUp.CorePure.Entities.DTOs;
using StickmanBeatEmUp.CorePure.Exceptions;
using StickmanBeatEmUp.CorePure.Rules.Persistence;
using StickmanBeatEmUp.Tests.CoreUnit.TV2.TestDoubles;

namespace StickmanBeatEmUp.Tests.CoreUnit.TV2
{
    [TestFixture]
    public sealed class Tv2PersistenceFaultInjectionTests
    {
        [Test]
        public void MidMatchSaveService_ActiveEnemiesRoundTrip_PreservesWaveTransformAndBossPhase()
        {
            InMemorySaveStorage storage = new InMemorySaveStorage();
            FakeClock clock = new FakeClock("2026-12-01T11:00:00Z", 142.5f);
            MidMatchSaveService service = new MidMatchSaveService(storage, clock);

            GameStateDTO dto = new GameStateDTO
            {
                schemaVersion = 1,
                accountUsername = "chinhdinh2210",
                gameMode = 1,
                worldIndex = 3,
                stageIndex = 4,
                currentWaveIndex = 9,
                playerCharacterIndex = 0,
                playerHp = 72.5f,
                playerMaxHp = 120f,
                playerPosX = 8.5f,
                playerPosY = -2.5f,
                playerRage = 24f,
                isTransformed = true,
                virtualShieldHp = 35f,
                coins = 310,
                senzuCount = 4,
                spinalFluidCount = 2,
                ultraWaterCount = 1,
                equippedSlotQ = 1,
                equippedSlotE = 4,
                score = 5900,
                activeEnemies = new List<EnemySnapshotDTO>
                {
                    new EnemySnapshotDTO
                    {
                        enemyId = "W3_CyberDrone",
                        hp = 48.5f,
                        maxHp = 90f,
                        posX = 14.25f,
                        posY = -2.5f,
                        phase = 1,
                        isEnraged = true
                    },
                    new EnemySnapshotDTO
                    {
                        enemyId = "BrolyBoss",
                        hp = 210f,
                        maxHp = 500f,
                        posX = 19.75f,
                        posY = -2.5f,
                        phase = 2,
                        isEnraged = false
                    }
                }
            };

            service.SaveState(dto, "slot_wave9");
            GameStateDTO loaded = service.LoadState("slot_wave9");

            Assert.That(loaded.currentWaveIndex, Is.EqualTo(9));
            Assert.That(loaded.isTransformed, Is.True);
            Assert.That(loaded.activeEnemies, Is.Not.Null);
            Assert.That(loaded.activeEnemies.Count, Is.EqualTo(2));

            Assert.That(loaded.activeEnemies[0].enemyId, Is.EqualTo("W3_CyberDrone"));
            Assert.That(loaded.activeEnemies[0].hp, Is.EqualTo(48.5f).Within(0.001f));
            Assert.That(loaded.activeEnemies[0].isEnraged, Is.True);

            Assert.That(loaded.activeEnemies[1].enemyId, Is.EqualTo("BrolyBoss"));
            Assert.That(loaded.activeEnemies[1].phase, Is.EqualTo(2));
            Assert.That(loaded.activeEnemies[1].posX, Is.EqualTo(19.75f).Within(0.001f));
        }

        [Test]
        public void MidMatchSaveService_DeleteSave_ClearsSlotAndSubsequentLoadThrows()
        {
            InMemorySaveStorage storage = new InMemorySaveStorage();
            MidMatchSaveService service = new MidMatchSaveService(storage, new FakeClock());

            GameStateDTO valid = new GameStateDTO
            {
                schemaVersion = 1,
                accountUsername = "guest",
                worldIndex = 1,
                stageIndex = 1,
                currentWaveIndex = 1,
                playerHp = 100f,
                playerMaxHp = 100f,
                coins = 50
            };

            service.SaveState(valid, "slot_delete_test");
            Assert.That(service.HasSave("slot_delete_test"), Is.True);

            service.DeleteSave("slot_delete_test");
            Assert.That(service.HasSave("slot_delete_test"), Is.False);
            Assert.That(storage.DeleteCallCount, Is.EqualTo(1));
            Assert.Throws<SaveCorruptedException>(() => service.LoadState("slot_delete_test"));
        }

        [Test]
        public void MidMatchSaveService_InvalidDomainState_ThrowsSaveCorruptedException()
        {
            InMemorySaveStorage storage = new InMemorySaveStorage();
            MidMatchSaveService service = new MidMatchSaveService(storage, new FakeClock());

            GameStateDTO negativeCoins = new GameStateDTO
            {
                schemaVersion = 1,
                worldIndex = 1,
                stageIndex = 1,
                currentWaveIndex = 1,
                playerHp = 50f,
                playerMaxHp = 100f,
                coins = -1
            };

            GameStateDTO zeroWave = new GameStateDTO
            {
                schemaVersion = 1,
                worldIndex = 1,
                stageIndex = 1,
                currentWaveIndex = 0,
                playerHp = 50f,
                playerMaxHp = 100f,
                coins = 10
            };

            GameStateDTO hpExceedsMax = new GameStateDTO
            {
                schemaVersion = 1,
                worldIndex = 1,
                stageIndex = 1,
                currentWaveIndex = 1,
                playerHp = 150f,
                playerMaxHp = 100f,
                coins = 10
            };

            Assert.Throws<SaveCorruptedException>(() => service.SaveState(negativeCoins, "bad_coins"));
            Assert.Throws<SaveCorruptedException>(() => service.SaveState(zeroWave, "bad_wave"));
            Assert.Throws<SaveCorruptedException>(() => service.SaveState(hpExceedsMax, "bad_hp"));
        }

        [Test]
        public void GameConfigService_MalformedOrInvalidRangeJson_ThrowsInvalidGameConfigException()
        {
            Assert.Throws<InvalidGameConfigException>(() => GameConfigService.ParseAndValidate(string.Empty));
            Assert.Throws<InvalidGameConfigException>(() => GameConfigService.ParseAndValidate("{ malformed json"));

            const string badBlockMult =
                "{\"version\":1,\"playerBaseMaxHp\":100,\"maxRage\":30,\"blockDamageMultiplier\":1.5," +
                "\"endlessWaveHpGrowth\":0.03,\"endlessMaxDamageMultiplier\":1.75,\"shopItems\":[],\"levels\":[]}";
            InvalidGameConfigException ex = Assert.Throws<InvalidGameConfigException>(
                () => GameConfigService.ParseAndValidate(badBlockMult));
            Assert.That(ex.ErrorCode, Is.EqualTo("INVALID_CONFIG"));
        }

        [Test]
        public void HighScoreRanker_ModeFilter_KeepsSameUserAcrossModesAndFiltersCleanly()
        {
            List<HighScoreEntryDTO> entries = new List<HighScoreEntryDTO>
            {
                new HighScoreEntryDTO { username = "Chinh", gameMode = 0, worldOrWaveReached = 4, score = 1200, clearTimeSeconds = 80f },
                new HighScoreEntryDTO { username = "Chinh", gameMode = 1, worldOrWaveReached = 9, score = 2400, clearTimeSeconds = 190f },
                new HighScoreEntryDTO { username = "TAnh", gameMode = 0, worldOrWaveReached = 3, score = 950, clearTimeSeconds = 70f }
            };

            List<HighScoreEntryDTO> all = HighScoreRanker.RankTopK(entries, 10, gameModeFilter: null);
            List<HighScoreEntryDTO> campaignOnly = HighScoreRanker.RankTopK(entries, 10, gameModeFilter: 0);
            List<HighScoreEntryDTO> endlessOnly = HighScoreRanker.RankTopK(entries, 10, gameModeFilter: 1);

            Assert.That(all.Count, Is.EqualTo(3));
            Assert.That(campaignOnly.Count, Is.EqualTo(2));
            Assert.That(endlessOnly.Count, Is.EqualTo(1));
            Assert.That(endlessOnly[0].score, Is.EqualTo(2400));
        }

        [Test]
        public void HighScoreRanker_SanitizesCorruptRecords_AndHandlesEmptyOrZeroTopK()
        {
            List<HighScoreEntryDTO> raw = new List<HighScoreEntryDTO>
            {
                null,
                new HighScoreEntryDTO { username = "NegScore", gameMode = 0, score = -10, clearTimeSeconds = 10f },
                new HighScoreEntryDTO { username = "NanTime", gameMode = 0, score = 500, clearTimeSeconds = float.NaN },
                new HighScoreEntryDTO { username = "InfTime", gameMode = 0, score = 500, clearTimeSeconds = float.PositiveInfinity },
                new HighScoreEntryDTO { username = "NegTime", gameMode = 0, score = 500, clearTimeSeconds = -1f },
                new HighScoreEntryDTO { username = "   ", gameMode = 1, worldOrWaveReached = 0, score = 600, clearTimeSeconds = 45f }
            };

            List<HighScoreEntryDTO> ranked = HighScoreRanker.RankTopK(raw, 10);
            Assert.That(ranked.Count, Is.EqualTo(1));
            Assert.That(ranked[0].username, Is.EqualTo("Guest"));
            Assert.That(ranked[0].worldOrWaveReached, Is.EqualTo(1));

            Assert.That(HighScoreRanker.RankTopK(null, 10).Count, Is.EqualTo(0));
            Assert.That(HighScoreRanker.RankTopK(raw, 0).Count, Is.EqualTo(0));
        }

        [Test]
        public void HighScoreRanker_FullTieBreaker_PrefersHigherWaveThenAlphabeticalUsername()
        {
            List<HighScoreEntryDTO> tied = new List<HighScoreEntryDTO>
            {
                new HighScoreEntryDTO { username = "Zed", gameMode = 1, worldOrWaveReached = 6, score = 2000, clearTimeSeconds = 100f },
                new HighScoreEntryDTO { username = "Alpha", gameMode = 1, worldOrWaveReached = 6, score = 2000, clearTimeSeconds = 100f },
                new HighScoreEntryDTO { username = "Beta", gameMode = 1, worldOrWaveReached = 8, score = 2000, clearTimeSeconds = 100f }
            };

            List<HighScoreEntryDTO> ranked = HighScoreRanker.RankTopK(tied, 3);
            Assert.That(ranked[0].username, Is.EqualTo("Beta"));  // Cao wave nhất (8 > 6)
            Assert.That(ranked[1].username, Is.EqualTo("Alpha")); // Hòa wave 6 -> A trước Z
            Assert.That(ranked[2].username, Is.EqualTo("Zed"));
        }
    }
}
