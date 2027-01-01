using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Xml;
using NUnit.Framework;
using NUnit.Framework.Legacy;
using SpaceAge;

namespace UnitTests
{
	[TestFixture]
	public class TMarket : TTest
	{
		public TMarket()
		{			
		}
			
		[SetUp]
		public void SetupOrder()
		{
			this.LoadDefaultGame();
		}

		[TearDown]
		public void TeardownOrder()
		{
			this.ClearGame();
		}

		[Test]
		public void SetupTeardown()
		{
            Assert.That(true);
		}


        [Test]
        public void FindMatchLocal()
        {
            // buy 200 food
            // assert that buys sell orders are in place standing
            // berlin [000005] wants to buy 200 food
            // berlin farms [000008] wants to sell 40 food
            // TODO: this shouldn't be happening, either city or farms are greater need/output not both
            Region region = this.game.Regions["R00001"];
            Market market = region.Market;

            ItemType food = ItemType.All["food"];
            ItemType cash = ItemType.All["cash"];

            ModuleStack buyer = this.game.ModuleStacks["000005"];
            ModuleStack seller = this.game.ModuleStacks["000008"];

            Offer buyOffer = this.game.Offers[EOfferType.BuyItems][food][buyer].GetIndex(0);
            Assert.That(buyOffer.Quantity, Is.EqualTo(200));

            Offer sellOffer = this.game.Offers[EOfferType.SellItems][food][seller].GetIndex(0);
            Assert.That(sellOffer.Quantity, Is.EqualTo(40));

            Offer foundOffer = market.FindMatch(buyOffer);
            Assert.That(foundOffer, Is.Null);

            seller.Owner = Faction.All["2"];
            foundOffer = market.FindMatch(buyOffer);
            // can work only if buyer and seller are from different factions
            Assert.That(foundOffer, Is.EqualTo(sellOffer));
        }

        [Test]
        public void ProcessBuySellItemStack()
        {
            // buy 200 food
            // assert that buys sell orders are in place standing
            // berlin [000005] wants to buy 200 food
            // berlin farms [000008] wants to sell 40 food
            // note: this shouldn't be happening, either city or farms are greater need/output not both
			Region region = this.game.Regions["R00001"];
			Market market = region.Market;

            ItemType food = ItemType.All["food"];
            ItemType cash = ItemType.All["cash"];

            ModuleStack buyer = this.game.ModuleStacks["000005"];
            ModuleStack seller = this.game.ModuleStacks["000008"];

            // changing owner faction so the findMatch will find the seller offer
            seller.Owner = Faction.All["2"];

            // assert existing offers
            this.consoleOutReport("Existing offers", Offer.All, buyer.Owner);
            Assert.That(Offer.All.Count, Is.EqualTo(9));

            Assert.That(seller.ItemStacks[food].Quantity, Is.EqualTo(40));

            Offer buyOffer = this.game.Offers[EOfferType.BuyItems][food][buyer].GetIndex(0);
            Assert.That(buyOffer.Quantity, Is.EqualTo(200));

            Offer sellOffer = this.game.Offers[EOfferType.SellItems][food][seller].GetIndex(0);
            Assert.That(sellOffer.Quantity, Is.EqualTo(40));

            Assert.That(market.PriceList.ContainsKey(food), Is.False, "without prior transaction, pricelist should be empty");
            Assert.That(market.GetPrice(food), Is.EqualTo(0), "with getPrice initiated and no other prices on other markets, price should be set to 0 - any price");

            // market.process
            // assert orders are matched and done
            // assert matched orders are removed
            this.game.Week = 1;

            market.ProcessOffer(this.game.Week, buyOffer);
            Assert.That(buyOffer.Quantity, Is.EqualTo(160));

            Assert.That(this.game.Offers[EOfferType.SellItems][food][seller].Count, Is.EqualTo(0));
            
            // assert items transfers is taking place
            ReceivingItems foodTransfer = (ReceivingItems)buyer.Effects[0];
            Assert.That(foodTransfer.ItemStack.Quantity, Is.EqualTo(40));
            Assert.That(foodTransfer.ItemStack.ItemType, Is.EqualTo(food));

            this.consoleOutReport("food transfer event", foodTransfer, buyer.Owner);

            foodTransfer.Execute(this.game.Week);

            // received
            Assert.That(buyer.ItemStacks[food].Quantity, Is.EqualTo(40));

            // assert prices get updated accordingly
            Assert.That(market.PriceList[food], Is.EqualTo(2));
        }

        [Test]
        public void ProcessOffer_SellQuantityExceedsInventory_ClampsAndDoesNotThrow()
        {
            Region region = this.game.Regions["R00001"];
            Market market = region.Market;
            ItemType food = ItemType.All["food"];
            ModuleStack buyer = this.game.ModuleStacks["000005"];
            ModuleStack seller = this.game.ModuleStacks["000008"];
            seller.Owner = Faction.All["2"];
            seller.ItemStacks.Remove(new ItemStack(food, 30));
            Assert.That(seller.ItemStacks[food].Quantity, Is.EqualTo(10));

            Offer buyOffer = this.game.Offers[EOfferType.BuyItems][food][buyer].GetIndex(0);
            buyOffer.AllQuantity = true;

            Assert.DoesNotThrow(() => market.ProcessOffer(this.game.Week, buyOffer));
            Assert.That(seller.ItemStacks.Quantity(food), Is.EqualTo(0));
            ReceivingItems foodTransfer = (ReceivingItems)buyer.Effects[0];
            Assert.That(foodTransfer.ItemStack.Quantity, Is.EqualTo(10));
        }

        [Test, Ignore("Planetary market (BUY EVERYWHERE) not implemented yet. See engine-wishlist planetary market design.")]
        public void ProcessBuySellItemStackUnlimited()
        {
            // @buy all terran everywhere
            // berlin [000005] wants to sell 20 terrans

            // this should work like this.
            // 1. buy order starts to execute, an offer appear
            // 2. if the order is fullfilled (if it can be fullfilled) it is removed and the 
            //    matching offer is also removed
            // 3. if the order cannot be fullfilled the offer and order stays
            // 4. when the offer is fullfilled at some later point, the order is also removed
            // 5. if the order is removed (like the time has passed, or the order was set only 
            //    for a given week, or the turn has ended and the order didn't appear in next 
            //    turn set of orders) the offer is removed as well
            // 6. if the buy order matched and some sell order was fullfilled both the offer
            //    and the sell order are removed
            Region region = this.game.Regions["R00001"];
            Market market = region.Market;

            ItemType terran = ItemType.All["terran"];
            ItemType cash = ItemType.All["cash"];

            ModuleStack seller1 = this.game.ModuleStacks["000001"]; // note: this is in location of buyer's
            ModuleStack seller2 = this.game.ModuleStacks["000005"]; // note: this is in location other than buyer's
            ModuleStack buyer = this.game.ModuleStacks["000004"];

            Faction buyerFaction = this.game.Factions["2"];

            List<string> testcommands = new List<string>
            {
                "#faction 2",
                "#modulestack 000004",
                "@buy all terran everywhere",
                "#end"
            };

            OrdersReader ordersReader = new OrdersReader(game);
            ordersReader.AssignOrders(testcommands);

            // assert existing offers
            this.consoleOutReport("Existing offers", Offer.All, buyerFaction);
            Assert.That(Offer.All.Count, Is.EqualTo(9));

            // assert buyer and seller are existing and in a single place
            this.consoleOutReport("Location of buy/seller1", buyer.Location.Market, buyerFaction);
            this.consoleOutReport("Location of seller2", seller2.Location.Market, buyerFaction);

            Assert.That(seller1.ItemStacks[terran].Quantity, Is.EqualTo(10));
            Assert.That(seller2.ItemStacks[terran].Quantity, Is.EqualTo(20));

            // assert that buyer has cash
            Assert.That(buyer.ItemStacks[cash].Quantity, Is.EqualTo(300));
            // 300 cash would suffice for 6 terrans at 50 for cash, but we're using bank account anyway

            #region buyer.Execute(this.game.Week);
            BuyOrder order = (BuyOrder)buyer.Orders[0];
            Assert.That(order.AllQuantity);
            Assert.That(order.Repeat < 0);

            order.Execute(this.game.Week);
            this.ProcessMarketBuys(this.game.Week);
            buyer.Orders.RemoveExecuted();
            #endregion

            // assert existing offers
            this.consoleOutReport("Existing offers", Offer.All, buyerFaction);
            Assert.That(seller1.ItemStacks.ContainsKey(terran), Is.False);
            Assert.That(seller2.ItemStacks.ContainsKey(terran), Is.False);

            // there are still only 20 terrans in place (10 already received), the rest is in effects (transferring)
            Assert.That(buyer.ItemStacks[terran].Quantity, Is.EqualTo(20));

            // but the cash is already gone 10 local, 20 other region, transferCost for different regions transaction
            Assert.That(buyer.Owner.Bank.AvailableFunds, Is.EqualTo(20000 - 200 - 20 * 50 - 100));

            Assert.That(buyer.Effects.Count, Is.EqualTo(2));

            // first transfers reached 
            Assert.That(buyer.ItemStacks[terran].Quantity, Is.EqualTo(20));
            // second transfer has still 5 week of duration
            Receiving receivingEffect = (Receiving)buyer.Effects[1];
            Assert.That(receivingEffect.Duration, Is.EqualTo(5));

            // assert remaining offers
            this.consoleOutReport("Location of buyer/seller1", buyer.Location.Market, buyerFaction);
            this.consoleOutReport("Location of seller2", seller2.Location.Market, buyerFaction);
            Assert.That(Offer.All.Count, Is.EqualTo(8)); // two sell offers done, one new buy offer in place

            // TODO: this will require further work to remove possibility to add offers without orders, as of now it works the both ways, which can be useful
            // assert orders are matched and done
            // assert matched orders are removed

            #region buyer.Execute(this.game.Week) - continued2;
            Assert.That(order.Executed);
            Assert.That(buyer.Orders.Count, Is.EqualTo(1));
            buyer.Orders.RemoveExecuted();
            Assert.That(buyer.Orders.Count, Is.EqualTo(1)); // stays the same, because the order is unlimited
            #endregion

            // assert prices get updated accordingly
            Assert.That(buyer.Location.Market.PriceList.ContainsKey(terran));
            Assert.That(seller2.Location.Market.PriceList.ContainsKey(terran));
            Assert.That(buyer.Location.Market.GetPrice(terran), Is.EqualTo(50));
        }

