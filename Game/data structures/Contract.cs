using System;
using System.Collections.Generic;
using System.Xml;

namespace SpaceAge
{
	public class Contract : NamedObject, IReporting
	{
		public const string NamePrefix = "CT";

		public static readonly Contracts All = new Contracts();

		public new Region Location { get; set; }
		public Faction Issuer { get; set; }
		public IContractTrigger Trigger { get; set; }
		public Technology RewardTechnology { get; set; }
		public ModuleStack RewardStack { get; set; }
		public ItemStacks RewardItems { get; set; }
		public int RewardCash { get; set; }
		public string Title { get; set; }
		public string Flavour { get; set; }
		public bool CreatedThisSession { get; set; }
		public bool ChangedThisSession { get; set; }

		public Contract(string name)
			: base(name)
		{
			if (string.IsNullOrEmpty(this.name))
			{
				this.name = Contract.GenerateName();
				while (Contract.All.Contains(this.name))
				{
					this.name = Contract.GenerateName();
				}
			}
			else if (Contract.All.Contains(this.name))
			{
				throw new Exception("Contract with name " + this.name + " already exists");
			}

			Contract.All.Add(this);
		}

		public static string GenerateName()
		{
			int numericLength = NamedObject.MaxNameLength - Contract.NamePrefix.Length;
			string numeric = Sequence.GenerateRandomString(numericLength, "Random identifier");
			return Contract.NamePrefix + numeric.PadLeft(numericLength, '0');
		}

		public Contract(string name, Region location, Faction issuer, IContractTrigger trigger, Technology reward)
			: this(name)
		{
			this.Location = location;
			this.Issuer = issuer;
			this.Trigger = trigger;
			this.RewardTechnology = reward;
		}

		public Contract(string name, Region location, Faction issuer, IContractTrigger trigger, ModuleStack rewardStack)
			: this(name)
		{
			this.Location = location;
			this.Issuer = issuer;
			this.Trigger = trigger;
			this.RewardStack = rewardStack;
		}

		public Contract(string name, Region location, Faction issuer, IContractTrigger trigger)
			: this(name)
		{
			this.Location = location;
			this.Issuer = issuer;
			this.Trigger = trigger;
		}

		public static Contract Load(XmlElement elContract)
		{
			Contract contract = new Contract(elContract.GetAttribute("name"));
			contract.LoadXml(elContract);
			return contract;
		}

		public override void LoadXml(XmlElement elContract)
		{
			base.LoadXml(elContract);
			this.Location = Region.All[elContract.GetAttribute("location")];
			this.Issuer = Faction.All[elContract.GetAttribute("issuer")];
			this.Title = elContract.GetAttribute("title");
			this.Flavour = elContract.GetAttribute("flavour");

			string rewardType = elContract.GetAttribute("reward-type");
			if (string.IsNullOrEmpty(rewardType) || rewardType == "technology")
			{
				this.RewardTechnology = Technology.All[elContract.GetAttribute("reward")];
				if (this.RewardTechnology == null)
				{
					throw new Exception("Unknown contract reward technology: " + elContract.GetAttribute("reward"));
				}
			}
			else if (rewardType == "unit")
			{
				this.RewardStack = ModuleStack.All[elContract.GetAttribute("reward")];
				if (this.RewardStack == null)
				{
					throw new Exception("Unknown contract reward unit: " + elContract.GetAttribute("reward"));
				}
			}
			else if (rewardType == "cash")
			{
				this.RewardCash = Convert.ToInt32(elContract.GetAttribute("reward"));
				if (this.RewardCash < 1)
				{
					throw new Exception("Contract cash reward must be a positive amount.");
				}
			}
			else if (rewardType == "items")
			{
				this.RewardItems = new ItemStacks();
				foreach (XmlElement elItem in elContract.SelectNodes("itemstack"))
				{
					ItemType itemType = ItemType.All[elItem.GetAttribute("type")];
					if (itemType == null)
					{
						throw new Exception("Unknown contract reward item: " + elItem.GetAttribute("type"));
					}
					int quantity = Convert.ToInt32(elItem.GetAttribute("quantity"));
					if (quantity < 1)
					{
						throw new Exception("Contract reward item quantity must be positive.");
					}
					this.RewardItems.Add(new ItemStack(itemType, quantity));
				}
				if (this.RewardItems.Count == 0)
				{
					throw new Exception("Contract items reward requires at least one itemstack.");
				}
			}
			else
			{
				throw new Exception("Unknown contract reward type: " + rewardType);
			}

			string triggerType = elContract.GetAttribute("trigger");
			if (triggerType == "give-module")
			{
				this.Trigger = GiveModuleTrigger.Load(elContract);
			}
			else if (triggerType == "research")
			{
				this.Trigger = ResearchWreckageTrigger.Load(elContract);
			}
			else if (triggerType == "destroy-stack")
			{
				this.Trigger = DestroyStackTrigger.Load(elContract);
			}
			else if (triggerType == "region-presence")
			{
				this.Trigger = RegionPresenceTrigger.Load(elContract, this.Location, this.Issuer);
			}
			else
			{
				throw new Exception("Unknown contract trigger: " + triggerType);
			}
		}

