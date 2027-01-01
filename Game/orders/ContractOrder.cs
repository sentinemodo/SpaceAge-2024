using System;
using System.Collections.Generic;
using System.Xml;

namespace SpaceAge
{
	public class ContractOrder : ImmediateOrder
	{
		public override bool AllowedBetweenTurns
		{
			get { return true; }
		}

		public bool IsWithdraw { get; set; }
		public bool IsAmend { get; set; }
		public string ContractName { get; set; }
		public int RewardCash { get; set; }
		public Region Location { get; set; }
		public int Quantity { get; set; }
		public ModuleType ModuleType { get; set; }
		public ModuleStack Receiver { get; set; }
		public Technology RewardTechnology { get; set; }
		public ModuleStack RewardStack { get; set; }
		public ItemStacks RewardItems { get; set; }
		public ModuleStack ResearchTarget { get; set; }
		public ModuleStack DestroyTarget { get; set; }
		public int ResearchPoints { get; set; }
		public bool IsRegionPresence { get; set; }
		public string Title { get; set; }
		public string Flavour { get; set; }

		public Faction Issuer
		{
			get { return this.Subject as Faction; }
		}

		public ContractOrder(IOrderable subject)
			: base(subject)
		{
			this.type = EOrderType.contract;
			this.ResearchPoints = 5;
		}

		public override void Parse(string command)
		{
			string token = LineParser.GetToken(ref command);
			if (string.IsNullOrEmpty(token))
			{
				throw new Exception("Bad syntax, location or contract id expected.");
			}

			string second = LineParser.GetToken(ref command);
			if (string.IsNullOrEmpty(second))
			{
				throw new Exception("Bad syntax, give, research or WITHDRAW expected.");
			}

			if (second.ToLowerInvariant() == "withdraw")
			{
				this.IsWithdraw = true;
				this.ContractName = token;
				return;
			}

			this.IsWithdraw = false;
			string triggerKind;
			if (token.StartsWith(Contract.NamePrefix, StringComparison.OrdinalIgnoreCase)
				&& Region.All.ContainsKey(second))
			{
				this.ContractName = token;
				this.Location = Region.All[second];
				triggerKind = LineParser.GetToken(ref command);
				if (string.IsNullOrEmpty(triggerKind))
				{
					throw new Exception("Bad syntax, give, research, presence or destroy expected.");
				}
			}
			else if (!Region.All.ContainsKey(token))
			{
				this.ContractName = token;
				this.IsAmend = true;
				this.parseAmend(second, ref command);
				return;
			}
			else
			{
				this.Location = Region.All[token];
				triggerKind = second;
			}

			if (triggerKind.ToLowerInvariant() == "research")
			{
				this.parseResearch(ref command);
				this.parseTitleFlavour(ref command);
				return;
			}

			if (triggerKind.ToLowerInvariant() == "presence")
			{
				this.IsRegionPresence = true;
				this.parseReward(ref command);
				this.parseTitleFlavour(ref command);
				return;
			}

			if (triggerKind.ToLowerInvariant() == "destroy")
			{
				string targetName = LineParser.GetToken(ref command);
				if (string.IsNullOrEmpty(targetName) || !ModuleStack.All.ContainsKey(targetName))
				{
					throw new Exception("Unknown stack: " + targetName);
				}
				this.DestroyTarget = ModuleStack.All[targetName];
				this.parseReward(ref command);
				this.parseTitleFlavour(ref command);
				return;
			}

			if (triggerKind.ToLowerInvariant() != "give")
			{
				throw new Exception("Bad syntax, give, research, presence or destroy expected.");
			}

			string quantityToken = LineParser.GetToken(ref command);
			try
			{
				this.Quantity = Convert.ToInt32(quantityToken);
				if (this.Quantity < 1)
				{
					throw new Exception("Bad syntax, positive amount expected.");
				}
			}
			catch (Exception ex)
			{
				throw new Exception("Bad syntax, quantity expected.", ex);
			}

			string moduleName = LineParser.GetToken(ref command);
			if (string.IsNullOrEmpty(moduleName) || !ModuleType.All.ContainsKey(moduleName))
			{
				throw new Exception("Unknown module: " + moduleName);
			}
			this.ModuleType = ModuleType.All[moduleName];

			string toToken = LineParser.GetToken(ref command);
			if (toToken.ToLowerInvariant() != "to")
			{
				throw new Exception("Bad syntax, TO expected.");
			}

			string receiverName = LineParser.GetToken(ref command);
			if (string.IsNullOrEmpty(receiverName) || !ModuleStack.All.ContainsKey(receiverName))
			{
				throw new Exception("Unknown stack: " + receiverName);
			}
			this.Receiver = ModuleStack.All[receiverName];

			this.parseReward(ref command);
			this.parseTitleFlavour(ref command);
		}

