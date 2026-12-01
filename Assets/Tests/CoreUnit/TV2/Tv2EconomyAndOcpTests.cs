using System;
using NUnit.Framework;
using StickmanBeatEmUp.CorePure.Entities.DTOs;
using StickmanBeatEmUp.CorePure.Exceptions;
using StickmanBeatEmUp.CorePure.Interfaces;
using StickmanBeatEmUp.CorePure.Patterns.Items;
using StickmanBeatEmUp.CorePure.Rules.Economy;

namespace StickmanBeatEmUp.Tests.CoreUnit.TV2
{
    [TestFixture]
    public sealed class Tv2EconomyAndOcpTests
    {
        private sealed class InvalidZeroIdEffect : IItemEffect
        {
            public int ItemTypeId => 0;
            public string ItemName => "Invalid";
            public bool CanApply(ItemUseContext context) => true;
            public ItemEffectResult ApplyEffect(ItemUseContext context) => ItemEffectResult.Rejected("Invalid");
        }

        private sealed class OverrideSenzuEffect : IItemEffect
        {
            public int ItemTypeId => ConsumableItemIds.SENZU_BEAN;
            public string ItemName => "Đậu Thần Nâng Cấp";
            public bool CanApply(ItemUseContext context) => !context.IsPlayerDead && context.QuantityOwned > 0;

            public ItemEffectResult ApplyEffect(ItemUseContext context)
            {
                return new ItemEffectResult
                {
                    Applied = true,
                    HealAmount = 50f,
                    DamageMultiplier = 1f,
                    SpeedMultiplier = 1f,
                    ClearNegativeEffects = true,
                    FeedbackMessage = "Hồi 50 HP!"
                };
            }
        }

        [Test]
        public void ItemEffectRegistry_GuardsInvalidRegistrations_AndSupportsStrategyOverride()
        {
            ItemEffectRegistry registry = ItemEffectRegistry.CreateDefault();

            Assert.Throws<ArgumentNullException>(() => registry.Register(null));
            Assert.Throws<ArgumentOutOfRangeException>(() => registry.Register(new InvalidZeroIdEffect()));

            ItemUseContext ctx = new ItemUseContext { CurrentHp = 50f, MaxHp = 100f, QuantityOwned = 2, IsPlayerDead = false };
            ItemEffectResult unknown = registry.Execute(777, ctx);
            Assert.That(unknown.Applied, Is.False);

            // OCP: ghi đè Strategy cho mã sẵn có mà không sửa lớp ItemEffectRegistry
            registry.Register(new OverrideSenzuEffect());
            ItemEffectResult upgraded = registry.Execute(ConsumableItemIds.SENZU_BEAN, ctx);
            Assert.That(upgraded.Applied, Is.True);
            Assert.That(upgraded.HealAmount, Is.EqualTo(50f).Within(0.001f));
        }

        [Test]
        public void InventoryRuleEngine_AutoEquipPriority_PrefersEmptySlotThenZeroStockSlot()
        {
            InventoryRuleEngine inv = new InventoryRuleEngine();
            inv.TrySetEquippedItem(InventoryRuleEngine.SLOT_Q, ConsumableItemIds.NONE);
            inv.TrySetEquippedItem(InventoryRuleEngine.SLOT_E, ConsumableItemIds.SPINAL_FLUID);

            inv.AddItem(ConsumableItemIds.RAGE_ELIXIR, 1);
            bool assignedEmpty = inv.TryAutoEquipIfSlotAvailable(ConsumableItemIds.RAGE_ELIXIR, out int slotEmpty);
            Assert.That(assignedEmpty, Is.True);
            Assert.That(slotEmpty, Is.EqualTo(InventoryRuleEngine.SLOT_Q));

            // Slot E đang gắn SpinalFluid nhưng số lượng = 0 -> tự động thay thế khi mua UltraDivineWater
            inv.AddItem(ConsumableItemIds.ULTRA_DIVINE_WATER, 1);
            bool assignedZeroStock = inv.TryAutoEquipIfSlotAvailable(ConsumableItemIds.ULTRA_DIVINE_WATER, out int slotZero);
            Assert.That(assignedZeroStock, Is.True);
            Assert.That(slotZero, Is.EqualTo(InventoryRuleEngine.SLOT_E));

            // Đã gắn sẵn trong Q -> không tự gắn lại
            bool duplicateAssign = inv.TryAutoEquipIfSlotAvailable(ConsumableItemIds.RAGE_ELIXIR, out _);
            Assert.That(duplicateAssign, Is.False);
        }

