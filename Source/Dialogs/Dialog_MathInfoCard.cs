using CrunchyDuck.Math.ModCompat;
using HarmonyLib;
using RimWorld;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;
using Verse;

namespace CrunchyDuck.Math {
	// TODO: Possibly add a button to copy a variable directly from infocard.


	// oh my god the vanilla game dialog_infocard is programmed so poorly
	// the interface is so simple, yet for some reason instead of abstracting it down,
	// they have a shit load of different modes for different types of defs
	// it is some of the most poorly thought out code i've seen in a while

	// Hi this is Kd - I was thinking of removing this ^ big block of comments, but then I read them and almost died laughing, so they stay. Side-note: I couldn't agree more, Duck. It's real bad.
	class Dialog_MathInfoCard : Window {
		private const string LowercasePrefix = "\u200B";

		public static MethodInfo StatsWorker = AccessTools.Method(typeof(StatsReportUtility), "DrawStatsWorker");
		public static MethodInfo StatsFinalize = AccessTools.Method(typeof(StatsReportUtility), "FinalizeCachedDrawEntries");
		public static FieldInfo statsCache = AccessTools.Field(typeof(StatsReportUtility), "cachedDrawEntries");
#if v1_4
		public static FieldInfo statsCacheValues = AccessTools.Field(typeof(StatsReportUtility), "cachedEntryValues");
#endif

		public List<StatDrawEntry> statEntries;
		public BillComponent attachedBill;
		public override Vector2 InitialSize => new Vector2(950f, 760f);
		public override float Margin => 0.0f;

		// TODO BUG: Using search bar disables scroll.
		public override QuickSearchWidget CommonSearchWidget => StatsReportUtility.QuickSearchWidget;
		public override void Notify_CommonSearchChanged() => StatsReportUtility.Notify_QuickSearchChanged();

		private readonly List<MathInfoCardTabDef> availableTabs;
		private MathInfoCardTabDef selectedTab;

		public Dialog_MathInfoCard(BillComponent bc) {
			attachedBill = bc;
			statEntries = new List<StatDrawEntry>();
			availableTabs = DefDatabase<MathInfoCardTabDef>.AllDefsListForReading
				.Where(def => def.Available)
				.OrderBy(def => def.displayOrder)
				.ToList();
			selectedTab = availableTabs.FirstOrDefault();

#if v1_4
			statsCacheValues.SetValue(null, new List<string>());
#endif

			forcePause = true;
			doCloseX = true;
			doCloseButton = true;
			absorbInputAroundWindow = true;
			closeOnClickedOutside = true;
		}

		public override void Close(bool doCloseSound = true) {
			base.Close(doCloseSound);
		}

		// TODO: It would be nice if you could collapse categorydefs by clicking on them. Maybe add this later.
		public override void DoWindowContents(Rect inRect) {
			if (Math.IsNewImportantVersion()) {
				Find.WindowStack.Add(new Dialog_Updates());
			}
			if (MathSettings.settings.lastVersionInfocardChecked != Math.version) {
				MathSettings.settings.lastVersionInfocardChecked = Math.version;
				MathSettings.settings.Write();
			}

			List<TabRecord> tabs = availableTabs
				.Select(tab => new TabRecord(tab.DisplayLabel, () => selectedTab = tab, selectedTab == tab))
				.ToList();

			Rect label_area = new Rect(inRect);
			label_area = label_area.ContractedBy(18f);
			label_area.height = 34f;
			label_area.xMax -= 34f;

			label_area.x += 34f;
			Text.Font = GameFont.Medium;
			Widgets.Label(label_area, "Math");

			Rect stats_area = new Rect(inRect);
			stats_area.yMin = label_area.yMax + 40f;
			stats_area.yMax += -38f;

			if (tabs.Count > 0) {
				TabDrawer.DrawTabs(stats_area, tabs);
			}

			statEntries = BuildEntriesForSelectedTab();
			statsCache.SetValue(null, new List<StatDrawEntry>());
			statsCache.SetValue(null, statEntries);
			StatsFinalize.Invoke(null, new object[] { statsCache.GetValue(null) });

			// Draw image in top left.
			Rect card_image = new Rect(inRect.x + 9f, label_area.y, 34f, 34f);
			Widgets.ButtonImage(card_image, Resources.infoButtonImage, GUI.color);

			// Draw version number
			Rect version_butt = label_area.RightPartPixels(70);
			version_butt.xMax -= 15;
			if (Widgets.ButtonText(version_butt, "v" + Math.version)) {
				Find.WindowStack.Add(new Dialog_Updates());
			}

			StatsWorker.Invoke(null, new object[] { stats_area.ContractedBy(18f), null, null });
		}

