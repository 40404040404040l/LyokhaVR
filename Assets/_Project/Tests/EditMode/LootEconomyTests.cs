using System;
using System.Linq;
using NUnit.Framework;
using UnityEditor;

namespace LyokhaVR.Tests
{
    public sealed class LootEconomyTests
    {
        sealed class FixedRoll : Random
        {
            readonly int roll;public FixedRoll(int value){roll=value;}
            public override int Next(int maximum)=>roll;
        }
        [Test]
        public void WeightedTableHasExactlyTheApprovedProbabilities()
        {
            var counts=Enumerable.Range(0,1000).Select(i=>ContainerLoot.RollKind(new FixedRoll(i))).GroupBy(k=>k).ToDictionary(g=>g.Key,g=>g.Count());
            Assert.That(counts[ItemKind.Bottle],Is.EqualTo(400));Assert.That(counts[ItemKind.PlasticBottle],Is.EqualTo(100));
            Assert.That(counts[ItemKind.Can],Is.EqualTo(200));Assert.That(counts[ItemKind.AluminumCan],Is.EqualTo(100));Assert.That(counts[ItemKind.EnergyCan],Is.EqualTo(40));
            Assert.That(counts[ItemKind.Scrap],Is.EqualTo(50));Assert.That(counts[ItemKind.Battery],Is.EqualTo(50));
            Assert.That(counts[ItemKind.LargeScrap],Is.EqualTo(30));Assert.That(counts[ItemKind.Wallet],Is.EqualTo(20));
            Assert.That(counts[ItemKind.Phone],Is.EqualTo(5));Assert.That(counts[ItemKind.PhoneBox],Is.EqualTo(5));
        }
        [Test]
        public void TrashFoodCanBeStoredDroppedAndEatenAtFullHealthAndCanEndTheGame()
        {
            var config=GameConfig.CreateDefault();config.ContinuousSurvival=true;
            try
            {
                var rules=new GameRules(config);
                foreach(var kind in new[]{ItemKind.TrashApple,ItemKind.TrashBread})
                {
                    var item=rules.SpawnGroundItem(kind).Items[0];Assert.That(rules.PickUp(item.Id).Success,Is.True);
                    Assert.That(rules.Drop(item.Id).Success,Is.True);Assert.That(rules.PickUp(item.Id).Success,Is.True);
                    var eaten=rules.Use(item.Id);Assert.That(eaten.Success,Is.True);Assert.That(eaten.HealthDelta,Is.EqualTo(-1));
                    Assert.That(rules.Use(item.Id).Success,Is.False);Assert.That(rules.State.Inventory,Is.Empty);
                }
                Assert.That(rules.State.Health,Is.EqualTo(3));rules.TickSurvival(180);
                var last=rules.SpawnGroundItem(ItemKind.TrashBread).Items[0];rules.PickUp(last.Id);
                Assert.That(rules.Use(last.Id).Ending,Is.EqualTo(Ending.Health));Assert.That(rules.State.Health,Is.Zero);
            }
            finally{UnityEngine.Object.DestroyImmediate(config);}
        }
        [Test]
        public void WalletAmountBelongsToTheItemAndIsPaidOnlyOnce()
        {
            var config=GameConfig.CreateDefault();config.ContinuousSurvival=true;config.WalletCash=100;config.WalletCashMaximum=300;
            try
            {
                var rules=new GameRules(config,28);var amounts=new System.Collections.Generic.HashSet<int>();
                for(int i=0;i<30;i++)
                {
                    var item=rules.SpawnGroundItem(ItemKind.Wallet).Items[0];amounts.Add(item.WalletCash);Assert.That(item.WalletCash,Is.InRange(100,300));
                    rules.PickUp(item.Id);rules.Drop(item.Id);rules.PickUp(item.Id);int before=rules.State.Cash;
                    Assert.That(rules.ResolveWallet(false).Success,Is.False);rules.Drop(item.Id);
                    Assert.That(rules.TakeWalletCash(item.Id).CashDelta,Is.EqualTo(item.WalletCash));Assert.That(rules.State.Cash,Is.EqualTo(before+item.WalletCash));
                    Assert.That(rules.TakeWalletCash(item.Id).Success,Is.False);rules.ReturnWallet(item.Id,item.OwnerApartment);
                }
                Assert.That(amounts.Count,Is.GreaterThan(15));
            }
            finally{UnityEngine.Object.DestroyImmediate(config);}
        }
        [Test]
        public void ActiveCourtyardPricesMatchTheApprovedEconomyAndBatteryCannotBeSold()
        {
            var config=AssetDatabase.LoadAssetAtPath<GameConfig>("Assets/_Project/Settings/CourtyardConfig.asset");
            Assert.That(config.Find(ItemKind.Bottle).Price,Is.EqualTo(8));Assert.That(config.Find(ItemKind.Can).Price,Is.EqualTo(6));
            Assert.That(config.Find(ItemKind.PlasticBottle).Price,Is.EqualTo(3));Assert.That(config.Find(ItemKind.AluminumCan).Price,Is.EqualTo(12));Assert.That(config.Find(ItemKind.EnergyCan).Price,Is.EqualTo(15));
            Assert.That(config.Find(ItemKind.Scrap).Price,Is.EqualTo(25));Assert.That(config.Find(ItemKind.LargeScrap).Price,Is.EqualTo(180));
            var rules=new GameRules(config);
            foreach(var kind in new[]{ItemKind.Phone,ItemKind.PhoneBox})
            {var item=rules.SpawnGroundItem(kind).Items[0];rules.PickUp(item.Id);Assert.That(rules.SellItem(item.Id).CashDelta,Is.EqualTo(kind==ItemKind.Phone?500:80));}
            var battery=rules.SpawnGroundItem(ItemKind.Battery).Items[0];rules.PickUp(battery.Id);Assert.That(rules.SellItem(battery.Id).Success,Is.False);
            Assert.That(rules.Use(battery.Id).Success,Is.True);
        }
        [Test]
        public void TicketRequiresAvailableBalancePaysOnceAndEndsWithVictory()
        {
            var config=AssetDatabase.LoadAssetAtPath<GameConfig>("Assets/_Project/Settings/CourtyardConfig.asset");
            var rules=new GameRules(config);Assert.That(config.CashGoal,Is.EqualTo(1500));
            Assert.That(rules.BuyTicket().Success,Is.False);Assert.That(rules.State.Ending,Is.EqualTo(Ending.None));
            for(int i=0;i<3;i++){var phone=rules.SpawnGroundItem(ItemKind.Phone).Items[0];rules.PickUp(phone.Id);rules.SellItem(phone.Id);}
            var food=rules.BuyFood();Assert.That(food.Success,Is.True);Assert.That(rules.State.Cash,Is.EqualTo(1460));Assert.That(rules.BuyTicket().Success,Is.False);
            var radio=rules.SpawnGroundItem(ItemKind.LargeScrap).Items[0];rules.PickUp(radio.Id);rules.SellItem(radio.Id);
            var ticket=rules.BuyTicket();Assert.That(ticket.Success,Is.True);Assert.That(ticket.CashDelta,Is.EqualTo(-1500));Assert.That(ticket.Ending,Is.EqualTo(Ending.Ticket));
            Assert.That(rules.State.Cash,Is.EqualTo(140));Assert.That(rules.BuyTicket().Success,Is.False);Assert.That(rules.State.Cash,Is.EqualTo(140));
        }
    }
}