        [Test]
        public void InventoryRuleEngine_FreeUseMode_AllowsUnlimitedUse_WhileNormalModeDecrementsToZero()
        {
            InventoryRuleEngine inv = new InventoryRuleEngine();
            inv.TrySetEquippedItem(InventoryRuleEngine.SLOT_Q, ConsumableItemIds.RAGE_ELIXIR);

            Assert.That(inv.CanUseSlot(InventoryRuleEngine.SLOT_Q, isFreeUseMode: true), Is.True);
            Assert.That(inv.TryConsumeSlot(InventoryRuleEngine.SLOT_Q, isFreeUseMode: true, out int freeUsed), Is.True);
            Assert.That(freeUsed, Is.EqualTo(ConsumableItemIds.RAGE_ELIXIR));
            Assert.That(inv.GetOwnedCount(ConsumableItemIds.RAGE_ELIXIR), Is.EqualTo(0));

            inv.AddItem(ConsumableItemIds.RAGE_ELIXIR, 1);
            Assert.That(inv.TryConsumeSlot(InventoryRuleEngine.SLOT_Q, isFreeUseMode: false, out _), Is.True);
            Assert.That(inv.GetOwnedCount(ConsumableItemIds.RAGE_ELIXIR), Is.EqualTo(0));
            Assert.That(inv.TryConsumeSlot(InventoryRuleEngine.SLOT_Q, isFreeUseMode: false, out _), Is.False);
        }

        [Test]
        public void InventoryRuleEngine_SetEquippedItemOrThrow_RejectsOutOfRangeSlots()
        {
            InventoryRuleEngine inv = new InventoryRuleEngine();

            Assert.Throws<InvalidPurchaseException>(() => inv.SetEquippedItemOrThrow(-1, ConsumableItemIds.SENZU_BEAN));
            Assert.Throws<InvalidPurchaseException>(() => inv.SetEquippedItemOrThrow(2, ConsumableItemIds.SENZU_BEAN));

            Assert.DoesNotThrow(() => inv.SetEquippedItemOrThrow(InventoryRuleEngine.SLOT_Q, ConsumableItemIds.RAGE_ELIXIR));
            Assert.That(inv.GetEquippedItem(InventoryRuleEngine.SLOT_Q), Is.EqualTo(ConsumableItemIds.RAGE_ELIXIR));
        }

        [Test]
        public void InventoryRuleEngine_MaxStackClamping_AndResetToDefaults()
        {
            InventoryRuleEngine inv = new InventoryRuleEngine();

            int added1 = inv.AddItem(ConsumableItemIds.SENZU_BEAN, 60);
            int added2 = inv.AddItem(ConsumableItemIds.SENZU_BEAN, 80);
            Assert.That(added1, Is.EqualTo(60));
            Assert.That(added2, Is.EqualTo(39));
            Assert.That(inv.GetOwnedCount(ConsumableItemIds.SENZU_BEAN), Is.EqualTo(InventoryRuleEngine.MAX_STACK_PER_ITEM));

            inv.SetOwnedCountExact(ConsumableItemIds.RAGE_ELIXIR, -5);
            Assert.That(inv.GetOwnedCount(ConsumableItemIds.RAGE_ELIXIR), Is.EqualTo(0));

            inv.SetOwnedCountExact(ConsumableItemIds.RAGE_ELIXIR, 999);
            Assert.That(inv.GetOwnedCount(ConsumableItemIds.RAGE_ELIXIR), Is.EqualTo(InventoryRuleEngine.MAX_STACK_PER_ITEM));

            inv.ResetToDefaults(new[]
            {
                ConsumableItemIds.SENZU_BEAN,
                ConsumableItemIds.SPINAL_FLUID,
                ConsumableItemIds.ULTRA_DIVINE_WATER,
                ConsumableItemIds.RAGE_ELIXIR
            });
            Assert.That(inv.GetOwnedCount(ConsumableItemIds.SENZU_BEAN), Is.EqualTo(0));
            Assert.That(inv.GetOwnedCount(ConsumableItemIds.RAGE_ELIXIR), Is.EqualTo(0));
            Assert.That(inv.GetEquippedItem(InventoryRuleEngine.SLOT_Q), Is.EqualTo(ConsumableItemIds.SENZU_BEAN));
            Assert.That(inv.GetEquippedItem(InventoryRuleEngine.SLOT_E), Is.EqualTo(ConsumableItemIds.SPINAL_FLUID));
        }