        [Test]
        public void ProcessBuySellModulestack()
        {
            Sequence.Ints.Push(100);
            Sequence.Ints.Push(101);
            Sequence.Ints.Push(102);

            // buy 1 windplant
            // assert that buys sell orders are in place standing
            // market.process
            // assert orders are matched and done
            // assert matched orders are removed
            // assert prices get updated accordingly
            Region region = this.game.Regions["R00001"];
            Market market = region.Market;

            ModuleType windplant = ModuleType.All["wnplnt"];
            ItemType cash = ItemType.All["cash"];

            ModuleStack buyer = this.game.ModuleStacks["000009"];
            ModuleStack seller = this.game.ModuleStacks["000004"];

            // assert existing offers, there should be 9 offers and no windplants offers
            this.consoleOutReport("Existing offers", Offer.All, buyer.Owner);
            Assert.That(Offer.All.Count, Is.EqualTo(9));

            // there should be 10 existing windplants in seller and buyer shouldn't (yet) have any windplants for sale
            Assert.That(buyer.Modules.Count, Is.EqualTo(10));
            Assert.That(seller.HasModuleStacks(windplant), Is.False);

            // setup sell order
            List<string> testcommands = new List<string>
            {
                "#faction 2",
                "#modulestack 000004",
                "sell all wnplnt",
                "#end"
            };

            OrdersReader ordersReader = new OrdersReader(game);
            ordersReader.AssignOrders(testcommands);

            // execute order - should fail, because seller has no windplants
            seller.Orders[0].Execute(this.game.Week);
            Assert.That(seller.Orders[0].Executed, Is.False);

            // add the windplant and execute again, should go, but no sell done, since there is no matching order/offer
            ModuleStack windplantStack = new ModuleStack(seller, seller.Owner, windplant);
            windplantStack.AddModule();
            this.consoleOutReport("seller", seller, seller.Owner);
            Assert.That(seller.HasModuleStacks(windplant));
            seller.Orders[0].Execute(this.game.Week + 1);

            // check if an offer appeared
            Offer sellOffer = this.game.Offers[EOfferType.SellModules][windplant][seller].GetIndex(0);
            Assert.That(sellOffer.AllQuantity);
            Assert.That(seller.Orders[0].Executed, Is.False);

            // setup buy order
            testcommands = new List<string>
            {
                "#faction 1",
                "#modulestack 000009",
                "buy 1 wnplnt",
                "#end"
            };

            ordersReader.AssignOrders(testcommands);

            // execute order - should go through - but there is not enough cash, so it should reach the bank account
            buyer.Orders[0].Execute(this.game.Week + 1);
            this.ProcessMarketBuys(this.game.Week + 1);
            this.consoleOutReport("Buyer", buyer, buyer.Owner);
            this.consoleOutReport("Seller", seller, seller.Owner);

            Assert.That(
                buyer.EventReports[0].Report(buyer.Owner)[0],
                Is.EqualTo("week 2: received wind powerplant [wnplnt] from factory [000004]."));
            Assert.That(
                seller.EventReports[0].Report(seller.Owner)[0],
                Is.EqualTo("week 2: transferred wind powerplant [wnplnt] to Warsaw wind powerplants [000009]."));

            // check if both offers are no longer on the market, and that both orders are marked as executed          
            Assert.That(this.game.Offers[EOfferType.BuyModules][windplant][buyer].Count, Is.EqualTo(0));
            Assert.That(this.game.Offers[EOfferType.SellModules][windplant][seller].Count, Is.EqualTo(0));

            Assert.That(seller.Orders[0].Executed);
            Assert.That(buyer.Orders[0].Executed);

            // check if pricelist got updated
            Assert.That(market.PriceList.ContainsKey(windplant), Is.False, "without prior transaction, pricelist should be empty");
            Assert.That(market.GetPrice(windplant), Is.EqualTo(0), "any-price module trade does not post a list price; GetPrice falls back to catalog nominal");

            // received, factory again has no modulestack
            Assert.That(buyer.Modules.Count, Is.EqualTo(11));
            Assert.That(seller.HasModuleStacks(windplant), Is.False);
        }

        [Test]
        public void ProcessBuySellTechnology()
        {
            // sell ctypln
            // assert that buys sell orders are in place standing
            // market.process
            // assert orders are matched and done
            // assert matched orders are removed
            // assert prices get updated accordingly
            Region region = this.game.Regions["R00002"];
            Market market = region.Market;

            Technology cityPlanning = Technology.All["ctypln"];

            ModuleStack seller = this.game.ModuleStacks["000112"]; 
            ModuleStack buyer1 = this.game.ModuleStacks["000001"]; // same region
            ModuleStack buyer2 = this.game.ModuleStacks["000005"]; // other region and too low price
            
            // assert existing offers, there should be 9 offers and no windplants offers
            this.consoleOutReport("Existing offers", Offer.All, seller.Owner);
            Assert.That(Offer.All.Count, Is.EqualTo(9));

            // there shouldn't be technology in seller nor in buyers 
            Assert.That(buyer1.Technologies.Count, Is.EqualTo(0));
            Assert.That(buyer2.Technologies.Count, Is.EqualTo(0));
            Assert.That(seller.Technologies.Count, Is.EqualTo(0));
            Assert.That(seller.HasTechnology(cityPlanning), Is.False);

            // setup sell order
            List<string> testcommands = new List<string>
            {
                "#faction 2",
                "#modulestack 000112",
                "sell ctypln at 500",
                "#end"
            };

            OrdersReader ordersReader = new OrdersReader(game);
            ordersReader.AssignOrders(testcommands);

            // execute order - should fail, because seller has no technology
            seller.Orders[0].Execute(this.game.Week);
            Assert.That(seller.Orders[0].Executed, Is.False);

            // add the technology and execute again, should go, but no sell done, since there is no matching order/offer
            // the existing one is too low and in bad region
            seller.Technologies.Add(cityPlanning);
            this.consoleOutReport("seller", seller, seller.Owner);
            this.consoleOutReport("seller orders", seller.Orders, seller.Owner);
            Assert.That(seller.HasTechnology(cityPlanning));
            seller.Orders[0].Execute(this.game.Week + 1);

            // check if an offer appeared
            this.consoleOutReport("Existing offers", Offer.All, seller.Owner);
            Offer sellOffer = this.game.Offers[EOfferType.SellTechnologies][cityPlanning][seller].GetIndex(0);
            Assert.That(sellOffer.Technology.Name, Is.EqualTo(cityPlanning.Name));
            Assert.That(seller.Orders[0].Executed, Is.False);

            // change the external buyer to increase the price
            Offer buyer2Offer = this.game.Offers[EOfferType.BuyTechnologies][cityPlanning][buyer2].GetIndex(0);
            buyer2Offer.Price = 600;

            // execute again, should go, but no sell done, since there is no matching order/offer
            // the existing one is in a bad region 
            seller.Orders[0].Execute(this.game.Week + 2);

            // setup buy order
            testcommands = new List<string>
            {
                "#faction 1",
                "#modulestack 000001",
                "buy ctypln at 525",
                "#end"
            };

            ordersReader.AssignOrders(testcommands);

            // execute order - should go through - but there is not enough cash, so it should reach the bank account
            buyer1.Orders[0].Execute(this.game.Week + 3);
            this.ProcessMarketBuys(this.game.Week + 3);
            this.consoleOutReport("Buyer1", buyer1, buyer1.Owner);
            this.consoleOutReport("Seller", seller, seller.Owner);
            this.consoleOutReport("Market", seller.Location.Market, seller.Owner);

            Assert.That(
                buyer1.EventReports[0].Report(buyer1.Owner)[0],
                Is.EqualTo("week 4: received copy of city planning [ctypln] technology from Caste Prime Headquarters [000112]."));
            Assert.That(
                seller.EventReports[0].Report(seller.Owner)[0],
                Is.EqualTo("week 4: copied city planning [ctypln] technology to Warszawa [000001]."));

            // check if both offers are no longer on the market, and that both orders are marked as executed          
            Assert.That(this.game.Offers[EOfferType.BuyTechnologies][cityPlanning][buyer1].Count, Is.EqualTo(0));
            Assert.That(this.game.Offers[EOfferType.SellTechnologies][cityPlanning][seller].Count, Is.EqualTo(0));

            Assert.That(seller.Orders[0].Executed);
            Assert.That(buyer1.Orders[0].Executed);
            // an assert should be there to prove buyer2 not executed order, but there wasn't an order in the first place, 
            // just an auto generated offer

            // check if pricelist got updated
            Console.WriteLine("Pricelist:");
            foreach (NamedType namedType in market.PriceList.Keys)
            {
                Console.WriteLine(namedType.ReportName + " " + market.PriceList[namedType]);
            }
            Assert.That(market.PriceList.ContainsKey(cityPlanning), "with prior transaction, pricelist should have a single entry");
            Assert.That(
                market.GetPrice(cityPlanning),
                Is.EqualTo(500),
                "with getPrice initiated and no other prices on other markets, price should be set to last selling price");

            // received, we have technology in two places now
            Assert.That(buyer1.HasTechnology(cityPlanning));
            Assert.That(buyer2.HasTechnology(cityPlanning), Is.False);
            Assert.That(seller.HasTechnology(cityPlanning));
        }

        [Test]
        public void UpdateRates_SyncsRegionalPriceToGalaxyAverage()
        {
            Region berlin = this.game.Regions["R00001"];
            Region sydney = this.game.Regions["R00002"];
            ItemType food = ItemType.All["food"];

            foreach (Region region in Region.All.Values)
            {
                if (region.Market.PriceList.ContainsKey(food))
                {
                    region.Market.PriceList.Remove(food);
                }
            }
            berlin.Market.AddPrice(food, 4);
            sydney.Market.AddPrice(food, 6);

            this.game.UpdateRates();
            this.game.UpdateRates();

            Assert.That(berlin.Market.PriceList[food], Is.EqualTo(sydney.Market.PriceList[food]));
            Assert.That(berlin.Market.PriceList[food], Is.EqualTo(5).Within(1));
        }

        [Test]
        public void UpdateRates_ReducesDepositRateWhenBalanceHigh()
        {
            Faction player = Faction.All["2"];
            player.Bank.Balance = 6000;
            player.Bank.DepositRate = 0.05;

            this.game.UpdateRates();

            Assert.That(player.Bank.DepositRate, Is.EqualTo(0.045).Within(0.0001));
        }

        [Test]
        public void UpdateRates_IncreasesCreditRateWhenOverdrawn()
        {
            Faction player = Faction.All["2"];
            player.Bank.Balance = -100;
            player.Bank.CreditRate = 0.2;

            this.game.UpdateRates();

            Assert.That(player.Bank.CreditRate, Is.EqualTo(0.205).Within(0.0001));
        }

        [Test]
        public void RefillSettlementBuyOffers_RestoresCityFoodAfterPartialFill()
        {
            ModuleStack berlin = this.game.ModuleStacks["000005"];
            ItemType food = ItemType.All["food"];
            Offer foodBuy = this.game.Offers[EOfferType.BuyItems][food][berlin].GetIndex(0);
            Assert.That(foodBuy.Quantity, Is.EqualTo(200));

            foodBuy.Quantity = 40;
            this.game.GenerateOffers();

            Assert.That(this.game.Offers[EOfferType.BuyItems][food][berlin].GetIndex(0).Quantity, Is.EqualTo(200),
                "city food buy refills to 100 per settlement module (Berlin qty 2)");
        }

        [Test]
        public void RefillSettlementBuyOffers_PreservesStandingBuyPrice()
        {
            ModuleStack berlin = this.game.ModuleStacks["000005"];
            ItemType food = ItemType.All["food"];
            Offer foodBuy = this.game.Offers[EOfferType.BuyItems][food][berlin].GetIndex(0);
            Assert.That(foodBuy.Price, Is.EqualTo(0));

            foodBuy.Quantity = 10;
            this.game.GenerateOffers();

            Offer after = this.game.Offers[EOfferType.BuyItems][food][berlin].GetIndex(0);
            Assert.That(after.Quantity, Is.EqualTo(200));
            Assert.That(after.Price, Is.EqualTo(0));
        }