		private void parseResearch(ref string command)
		{
			string targetName = LineParser.GetToken(ref command);
			if (string.IsNullOrEmpty(targetName) || !ModuleStack.All.ContainsKey(targetName))
			{
				throw new Exception("Unknown stack: " + targetName);
			}
			this.ResearchTarget = ModuleStack.All[targetName];

			string lookahead = command;
			string maybePoints = LineParser.GetToken(ref lookahead);
			if (maybePoints.ToLowerInvariant() == "points")
			{
				command = lookahead;
				string pointsToken = LineParser.GetToken(ref command);
				this.ResearchPoints = Convert.ToInt32(pointsToken);
				if (this.ResearchPoints < 1)
				{
					throw new Exception("Bad syntax, positive research points expected.");
				}
			}

			this.parseReward(ref command);
		}

		private void parseReward(ref string command)
		{
			string rewardToken = LineParser.GetToken(ref command);
			if (rewardToken.ToLowerInvariant() != "reward")
			{
				throw new Exception("Bad syntax, REWARD expected.");
			}

			string rewardName = LineParser.GetToken(ref command);
			string rewardKind = LineParser.GetToken(ref command);
			if (rewardName.ToLowerInvariant() == "items")
			{
				string pending = rewardKind;
				if (!string.IsNullOrEmpty(command))
				{
					pending = string.Concat(pending, " ", command);
				}
				command = pending;
				this.parseItemRewardPairs(ref command);
				return;
			}

			if (rewardKind.ToLowerInvariant() == "items")
			{
				this.RewardItems = new ItemStacks();
				this.addItemRewardPair(rewardName, LineParser.GetToken(ref command));
				this.parseItemRewardPairs(ref command);
				return;
			}

			if (rewardKind.ToLowerInvariant() == "unit")
			{
				if (!ModuleStack.All.ContainsKey(rewardName))
				{
				 throw new Exception("Unknown stack: " + rewardName);
				}
				this.RewardStack = ModuleStack.All[rewardName];
			}
			else if (rewardKind.ToLowerInvariant() == "cash")
			{
				this.RewardCash = Convert.ToInt32(rewardName);
				if (this.RewardCash < 1)
				{
					throw new Exception("Bad syntax, positive cash reward expected.");
				}
			}
		 else
			{
				if (string.IsNullOrEmpty(rewardName) || Technology.All[rewardName] == null)
				{
					throw new Exception("Unknown technology: " + rewardName);
				}
				this.RewardTechnology = Technology.All[rewardName];
			}
		}