        [Test]
        public void ShopRuleEngine_BoundaryValueAnalysis_ExactCoins_ShortByOne_MaxStackBoundary()
        {
            ShopRuleEngine shop = new ShopRuleEngine();

            ShopPurchaseResult exact = shop.EvaluatePurchase(ConsumableItemIds.RAGE_ELIXIR, "Tinh Chất Cuồng Nộ", 55, 55, 98);
            Assert.That(exact.Succeeded, Is.True);
            Assert.That(exact.RemainingCoins, Is.EqualTo(0));
            Assert.That(exact.NewOwnedCount, Is.EqualTo(99));

            ShopPurchaseResult shortByOne = shop.EvaluatePurchase(ConsumableItemIds.RAGE_ELIXIR, "Tinh Chất Cuồng Nộ", 55, 54, 0);
            Assert.That(shortByOne.Succeeded, Is.False);
            Assert.That(shortByOne.RemainingCoins, Is.EqualTo(54));
            Assert.That(shortByOne.FeedbackMessage, Is.EqualTo("Không đủ Xu!"));

            ShopPurchaseResult freePromo = shop.EvaluatePurchase(ConsumableItemIds.SENZU_BEAN, "Đậu Thần", 0, 0, 0);
            Assert.That(freePromo.Succeeded, Is.True);
            Assert.That(freePromo.NewOwnedCount, Is.EqualTo(1));

            ShopPurchaseResult fullStack = shop.EvaluatePurchase(ConsumableItemIds.SENZU_BEAN, "Đậu Thần", 30, 1000, 99);
            Assert.That(fullStack.Succeeded, Is.False);
            Assert.That(fullStack.NewOwnedCount, Is.EqualTo(99));
        }

        [Test]
        public void ShopRuleEngine_ValidatePurchaseOrThrow_ThrowsForEveryInvalidCondition()
        {
            ShopRuleEngine shop = new ShopRuleEngine();

            Assert.Throws<InvalidPurchaseException>(() => shop.ValidatePurchaseOrThrow(ConsumableItemIds.NONE, 30, 100, 0));
            Assert.Throws<InvalidPurchaseException>(() => shop.ValidatePurchaseOrThrow(ConsumableItemIds.SENZU_BEAN, -1, 100, 0));
            Assert.Throws<InvalidPurchaseException>(() => shop.ValidatePurchaseOrThrow(ConsumableItemIds.SENZU_BEAN, 30, -10, 0));
            Assert.Throws<InvalidPurchaseException>(() => shop.ValidatePurchaseOrThrow(ConsumableItemIds.SENZU_BEAN, 30, 100, 99));
            Assert.Throws<InvalidPurchaseException>(() => shop.ValidatePurchaseOrThrow(ConsumableItemIds.SENZU_BEAN, 30, 29, 0));

            Assert.DoesNotThrow(() => shop.ValidatePurchaseOrThrow(ConsumableItemIds.RAGE_ELIXIR, 55, 55, 98));
        }
    }
}
