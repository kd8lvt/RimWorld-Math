using RimWorld;
using System.Collections.Generic;
using System.Linq;
using Verse;

namespace CrunchyDuck.Math {
	public class MathInfoCardTabDef : Def {
		public string labelKey;
		public int displayOrder;
		public string requiredPackageId;
		public List<MathInfoCardSection> sections = new List<MathInfoCardSection>();

		public string DisplayLabel {
			get {
				if (!labelKey.NullOrEmpty()) {
					return labelKey.Translate().ToString();
				}
				if (!label.NullOrEmpty()) {
					return label.CapitalizeFirst();
				}
				return defName;
			}
		}

		public bool Available =>
			requiredPackageId.NullOrEmpty() ||
			LoadedModManager.RunningModsListForReading.Any(mod => mod.PackageId == requiredPackageId);
	}

	public class MathInfoCardSection {
		public string categoryDefName;
		public MathInfoCardSectionContentMode contentMode = MathInfoCardSectionContentMode.StaticEntries;
		public List<MathInfoCardEntryData> entries = new List<MathInfoCardEntryData>();

		public StatCategoryDef Category =>
			categoryDefName.NullOrEmpty() ? null : DefDatabase<StatCategoryDef>.GetNamedSilentFail(categoryDefName);
	}

	public class MathInfoCardEntryData {
		public string label;
		public string labelKey;
		public bool translateLabel = true;
		public string description;
		public string descriptionKey;
		public bool forceLowercaseStyle;

		public string DisplayLabel {
			get {
				if (!labelKey.NullOrEmpty() && translateLabel) {
					return labelKey.Translate().ToString();
				}
				if (!label.NullOrEmpty()) {
					return label;
				}
				return labelKey ?? string.Empty;
			}
		}

		public string Description {
			get {
				if (!descriptionKey.NullOrEmpty()) {
					return descriptionKey.Translate().ToString();
				}
				return description ?? string.Empty;
			}
		}
	}

	public enum MathInfoCardSectionContentMode {
		StaticEntries,
		SearchableCategories,
		SearchableStats,
		SearchableTraits,
		WorkTags,
		CompositableLoadoutTags
	}
}