        [Test]
        public void RefillSettlementBuyOffers_AddsCityModuleBids()
        {
            ModuleStack berlin = this.game.ModuleStacks["000005"];
            ModuleType cargob = ModuleType.All["cargob"];
            Assert.That(this.findModuleBuyOffer(berlin, cargob), Is.Null);

            this.game.GenerateOffers();

            Offer cargobBid = this.findModuleBuyOffer(berlin, cargob);
            Assert.That(cargobBid, Is.Not.Null);
            Assert.That(cargobBid.Quantity, Is.EqualTo(1));
            Assert.That(cargobBid.Price, Is.EqualTo(100));

            ModuleType wnplnt = ModuleType.All["wnplnt"];
            Offer windBid = this.findModuleBuyOffer(berlin, wnplnt);
            Assert.That(windBid, Is.Not.Null);
            Assert.That(windBid.Quantity, Is.EqualTo(5));
            Assert.That(windBid.Price, Is.EqualTo(20));

            ModuleType factry = ModuleType.All["factry"];
            Offer factoryBid = this.findModuleBuyOffer(berlin, factry);
            Assert.That(factoryBid, Is.Not.Null);
            Assert.That(factoryBid.Price, Is.EqualTo(200));
        }

        private Offer findModuleBuyOffer(ModuleStack stack, ModuleType moduleType)
        {
            foreach (Offer offer in Offer.All[stack])
            {
                if (offer.OfferType == EOfferType.BuyModules && offer.ModuleType == moduleType)
                {
                    return offer;
                }
            }
            return null;
        }

        [Test]
        public void ProcessGenerateAutoOffers()
        {
            ModuleStack berlin = this.game.ModuleStacks["000005"];
            ModuleStack farms = this.game.ModuleStacks["000008"];
            ItemType food = ItemType.All["food"];
            ItemType terran = ItemType.All["terran"];
            ItemType iron = ItemType.All["iron"];
            ItemType cash = ItemType.All.Cash;

            Offer standingBuyFood = this.game.Offers[EOfferType.BuyItems][food][berlin].GetIndex(0);
            Assert.That(standingBuyFood.Quantity, Is.EqualTo(200));
            Offer standingSellTerran = this.game.Offers[EOfferType.SellItems][terran][berlin].GetIndex(0);
            Assert.That(standingSellTerran.Quantity, Is.EqualTo(20));
            Assert.That(standingSellTerran.Price, Is.EqualTo(50));
            Offer standingFarmFood = this.game.Offers[EOfferType.SellItems][food][farms].GetIndex(0);
            Assert.That(standingFarmFood.Quantity, Is.EqualTo(40));

            berlin.ItemStacks.Add(new ItemStack(iron, 15));
            berlin.Location.Market.AddPrice(iron, 10);

            this.game.GenerateOffers();

            Assert.That(this.game.Offers[EOfferType.BuyItems][food][berlin].GetIndex(0).Quantity, Is.EqualTo(200));
            Offer terranAfter = this.game.Offers[EOfferType.SellItems][terran][berlin].GetIndex(0);
            Assert.That(terranAfter.Quantity, Is.EqualTo(20));
            Assert.That(terranAfter.Price, Is.EqualTo(50));
            Assert.That(this.game.Offers[EOfferType.SellItems][food][farms].GetIndex(0).Quantity, Is.EqualTo(40));
            Assert.That(this.game.Offers[EOfferType.SellItems][food][berlin].Count, Is.EqualTo(0),
                "city already buying food must not also auto-sell it");
            Assert.That(this.game.Offers[EOfferType.SellItems][cash][berlin].Count, Is.EqualTo(0),
                "cash is not listed for sale");

            Assert.That(this.game.Offers[EOfferType.SellItems][iron][berlin].Count, Is.EqualTo(0),
                "city with an iron buy bid must not also auto-sell iron");
            Offer ironBuy = this.findItemBuyOffer(berlin, iron);
            Assert.That(ironBuy, Is.Not.Null);
            Assert.That(ironBuy.Quantity, Is.EqualTo(50), "Berlin qty 2 city modules refill iron buy to 25 each");
        }

        private Offer findItemBuyOffer(ModuleStack stack, ItemType itemType)
        {
            foreach (Offer offer in Offer.All[stack])
            {
                if (offer.OfferType == EOfferType.BuyItems && offer.ItemType == itemType)
                {
                    return offer;
                }
            }
            return null;
        }

        [Test]
        public void DoNotFindOwnOffer()
        {
            // buy 200 food
            // assert that buys sell orders are in place standing
            // berlin [000005] wants to buy 200 food
            // berlin farms [000008] wants to sell 40 food
            // TODO: this shouldn't be happening, either city or farms are greater need/output not both
            Region region = this.game.Regions["R00001"];
            Market market = region.Market;

            ItemType food = ItemType.All["food"];
            ItemType cash = ItemType.All["cash"];

            ModuleStack buyer = this.game.ModuleStacks["000005"];
            ModuleStack seller = this.game.ModuleStacks["000008"];

            Offer buyOffer = this.game.Offers[EOfferType.BuyItems][food][buyer].GetIndex(0);
            Assert.That(buyOffer.Quantity, Is.EqualTo(200));

            Offer sellOffer = this.game.Offers[EOfferType.SellItems][food][seller].GetIndex(0);
            Assert.That(sellOffer.Quantity, Is.EqualTo(40));

            seller.Owner = buyer.Owner;

            Offer foundOffer = market.FindMatch(buyOffer);
            Assert.That(foundOffer, Is.Null);
        }

		[Test]
		public void AssignBuyOrder()
		{
			Faction testFaction = this.game.Factions["2"];
			ModuleStack testModuleStack = this.game.ModuleStacks["000004"];

			List<string> testcommands = new List<string>
            {
                "#faction 2",
                "#modulestack 000004",
                "buy 5 terran at 5",
                "#end"
            };

            Assert.That(Offer.All.Count, Is.EqualTo(9));

			OrdersReader ordersReader = new OrdersReader(game);
			ordersReader.AssignOrders(testcommands);
            Assert.That(testModuleStack.Orders.Count, Is.EqualTo(1));

            Assert.That(testModuleStack.Orders[0] is BuyOrder);
			BuyOrder buyOrder = (BuyOrder)testModuleStack.Orders[0];
            Assert.That(buyOrder.ItemType, Is.EqualTo(ItemType.All["terran"]));
            Assert.That(buyOrder.Repeat, Is.EqualTo(1));

            Assert.That(Offer.All.Count, Is.EqualTo(9), "assign shouldn't change number of offers");
		}


		[Test]
		public void ExecuteBuyOrder_ImmediateRange()
		{
			this.AssignBuyOrder();

			Faction testFaction = this.game.Factions["2"];
			ModuleStack testModuleStack = this.game.ModuleStacks["000004"];
			Market market = testModuleStack.Location.Market;
			BuyOrder order = (BuyOrder)testModuleStack.Orders[0];
			ItemType terran = ItemType.All["terran"];
			ItemType cash = ItemType.All["cash"];

            // check if the world state changes corretly	
            Assert.That(testModuleStack.ItemStacks[terran].Quantity, Is.EqualTo(10));
            Assert.That(testModuleStack.ItemStacks[cash].Quantity, Is.EqualTo(300));
            Assert.That(testModuleStack.Orders.Count, Is.EqualTo(1));
            Assert.That(order.Executing, Is.False);
            Assert.That(order.Executed, Is.False);
            Assert.That(testModuleStack.Effects.Count, Is.EqualTo(0));
			Console.WriteLine("existing offers");
			List<string> lines = testModuleStack.Location.Market.Report(testFaction);

			foreach (string line in lines)
			{
				Console.WriteLine(line);
			}

            Assert.That(Offer.All[market].Count, Is.EqualTo(4));

			testModuleStack.Execute(this.game.Week);
            Assert.That(testModuleStack.ItemStacks[terran].Quantity, Is.EqualTo(10), "shouldn'teardownOrder execute - offers are to expensive");
            Assert.That(testModuleStack.ItemStacks[cash].Quantity, Is.EqualTo(300));
            Assert.That(testModuleStack.Owner.Bank.AvailableFunds, Is.EqualTo(20000));
            Assert.That(testModuleStack.Orders.Count, Is.EqualTo(1));
            Assert.That(order.Executing, Is.False, "it's immediate, can't be continously executing");
            Assert.That(order.Executed, Is.False, "offer is placed but not completed - not executed");

			Console.WriteLine("existing offers stage 2");
			lines = testModuleStack.Location.Market.Report(testFaction);
			foreach (string line in lines)
			{
				Console.WriteLine(line);
			}

            Assert.That(Offer.All[market].Count, Is.EqualTo(5));


			Offers testOffers = Offer.All[testModuleStack][EOfferType.BuyItems];
            Assert.That(testOffers.Count, Is.EqualTo(1));
			foreach (Offer offer in testOffers)
			{
                Assert.That(offer.Offerent, Is.EqualTo(testModuleStack));
			}

			order.Buy.Price = 50;
			testModuleStack.Execute(this.game.Week);
			this.ProcessMarketBuys(this.game.Week);
            Assert.That(testModuleStack.ItemStacks[terran].Quantity, Is.EqualTo(15));
            Assert.That(testModuleStack.ItemStacks[cash].Quantity, Is.EqualTo(50));
            Assert.That(testModuleStack.Owner.Bank.AvailableFunds, Is.EqualTo(20000));
            Assert.That(testModuleStack.Effects.Count, Is.LessThanOrEqualTo(1));
            Assert.That(Offer.All[market].Count, Is.EqualTo(4));
		}

		[Test]
		public void Execute_RepeatedIdenticalBuy_DoesNotDuplicateOffer()
		{
			ModuleStack buyer = this.game.ModuleStacks["000004"];
			ItemType terran = ItemType.All["terran"];
			int before = Offer.All[buyer][EOfferType.BuyItems][terran].Count;

			BuyOrder first = new BuyOrder(buyer);
			first.Parse("all terran");
			first.Repeat = -1;
			first.Execute(1);

			BuyOrder second = new BuyOrder(buyer);
			second.Parse("all terran");
			second.Repeat = -1;
			second.Execute(1);

			Assert.That(Offer.All[buyer][EOfferType.BuyItems][terran].Count, Is.EqualTo(before + 1));
			Assert.That(second.Buy, Is.SameAs(first.Buy));
		}

		[Test]
		public void Execute_RepeatedIdenticalSell_DoesNotDuplicateOffer()
		{
			ModuleStack seller = this.game.ModuleStacks["000004"];
			ItemType terran = ItemType.All["terran"];
			int before = Offer.All[seller][EOfferType.SellItems][terran].Count;

			SellOrder first = new SellOrder(seller);
			first.Parse("5 terran at 50");
			first.Execute(1);

			SellOrder second = new SellOrder(seller);
			second.Parse("5 terran at 50");
			second.Execute(1);

			Assert.That(Offer.All[seller][EOfferType.SellItems][terran].Count, Is.EqualTo(before + 1));
			Assert.That(second.Sell, Is.SameAs(first.Sell));
		}