		public override XmlElement SaveXml(XmlDocument doc)
		{
			XmlElement elContract = doc.CreateElement("contract");
			elContract.SetAttribute("name", this.Name);
			elContract.SetAttribute("location", this.Location.Name);
			elContract.SetAttribute("issuer", this.Issuer.Name);
			elContract.SetAttribute("trigger", this.Trigger.TypeName);
			if (!string.IsNullOrEmpty(this.Title))
			{
				elContract.SetAttribute("title", this.Title);
			}
			if (!string.IsNullOrEmpty(this.Flavour))
			{
				elContract.SetAttribute("flavour", this.Flavour);
			}
			if (this.RewardStack != null)
			{
				elContract.SetAttribute("reward-type", "unit");
				elContract.SetAttribute("reward", this.RewardStack.Name);
			}
			else if (this.RewardCash > 0)
			{
				elContract.SetAttribute("reward-type", "cash");
				elContract.SetAttribute("reward", this.RewardCash.ToString());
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
			this.Trigger.SaveAttributes(elContract);
			this.xmlElement = elContract;
			return elContract;
		}

		public bool Evaluate(int week)
		{
			if (this.Trigger == null || !this.Trigger.IsComplete())
			{
				return false;
			}

			this.Award(week);
			return true;
		}

		public void Award(int week)
		{
			Faction winner = this.Trigger.Winner;
			if (winner == null)
			{
				return;
			}

			if (this.RewardStack != null)
			{
				this.awardUnit(week, winner);
				this.issueCompletionPress(winner);
				return;
			}

			if (this.RewardCash > 0)
			{
				this.awardCash(week, winner);
				this.issueCompletionPress(winner);
				return;
			}

			if (this.RewardItems != null && this.RewardItems.Count > 0)
			{
				this.awardItems(week, winner);
				this.issueCompletionPress(winner);
				return;
			}

			if (this.RewardTechnology == null)
			{
				return;
			}

			GiveModuleTrigger give = this.Trigger as GiveModuleTrigger;
			ModuleStack rewardStack = this.findTechnologyRewardStack(give, winner);
			if (rewardStack != null)
			{
				rewardStack.ReceiveTechnologyCopy(
					this.RewardTechnology,
					week,
					string.Format("received copy of {0} technology.",
						this.RewardTechnology.ReportName));
			}

			this.recordContractCompletion(
				week,
				winner,
				string.Format("reward: copy of {0} technology.", this.RewardTechnology.ReportName));

			if (this.Location != null)
			{
				this.Location.EventReports.Add(
					week,
					string.Format("contract {0} completed by {1}.",
						this.Name,
						winner.ReportName));
			}

			this.issueCompletionPress(winner);
		}

		private void recordContractCompletion(int week, Faction winner, string rewardDetail)
		{
			if (winner == null || string.IsNullOrEmpty(rewardDetail))
			{
				return;
			}

			string titleSuffix = string.IsNullOrEmpty(this.Title) ? string.Empty : string.Format(" ({0})", this.Title);
			winner.ContractEventReports.Add(
				week,
				string.Format("completed {0}{1}; {2}", this.Name, titleSuffix, rewardDetail));
		}

		private void issueCompletionPress(Faction winner)
		{
			if (this.Issuer == null || winner == null || this.Location == null)
			{
				return;
			}

			string scopeId = PressRelease.ResolveScopeId(this.Location);
			if (string.IsNullOrEmpty(scopeId))
			{
				return;
			}

			string descriptor = string.IsNullOrEmpty(this.Title) ? this.Name : this.Title;
			string title = string.Format("{0} closes {1}", winner.FullName, descriptor);
			string issuerName = this.Issuer != null ? this.Issuer.FullName : "United Star Nations";
			string flavour = string.Format(
				"{0} records {1}'s fulfillment of {2} at {3} on {4}.",
				issuerName,
				winner.FullName,
				this.Name,
				this.Location.FullName,
				PressRelease.ScopeReportName(scopeId));
			if (this.RewardCash > 0)
			{
				flavour = string.Format(
					"{0} {1} paid {2} credits to {3}.",
					flavour,
					issuerName,
					this.RewardCash,
					winner.FullName);
			}
			new PressRelease(this.Issuer, title, flavour, false, scopeId);
		}

		private ModuleStack findTechnologyRewardStack(GiveModuleTrigger give, Faction winner)
		{
			if (winner == null)
			{
				return null;
			}

			ModuleStack rewardStack = give != null ? give.LastGiverStack : null;
			if (rewardStack != null
				&& rewardStack.Owner == winner
				&& ModuleStack.All.ContainsKey(rewardStack.Name))
			{
				return rewardStack;
			}

			if (this.Location != null)
			{
				foreach (ModuleStack stack in this.Location.ModuleStacks.Values)
				{
					if (stack.Owner == winner)
					{
						return stack;
					}
				}
			}

			foreach (ModuleStack stack in ModuleStack.All.Values)
			{
				if (stack.Owner == winner)
				{
					return stack;
				}
			}

			if (rewardStack != null && ModuleStack.All.ContainsKey(rewardStack.Name))
			{
				return rewardStack;
			}

			return null;
		}

		private void awardCash(int week, Faction winner)
		{
			winner.Bank.Credit(
				week,
				this.RewardCash,
				string.Format("contract {0} completion.", this.Name));
			this.recordContractCompletion(
				week,
				winner,
				string.Format("reward: {0} cash credited to bank (balance {1}).",
					this.RewardCash,
					winner.Bank.Balance.ToString("0")));
			if (this.Location != null)
			{
				this.Location.EventReports.Add(
					week,
					string.Format("contract {0} completed by {1}.",
						this.Name,
						winner.ReportName));
			}
		}

		private void awardItems(int week, Faction winner)
		{
			GiveModuleTrigger give = this.Trigger as GiveModuleTrigger;
			ModuleStack rewardStack = this.findTechnologyRewardStack(give, winner);
			if (rewardStack == null)
			{
				this.recordContractCompletion(
					week,
					winner,
					"reward: items (no eligible stack to receive cargo).");
				return;
			}

			foreach (ItemStack template in this.RewardItems.Values)
			{
				ItemStack grant = new ItemStack(template.ItemType, template.Quantity);
				rewardStack.ItemStacks.Add(grant);
				rewardStack.EventReports.Add(
					week,
					string.Format(
						"received {0} {1} from contract {2} completion.",
						grant.Quantity,
						(grant.Quantity > 1) ? grant.ItemType.ReportNameMultiple : grant.ItemType.ReportName,
						this.Name));
			}

			this.recordContractCompletion(
				week,
				winner,
				string.Format("reward: items delivered to {0}.", rewardStack.ReportName));

			if (this.Location != null)
			{
				this.Location.EventReports.Add(
					week,
					string.Format("contract {0} completed by {1}.",
						this.Name,
						winner.ReportName));
			}
		}

		private void awardUnit(int week, Faction winner)
		{
			this.RewardStack.SetOwnerRecursive(winner);
			foreach (Technology technology in this.RewardStack.CollectTechnologiesRecursive())
			{
				if (!winner.TechnologiesToShow.Contains(technology.Name)
					&& !winner.TechnologiesSeen.Contains(technology.Name))
				{
					winner.TechnologiesToShow.Add(technology);
				}
				winner.RevealSkillsGrantedBy(technology);
			}

			this.recordContractCompletion(
				week,
				winner,
				string.Format("reward: {0} (systems activated).", this.RewardStack.ReportName));
			this.RewardStack.EventReports.Add(
				week,
				"activated onboard systems.");

			if (this.Location != null)
			{
				this.Location.EventReports.Add(
					week,
					string.Format("contract {0} completed by {1}.",
						this.Name,
						winner.ReportName));
			}
		}

		public List<string> Report(Faction faction)
		{
			return this.Report();
		}

		public List<string> Report()
		{
			List<string> lines = new List<string>();
			if (!string.IsNullOrEmpty(this.Title))
			{
				lines.Add(string.Format("  {0}: {1}.", this.Name, this.Title));
			}

			ResearchWreckageTrigger research = this.Trigger as ResearchWreckageTrigger;
			if (research != null)
			{
				if (string.IsNullOrEmpty(this.Title))
				{
					lines.Add(string.Format("  {0}: research {1}.",
						this.Name,
						research.Target.ReportName));
				}
				else
				{
					lines.Add(string.Format("    Research {0} ({1}/{2} research points).",
						research.Target.ReportName,
						research.Progress,
						research.RequiredPoints));
				}
				if (!string.IsNullOrEmpty(this.Flavour))
				{
					lines.Add(string.Format("    {0}", this.Flavour));
				}
				if (this.RewardStack != null)
				{
					lines.Add(string.Format("    Reward: {0}.", this.RewardStack.ReportName));
				}
				return lines;
			}

			RegionPresenceTrigger presence = this.Trigger as RegionPresenceTrigger;
			if (presence != null)
			{
				if (string.IsNullOrEmpty(this.Title))
				{
					lines.Add(string.Format("  {0}: establish presence at {1} (surface or orbit).",
						this.Name,
						this.Location.FullName));
				}
				if (!string.IsNullOrEmpty(this.Flavour))
				{
					lines.Add(string.Format("    {0}", this.Flavour));
				}
				if (this.RewardCash > 0)
				{
					lines.Add(string.Format("    Reward: {0} cash.", this.RewardCash));
				}
				else if (this.RewardTechnology != null)
				{
					lines.Add(string.Format("    Reward: {0} technology.",
						this.RewardTechnology.ReportName));
				}
				return lines;
			}

			DestroyStackTrigger destroy = this.Trigger as DestroyStackTrigger;
			if (destroy != null)
			{
				if (string.IsNullOrEmpty(this.Title))
				{
					lines.Add(string.Format("  {0}: destroy {1}.",
						this.Name,
						destroy.Target.ReportName));
				}
				if (!string.IsNullOrEmpty(this.Flavour))
				{
					lines.Add(string.Format("    {0}", this.Flavour));
				}
				if (this.RewardCash > 0)
				{
					lines.Add(string.Format("    Reward: {0} cash.", this.RewardCash));
				}
				else if (this.RewardTechnology != null)
				{
					lines.Add(string.Format("    Reward: {0} technology.",
						this.RewardTechnology.ReportName));
				}
				return lines;
			}

			GiveModuleTrigger give = this.Trigger as GiveModuleTrigger;
			if (give == null)
			{
				if (lines.Count == 0)
				{
					lines.Add(string.Format("  {0}.", this.Name));
				}
				return lines;
			}

			string moduleName = (give.Quantity == 1)
				? give.ModuleType.ReportName
				: give.ModuleType.ReportNameMultiple;
			if (string.IsNullOrEmpty(this.Title))
			{
				lines.Add(string.Format("  {0}: deliver {1} {2} to {3}.",
					this.Name,
					give.Quantity,
					moduleName,
					give.Receiver.ReportName));
			}
			else
			{
				lines.Add(string.Format("    Deliver {0} {1} to {2}.",
					give.Quantity,
					moduleName,
					give.Receiver.ReportName));
			}
			if (!string.IsNullOrEmpty(this.Flavour))
			{
				lines.Add(string.Format("    {0}", this.Flavour));
			}
			if (this.RewardCash > 0)
			{
				lines.Add(string.Format("    Reward: {0} cash.", this.RewardCash));
			}
			else if (this.RewardItems != null && this.RewardItems.Count > 0)
			{
				lines.Add(string.Format("    Reward: {0}.", this.formatRewardItemsReport()));
			}
			else if (this.RewardTechnology != null)
			{
				lines.Add(string.Format("    Reward: {0} technology.",
					this.RewardTechnology.ReportName));
			}
			else if (this.RewardItems != null && this.RewardItems.Count > 0)
			{
				lines.Add(string.Format("    Reward: {0}.", this.formatRewardItemsReport()));
			}
			return lines;
		}

		private string formatRewardItemsReport()
		{
			if (this.RewardItems == null || this.RewardItems.Count == 0)
			{
				return string.Empty;
			}

			List<string> parts = new List<string>();
			foreach (ItemStack itemStack in this.RewardItems.Values)
			{
				string name = (itemStack.Quantity > 1)
					? itemStack.ItemType.ReportNameMultiple
					: itemStack.ItemType.ReportName;
				parts.Add(string.Format("{0} {1}", itemStack.Quantity, name));
			}
			return string.Join(", ", parts.ToArray());
		}
	}
}