		private List<StatDrawEntry> BuildEntriesForSelectedTab() {
			var stats = new List<StatDrawEntry>();
			if (selectedTab == null) {
				return stats;
			}

			int displayPriority = 10000;
			foreach (MathInfoCardSection section in selectedTab.sections) {
				if (section == null) {
					continue;
				}

				StatCategoryDef category = section.Category;
				if (category == null) {
					Math.TryLogErrorMessage(
						$"missing infocard category '{section.categoryDefName ?? "<null>"}'",
						$"Encountered an error while building info card tab \"{selectedTab.defName}\"");
					continue;
				}

				switch (section.contentMode) {
					case MathInfoCardSectionContentMode.SearchableCategories:
						AddThingCategoryEntries(stats, category, ref displayPriority);
						break;
					case MathInfoCardSectionContentMode.SearchableStats:
						AddStatEntries(stats, category, ref displayPriority);
						break;
					case MathInfoCardSectionContentMode.SearchableTraits:
						AddTraitEntries(stats, category, ref displayPriority);
						break;
					case MathInfoCardSectionContentMode.WorkTags:
						AddWorkTagEntries(stats, category, ref displayPriority);
						break;
					case MathInfoCardSectionContentMode.CompositableLoadoutTags:
						AddCompositableLoadoutEntries(stats, category, ref displayPriority);
						break;
					default:
						AddStaticEntries(stats, section, category, ref displayPriority);
						break;
				}
			}

			return stats;
		}

		private static void AddStaticEntries(List<StatDrawEntry> stats, MathInfoCardSection section, StatCategoryDef category, ref int displayPriority) {
			if (section.entries == null) {
				return;
			}

			foreach (MathInfoCardEntryData entry in section.entries) {
				if (entry == null) {
					continue;
				}

				string label = entry.DisplayLabel;
				if (entry.forceLowercaseStyle) {
					label = LowercasePrefix + label;
				}

				stats.Add(new StatDrawEntry(category, label, "", entry.Description, displayPriority--));
			}
		}

		private static void AddThingCategoryEntries(List<StatDrawEntry> stats, StatCategoryDef category, ref int displayPriority) {
			foreach (ThingCategoryDef categoryDef in MathFilters.CategoryFilter.searchableCategories.Values.OrderBy(def => def.label)) {
				stats.Add(new StatDrawEntry(category, LowercasePrefix + categoryDef.label.ToParameter(), "", categoryDef.description ?? "", displayPriority--));
			}
		}

		private static void AddStatEntries(List<StatDrawEntry> stats, StatCategoryDef category, ref int displayPriority) {
			foreach (StatDef statDef in Math.searchableStats.Values.OrderBy(def => def.label)) {
				stats.Add(new StatDrawEntry(category, LowercasePrefix + statDef.label.ToParameter(), "", statDef.description ?? "", displayPriority--));
			}
		}

		private static void AddTraitEntries(List<StatDrawEntry> stats, StatCategoryDef category, ref int displayPriority) {
			foreach ((TraitDef traitDef, int index) in Math.searchableTraits.Values.OrderBy(value => value.traitDef.degreeDatas[value.index].label)) {
				TraitDegreeData traitData = traitDef.degreeDatas[index];
				stats.Add(new StatDrawEntry(category, LowercasePrefix + traitData.label.ToParameter(), "", traitData.description, displayPriority--));
			}
		}

		private static void AddWorkTagEntries(List<StatDrawEntry> stats, StatCategoryDef category, ref int displayPriority) {
			foreach (string tag in Enum.GetNames(typeof(WorkTags)).OrderBy(tagName => tagName)) {
				stats.Add(new StatDrawEntry(
					category,
					tag,
					"",
					CharacterCardUtility.GetWorkTypesDisabledByWorkTag((WorkTags)Enum.Parse(typeof(WorkTags), tag)),
					displayPriority--));
			}
		}

		private static void AddCompositableLoadoutEntries(List<StatDrawEntry> stats, StatCategoryDef category, ref int displayPriority) {
			IReadOnlyList<object> tags = CompositableLoadoutsSupport.GetTags();
			if (tags.Count == 0) {
				stats.Add(new StatDrawEntry(
					category,
					"CD.M.infocard.compositable_loadouts.no_tags".Translate(),
					"",
					"CD.M.infocard.compositable_loadouts.no_tags.description".Translate(),
					displayPriority--));
				return;
			}

			var tagNames = new SortedSet<string>();
			foreach (object tag in tags) {
				tagNames.Add(CompositableLoadoutsSupport.GetTagName(tag));
			}
			foreach (string tag in tagNames) {
				stats.Add(new StatDrawEntry(
					category,
					"CD.M.infocard.compositable_loadouts.tag".Translate(tag.ToParameter()),
					"",
					"CD.M.infocard.compositable_loadouts.tag.description".Translate(tag),
					displayPriority--));
			}
		}
	}
}