		private void parseItemRewardPairs(ref string command)
		{
			if (this.RewardItems == null)
			{
				this.RewardItems = new ItemStacks();
			}

			while (!string.IsNullOrEmpty(command))
			{
				string pending = command.Trim();
				if (pending.StartsWith("title ", StringComparison.OrdinalIgnoreCase)
					|| pending.StartsWith("flavour ", StringComparison.OrdinalIgnoreCase)
					|| pending.StartsWith("flavor ", StringComparison.OrdinalIgnoreCase))
				{
					break;
				}

				string quantityToken = LineParser.GetToken(ref command);
				if (string.IsNullOrEmpty(quantityToken))
				{
					break;
				}

				if (quantityToken.ToLowerInvariant().Equals("title", StringComparison.OrdinalIgnoreCase)
					|| quantityToken.ToLowerInvariant().Equals("flavour", StringComparison.OrdinalIgnoreCase)
					|| quantityToken.ToLowerInvariant().Equals("flavor", StringComparison.OrdinalIgnoreCase))
				{
					command = string.Concat(quantityToken, " ", command).Trim();
					break;
				}

				string itemToken = LineParser.GetToken(ref command);
				if (string.IsNullOrEmpty(itemToken))
				{
					throw new Exception("Bad syntax, item type expected after quantity in items reward.");
				}

				this.addItemRewardPair(quantityToken, itemToken);
			}

			if (this.RewardItems.Count == 0)
			{
				throw new Exception("Bad syntax, at least one item required for items reward.");
			}
		}

		private void addItemRewardPair(string quantityToken, string itemToken)
		{
			int quantity;
			try
			{
				quantity = Convert.ToInt32(quantityToken);
			}
			catch (Exception ex)
			{
				throw new Exception("Bad syntax, item quantity expected.", ex);
			}
			if (quantity < 1)
			{
				throw new Exception("Bad syntax, positive item quantity expected.");
			}
			if (string.IsNullOrEmpty(itemToken) || !ItemType.All.ContainsKey(itemToken))
			{
				throw new Exception("Unknown item: " + itemToken);
			}
			this.RewardItems.Add(new ItemStack(ItemType.All[itemToken], quantity));
		}

		private ItemStacks cloneRewardItems(ItemStacks source)
		{
			if (source == null || source.Count == 0)
			{
				return null;
			}

			ItemStacks clone = new ItemStacks();
			foreach (ItemStack itemStack in source.Values)
			{
				clone.Add(new ItemStack(itemStack.ItemType, itemStack.Quantity));
			}
			return clone;
		}

		private void parseTitleFlavour(ref string command)
		{
			while (!string.IsNullOrEmpty(command))
			{
				string token = LineParser.GetToken(ref command);
				if (token.ToLowerInvariant() == "title")
				{
					this.Title = LineParser.GetQuotedToken(ref command);
				}
				else if (token.ToLowerInvariant() == "flavour" || token.ToLowerInvariant() == "flavor")
				{
					this.Flavour = LineParser.GetQuotedToken(ref command);
				}
			}
		}

		private void parseAmend(string firstToken, ref string command)
		{
			string pending = firstToken;
			if (!string.IsNullOrEmpty(command))
			{
				pending = string.Concat(firstToken, " ", command);
			}

			while (!string.IsNullOrEmpty(pending))
			{
				string token = LineParser.GetToken(ref pending);
				if (token.ToLowerInvariant() == "title")
				{
					this.Title = LineParser.GetQuotedToken(ref pending);
				}
				else if (token.ToLowerInvariant() == "flavour" || token.ToLowerInvariant() == "flavor")
				{
					this.Flavour = LineParser.GetQuotedToken(ref pending);
				}
				else if (token.ToLowerInvariant() == "reward")
				{
					this.parseAmendCashReward(ref pending);
				}
				else
				{
					throw new Exception("Bad syntax, TITLE, FLAVOUR or REWARD expected for contract amend.");
				}
			}
		}

		private void parseAmendCashReward(ref string command)
		{
			string amountToken = LineParser.GetToken(ref command);
			string kindToken = LineParser.GetToken(ref command);
			if (kindToken.ToLowerInvariant() != "cash")
			{
				throw new Exception("Bad syntax, cash reward expected on contract amend.");
			}

			this.RewardCash = Convert.ToInt32(amountToken);
			if (this.RewardCash < 1)
			{
				throw new Exception("Bad syntax, positive cash reward expected.");
			}
		}