		[Test]
		public void LoadXml_DuplicateBuyingNodes_CollapsesToOneOffer()
		{
			ModuleStack buyer = this.game.ModuleStacks["000004"];
			ItemType terran = ItemType.All["terran"];
			int before = Offer.All[buyer][EOfferType.BuyItems][terran].Count;

			XmlDocument doc = new XmlDocument();
			XmlElement holder = doc.CreateElement("modulestack");
			for (int i = 0; i < 3; i++)
			{
				XmlElement buying = doc.CreateElement("buying");
				buying.SetAttribute("item", "terran");
				buying.SetAttribute("quantity", "all");
				buying.SetAttribute("price", "any");
				holder.AppendChild(buying);
			}

			new Offers().LoadXml(holder, buyer.Location.Market, buyer);

			Assert.That(Offer.All[buyer][EOfferType.BuyItems][terran].Count, Is.EqualTo(before + 1));
		}

		[Test]
		public void Execute_LoadedBuyingNodesAndTwoLeftoverBuys_DoesNotDuplicateOffer()
		{
			ModuleStack buyer = this.game.ModuleStacks["000004"];
			ItemType terran = ItemType.All["terran"];
			int before = Offer.All[buyer][EOfferType.BuyItems][terran].Count;

			XmlDocument doc = new XmlDocument();
			XmlElement holder = doc.CreateElement("modulestack");
			for (int i = 0; i < 3; i++)
			{
				XmlElement buying = doc.CreateElement("buying");
				buying.SetAttribute("item", "terran");
				buying.SetAttribute("quantity", "all");
				buying.SetAttribute("price", "any");
				holder.AppendChild(buying);
			}
			new Offers().LoadXml(holder, buyer.Location.Market, buyer);

			for (int i = 0; i < 2; i++)
			{
				BuyOrder leftover = new BuyOrder(buyer);
				leftover.Parse("all terran");
				leftover.Repeat = -1;
			}

			for (int week = 1; week <= 13; week++)
			{
				foreach (Order order in new List<Order>(buyer.Orders))
				{
					BuyOrder buy = order as BuyOrder;
					if (buy != null)
					{
						buy.Execute(week);
					}
				}
			}

			Assert.That(Offer.All[buyer][EOfferType.BuyItems][terran].Count, Is.EqualTo(before + 1));
			int listed = 0;
			foreach (string line in buyer.Location.Market.Report(buyer.Owner))
			{
				if (line.IndexOf("buy all terrans") >= 0 && line.IndexOf(buyer.ReportName) >= 0)
				{
					listed++;
				}
			}
			Assert.That(listed, Is.EqualTo(1), "the same standing buy must appear once on the market");
		}

        [Test]
        public void AssignSellOrder()
        {
            Faction testFaction = this.game.Factions["2"];
            ModuleStack testModuleStack = this.game.ModuleStacks["000004"];

            List<string> testcommands = new List<string>
            {
                "#faction 2",
                "#modulestack 000004",
                "sell 5 terran at 5",
                "#end"
            };

            Assert.That(Offer.All.Count, Is.EqualTo(9));

            OrdersReader ordersReader = new OrdersReader(game);
            ordersReader.AssignOrders(testcommands);
            Assert.That(testModuleStack.Orders.Count, Is.EqualTo(1));

            Assert.That(testModuleStack.Orders[0] is SellOrder);
            SellOrder sellOrder = (SellOrder)testModuleStack.Orders[0];
            Assert.That(sellOrder.ItemType, Is.EqualTo(ItemType.All["terran"]));
            Assert.That(sellOrder.Repeat, Is.EqualTo(1));

            Assert.That(Offer.All.Count, Is.EqualTo(9), "assign shouldn't change number of offers");
        }

		[Test]
		public void SetAllowBank_False_BlocksMarketBuyFromBank()
		{
			ModuleStack buyer = this.game.ModuleStacks["000004"];
			ItemType terran = ItemType.All["terran"];
			ItemType cash = ItemType.All["cash"];
			ModuleStack seller = this.game.ModuleStacks["000001"];
			seller.Owner = this.game.Factions["1"];
			seller.ItemStacks.Add(new ItemStack(terran, 5));
			this.removeSellOffers(seller, terran);
			Offer sellOffer = new Offer(seller.Location.Market, seller, EOfferType.SellItems);
			sellOffer.ItemType = terran;
			sellOffer.Quantity = 5;
			sellOffer.Price = 50;

			buyer.AllowBank = false;
			buyer.ItemStacks.Remove(new ItemStack(cash, buyer.ItemStacks.Quantity(cash)));
			int bankBefore = (int)buyer.Owner.Bank.AvailableFunds;

			BuyOrder buyOrder = new BuyOrder(buyer);
			buyOrder.Parse("5 terran at 50");
			buyOrder.Execute(1);
			this.ProcessMarketBuys(1);

			Assert.That(buyer.ItemStacks.Quantity(terran), Is.EqualTo(10));
			Assert.That(buyer.Owner.Bank.AvailableFunds, Is.EqualTo(bankBefore));
			Assert.That(this.hasEvent(buyer, 1, "BUY failed, not enough cash."), Is.True);
		}

		[Test]
		public void RegionalMarketIndexer_UsesOfferentLocationNotStaleMarketField()
		{
			Region regionA = this.game.Regions["R00001"];
			Region regionB = this.game.Regions["R00002"];
			ModuleStack seller = this.game.ModuleStacks["000008"];
			ItemType food = ItemType.All["food"];
			this.removeSellOffers(seller, food);
			Offer sellOffer = new Offer(regionB.Market, seller, EOfferType.SellItems);
			sellOffer.ItemType = food;
			sellOffer.Quantity = 10;
			sellOffer.Price = 1;

			Assert.That(sellOffer.IsListedInMarket(regionA.Market), Is.True);
			Assert.That(sellOffer.IsListedInMarket(regionB.Market), Is.False);
			Assert.That(Offer.All[regionA.Market].Contains(sellOffer), Is.True);
			Assert.That(Offer.All[regionB.Market].Contains(sellOffer), Is.False);
			Assert.That(regionA.Market.Report(this.game.Factions["2"]).Exists(l => l.Contains("sell 10 units of food")), Is.True);
		}

		[Test]
		public void BuyOrder_Everywhere_StubDoesNotPostOffer()
		{
			ModuleStack buyer = this.game.ModuleStacks["000004"];
			ItemType terran = ItemType.All["terran"];
			int offersBefore = Offer.All[buyer][EOfferType.BuyItems][terran].Count;

			BuyOrder buyOrder = new BuyOrder(buyer);
			buyOrder.Parse("all terran everywhere");
			buyOrder.Execute(1);

			Assert.That(buyOrder.FailedToExecute, Is.True);
			Assert.That(Offer.All[buyer][EOfferType.BuyItems][terran].Count, Is.EqualTo(offersBefore));
			Assert.That(this.hasEvent(buyer, 1, "cross-region market matching is not available"), Is.True);
		}

		[Test]
		public void ParseBuyOrder_AtPlusOne_SetsRelativeOffset()
		{
			ModuleStack buyer = this.game.ModuleStacks["000004"];
			BuyOrder buyOrder = new BuyOrder(buyer);
			buyOrder.Parse("all terran at +1");
			Assert.That(buyOrder.PriceRelative, Is.True);
			Assert.That(buyOrder.PriceOffset, Is.EqualTo(1));
		}

		[Test]
		public void ParseBuyOrder_AtAverage_SetsRelativePrice()
		{
			ModuleStack buyer = this.game.ModuleStacks["000004"];
			BuyOrder buyOrder = new BuyOrder(buyer);
			buyOrder.Parse("all food at average");
			Assert.That(buyOrder.PriceRelative, Is.True);
			Assert.That(buyOrder.PriceOffset, Is.EqualTo(0));
		}

		[Test]
		public void ProcessBuyClearing_TwoEqualBuys_ProRataSplit()
		{
			ItemType terran = ItemType.All["terran"];
			ModuleStack seller = this.game.ModuleStacks["000001"];
			ModuleStack buyerA = this.game.ModuleStacks["000004"];
			ModuleStack buyerB = this.game.ModuleStacks["000112"];
			seller.Owner = this.game.Factions["1"];
			seller.ItemStacks.Remove(new ItemStack(terran, seller.ItemStacks.Quantity(terran)));
			seller.ItemStacks.Add(new ItemStack(terran, 20));
			this.removeSellOffers(seller, terran);
			Offer sellOffer = new Offer(seller.Location.Market, seller, EOfferType.SellItems);
			sellOffer.ItemType = terran;
			sellOffer.Quantity = 20;
			sellOffer.Price = 50;

			BuyOrder buyA = new BuyOrder(buyerA);
			buyA.Parse("all terran");
			buyA.Repeat = -1;
			buyA.Execute(1);

			BuyOrder buyB = new BuyOrder(buyerB);
			buyB.Parse("all terran");
			buyB.Repeat = -1;
			buyB.Execute(1);

			this.ProcessMarketBuys(1);

			int gainA = buyerA.ItemStacks.Quantity(terran) - 10;
			int gainB = buyerB.ItemStacks.Quantity(terran) - 20;
			Assert.That(gainA + gainB, Is.EqualTo(20));
			Assert.That(gainA, Is.GreaterThan(0));
			Assert.That(gainB, Is.GreaterThan(0));
		}

		[Test]
		public void ProcessBuyClearing_HigherBidWins()
		{
			ItemType terran = ItemType.All["terran"];
			ModuleStack seller = this.game.ModuleStacks["000001"];
			ModuleStack buyerA = this.game.ModuleStacks["000004"];
			ModuleStack buyerB = this.game.ModuleStacks["000112"];
			Market market = seller.Location.Market;
			market.AddPrice(terran, 50);
			seller.Owner = this.game.Factions["1"];
			seller.ItemStacks.Remove(new ItemStack(terran, seller.ItemStacks.Quantity(terran)));
			seller.ItemStacks.Add(new ItemStack(terran, 20));
			this.removeSellOffers(seller, terran);
			Offer sellOffer = new Offer(market, seller, EOfferType.SellItems);
			sellOffer.ItemType = terran;
			sellOffer.Quantity = 20;
			sellOffer.Price = 50;

			BuyOrder buyA = new BuyOrder(buyerA);
			buyA.Parse("all terran");
			buyA.Repeat = -1;
			buyA.Execute(1);

			BuyOrder buyB = new BuyOrder(buyerB);
			buyB.Parse("all terran at +1");
			buyB.Repeat = -1;
			buyB.Execute(1);

			this.ProcessMarketBuys(1);

			Assert.That(buyerA.ItemStacks.Quantity(terran), Is.EqualTo(10));
			Assert.That(buyerB.ItemStacks.Quantity(terran), Is.EqualTo(40));
		}

		[Test]
		public void ParseBuyOrder_ZeroPrice_Throws()
		{
			ModuleStack buyer = this.game.ModuleStacks["000004"];
			BuyOrder buyOrder = new BuyOrder(buyer);
			Assert.Throws<Exception>(() => buyOrder.Parse("5 food at 0"));
		}

		[Test]
		public void ParseBuyOrder_NegativePrice_Throws()
		{
			ModuleStack buyer = this.game.ModuleStacks["000004"];
			BuyOrder buyOrder = new BuyOrder(buyer);
			Assert.Throws<Exception>(() => buyOrder.Parse("5 food at -3"));
		}

