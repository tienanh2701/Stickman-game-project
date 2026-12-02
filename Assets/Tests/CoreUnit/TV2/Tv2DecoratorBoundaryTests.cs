using System;
using System.Collections.Generic;
using NUnit.Framework;
using StickmanBeatEmUp.CorePure.Entities.Combat;
using StickmanBeatEmUp.CorePure.Entities.DTOs;
using StickmanBeatEmUp.CorePure.Interfaces;
using StickmanBeatEmUp.CorePure.Patterns.Decorators;
using StickmanBeatEmUp.Tests.CoreUnit.TV2.TestDoubles;

namespace StickmanBeatEmUp.Tests.CoreUnit.TV2
{
    [TestFixture]
    public sealed class Tv2DecoratorBoundaryTests
    {
        private sealed class CustomBerserkDecorator : StatDecoratorBase
        {
            private readonly float bonusDamageMult;

            public CustomBerserkDecorator(IStatSource inner, float bonusDamageMult = 1.25f) : base(inner)
            {
                this.bonusDamageMult = bonusDamageMult;
            }

            public override float AttackDamageMultiplier => Inner.AttackDamageMultiplier * bonusDamageMult;
        }

        [Test]
        public void FakeAudioService_TracksPlayback_AndClampsVolumeBoundaries()
        {
            FakeAudioService audio = new FakeAudioService();

            audio.PlayBgm("bgm_battle");
            audio.PlaySfx("sfx_hit");
            audio.PlaySfx("   ");
            audio.SetMasterVolume(1.75f);
            Assert.That(audio.MasterVolume, Is.EqualTo(1f).Within(0.0001f));

            audio.SetMasterVolume(-0.4f);
            Assert.That(audio.MasterVolume, Is.EqualTo(0f).Within(0.0001f));

            audio.SetMasterVolume(float.NaN);
            Assert.That(audio.MasterVolume, Is.EqualTo(0f).Within(0.0001f));

            audio.SetMuted(true);
            audio.StopBgm();

            Assert.That(audio.IsMuted, Is.True);
            Assert.That(audio.ActiveBgmTrack, Is.Empty);
            Assert.That(audio.StopBgmCallCount, Is.EqualTo(1));
            Assert.That(audio.PlayedBgmTracks.Count, Is.EqualTo(1));
            Assert.That(audio.PlayedSfxIds.Count, Is.EqualTo(1));
            Assert.That(audio.PlayedSfxIds[0], Is.EqualTo("sfx_hit"));
        }

        [Test]
        public void BuffStackResolver_ApplyOrRefresh_CaseInsensitive_RefreshesWithoutDuplicating()
        {
            BuffStackResolver resolver = new BuffStackResolver();

            resolver.ApplyOrRefresh("SpinalFluid", 15f, 25f, true, inner => new SpinalFluidShieldDecorator(inner, 25f, 5f));
            resolver.ApplyOrRefresh("spinalfluid", 30f, 40f, true, inner => new SpinalFluidShieldDecorator(inner, 40f, 5f));

            Assert.That(resolver.ActiveCount, Is.EqualTo(1));
            Assert.That(resolver.GetRemainingSeconds("SPINALFLUID"), Is.EqualTo(30f).Within(0.001f));

            IStatSource chain = resolver.BuildStatChain(BaseStatSource.Default);
            Assert.That(chain.MaxShieldCapacity, Is.EqualTo(40f).Within(0.001f));
        }

        [Test]
        public void BuffStackResolver_IgnoresInvalidDurations_AndZeroShieldDependentBuff()
        {
            BuffStackResolver resolver = new BuffStackResolver();

            resolver.ApplyOrRefresh("zero_dur", 0f, 0f, false, inner => new RageRegenDecorator(inner, 3f));
            resolver.ApplyOrRefresh("neg_dur", -5f, 0f, false, inner => new RageRegenDecorator(inner, 3f));
            resolver.ApplyOrRefresh("nan_dur", float.NaN, 0f, false, inner => new RageRegenDecorator(inner, 3f));
            resolver.ApplyOrRefresh("inf_dur", float.PositiveInfinity, 0f, false, inner => new RageRegenDecorator(inner, 3f));
            resolver.ApplyOrRefresh("empty_shield", 20f, 0f, true, inner => new SpinalFluidShieldDecorator(inner, 0f, 5f));

            Assert.That(resolver.ActiveCount, Is.EqualTo(0));
            Assert.Throws<ArgumentException>(() => resolver.ApplyOrRefresh("  ", 10f, 0f, false, inner => inner));
            Assert.Throws<ArgumentNullException>(() => resolver.ApplyOrRefresh("valid", 10f, 0f, false, null));
        }