		public override void Execute(int week)
		{
			this.Executed = false;
			Faction issuer = this.Issuer;
			if (issuer == null)
			{
				base.Execute(week);
				return;
			}

			if (this.IsWithdraw)
			{
				Contract contract = Contract.All[this.ContractName];
				if (contract == null)
				{
					issuer.EventReports.Add(week, string.Format("CONTRACT failed. Unknown contract {0}.", this.ContractName));
					base.Execute(week);
					return;
				}

				Contract.All.Remove(contract);
				issuer.EventReports.Add(week, string.Format("withdrew contract {0}.", contract.Name));
				this.Executed = true;
				base.Execute(week);
				return;
			}

			if (this.IsAmend)
			{
				Contract contract = Contract.All[this.ContractName];
				if (contract == null)
				{
					issuer.EventReports.Add(week, string.Format("CONTRACT failed. Unknown contract {0}.", this.ContractName));
					base.Execute(week);
					return;
				}

				if (!string.IsNullOrEmpty(this.Title))
				{
					contract.Title = this.Title;
				}
				if (!string.IsNullOrEmpty(this.Flavour))
				{
					contract.Flavour = this.Flavour;
				}
				if (this.RewardCash > 0)
				{
					contract.RewardCash = this.RewardCash;
					contract.RewardTechnology = null;
					contract.RewardStack = null;
				}

				contract.ChangedThisSession = true;
				issuer.EventReports.Add(week, string.Format("amended contract {0}.", contract.Name));
				this.Executed = true;
				base.Execute(week);
				return;
			}

			if (this.Location == null)
			{
				issuer.EventReports.Add(week, "CONTRACT failed. Location unknown.");
				base.Execute(week);
				return;
			}

			Contract published;
			if (this.ResearchTarget != null)
			{
				if (this.RewardStack == null)
				{
					issuer.EventReports.Add(week, "CONTRACT failed. Unit reward unknown.");
					base.Execute(week);
					return;
				}
				ResearchWreckageTrigger trigger = new ResearchWreckageTrigger(this.ResearchTarget, this.ResearchPoints);
				published = new Contract(this.ContractName, this.Location, issuer, trigger, this.RewardStack);
			}
			else if (this.IsRegionPresence)
			{
				if (this.RewardTechnology == null)
				{
					issuer.EventReports.Add(week, "CONTRACT failed. Technology reward unknown.");
					base.Execute(week);
					return;
				}
				RegionPresenceTrigger trigger = new RegionPresenceTrigger(this.Location, issuer);
				published = new Contract(this.ContractName, this.Location, issuer, trigger, this.RewardTechnology);
			}
			else if (this.DestroyTarget != null)
			{
				if (this.RewardCash < 1)
				{
					issuer.EventReports.Add(week, "CONTRACT failed. Cash reward unknown.");
					base.Execute(week);
					return;
				}
				DestroyStackTrigger trigger = new DestroyStackTrigger(this.DestroyTarget);
				published = new Contract(this.ContractName, this.Location, issuer, trigger, (Technology)null);
				published.RewardCash = this.RewardCash;
			}
			else
			{
				if (this.Receiver == null || this.ModuleType == null)
				{
					issuer.EventReports.Add(week, "CONTRACT failed. Location, stack or technology unknown.");
					base.Execute(week);
					return;
				}
				GiveModuleTrigger trigger = new GiveModuleTrigger(this.Quantity, this.ModuleType, this.Receiver);
				if (this.RewardStack != null)
				{
					published = new Contract(this.ContractName, this.Location, issuer, trigger, this.RewardStack);
				}
				else if (this.RewardItems != null && this.RewardItems.Count > 0)
				{
					published = new Contract(this.ContractName, this.Location, issuer, trigger);
					published.RewardItems = this.cloneRewardItems(this.RewardItems);
				}
				else if (this.RewardTechnology != null)
				{
					published = new Contract(this.ContractName, this.Location, issuer, trigger, this.RewardTechnology);
				}
				else
				{
					issuer.EventReports.Add(week, "CONTRACT failed. Technology, unit or items reward unknown.");
					base.Execute(week);
					return;
				}
			}

			published.Title = this.Title;
			published.Flavour = this.Flavour;
			published.CreatedThisSession = true;
			issuer.EventReports.Add(week, string.Format("published contract {0}.", published.Name));
			this.Executed = true;
			base.Execute(week);
		}