		[Test]
		public void Trade_OutlierSellPrice_DoesNotUpdateRegionalList()
		{
			Region region = this.game.Regions["R00001"];
			ItemType food = ItemType.All["food"];
			ModuleStack buyer = this.game.ModuleStacks["000005"];
			ModuleStack seller = this.game.ModuleStacks["000008"];
			seller.Owner = Faction.All["2"];

			foreach (Region other in Region.All.Values)
			{
				if (other.Market.PriceList.ContainsKey(food))
				{
					other.Market.PriceList.Remove(food);
				}
			}
			region.Market.AddPrice(food, 10);

			this.removeSellOffers(seller, food);
			Offer sellOffer = new Offer(region.Market, seller, EOfferType.SellItems);
			sellOffer.ItemType = food;
			sellOffer.Quantity = 5;
			sellOffer.Price = 10000;

			BuyOrder buyOrder = new BuyOrder(buyer);
			buyOrder.Parse("5 food at 10000");
			buyOrder.Execute(1);
			this.ProcessMarketBuys(1);

			Assert.That(region.Market.PriceList[food], Is.EqualTo(10));
		}

		[Test]
		public void Trade_NormalSellPrice_UpdatesRegionalList()
		{
			Region region = this.game.Regions["R00001"];
			ItemType food = ItemType.All["food"];
			ModuleStack buyer = this.game.ModuleStacks["000005"];
			ModuleStack seller = this.game.ModuleStacks["000008"];
			seller.Owner = Faction.All["2"];

			foreach (Region other in Region.All.Values)
			{
				if (other.Market.PriceList.ContainsKey(food))
				{
					other.Market.PriceList.Remove(food);
				}
			}
			region.Market.AddPrice(food, 10);

			this.removeSellOffers(seller, food);
			Offer sellOffer = new Offer(region.Market, seller, EOfferType.SellItems);
			sellOffer.ItemType = food;
			sellOffer.Quantity = 5;
			sellOffer.Price = 12;

			BuyOrder buyOrder = new BuyOrder(buyer);
			buyOrder.Parse("5 food at 12");
			buyOrder.Execute(1);
			this.ProcessMarketBuys(1);

			Assert.That(region.Market.PriceList[food], Is.EqualTo(12));
		}

		[Test]
		public void UpdateRates_OfferPressureDriftsDownTowardModerateLowBid()
		{
			Region berlin = this.game.Regions["R00001"];
			ItemType food = ItemType.All["food"];
			ModuleStack buyer = this.game.ModuleStacks["000005"];

			foreach (Region region in Region.All.Values)
			{
				if (region.Market.PriceList.ContainsKey(food))
				{
					region.Market.PriceList.Remove(food);
				}
			}
			berlin.Market.AddPrice(food, 10);

			Offer buyOffer = new Offer(berlin.Market, buyer, EOfferType.BuyItems);
			buyOffer.ItemType = food;
			buyOffer.Price = 8;
			buyOffer.Quantity = 100;
			Offer.All.ReuseEquivalent(buyOffer);

			this.game.UpdateRates();

			Assert.That(berlin.Market.PriceList[food], Is.EqualTo(9));
		}

		[Test]
		public void UpdateRates_ExtremeLowBidIgnoredForDrift()
		{
			Region berlin = this.game.Regions["R00001"];
			ItemType food = ItemType.All["food"];
			ModuleStack buyer = this.game.ModuleStacks["000005"];

			foreach (Region region in Region.All.Values)
			{
				if (region.Market.PriceList.ContainsKey(food))
				{
					region.Market.PriceList.Remove(food);
				}
			}
			berlin.Market.AddPrice(food, 100);

			Offer buyOffer = new Offer(berlin.Market, buyer, EOfferType.BuyItems);
			buyOffer.ItemType = food;
			buyOffer.Price = 1;
			buyOffer.Quantity = 100;
			Offer.All.ReuseEquivalent(buyOffer);

			this.game.UpdateRates();

			Assert.That(berlin.Market.PriceList[food], Is.EqualTo(100));
		}

		[Test]
		public void UpdateRates_ModerateHighSellDriftsUp()
		{
			Region berlin = this.game.Regions["R00001"];
			ItemType food = ItemType.All["food"];
			ModuleStack seller = this.game.ModuleStacks["000008"];
			seller.Owner = Faction.All["2"];

			foreach (Region region in Region.All.Values)
			{
				if (region.Market.PriceList.ContainsKey(food))
				{
					region.Market.PriceList.Remove(food);
				}
			}
			berlin.Market.AddPrice(food, 10);

			this.removeSellOffers(seller, food);
			Offer sellOffer = new Offer(berlin.Market, seller, EOfferType.SellItems);
			sellOffer.ItemType = food;
			sellOffer.Quantity = 5;
			sellOffer.Price = 12;
			Offer.All.ReuseEquivalent(sellOffer);

			this.game.UpdateRates();

			Assert.That(berlin.Market.PriceList[food], Is.EqualTo(11));
		}

		[Test]
		public void UpdateRates_OutlierHighSellIgnoredForDrift()
		{
			Region berlin = this.game.Regions["R00001"];
			ItemType food = ItemType.All["food"];
			ModuleStack seller = this.game.ModuleStacks["000008"];
			seller.Owner = Faction.All["2"];

			foreach (Region region in Region.All.Values)
			{
				if (region.Market.PriceList.ContainsKey(food))
				{
					region.Market.PriceList.Remove(food);
				}
			}
			berlin.Market.AddPrice(food, 10);

			this.removeSellOffers(seller, food);
			Offer sellOffer = new Offer(berlin.Market, seller, EOfferType.SellItems);
			sellOffer.ItemType = food;
			sellOffer.Quantity = 1;
			sellOffer.Price = 500;
			Offer.All.ReuseEquivalent(sellOffer);

			this.game.UpdateRates();

			Assert.That(berlin.Market.PriceList[food], Is.EqualTo(10));
		}

		private void removeSellOffers(ModuleStack seller, ItemType itemType)
		{
			Offers toRemove = new Offers();
			foreach (Offer offer in Offer.All[seller])
			{
				if (offer.OfferType == EOfferType.SellItems && offer.ItemType == itemType)
				{
					toRemove.Add(offer);
				}
			}
			foreach (Offer offer in toRemove)
			{
				Offer.All.Remove(offer);
			}
		}

		private bool hasEvent(ModuleStack stack, int week, string text)
		{
			foreach (EventReport eventReport in stack.EventReports)
			{
				if (eventReport.Week == week && eventReport.Description.IndexOf(text) >= 0)
				{
					return true;
				}
			}
			return false;
		}

        // prices changes

		private DeliveringPurchase executeCrossRegionTerranBuy(out ModuleStack buyer, out double bankBeforeCancel)
		{
			ItemType terran = ItemType.All["terran"];
			ModuleStack sellerLocal = this.game.ModuleStacks["000001"];
			ModuleStack sellerRemote = this.game.ModuleStacks["000005"];
			buyer = this.game.ModuleStacks["000004"];
			sellerLocal.ItemStacks.Remove(new ItemStack(terran, sellerLocal.ItemStacks[terran].Quantity));
			foreach (Offer offer in Offer.All[EOfferType.SellItems][terran][sellerLocal])
			{
				Offer.All.Remove(offer);
			}

			List<string> testcommands = new List<string>
			{
				"#faction 2",
				"#modulestack 000004",
				"@buy all terran everywhere",
				"#end"
			};
			OrdersReader ordersReader = new OrdersReader(this.game);
			ordersReader.AssignOrders(testcommands);

			BuyOrder order = (BuyOrder)buyer.Orders[0];
			order.Execute(this.game.Week);
			this.ProcessMarketBuys(this.game.Week);

			DeliveringPurchase delivery = null;
			foreach (Effect effect in buyer.Effects)
			{
				delivery = effect as DeliveringPurchase;
				if (delivery != null)
				{
					break;
				}
			}
			Assert.That(delivery, Is.Not.Null);
			Assert.That(sellerRemote.ItemStacks.ContainsKey(terran), Is.False);
			bankBeforeCancel = buyer.Owner.Bank.AvailableFunds;
			return delivery;
		}

		[Test, Ignore("Planetary market (cross-region BUY) not implemented yet. See engine-wishlist planetary market design.")]
		public void BuyCancel_PendingCrossRegionDelivery_RefundsEightyPercentAndReturnsGoods()
		{
			ModuleStack buyer;
			double bankBeforeCancel;
			ModuleStack sellerRemote = this.game.ModuleStacks["000005"];
			DeliveringPurchase delivery = this.executeCrossRegionTerranBuy(out buyer, out bankBeforeCancel);
			int expectedRefund = (int)Math.Floor(delivery.PurchaseValue * DeliveringPurchase.CancelRefundRatio);
			ItemType cash = ItemType.All["cash"];
			sellerRemote.ItemStacks.Remove(ItemStack.Cash(sellerRemote.ItemStacks.Quantity(cash)));
			double sellerBankBeforeCancel = sellerRemote.Owner.Bank.Balance;

			List<string> testcommands = new List<string>
			{
				"#faction 2",
				"#modulestack 000004",
				"buy cancel",
				"#end"
			};
			OrdersReader ordersReader = new OrdersReader(this.game);
			ordersReader.AssignOrders(testcommands);
			BuyOrder cancelOrder = (BuyOrder)buyer.Orders[1];
			Assert.That(cancelOrder.CancelMode);
			cancelOrder.Execute(this.game.Week);

			Assert.That(buyer.Effects.FindAll(effect => effect is DeliveringPurchase).Count, Is.EqualTo(0));
			Assert.That(buyer.Owner.Bank.AvailableFunds, Is.EqualTo(bankBeforeCancel + expectedRefund));
			Assert.That(expectedRefund, Is.EqualTo(800));
			Assert.That(delivery.TransferCost, Is.EqualTo(100));
			Assert.That(sellerRemote.Owner.Bank.Balance, Is.EqualTo(sellerBankBeforeCancel - expectedRefund));

			DeliveringPurchase returnDelivery = null;
			foreach (Effect effect in sellerRemote.Effects)
			{
				returnDelivery = effect as DeliveringPurchase;
				if (returnDelivery != null)
				{
					break;
				}
			}
			Assert.That(returnDelivery, Is.Not.Null);
			Assert.That(returnDelivery.IsReturn);
			Assert.That(returnDelivery.PurchaseValue, Is.EqualTo(0));
			Assert.That(returnDelivery.ItemStack.Quantity, Is.EqualTo(20));
			Assert.That(sellerRemote.ItemStacks.ContainsKey(ItemType.All["terran"]), Is.False);
		}

