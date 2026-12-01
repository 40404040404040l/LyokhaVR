using System.Linq;
using NUnit.Framework;
namespace LyokhaVR.Tests
{
    public sealed class WalletReturnTests
    {
        GameConfig config;GameRules rules;
        [SetUp]public void Setup(){config=GameConfig.CreateDefault();config.ContinuousSurvival=true;config.WalletCashMaximum=300;rules=new GameRules(config,802);}
        [TearDown]public void Cleanup(){UnityEngine.Object.DestroyImmediate(config);}
        [Test]public void FullWalletOnlyReturnsToItsNumberAndPaysConfiguredRewardOnceWithoutEndingGame()
        {
            var wallet=rules.SpawnGroundItem(ItemKind.Wallet).Items[0];Assert.That(GameConfig.WalletApartments,Does.Contain(wallet.OwnerApartment));
            int wrong=GameConfig.WalletApartments.First(n=>n!=wallet.OwnerApartment);
            Assert.That(rules.ReturnWallet(wallet.Id,wrong).Success,Is.False);Assert.That(rules.State.GroundItems.ContainsKey(wallet.Id),Is.True);
            var returned=rules.ReturnWallet(wallet.Id,wallet.OwnerApartment);Assert.That(returned.CashDelta,Is.EqualTo(config.WalletReturnReward));Assert.That(returned.Ending,Is.EqualTo(Ending.None));
            Assert.That(rules.State.Cash,Is.EqualTo(config.WalletReturnReward));Assert.That(wallet.WalletReturned,Is.True);
            Assert.That(rules.ReturnWallet(wallet.Id,wallet.OwnerApartment).Success,Is.False);Assert.That(rules.TakeWalletCash(wallet.Id).Success,Is.False);
        }
        [Test]public void PullingMoneyLeavesEmptyWalletWithSameNumberAndNoReturnReward()
        {
            var wallet=rules.SpawnGroundItem(ItemKind.Wallet).Items[0];int apartment=wallet.OwnerApartment;
            var cash=rules.TakeWalletCash(wallet.Id);Assert.That(cash.CashDelta,Is.EqualTo(wallet.WalletCash));Assert.That(wallet.WalletCashTaken,Is.True);
            Assert.That(rules.TakeWalletCash(wallet.Id).Success,Is.False);Assert.That(rules.State.GroundItems[wallet.Id],Is.SameAs(wallet));
            rules.PickUp(wallet.Id);Assert.That(rules.Use(wallet.Id).Success,Is.False);Assert.That(rules.TakeWalletCash(wallet.Id).Success,Is.False);
            rules.Drop(wallet.Id);Assert.That(wallet.OwnerApartment,Is.EqualTo(apartment));Assert.That(wallet.Name,Does.Contain("пустой"));
            Assert.That(rules.ReturnWallet(wallet.Id,apartment).CashDelta,Is.Zero);Assert.That(rules.State.Cash,Is.EqualTo(wallet.WalletCash));
        }
        [Test]public void WalletsKeepIndependentContentsAndCannotBeReturnedWhileInInventory()
        {
            var a=rules.SpawnGroundItem(ItemKind.Wallet).Items[0];var b=rules.SpawnGroundItem(ItemKind.Wallet).Items[0];
            rules.PickUp(a.Id);Assert.That(rules.ReturnWallet(a.Id,a.OwnerApartment).Success,Is.False);
            rules.TakeWalletCash(b.Id);Assert.That(a.WalletCashTaken,Is.False);Assert.That(b.WalletCashTaken,Is.True);
            rules.Drop(a.Id);Assert.That(rules.ReturnWallet(a.Id,a.OwnerApartment).CashDelta,Is.EqualTo(config.WalletReturnReward));
            Assert.That(rules.State.GroundItems.ContainsKey(b.Id),Is.True);
        }
    }
}