		public override void LoadXml(XmlElement elOrder)
		{
			XmlElement elContract = (XmlElement)elOrder.SelectNodes("contract")[0];
			if (elContract.HasAttribute("withdraw"))
			{
				this.IsWithdraw = true;
				this.ContractName = elContract.GetAttribute("withdraw");
				return;
			}

			this.IsWithdraw = false;
			this.Location = Region.All[elContract.GetAttribute("location")];
			this.Title = elContract.GetAttribute("title");
			this.Flavour = elContract.GetAttribute("flavour");
			if (elContract.GetAttribute("trigger") == "research")
			{
				this.ResearchTarget = ModuleStack.All[elContract.GetAttribute("target")];
				this.ResearchPoints = this.XMLAssignInteger(elContract.GetAttribute("points"), 5);
				this.RewardStack = ModuleStack.All[elContract.GetAttribute("reward")];
				return;
			}

			if (elContract.GetAttribute("trigger") == "region-presence")
			{
				this.IsRegionPresence = true;
				this.RewardTechnology = Technology.All[elContract.GetAttribute("reward")];
				return;
			}

			if (elContract.GetAttribute("trigger") == "destroy-stack")
			{
				this.DestroyTarget = ModuleStack.All[elContract.GetAttribute("target")];
				this.RewardCash = this.XMLAssignInteger(elContract.GetAttribute("reward"), 0);
				return;
			}

			this.Quantity = this.XMLAssignInteger(elContract.GetAttribute("quantity"), 1);
			this.ModuleType = ModuleType.All[elContract.GetAttribute("module")];
			this.Receiver = ModuleStack.All[elContract.GetAttribute("receiver")];
			string rewardType = elContract.GetAttribute("reward-type");
			if (rewardType == "unit")
			{
				this.RewardStack = ModuleStack.All[elContract.GetAttribute("reward")];
			}
			else if (rewardType == "items")
			{
				this.RewardItems = new ItemStacks();
				foreach (XmlElement elItem in elContract.SelectNodes("itemstack"))
				{
					ItemType itemType = ItemType.All[elItem.GetAttribute("type")];
					int quantity = this.XMLAssignInteger(elItem.GetAttribute("quantity"), 1);
					this.RewardItems.Add(new ItemStack(itemType, quantity));
				}
			}
			else
			{
				this.RewardTechnology = Technology.All[elContract.GetAttribute("reward")];
			}
		}