		[Test, Ignore("Planetary market (cross-region BUY) not implemented yet. See engine-wishlist planetary market design.")]
		public void Move_Starts_CancelsPendingCrossRegionDeliveryWithEightyPercentRefund()
		{
			ItemType terran = ItemType.All["terran"];
			ModuleStack buyer = this.game.ModuleStacks["100001"];
			ModuleStack sellerLocal = this.game.ModuleStacks["000005"];
			ModuleStack sellerRemote = this.game.ModuleStacks["000001"];
			sellerLocal.ItemStacks.Remove(new ItemStack(terran, sellerLocal.ItemStacks[terran].Quantity));
			foreach (Offer offer in Offer.All[EOfferType.SellItems][terran][sellerLocal])
			{
				Offer.All.Remove(offer);
			}

			List<string> testcommands = new List<string>
			{
				"#faction 2",
				"#modulestack 100001",
				"@buy all terran everywhere",
				"#end"
			};
			OrdersReader ordersReader = new OrdersReader(this.game);
			ordersReader.AssignOrders(testcommands);
			BuyOrder buyOrder = (BuyOrder)buyer.Orders[0];
			buyOrder.Execute(this.game.Week);
			this.ProcessMarketBuys(this.game.Week);

			DeliveringPurchase delivery = null;
			foreach (Effect effect in buyer.Effects)
			{
				delivery = effect as DeliveringPurchase;
				if (delivery != null)
				{
					break;
				}
			}
			Assert.That(delivery, Is.Not.Null);
			Assert.That(sellerRemote.ItemStacks.ContainsKey(terran), Is.False);
			double bankBeforeMove = buyer.Owner.Bank.AvailableFunds;
			int expectedRefund = (int)Math.Floor(delivery.PurchaseValue * DeliveringPurchase.CancelRefundRatio);

			testcommands = new List<string>
			{
				"#faction 2",
				"#modulestack 100001",
				"move R00002",
				"#end"
			};
			ordersReader.AssignOrders(testcommands);
			MoveOrder moveOrder = (MoveOrder)buyer.Orders[1];
			buyer.ExecutedLongOrder = false;
			buyer.Orders.Execute(this.game.Week);

			Assert.That(buyer.Effects.FindAll(effect => effect is DeliveringPurchase).Count, Is.EqualTo(0));
			Assert.That(buyer.Owner.Bank.AvailableFunds, Is.EqualTo(bankBeforeMove + expectedRefund));
			Assert.That(moveOrder.Executing, Is.True);

			DeliveringPurchase returnDelivery = null;
			foreach (Effect effect in sellerRemote.Effects)
			{
				returnDelivery = effect as DeliveringPurchase;
				if (returnDelivery != null)
				{
					break;
				}
			}
			Assert.That(returnDelivery, Is.Not.Null);
			Assert.That(returnDelivery.IsReturn);
		}

		[Test, Ignore("Planetary market (BUY IN region) not implemented yet. See engine-wishlist planetary market design.")]
		public void BuyInRegion_MatchesOnlySpecifiedRegion()
		{
			ItemType terran = ItemType.All["terran"];
			ModuleStack buyer = this.game.ModuleStacks["000004"];
			ModuleStack sellerBerlin = this.game.ModuleStacks["000005"];
			ModuleStack sellerWarsaw = this.game.ModuleStacks["000001"];
			foreach (Offer offer in Offer.All[EOfferType.SellItems][terran][sellerWarsaw])
			{
				Offer.All.Remove(offer);
			}

			List<string> testcommands = new List<string>
			{
				"#faction 2",
				"#modulestack 000004",
				"@buy all terran in R00001",
				"#end"
			};
			OrdersReader ordersReader = new OrdersReader(this.game);
			ordersReader.AssignOrders(testcommands);

			BuyOrder order = (BuyOrder)buyer.Orders[0];
			Assert.That(order.BuyInRegion.Name, Is.EqualTo("R00001"));
			order.Execute(this.game.Week);
			this.ProcessMarketBuys(this.game.Week);

			Assert.That(sellerBerlin.ItemStacks.ContainsKey(terran), Is.False);
			Assert.That(sellerWarsaw.ItemStacks.ContainsKey(terran), Is.True);
			DeliveringPurchase delivery = null;
			foreach (Effect effect in buyer.Effects)
			{
				delivery = effect as DeliveringPurchase;
				if (delivery != null)
				{
					break;
				}
			}
			Assert.That(delivery, Is.Not.Null);
			Assert.That(delivery.SellerStack.Name, Is.EqualTo("000005"));
		}

		[Test]
		public void SellerMove_DestroyReturnShipmentInTransit()
		{
			ModuleStack seller = this.game.ModuleStacks["100001"];
			ModuleStack buyer = this.game.ModuleStacks["000004"];
			ItemType terran = ItemType.All["terran"];
			int terransBefore = seller.ItemStacks.Quantity(terran);
			ItemStack returningTerrans = new ItemStack(terran, 5);
			DeliveringPurchase returnDelivery = new DeliveringPurchase(
				seller,
				buyer,
				seller,
				returningTerrans,
				0,
				0,
				(Region)seller.Location,
				4,
				true);
			returnDelivery.Execute(this.game.Week);

			List<string> testcommands = new List<string>
			{
				"#faction 2",
				"#modulestack 100001",
				"move R00002",
				"#end"
			};
			OrdersReader ordersReader = new OrdersReader(this.game);
			ordersReader.AssignOrders(testcommands);
			MoveOrder moveOrder = (MoveOrder)seller.Orders[0];
			seller.ExecutedLongOrder = false;
			seller.Orders.Execute(this.game.Week);

			Assert.That(seller.Effects.FindAll(effect => effect is DeliveringPurchase).Count, Is.EqualTo(0));
			Assert.That(moveOrder.Executing, Is.True);
			Assert.That(seller.ItemStacks.Quantity(terran), Is.EqualTo(terransBefore));
		}
	}

	[TestFixture]
	public class TContract : TTest
	{
		[SetUp]
		public void Setup()
		{
			this.LoadDefaultGame();
		}

		[TearDown]
		public void Teardown()
		{
			this.game.Week = 1;
			this.ClearGame();
		}

		[Test]
		public void SetupTeardown()
		{
			Assert.That(true);
		}

		private Contract Publish(string name, string locationName, string receiverName)
		{
			GiveModuleTrigger trigger = new GiveModuleTrigger(
				1,
				ModuleType.All["inftry"],
				ModuleStack.All[receiverName]);
			return new Contract(
				name,
				Region.All[locationName],
				Faction.All["1"],
				trigger,
				Technology.All["rckter"]);
		}

		private ModuleStack CreateInfantry(string name, Faction owner, IHolder parent, int quantity)
		{
			ModuleStack infantry = new ModuleStack(parent, owner, ModuleType.All["inftry"], name);
			infantry.AddModules(quantity);
			return infantry;
		}

		[Test]
		public void Parse_CreateAndWithdraw()
		{
			List<string> commands = new List<string>
			{
				"#faction 1",
				"CONTRACT R00002 give 1 inftry to 000001 REWARD rckter technology",
				"#end"
			};
			OrdersReader reader = new OrdersReader(this.game);
			reader.AssignOrders(commands);

			ContractOrder create = (ContractOrder)Faction.All["1"].Orders[0];
			Assert.That(create.IsWithdraw, Is.False);
			Assert.That(create.Location.Name, Is.EqualTo("R00002"));
			Assert.That(create.Quantity, Is.EqualTo(1));
			Assert.That(create.ModuleType.Name, Is.EqualTo("inftry"));
			Assert.That(create.Receiver.Name, Is.EqualTo("000001"));
			Assert.That(create.RewardTechnology.Name, Is.EqualTo("rckter"));
			Assert.That(create.AllowedBetweenTurns, Is.True);

			create.Execute(1);
			Assert.That(create.Executed, Is.True);
			Assert.That(Contract.All.Count, Is.EqualTo(1));
			string contractName = Contract.All[0].Name;
			Assert.That(contractName.StartsWith(Contract.NamePrefix), Is.True);
			Assert.That(contractName.Length, Is.EqualTo(NamedObject.MaxNameLength));
			Assert.That(Contract.All[0].CreatedThisSession, Is.True);

			List<string> withdrawCommands = new List<string>
			{
				"#faction 1",
				"contract " + contractName + " WITHDRAW",
				"#end"
			};
			reader.AssignOrders(withdrawCommands);
			ContractOrder withdraw = (ContractOrder)Faction.All["1"].Orders[Faction.All["1"].Orders.Count - 1];
			Assert.That(withdraw.IsWithdraw, Is.True);
			Assert.That(withdraw.ContractName, Is.EqualTo(contractName));

			withdraw.Execute(1);
			Assert.That(withdraw.Executed, Is.True);
			Assert.That(Contract.All.Count, Is.EqualTo(0));
		}

		[Test]
		public void Parse_CreateGiveContract_ItemsReward()
		{
			List<string> commands = new List<string>
			{
				"#faction 1",
				"CONTRACT CT0040 R00002 GIVE 1 inftry TO 000001 REWARD items 10 terran 20 food",
				"#end"
			};
			OrdersReader reader = new OrdersReader(this.game);
			reader.AssignOrders(commands);

			ContractOrder create = (ContractOrder)Faction.All["1"].Orders[0];
			Assert.That(create.ContractName, Is.EqualTo("CT0040"));
			Assert.That(create.RewardItems.Count, Is.EqualTo(2));
			Assert.That(create.RewardItems[ItemType.All["terran"]].Quantity, Is.EqualTo(10));
			Assert.That(create.RewardItems[ItemType.All["food"]].Quantity, Is.EqualTo(20));

			create.Execute(1);
			Contract contract = Contract.All["CT0040"];
			Assert.That(contract.RewardItems[ItemType.All["terran"]].Quantity, Is.EqualTo(10));
			Assert.That(contract.RewardItems[ItemType.All["food"]].Quantity, Is.EqualTo(20));
		}

		[Test]
		public void Parse_RejectsUnknownLocation()
		{
			List<string> commands = new List<string>
			{
				"#faction 1",
				"contract R99999 give 1 inftry to 000001 reward rckter technology",
				"#end"
			};
			OrdersReader reader = new OrdersReader(this.game);
			Assert.Throws<Exception>(() => reader.AssignOrders(commands));
		}

		[Test]
		public void XmlRoundTrip_PersistsOpenContract()
		{
			this.Publish("CT0001", "R00002", "000001");
			GiveModuleTrigger trigger = (GiveModuleTrigger)Contract.All["CT0001"].Trigger;
			int baseline = trigger.Baseline;

			string testdir = Directory.GetCurrentDirectory();
			string testfile = "gameout.contracts.xml";
			this.dataFile.SaveGame(testdir, testfile);

			XmlDocument saved = new XmlDocument();
			saved.Load(Path.Combine(testdir, testfile));
			XmlElement elContract = (XmlElement)saved.SelectSingleNode("/game/contracts/contract[@name='CT0001']");
			Assert.That(elContract, Is.Not.Null);
			Assert.That(elContract.GetAttribute("location"), Is.EqualTo("R00002"));
			Assert.That(elContract.GetAttribute("issuer"), Is.EqualTo("1"));
			Assert.That(elContract.GetAttribute("trigger"), Is.EqualTo("give-module"));
			Assert.That(elContract.GetAttribute("quantity"), Is.EqualTo("1"));
			Assert.That(elContract.GetAttribute("module"), Is.EqualTo("inftry"));
			Assert.That(elContract.GetAttribute("receiver"), Is.EqualTo("000001"));
			Assert.That(elContract.GetAttribute("reward-type"), Is.EqualTo("technology"));
			Assert.That(elContract.GetAttribute("reward"), Is.EqualTo("rckter"));
			Assert.That(elContract.GetAttribute("baseline"), Is.EqualTo(baseline.ToString()));

			this.game.ClearDictionaries();
			this.game = null;
			this.dataFile = null;

			this.dataFile = new DataFile(testdir);
			this.dataFile.LoadGameDocument(testdir, testfile);
			this.dataFile.LoadConfiguration(testdir);
			this.dataFile.LoadFactions();
			this.dataFile.LoadGalaxy();
			this.dataFile.LoadContracts();
			this.game = this.dataFile.Game;

			Assert.That(Contract.All.Count, Is.EqualTo(1));
			Contract loaded = Contract.All["CT0001"];
			Assert.That(loaded, Is.Not.Null);
			Assert.That(loaded.Location.Name, Is.EqualTo("R00002"));
			Assert.That(loaded.Issuer.Name, Is.EqualTo("1"));
			Assert.That(loaded.RewardTechnology.Name, Is.EqualTo("rckter"));
			GiveModuleTrigger loadedTrigger = (GiveModuleTrigger)loaded.Trigger;
			Assert.That(loadedTrigger.Quantity, Is.EqualTo(1));
			Assert.That(loadedTrigger.ModuleType.Name, Is.EqualTo("inftry"));
			Assert.That(loadedTrigger.Receiver.Name, Is.EqualTo("000001"));
			Assert.That(loadedTrigger.Baseline, Is.EqualTo(baseline));
			Assert.That(loaded.CreatedThisSession, Is.False);
		}