        [Test]
        public void BuffStackResolver_UpdateShieldZero_ExpiresOnlyShieldDependentBuff()
        {
            BuffStackResolver resolver = new BuffStackResolver();
            resolver.ApplyOrRefresh("shield_buff", 30f, 40f, true, inner => new SpinalFluidShieldDecorator(inner, 40f, 5f));
            resolver.ApplyOrRefresh("rage_buff", 20f, 0f, false, inner => new RageRegenDecorator(inner, 3f));

            resolver.UpdateShield("shield_buff", 0f);
            resolver.UpdateShield("rage_buff", 0f);

            Assert.That(resolver.HasBuff("shield_buff"), Is.False);
            Assert.That(resolver.HasBuff("rage_buff"), Is.True);
            Assert.That(resolver.ActiveCount, Is.EqualTo(1));
        }

        [Test]
        public void BuffStackResolver_TickIgnoresInvalidDeltaTime_AndRemovesExpiredInOnePass()
        {
            BuffStackResolver resolver = new BuffStackResolver();
            resolver.ApplyOrRefresh("short_buff", 2f, 0f, false, inner => new RageRegenDecorator(inner, 3f));
            resolver.ApplyOrRefresh("long_buff", 10f, 0f, false, inner => new UltraDivineWaterDecorator(inner, 1.5f, 1.3f, 2f));

            resolver.Tick(0f);
            resolver.Tick(-3f);
            resolver.Tick(float.NaN);
            resolver.Tick(float.PositiveInfinity);
            Assert.That(resolver.ActiveCount, Is.EqualTo(2));

            resolver.Tick(2.5f);
            Assert.That(resolver.HasBuff("short_buff"), Is.False);
            Assert.That(resolver.HasBuff("long_buff"), Is.True);
            Assert.That(resolver.GetRemainingSeconds("long_buff"), Is.EqualTo(7.5f).Within(0.001f));
        }

        [Test]
        public void BuffStackResolver_RestoreSnapshots_FiltersInvalidEntries_AndPreservesValidChain()
        {
            BuffStackResolver source = new BuffStackResolver();
            source.ApplyOrRefresh("UltraDivineWater", 42f, 0f, false, inner => new UltraDivineWaterDecorator(inner, 1.5f, 1.3f, 2f));
            source.ApplyOrRefresh("RageElixir", 18f, 0f, false, inner => new RageRegenDecorator(inner, 3f));

            List<BuffSnapshotDTO> snapshots = source.ExportSnapshots();
            snapshots.Add(null);
            snapshots.Add(new BuffSnapshotDTO { buffId = "", remainingSeconds = 10f, remainingShield = 0f });
            snapshots.Add(new BuffSnapshotDTO { buffId = "UltraDivineWater", remainingSeconds = 0f, remainingShield = 0f });
            snapshots.Add(new BuffSnapshotDTO { buffId = "UnknownBuff", remainingSeconds = 15f, remainingShield = 0f });

            BuffStackResolver restored = new BuffStackResolver();
            restored.RestoreSnapshots(
                snapshots,
                dto =>
                {
                    if (string.Equals(dto.buffId, "UltraDivineWater", StringComparison.OrdinalIgnoreCase))
                        return inner => new UltraDivineWaterDecorator(inner, 1.5f, 1.3f, 2f);
                    if (string.Equals(dto.buffId, "RageElixir", StringComparison.OrdinalIgnoreCase))
                        return inner => new RageRegenDecorator(inner, 3f);
                    return null;
                });

            Assert.That(restored.ActiveCount, Is.EqualTo(2));
            IStatSource stats = restored.BuildStatChain(BaseStatSource.Default);
            Assert.That(stats.AttackDamageMultiplier, Is.EqualTo(1.5f).Within(0.001f));
            Assert.That(stats.MoveSpeedMultiplier, Is.EqualTo(1.3f).Within(0.001f));
            Assert.That(stats.RagePerSecondBonus, Is.EqualTo(5f).Within(0.001f));
        }

        [Test]
        public void StatDecoratorBase_OpenClosed_AllowsStackingNewCustomDecoratorWithoutModifyingExistingClasses()
        {
            BuffStackResolver resolver = new BuffStackResolver();
            resolver.ApplyOrRefresh("Ultra", 60f, 0f, false, inner => new UltraDivineWaterDecorator(inner, 1.5f, 1.3f, 2f));
            resolver.ApplyOrRefresh("CustomBerserk", 12f, 0f, false, inner => new CustomBerserkDecorator(inner, 1.25f));

            IStatSource stats = resolver.BuildStatChain(BaseStatSource.Default);
            Assert.That(stats.AttackDamageMultiplier, Is.EqualTo(1.875f).Within(0.001f));
            Assert.That(stats.MoveSpeedMultiplier, Is.EqualTo(1.3f).Within(0.001f));
            Assert.That(stats.RagePerSecondBonus, Is.EqualTo(2f).Within(0.001f));
        }
    }
}