		public override XmlElement SaveXml_core(XmlDocument doc, string subject)
		{
			XmlElement elContract = doc.CreateElement("contract");
			if (this.IsWithdraw)
			{
				elContract.SetAttribute("withdraw", this.ContractName);
			}
			else
			{
				elContract.SetAttribute("location", this.Location.Name);
				if (!string.IsNullOrEmpty(this.Title))
				{
					elContract.SetAttribute("title", this.Title);
				}
				if (!string.IsNullOrEmpty(this.Flavour))
				{
					elContract.SetAttribute("flavour", this.Flavour);
				}
				if (this.ResearchTarget != null)
				{
					elContract.SetAttribute("trigger", "research");
					elContract.SetAttribute("target", this.ResearchTarget.Name);
					elContract.SetAttribute("points", this.ResearchPoints.ToString());
					elContract.SetAttribute("reward-type", "unit");
					elContract.SetAttribute("reward", this.RewardStack.Name);
				}
				else if (this.IsRegionPresence)
				{
					elContract.SetAttribute("trigger", "region-presence");
					elContract.SetAttribute("reward-type", "technology");
					elContract.SetAttribute("reward", this.RewardTechnology.Name);
				}
				else if (this.DestroyTarget != null)
				{
					elContract.SetAttribute("trigger", "destroy-stack");
					elContract.SetAttribute("target", this.DestroyTarget.Name);
					elContract.SetAttribute("reward-type", "cash");
					elContract.SetAttribute("reward", this.RewardCash.ToString());
				}
				else
				{
					elContract.SetAttribute("quantity", this.Quantity.ToString());
					elContract.SetAttribute("module", this.ModuleType.Name);
					elContract.SetAttribute("receiver", this.Receiver.Name);
					if (this.RewardStack != null)
					{
						elContract.SetAttribute("reward-type", "unit");
						elContract.SetAttribute("reward", this.RewardStack.Name);
					}
					else if (this.RewardItems != null && this.RewardItems.Count > 0)
					{
						elContract.SetAttribute("reward-type", "items");
						foreach (ItemStack itemStack in this.RewardItems.Values)
						{
							XmlElement elItem = doc.CreateElement("itemstack");
							elItem.SetAttribute("type", itemStack.ItemType.Name);
							elItem.SetAttribute("quantity", itemStack.Quantity.ToString());
							elContract.AppendChild(elItem);
						}
					}
					else
					{
						elContract.SetAttribute("reward-type", "technology");
						elContract.SetAttribute("reward", this.RewardTechnology.Name);
					}
				}
			}
			this.xmlElement.AppendChild(elContract);
			return this.xmlElement;
		}

		public override List<string> Report(Faction owner)
		{
			string prefix = string.Format("{0}{1}",
				this.Conditions,
				(this.Repeat == 1) ? string.Empty : ((this.Repeat < 0) ? "@" : string.Concat(this.Repeat.ToString(), " ")));
			List<string> lines = new List<string>();
			if (this.IsWithdraw)
			{
				lines.Add(string.Format("{0}contract {1} withdraw", prefix, this.ContractName));
			}
			else if (this.IsAmend)
			{
				lines.Add(string.Format("{0}contract {1} amend", prefix, this.ContractName));
			}
			else if (this.ResearchTarget != null)
			{
				lines.Add(string.Format("{0}contract {1} research {2} points {3} reward {4} unit",
					prefix,
					this.Location.Name,
					this.ResearchTarget.Name,
					this.ResearchPoints,
					this.RewardStack.Name));
			}
			else if (this.DestroyTarget != null)
			{
				lines.Add(string.Format("{0}contract {1} destroy {2} reward {3} cash",
					prefix,
					this.Location.Name,
					this.DestroyTarget.Name,
					this.RewardCash));
			}
			else if (this.RewardStack != null)
			{
				lines.Add(string.Format("{0}contract {1} give {2} {3} to {4} reward {5} unit",
					prefix,
					this.Location.Name,
					this.Quantity,
					this.ModuleType.Name,
					this.Receiver.Name,
					this.RewardStack.Name));
			}
			else if (this.RewardItems != null && this.RewardItems.Count > 0)
			{
				lines.Add(string.Format("{0}contract {1} give {2} {3} to {4} reward items",
					prefix,
					this.Location.Name,
					this.Quantity,
					this.ModuleType.Name,
					this.Receiver.Name));
			}
			else
			{
				lines.Add(string.Format("{0}contract {1} give {2} {3} to {4} reward {5} technology",
					prefix,
					this.Location.Name,
					this.Quantity,
					this.ModuleType.Name,
					this.Receiver.Name,
					this.RewardTechnology.Name));
			}
			return lines;
		}
	}
}