		[Test]
		public void Transfer_FirstGiverReceivesRckterAndRemovesContract()
		{
			this.Publish("CT0001", "R00002", "000001");
			Faction player = Faction.All["2"];
			ModuleStack infantry = this.CreateInfantry("i99901", player, Region.All["R00002"], 2);
			ModuleStack city = ModuleStack.All["000001"];

			TransferOrder first = new TransferOrder(infantry, city, ModuleType.All["inftry"], 1, 0);
			first.Execute(1);
			Assert.That(first.Executed, Is.True);

			Contract.All.Evaluate(1);
			Assert.That(Contract.All.Count, Is.EqualTo(0));
			Assert.That(infantry.Technologies.Contains("rckter"), Is.False, "inftry has no technology capacity");
			Assert.That(ModuleStack.All["000112"].Technologies.Contains("rckter"), Is.True);
			Assert.That(player.TechnologiesToShow.Contains("rckter"), Is.True);
			Assert.That(player.TechnologiesSeen.Contains("rckter"), Is.False);

			TransferOrder second = new TransferOrder(infantry, city, ModuleType.All["inftry"], 1, 0);
			second.Execute(1);
			Contract.All.Evaluate(1);
			Assert.That(Contract.All.Count, Is.EqualTo(0));
			Assert.That(player.TechnologiesToShow.Count, Is.EqualTo(1));
			Assert.That(player.TechnologiesSeen.Count, Is.EqualTo(0));
		}

		[Test]
		public void Evaluate_DoesNothingWhenCountUnchanged()
		{
			this.Publish("CT0001", "R00002", "000001");
			Faction player = Faction.All["2"];

			Contract.All.Evaluate(1);

			Assert.That(Contract.All.Count, Is.EqualTo(1));
			Assert.That(player.TechnologiesSeen.Contains("rckter"), Is.False);
			Assert.That(player.TechnologiesToShow.Contains("rckter"), Is.False);
		}

		[Test]
		public void Transfer_IgnoresIssuerSelfMove()
		{
			this.Publish("CT0001", "R00002", "000001");
			Faction npc = Faction.All["1"];
			ModuleStack infantry = this.CreateInfantry("i99902", npc, Region.All["R00002"], 1);

			TransferOrder order = new TransferOrder(infantry, ModuleStack.All["000001"], ModuleType.All["inftry"], 1, 0);
			order.Execute(1);
			Contract.All.Evaluate(1);

			Assert.That(Contract.All.Count, Is.EqualTo(1));
			Assert.That(npc.TechnologiesSeen.Contains("rckter"), Is.False);
		}

		[Test]
		public void UseFor_SameTypeParentTransfersAndCompletesContract()
		{
			Sequence.Ints.Push(201);
			Sequence.Ints.Push(200);

			ModuleStack factory = ModuleStack.All["000004"];
			factory.Technologies.Add(Technology.All["frminf"]);
			ModuleStack garrison = this.CreateInfantry("g99902", Faction.All["1"], Region.All["R00002"], 1);
			this.Publish("CT0002", "R00002", "g99902");

			UseOrder use = new UseOrder(factory);
			use.Parse("frminf for g99902");
			use.DurationInitial = 1;
			use.Execute(1);

			Assert.That(use.Executed, Is.True);
			Assert.That(garrison.Quantity, Is.EqualTo(2));
			Assert.That(ModuleStack.All.ContainsKey("g99902"), Is.True, "contract garrison id remains registered after merge-in delivery");

			Contract.All.Evaluate(1);
			Assert.That(Contract.All.Count, Is.EqualTo(0));
			Assert.That(factory.Technologies.Contains("rckter"), Is.False, "factory is already over technology capacity");
			Assert.That(ModuleStack.All["000112"].Technologies.Contains("rckter"), Is.True, "overflow copy lands on Caste Prime Headquarters");
			Assert.That(garrison.Technologies.Contains("rckter"), Is.False);
			Assert.That(Faction.All["2"].TechnologiesToShow.Contains("rckter"), Is.True);
			Assert.That(Faction.All["2"].TechnologiesSeen.Contains("rckter"), Is.False);
		}

		[Test]
		public void ReceiveTechnologyCopy_WhenStartIsFull_HostsOnSameOwnerCityBeforeNestedHeadquarters()
		{
			Faction owner = Faction.All["2"];
			Region region = Region.All["R10009"];
			ModuleStack city = new ModuleStack(region, owner, ModuleType.All["city"], "c90001");
			city.AddModule();
			ModuleStack headquarters = new ModuleStack(city, owner, ModuleType.All["corphq"], "h90001");
			headquarters.AddModule();
			ModuleStack barracks = new ModuleStack(city, owner, ModuleType.All["barrck"], "b90001");
			barracks.AddModule();
			barracks.Technologies.Add(Technology.All["frminf"]);

			barracks.ReceiveTechnologyCopy(
				Technology.All["rckter"],
				1,
				"received copy of rocket launcher production [rckter] technology.");

			Assert.That(barracks.Technologies.Contains("rckter"), Is.False);
			Assert.That(headquarters.Technologies.Contains("rckter"), Is.False);
			Assert.That(city.Technologies.Contains("rckter"), Is.True);
			Assert.That(owner.TechnologiesToShow.Contains("rckter"), Is.True);
		}

		[Test]
		public void UseFor_DifferentLocationDoesNotDeliver()
		{
			Sequence.Ints.Push(203);
			Sequence.Ints.Push(202);

			ModuleStack factory = ModuleStack.All["000004"];
			factory.Technologies.Add(Technology.All["frminf"]);
			ModuleStack garrison = this.CreateInfantry("g10009", Faction.All["1"], Region.All["R10009"], 1);
			this.Publish("CT1009", "R10009", "g10009");

			UseOrder use = new UseOrder(factory);
			use.Parse("frminf for g10009");
			use.DurationInitial = 1;
			use.Execute(1);

			Assert.That(use.Executed, Is.True);
			Assert.That(garrison.Quantity, Is.EqualTo(1));
			Contract.All.Evaluate(1);
			Assert.That(Contract.All.Count, Is.EqualTo(1));
			Assert.That(factory.Technologies.Contains("rckter"), Is.False);
			Assert.That(ModuleStack.All["000112"].Technologies.Contains("rckter"), Is.False);
			Assert.That(Faction.All["2"].TechnologiesToShow.Contains("rckter"), Is.False);
		}

		[Test]
		public void NoTurn_AppliesContractOrderWithoutAdvancingTurn()
		{
			int turnBefore = this.game.Turn;
			List<string> commands = new List<string>
			{
				"#faction 1",
				"contract R00002 give 1 inftry to 000001 reward rckter technology",
				"#end"
			};
			OrdersReader reader = new OrdersReader(this.game);
			reader.AssignOrders(commands);

			this.game.ExecuteBetweenTurnOrders();

			Assert.That(this.game.Turn, Is.EqualTo(turnBefore));
			Assert.That(Contract.All.Count, Is.EqualTo(1));
			Assert.That(Faction.All["1"].Orders.Count, Is.EqualTo(0));
		}

		[Test]
		public void NoTurn_AnnouncesToPresentFaction()
		{
			string turnDir = Directory.GetCurrentDirectory();
			string presentFile = Path.Combine(turnDir, "announce." + this.game.Turn + ".2.txt");
			if (File.Exists(presentFile))
			{
				File.Delete(presentFile);
			}

			Contract open = this.Publish("CT0001", "R00002", "000001");
			open.CreatedThisSession = true;
			Contract.All.WriteAnnouncements(turnDir, this.game);

			Assert.That(File.Exists(presentFile), Is.True);
			string announcement = File.ReadAllText(presentFile, Encoding.GetEncoding(1251));
			Assert.That(announcement.Contains("To: mail@mail.pl"), Is.True);
			Assert.That(announcement.Contains("Subject: [SpaceAge] Report for turn " + this.game.Turn), Is.True);
			Assert.That(announcement.Contains("CT0001"), Is.True);
			Assert.That(announcement.Contains("infantry battalion [inftry]"), Is.True);
			Assert.That(announcement.Contains("rocket launcher production [rckter]"), Is.True);
			File.Delete(presentFile);
		}

		[Test]
		public void NoTurn_SkipsAbsentFaction()
		{
			string turnDir = Directory.GetCurrentDirectory();
			string absentFile = Path.Combine(turnDir, "announce." + this.game.Turn + ".2.txt");
			if (File.Exists(absentFile))
			{
				File.Delete(absentFile);
			}

			ModuleStack remote = this.CreateInfantry("i10009", Faction.All["1"], Region.All["R00010"], 1);
			Contract remoteContract = this.Publish("CT1009", "R00010", remote.Name);
			remoteContract.CreatedThisSession = true;
			Contract.All.WriteAnnouncements(turnDir, this.game);

			Assert.That(File.Exists(absentFile), Is.False);
			string npcFile = Path.Combine(turnDir, "announce." + this.game.Turn + ".1.txt");
			if (File.Exists(npcFile))
			{
				File.Delete(npcFile);
			}
		}

		[Test]
		public void Parse_ResearchWreckage_UnitRewardTitleFlavour()
		{
			ModuleStack wreck = new ModuleStack(Region.All["R00002"], Faction.All["1"], ModuleType.All["alnhul"], "200");
			wreck.AddModule();
			List<string> commands = new List<string>
			{
				"#faction 1",
				"CONTRACT R00002 research 200 points 5 REWARD 200 unit TITLE \"Wake the wreck\" FLAVOUR \"Activating the systems.\"",
				"#end"
			};
			OrdersReader reader = new OrdersReader(this.game);
			reader.AssignOrders(commands);

			ContractOrder create = (ContractOrder)Faction.All["1"].Orders[0];
			Assert.That(create.ResearchTarget.Name, Is.EqualTo("200"));
			Assert.That(create.ResearchPoints, Is.EqualTo(5));
			Assert.That(create.RewardStack.Name, Is.EqualTo("200"));
			Assert.That(create.Title, Is.EqualTo("Wake the wreck"));
			Assert.That(create.Flavour, Is.EqualTo("Activating the systems."));
			create.Execute(1);

			Assert.That(Contract.All.Count, Is.EqualTo(1));
			Contract published = Contract.All[0];
			Assert.That(published.Title, Is.EqualTo("Wake the wreck"));
			Assert.That(published.RewardStack.Name, Is.EqualTo("200"));
			Assert.That(published.Trigger, Is.InstanceOf<ResearchWreckageTrigger>());
		}

		[Test]
		public void Parse_Press_BetweenTurns()
		{
			List<string> commands = new List<string>
			{
				"#faction 2",
				"PRESS TITLE \"Moon shot\" FLAVOUR \"We go to Luna.\"",
				"#end"
			};
			OrdersReader reader = new OrdersReader(this.game);
			reader.AssignOrders(commands);
			PressOrder press = (PressOrder)Faction.All["2"].Orders[Faction.All["2"].Orders.Count - 1];
			Assert.That(press.AllowedBetweenTurns, Is.True);
			Assert.That(press.Title, Is.EqualTo("Moon shot"));
			this.game.ExecuteBetweenTurnOrders();
			Assert.That(PressRelease.All.Count, Is.EqualTo(1));
			Assert.That(PressRelease.All[0].Issuer.Name, Is.EqualTo("2"));
		}

		[Test]
		public void ReportPublications_OnlyNewRumorsAndPress()
		{
			Faction faction = Faction.All["2"];
			new PressRelease(Faction.All["1"], "Moon shot", "We go to Luna.", false, string.Empty);
			PressRelease.All[0].CreatedThisSession = false;
			new PressRelease(null, "Hostile fauna", "Something hunts the grass.", true, "P00002");
			PressRelease.All[1].CreatedThisSession = false;

			List<string> report = faction.Report();
			string reportText = string.Join("\n", report.ToArray());
			Assert.That(reportText, Does.Not.Contain("Press releases:"));
			Assert.That(reportText, Does.Not.Contain("Rumors:"));
			Assert.That(reportText, Does.Not.Contain("Moon shot"));
			Assert.That(reportText, Does.Not.Contain("Hostile fauna"));

			new PressRelease(Faction.All["2"], "Fresh headline", "Published this turn.", false, string.Empty);
			report = faction.Report();
			reportText = string.Join("\n", report.ToArray());
			Assert.That(reportText, Does.Contain("Press releases:"));
			Assert.That(reportText, Does.Contain("Fresh headline"));
		}

		[Test]
		public void Parse_AmendContract_UpdatesFlavour()
		{
			Contract contract = this.Publish("CT0098", "R00001", "000005");
			contract.Flavour = "Original charter language.";

			List<string> commands = new List<string>
			{
				"#faction 1",
				"CONTRACT CT0098 FLAVOUR \"Revised isotope ledger and calorie escrow terms.\"",
				"#end"
			};
			OrdersReader reader = new OrdersReader(this.game);
			reader.AssignOrders(commands);
			ContractOrder amend = (ContractOrder)Faction.All["1"].Orders[0];
			Assert.That(amend.IsAmend, Is.True);
			Assert.That(amend.Flavour, Does.Contain("Revised isotope"));

			amend.Execute(1);
			Assert.That(contract.Flavour, Does.Contain("Revised isotope"));
			Assert.That(contract.ChangedThisSession, Is.True);
			Assert.That(contract.RewardCash, Is.EqualTo(0));
			Assert.That(((GiveModuleTrigger)contract.Trigger).Quantity, Is.EqualTo(1));

			List<string> report = Faction.All["2"].Report();
			Assert.That(string.Join("\n", report.ToArray()), Does.Contain("Revised isotope"));
		}

		[Test]
		public void Parse_AmendContract_IncreasesCashReward()
		{
			Contract contract = this.Publish("CT0099", "R00001", "000005");
			contract.Title = "Calorie charter";
			contract.RewardTechnology = null;
			contract.RewardCash = 1000;
			GiveModuleTrigger give = (GiveModuleTrigger)contract.Trigger;
			give.Quantity = 4;
			give.ModuleType = ModuleType.All["farms"];

			List<string> commands = new List<string>
			{
				"#faction 1",
				"CONTRACT CT0099 REWARD 4000 cash",
				"#end"
			};
			OrdersReader reader = new OrdersReader(this.game);
			reader.AssignOrders(commands);
			ContractOrder amend = (ContractOrder)Faction.All["1"].Orders[0];
			Assert.That(amend.IsAmend, Is.True);
			Assert.That(amend.ContractName, Is.EqualTo("CT0099"));
			Assert.That(amend.RewardCash, Is.EqualTo(4000));

			amend.Execute(1);
			Assert.That(contract.RewardCash, Is.EqualTo(4000));
			Assert.That(contract.ChangedThisSession, Is.True);
			Assert.That(give.Quantity, Is.EqualTo(4));

			List<string> report = Faction.All["2"].Report();
			string reportText = string.Join("\n", report.ToArray());
			Assert.That(reportText, Does.Contain("Contract reports:"));
			Assert.That(reportText, Does.Contain("CT0099"));
			Assert.That(reportText, Does.Contain("4000 cash"));
		}

		[Test]
		public void Parse_Rumor_BetweenTurns()
		{
			List<string> commands = new List<string>
			{
				"#faction 1",
				"RUMOR P00002 TITLE \"Hostile fauna\" FLAVOUR \"Something hunts the grass east of Northwind.\"",
				"#end"
			};
			OrdersReader reader = new OrdersReader(this.game);
			reader.AssignOrders(commands);
			RumorOrder rumor = (RumorOrder)Faction.All["1"].Orders[Faction.All["1"].Orders.Count - 1];
			Assert.That(rumor.AllowedBetweenTurns, Is.True);
			Assert.That(rumor.PlanetId, Is.EqualTo("P00002"));
			Assert.That(rumor.Title, Is.EqualTo("Hostile fauna"));
			this.game.ExecuteBetweenTurnOrders();
			Assert.That(PressRelease.All.Count, Is.EqualTo(1));
			Assert.That(PressRelease.All[0].Anonymous, Is.True);
			Assert.That(PressRelease.All[0].Issuer, Is.Null);
			List<string> report = Faction.All["2"].Report();
			Assert.That(report, Does.Contain("Rumors:"));
			Assert.That(string.Join("\n", report.ToArray()), Does.Contain("Hostile fauna"));
		}

		[Test]
		public void XmlRoundTrip_PersistsResearchUnitContract()
		{
			ModuleStack wreck = new ModuleStack(Region.All["R00002"], Faction.All["1"], ModuleType.All["alnhul"], "200");
			wreck.AddModule();
			ResearchWreckageTrigger trigger = new ResearchWreckageTrigger(wreck, 5);
			Contract published = new Contract("CT0200", Region.All["R00002"], Faction.All["1"], trigger, wreck);
			published.Title = "Wake the wreck";
			published.Flavour = "Activating the systems.";

			string testdir = Directory.GetCurrentDirectory();
			string testfile = "gameout.researchcontract.xml";
			this.dataFile.SaveGame(testdir, testfile);

			this.game.ClearDictionaries();
			this.game = null;
			this.dataFile = null;

			this.dataFile = new DataFile(testdir);
			this.dataFile.LoadGameDocument(testdir, testfile);
			this.dataFile.LoadConfiguration(testdir);
			this.dataFile.LoadFactions();
			this.dataFile.LoadGalaxy();
			this.dataFile.LoadContracts();
			this.game = this.dataFile.Game;

			Contract loaded = Contract.All["CT0200"];
			Assert.That(loaded, Is.Not.Null);
			Assert.That(loaded.Title, Is.EqualTo("Wake the wreck"));
			Assert.That(loaded.RewardStack.Name, Is.EqualTo("200"));
			ResearchWreckageTrigger loadedTrigger = (ResearchWreckageTrigger)loaded.Trigger;
			Assert.That(loadedTrigger.RequiredPoints, Is.EqualTo(5));
			Assert.That(loadedTrigger.Target.Name, Is.EqualTo("200"));
		}

		[Test]
		public void RegionPresence_OrbitStackCompletesTechnologyContract()
		{
			Faction player = Faction.All["2"];
			Region anchor = Region.All["R00002"];
			Orbit orbit = Planet.All["P00002"].Orbit;
			Assert.That(orbit, Is.Not.Null);

			new Contract(
				"CT0998",
				anchor,
				Faction.All["1"],
				new RegionPresenceTrigger(anchor, Faction.All["1"]),
				Technology.All["rckter"]);

			ModuleStack shuttle = new ModuleStack(orbit, player, ModuleType.All["shuttl"], "s99801");
			shuttle.AddModules(1);

			Contract.All.Evaluate(1);
			Assert.That(Contract.All.Count, Is.EqualTo(0));
			Assert.That(player.TechnologiesToShow.Contains("rckter"), Is.True);
		}

		[Test]
		public void XmlRoundTrip_PersistsRegionPresenceContract()
		{
			new Contract(
				"CT0997",
				Region.All["R00002"],
				Faction.All["1"],
				new RegionPresenceTrigger(Region.All["R00002"], Faction.All["1"]),
				Technology.All["rckter"]);

			string testdir = Directory.GetCurrentDirectory();
			string testfile = "gameout.region_presence.xml";
			this.dataFile.SaveGame(testdir, testfile);

			XmlDocument saved = new XmlDocument();
			saved.Load(Path.Combine(testdir, testfile));
			XmlElement elContract = (XmlElement)saved.SelectSingleNode("/game/contracts/contract[@name='CT0997']");
			Assert.That(elContract, Is.Not.Null);
			Assert.That(elContract.GetAttribute("trigger"), Is.EqualTo("region-presence"));

			this.game.ClearDictionaries();
			this.game = null;
			this.dataFile = null;

			this.dataFile = new DataFile(testdir);
			this.dataFile.LoadGameDocument(testdir, testfile);
			this.dataFile.LoadConfiguration(testdir);
			this.dataFile.LoadFactions();
			this.dataFile.LoadGalaxy();
			this.dataFile.LoadContracts();
			this.game = this.dataFile.Game;

			RegionPresenceTrigger loaded = (RegionPresenceTrigger)Contract.All["CT0997"].Trigger;
			Assert.That(loaded, Is.Not.Null);
			Assert.That(loaded.AnchorRegion.Name, Is.EqualTo("R00002"));
		}

		[Test, Ignore("Contract partial fulfillment tracking not implemented yet.")]
		public void PartialFulfillment_ReportsProgressInQuarterlyReport()
		{
			Assert.Fail("Track x-of-y module/item contributions per faction in contract reports.");
		}

		[Test, Ignore("Contract partial fulfillment tracking not implemented yet.")]
		public void PartialFulfillment_ClosesWhenAllRequiredContributionsMet()
		{
			Assert.Fail("Close contract only after cumulative deliveries satisfy trigger totals.");
		}

		[Test, Ignore("Contract partial fulfillment tracking not implemented yet.")]
		public void PartialFulfillment_PaysRewardProportionalToContribution()
		{
			Assert.Fail("Credit rewards by contribution share; technology rewards copy for each qualifying contributor.");
		}

	}
}
