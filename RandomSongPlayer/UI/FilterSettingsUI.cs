using BeatSaberMarkupLanguage.Attributes;
using BeatSaberMarkupLanguage.GameplaySetup;
using BeatSaberMarkupLanguage.Parser;
using BeatSaberMarkupLanguage.Util;
using SimpleJSON;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using TMPro;
using UnityEngine;

namespace RandomSongPlayer.UI
{
    public class FilterSettingsUI : NotifiableSingleton<FilterSettingsUI>
    {
        internal static readonly string EMPTY_FIELD = "";
        internal static readonly Color COLOR_RED = new Color(1, 0, 0, 1);
        internal static readonly Color COLOR_ORANGE = new Color(1, (float)0.625, 0, 1);
        internal static readonly Color COLOR_YELLOW = new Color(1, 1, 0, 1);
        internal static readonly Color COLOR_GREEN = new Color(0, 1, 0, 1);
        internal static readonly Color COLOR_WHITE = new Color(1, 1, 1, 1);

        [UIParams]
        private BSMLParserParams parserParams;

        public static void Init()
        {
            GameplaySetup.Instance.AddTab("RandomSongPlayer", "RandomSongPlayer.UI.FilterSettings.bsml", instance);
        }

        #region HelperFunctions
        private bool GetCharHelper(string name)
        {
            if (Filter.FilterHelper.CurrentFilterSet["diffIsCharacteristic"] == null)
                return true;

            foreach (var characteristic in Filter.FilterHelper.CurrentFilterSet["diffIsCharacteristic"].AsArray.Children)
            {
                if (characteristic.Value == name)
                    return true;
            }

            return false;
        }

        private void SetCharHelper(string name, bool value)
        {
            if (value)
            {
                Filter.FilterHelper.CurrentFilterSet["diffIsCharacteristic"].Add(name);

                if (GetCharHelper("Standard") && GetCharHelper("Lawless") && GetCharHelper("Lightshow") && GetCharHelper("OneSaber") && GetCharHelper("NoArrows") && GetCharHelper("90Degree") && GetCharHelper("360Degree"))
                    Filter.FilterHelper.CurrentFilterSet.Remove("diffIsCharacteristic");
            }
            else
            {
                if (Filter.FilterHelper.CurrentFilterSet["diffIsCharacteristic"] == null)
                {
                    Filter.FilterHelper.CurrentFilterSet["diffIsCharacteristic"][0] = "Standard";
                    Filter.FilterHelper.CurrentFilterSet["diffIsCharacteristic"][1] = "Lawless";
                    Filter.FilterHelper.CurrentFilterSet["diffIsCharacteristic"][2] = "Lightshow";
                    Filter.FilterHelper.CurrentFilterSet["diffIsCharacteristic"][3] = "OneSaber";
                    Filter.FilterHelper.CurrentFilterSet["diffIsCharacteristic"][4] = "NoArrows";
                    Filter.FilterHelper.CurrentFilterSet["diffIsCharacteristic"][5] = "90Degree";
                    Filter.FilterHelper.CurrentFilterSet["diffIsCharacteristic"][6] = "360Degree";
                }

                foreach (var characteristic in Filter.FilterHelper.CurrentFilterSet["diffIsCharacteristic"].AsArray.Children)
                {
                    if (characteristic.Value == name)
                    {
                        Filter.FilterHelper.CurrentFilterSet["diffIsCharacteristic"].Remove(characteristic);
                        break;
                    }
                }
            }

            Filter.FilterHelper.SaveCurrent();
            NotifyFilterSetsAltered();
        }

        private bool GetDiffHelper(string name)
        {
            if (Filter.FilterHelper.CurrentFilterSet["diffIsDifficulty"] == null)
                return true;

            foreach (var characteristic in Filter.FilterHelper.CurrentFilterSet["diffIsDifficulty"].AsArray.Children)
            {
                if (characteristic.Value == name)
                    return true;
            }

            return false;
        }

        private void SetDiffHelper(string name, bool value)
        {
            if (value)
            {
                Filter.FilterHelper.CurrentFilterSet["diffIsDifficulty"].Add(name);

                if (GetDiffHelper("easy") && GetDiffHelper("normal") && GetDiffHelper("hard") && GetDiffHelper("expert") && GetDiffHelper("expertplus"))
                    Filter.FilterHelper.CurrentFilterSet.Remove("diffIsDifficulty");
            }
            else
            {
                if (Filter.FilterHelper.CurrentFilterSet["diffIsDifficulty"] == null)
                {
                    Filter.FilterHelper.CurrentFilterSet["diffIsDifficulty"][0] = "easy";
                    Filter.FilterHelper.CurrentFilterSet["diffIsDifficulty"][1] = "normal";
                    Filter.FilterHelper.CurrentFilterSet["diffIsDifficulty"][2] = "hard";
                    Filter.FilterHelper.CurrentFilterSet["diffIsDifficulty"][3] = "expert";
                    Filter.FilterHelper.CurrentFilterSet["diffIsDifficulty"][4] = "expertplus";
                }

                foreach (var diff in Filter.FilterHelper.CurrentFilterSet["diffIsDifficulty"].AsArray.Children)
                {
                    if (diff.Value == name)
                    {
                        Filter.FilterHelper.CurrentFilterSet["diffIsDifficulty"].Remove(diff);
                        break;
                    }
                }
            }

            Filter.FilterHelper.SaveCurrent();
            NotifyFilterSetsAltered();
        }

        private bool GetModHelper(string name)
        {
            if (Filter.FilterHelper.CurrentFilterSet["diffHasMods"] == null)
                return false;

            foreach (var characteristic in Filter.FilterHelper.CurrentFilterSet["diffHasMods"].AsArray.Children)
            {
                if (characteristic.Value == name)
                    return true;
            }

            return false;
        }

        private void SetModHelper(string name, bool value)
        {
            Plugin.Log.Info(name + " -> " + value.ToString());
            if (value)
            {
                Filter.FilterHelper.CurrentFilterSet["diffHasMods"].Add(name);
            }
            else
            {
                foreach (var diff in Filter.FilterHelper.CurrentFilterSet["diffHasMods"].AsArray.Children)
                {
                    if (diff.Value == name)
                    {
                        Filter.FilterHelper.CurrentFilterSet["diffHasMods"].Remove(diff);
                        break;
                    }
                }

                if (!GetModHelper("noodleextensions") && !GetModHelper("mappingextensions") && !GetModHelper("chroma") && !GetModHelper("cinema"))
                    Filter.FilterHelper.CurrentFilterSet.Remove("diffHasMods");
            }

            Filter.FilterHelper.SaveCurrent();
            NotifyFilterSetsAltered();
        }

        private string GetStringHelper(string name)
        {
            if (Filter.FilterHelper.CurrentFilterSet[name] != null)
                return Filter.FilterHelper.CurrentFilterSet[name].Value;
            else
                return EMPTY_FIELD;
        }

        private void SetStringHelper(string name, string value)
        {
            if (value != "")
                Filter.FilterHelper.CurrentFilterSet[name] = value;
            else
                Filter.FilterHelper.CurrentFilterSet.Remove(name);

            Filter.FilterHelper.SaveCurrent();
            NotifyFilterSetsAltered();
        }

        private enum Kind { Int, Dec, Pct, Hex, Dur }

        private sealed class SliderSpec
        {
            public readonly float Min, Max, Step;
            public readonly Kind Kind;
            public SliderSpec(float min, float max, float step, Kind kind) { Min = min; Max = max; Step = step; Kind = kind; }
        }

        // Ranges must match the min/max/increment of the sliders in FilterSettings.bsml.
        private static readonly SliderSpec KEY = new SliderSpec(0f, 393216f, 4096f, Kind.Hex);
        private static readonly SliderSpec RATING = new SliderSpec(0f, 100f, 1f, Kind.Pct);
        private static readonly SliderSpec DURATION = new SliderSpec(0f, 600f, 10f, Kind.Dur);
        private static readonly SliderSpec BPM = new SliderSpec(0f, 400f, 5f, Kind.Int);
        private static readonly SliderSpec NJS = new SliderSpec(0f, 30f, 0.5f, Kind.Dec);
        private static readonly SliderSpec NOTES = new SliderSpec(0f, 5000f, 50f, Kind.Int);
        private static readonly SliderSpec NPS = new SliderSpec(0f, 20f, 0.5f, Kind.Dec);
        private static readonly SliderSpec BOMBS = new SliderSpec(0f, 1000f, 10f, Kind.Int);
        private static readonly SliderSpec BPS = new SliderSpec(0f, 5f, 0.1f, Kind.Dec);
        private static readonly SliderSpec OBSTACLES = new SliderSpec(0f, 500f, 5f, Kind.Int);
        private static readonly SliderSpec OPS = new SliderSpec(0f, 5f, 0.1f, Kind.Dec);
        private static readonly SliderSpec STARS = new SliderSpec(0f, 20f, 0.1f, Kind.Dec);

        private static double ReadStored(JSONNode node, SliderSpec spec)
        {
            switch (spec.Kind)
            {
                case Kind.Hex:
                    return int.TryParse(node.Value, System.Globalization.NumberStyles.HexNumber, System.Globalization.CultureInfo.InvariantCulture, out int key) ? key : 0;
                case Kind.Pct:
                    return node.AsDouble * 100;
                default:
                    return node.AsDouble;
            }
        }

        private static void WriteStored(JSONNode set, string name, SliderSpec spec, float value)
        {
            switch (spec.Kind)
            {
                case Kind.Hex:
                    set[name] = ((int)Math.Round(value)).ToString("x", System.Globalization.CultureInfo.InvariantCulture);
                    break;
                case Kind.Pct:
                    set[name].AsDouble = Math.Round(value / 100.0, 4);
                    break;
                case Kind.Int:
                case Kind.Dur:
                    set[name].AsInt = (int)Math.Round(value);
                    break;
                default:
                    set[name].AsDouble = Math.Round(value, 3);
                    break;
            }
        }

        // A slider resting at its far end (lowest for min, highest for max) means "no filter".
        private float GetSlider(string name, bool isMin, SliderSpec spec)
        {
            JSONNode node = Filter.FilterHelper.CurrentFilterSet[name];
            if (node == null)
                return isMin ? spec.Min : spec.Max;
            return (float)Math.Max(spec.Min, Math.Min(spec.Max, ReadStored(node, spec)));
        }

        private void SetSlider(string name, string partner, bool isMin, SliderSpec spec, float value)
        {
            JSONNode set = Filter.FilterHelper.CurrentFilterSet;
            float eps = spec.Step / 2;
            bool unset = isMin ? value <= spec.Min + eps : value >= spec.Max - eps;
            bool partnerChanged = false;

            if (unset)
            {
                set.Remove(name);
            }
            else
            {
                WriteStored(set, name, spec, value);
                // keep min <= max by dragging the other slider along
                JSONNode other = set[partner];
                if (other != null)
                {
                    double otherValue = ReadStored(other, spec);
                    if (isMin ? value > otherValue : value < otherValue)
                    {
                        WriteStored(set, partner, spec, value);
                        partnerChanged = true;
                    }
                }
            }

            Filter.FilterHelper.SaveCurrent();
            if (partnerChanged)
                NotifyFilterSetsAltered();
            else
            {
                findMapButton.interactable = true;
                ChangeWarning("", COLOR_WHITE);
            }
        }

        private static string FormatValue(SliderSpec spec, float v)
        {
            var inv = System.Globalization.CultureInfo.InvariantCulture;
            switch (spec.Kind)
            {
                case Kind.Hex: return ((int)Math.Round(v)).ToString("X", inv);
                case Kind.Pct: return v.ToString("0", inv) + "%";
                case Kind.Dur: return ((int)v / 60).ToString(inv) + ":" + ((int)v % 60).ToString("00", inv);
                case Kind.Dec: return v.ToString("0.0", inv);
                default: return v.ToString("0", inv);
            }
        }

        private static string FormatMin(SliderSpec spec, float v) { return v <= spec.Min + spec.Step / 2 ? "Any" : FormatValue(spec, v); }
        private static string FormatMax(SliderSpec spec, float v) { return v >= spec.Max - spec.Step / 2 ? "Any" : FormatValue(spec, v); }

        #region SliderFormatters
        [UIAction("fmin-key")] private string FmtMinKey(float v) => FormatMin(KEY, v);
        [UIAction("fmax-key")] private string FmtMaxKey(float v) => FormatMax(KEY, v);
        [UIAction("fmin-rating")] private string FmtMinRating(float v) => FormatMin(RATING, v);
        [UIAction("fmax-rating")] private string FmtMaxRating(float v) => FormatMax(RATING, v);
        [UIAction("fmin-duration")] private string FmtMinDuration(float v) => FormatMin(DURATION, v);
        [UIAction("fmax-duration")] private string FmtMaxDuration(float v) => FormatMax(DURATION, v);
        [UIAction("fmin-bpm")] private string FmtMinBPM(float v) => FormatMin(BPM, v);
        [UIAction("fmax-bpm")] private string FmtMaxBPM(float v) => FormatMax(BPM, v);
        [UIAction("fmin-njs")] private string FmtMinNJS(float v) => FormatMin(NJS, v);
        [UIAction("fmax-njs")] private string FmtMaxNJS(float v) => FormatMax(NJS, v);
        [UIAction("fmin-notes")] private string FmtMinNotes(float v) => FormatMin(NOTES, v);
        [UIAction("fmax-notes")] private string FmtMaxNotes(float v) => FormatMax(NOTES, v);
        [UIAction("fmin-nps")] private string FmtMinNPS(float v) => FormatMin(NPS, v);
        [UIAction("fmax-nps")] private string FmtMaxNPS(float v) => FormatMax(NPS, v);
        [UIAction("fmin-bombs")] private string FmtMinBombs(float v) => FormatMin(BOMBS, v);
        [UIAction("fmax-bombs")] private string FmtMaxBombs(float v) => FormatMax(BOMBS, v);
        [UIAction("fmin-bps")] private string FmtMinBPS(float v) => FormatMin(BPS, v);
        [UIAction("fmax-bps")] private string FmtMaxBPS(float v) => FormatMax(BPS, v);
        [UIAction("fmin-obstacles")] private string FmtMinObstacles(float v) => FormatMin(OBSTACLES, v);
        [UIAction("fmax-obstacles")] private string FmtMaxObstacles(float v) => FormatMax(OBSTACLES, v);
        [UIAction("fmin-ops")] private string FmtMinOPS(float v) => FormatMin(OPS, v);
        [UIAction("fmax-ops")] private string FmtMaxOPS(float v) => FormatMax(OPS, v);
        [UIAction("fmin-starsscoresaber")] private string FmtMinStarsScoreSaber(float v) => FormatMin(STARS, v);
        [UIAction("fmax-starsscoresaber")] private string FmtMaxStarsScoreSaber(float v) => FormatMax(STARS, v);
        [UIAction("fmin-starsbeatleader")] private string FmtMinStarsBeatLeader(float v) => FormatMin(STARS, v);
        [UIAction("fmax-starsbeatleader")] private string FmtMaxStarsBeatLeader(float v) => FormatMax(STARS, v);
        #endregion
        #endregion

        #region uhhyes
        private void NotifyFilterSetsAltered()
        {
            UpdateFilterSets();
            parserParams.EmitEvent("reload");
            findMapButton.interactable = true;
            ChangeWarning("", COLOR_WHITE);
        }

        [UIAction("#post-parse")]
        public void Setup()
        {
            NotifyFilterSetsAltered();
            Filter.FilterHelper.OnFilterSetsAltered += NotifyFilterSetsAltered;
        }

        private void UpdateFilterSets()
        {
            filterSetNames.Clear();
            filterSetNames.AddRange(Filter.FilterHelper.GetFilterSetNames());
            currentSelected = Filter.FilterHelper.CurrentFilterSetName;
            filterSetDropDown.UpdateChoices();
        }
        #endregion

        #region TabGeneral
        [UIValue("FilterSetList")]
        public List<object> filterSetNames = new List<object>() { "default" };

        [UIValue("CurrentFilterSet")]
        public string currentSelected = "default";

        [UIComponent("random-button")]
        internal UnityEngine.UI.Button findMapButton;

        [UIComponent("filterset-list")]
        internal BeatSaberMarkupLanguage.Components.Settings.DropDownListSetting filterSetDropDown;

        [UIComponent("warning-text")]
        internal TextMeshProUGUI warningText;

        [UIAction("switch-filter")]
        private void SwitchFilterSet(string choice)
        {
            Filter.FilterHelper.TrySetCurrentFilter(choice);
        }

        [UIAction("new-filter")]
        private void NewFilterSet(string name)
        {
            string filterName = string.Join("_", name.Split(Path.GetInvalidFileNameChars()));
            filterName = filterName.Trim();
            if (filterName != string.Empty)
            {
                if (invalidFilenames.Contains(filterName)) filterName += "_";
                Filter.FilterHelper.NewOrSelect(filterName);
            }
        }

        private readonly string[] invalidFilenames =
        {
            "AUX", "CON", "NUL", "PRN", "COM1", "COM2", "COM3", "COM4", "COM5", "COM6", "COM7", "COM8",
            "COM9", "LPT1", "LPT2", "LPT3", "LPT4", "LPT5", "LPT6", "LPT7", "LPT8", "LPT9"
        };

        [UIAction("del-filter")]
        private void DeleteFilterSet()
        {
            Plugin.Log.Debug("Deleting current filterset");
            Filter.FilterHelper.DeleteCurrent();
        }

        [UIAction("find-map")]
        internal async void FindMap()
        {
            await GenerateMap();
        }

        internal async Task GenerateMap()
        {
            findMapButton.interactable = false;
            QuickButtonUI.instance.button.interactable = false;

            await MapSelector.SelectRandomSongAsync();
            if (Plugin.RandomSongsFolder?.LevelPack is null)
            {
                ChangeWarning("Wait for SongCore to finish loading level packs!", FilterSettingsUI.COLOR_ORANGE);
            }
            else if (RandomSongGenerator.InitialCache is null)
            {
                ChangeWarning("Something went wrong!", COLOR_RED);
            }
            else if (RandomSongGenerator.InitialCache.count == 0)
            {
                ChangeWarning("Could not find a map using these filters!", COLOR_ORANGE);
            }
            else if (RandomSongGenerator.AllMapsInCache && RandomSongGenerator.CurrentCache.Count == 0)
            {
                ChangeWarning("All maps with this filter have been used.", COLOR_YELLOW);
            }
            else
            {
                ChangeWarning("", COLOR_WHITE);
            }

            findMapButton.interactable = true;
            QuickButtonUI.instance.button.interactable = true;
        }

        internal void ChangeWarning(string text, Color color)
        {
            warningText.text = text;
            warningText.color = color;
        }
        #endregion

        #region TabBasic
        [UIValue("MinKey")]
        public float MinKey
        {
            get { return GetSlider("mapMinKey", true, KEY); }
            set { SetSlider("mapMinKey", "mapMaxKey", true, KEY, value); }
        }

        [UIValue("MaxKey")]
        public float MaxKey
        {
            get { return GetSlider("mapMaxKey", false, KEY); }
            set { SetSlider("mapMaxKey", "mapMinKey", false, KEY, value); }
        }

        [UIValue("MinRating")]
        public float MinRating
        {
            get { return GetSlider("mapMinRating", true, RATING); }
            set { SetSlider("mapMinRating", "mapMaxRating", true, RATING, value); }
        }

        [UIValue("MaxRating")]
        public float MaxRating
        {
            get { return GetSlider("mapMaxRating", false, RATING); }
            set { SetSlider("mapMaxRating", "mapMinRating", false, RATING, value); }
        }

        [UIValue("MinDuration")]
        public float MinDuration
        {
            get { return GetSlider("mapMinDuration", true, DURATION); }
            set { SetSlider("mapMinDuration", "mapMaxDuration", true, DURATION, value); }
        }

        [UIValue("MaxDuration")]
        public float MaxDuration
        {
            get { return GetSlider("mapMaxDuration", false, DURATION); }
            set { SetSlider("mapMaxDuration", "mapMinDuration", false, DURATION, value); }
        }

        [UIValue("MinBPM")]
        public float MinBPM
        {
            get { return GetSlider("mapMinBPM", true, BPM); }
            set { SetSlider("mapMinBPM", "mapMaxBPM", true, BPM, value); }
        }

        [UIValue("MaxBPM")]
        public float MaxBPM
        {
            get { return GetSlider("mapMaxBPM", false, BPM); }
            set { SetSlider("mapMaxBPM", "mapMinBPM", false, BPM, value); }
        }

        [UIValue("MinNJS")]
        public float MinNJS
        {
            get { return GetSlider("diffMinNJS", true, NJS); }
            set { SetSlider("diffMinNJS", "diffMaxNJS", true, NJS, value); }
        }

        [UIValue("MaxNJS")]
        public float MaxNJS
        {
            get { return GetSlider("diffMaxNJS", false, NJS); }
            set { SetSlider("diffMaxNJS", "diffMinNJS", false, NJS, value); }
        }
        #endregion

        #region TabMode        
        [UIValue("CharStandardToggle")]
        public bool CharStandardToggle
        {
            get { return GetCharHelper("Standard"); }
            set { SetCharHelper("Standard", value); }
        }

        [UIValue("CharLawlessToggle")]
        public bool CharLawlessToggle
        {
            get { return GetCharHelper("Lawless"); }
            set { SetCharHelper("Lawless", value); }
        }

        [UIValue("CharSingleSaberToggle")]
        public bool CharSingleSaberToggle
        {
            get { return GetCharHelper("OneSaber"); }
            set { SetCharHelper("OneSaber", value); }
        }

        [UIValue("CharLightshowToggle")]
        public bool CharLightshowToggle
        {
            get { return GetCharHelper("Lightshow"); }
            set { SetCharHelper("Lightshow", value); }
        }

        [UIValue("CharNoArrowsToggle")]
        public bool CharNoArrowsToggle
        {
            get { return GetCharHelper("NoArrows"); }
            set { SetCharHelper("NoArrows", value); }
        }

        [UIValue("Char90DegreeToggle")]
        public bool Char90DegreeToggle
        {
            get { return GetCharHelper("90Degree"); }
            set { SetCharHelper("90Degree", value); }
        }

        [UIValue("Char360DegreeToggle")]
        public bool Char360DegreeToggle
        {
            get { return GetCharHelper("360Degree"); }
            set { SetCharHelper("360Degree", value); }
        }

        [UIValue("DiffEasyToggle")]
        public bool DiffEasyToggle
        {
            get { return GetDiffHelper("easy"); }
            set { SetDiffHelper("easy", value); }
        }

        [UIValue("DiffNormalToggle")]
        public bool DiffNormalToggle
        {
            get { return GetDiffHelper("normal"); }
            set { SetDiffHelper("normal", value); }
        }

        [UIValue("DiffHardToggle")]
        public bool DiffHardToggle
        {
            get { return GetDiffHelper("hard"); }
            set { SetDiffHelper("hard", value); }
        }

        [UIValue("DiffExpertToggle")]
        public bool DiffExpertToggle
        {
            get { return GetDiffHelper("expert"); }
            set { SetDiffHelper("expert", value); }
        }

        [UIValue("DiffExpertplusToggle")]
        public bool DiffExpertplusToggle
        {
            get { return GetDiffHelper("expertplus"); }
            set { SetDiffHelper("expertplus", value); }
        }

        [UIValue("ModNoodleextensionsToggle")]
        public bool ModNoodleextensionsToggle
        {
            get { return GetModHelper("noodleextensions"); }
            set { SetModHelper("noodleextensions", value); }
        }

        [UIValue("ModMappingextensionsToggle")]
        public bool ModMappingextensionsToggle
        {
            get { return GetModHelper("mappingextensions"); }
            set { SetModHelper("mappingextensions", value); }
        }

        [UIValue("ModChromaToggle")]
        public bool ModChromaToggle
        {
            get { return GetModHelper("chroma"); }
            set { SetModHelper("chroma", value); }
        }

        [UIValue("ModCinemaToggle")]
        public bool ModCinemaToggle
        {
            get { return GetModHelper("cinema"); }
            set { SetModHelper("cinema", value); }
        }
        #endregion

        #region TabObjects
        [UIValue("MinNotes")]
        public float MinNotes
        {
            get { return GetSlider("diffMinNotes", true, NOTES); }
            set { SetSlider("diffMinNotes", "diffMaxNotes", true, NOTES, value); }
        }

        [UIValue("MaxNotes")]
        public float MaxNotes
        {
            get { return GetSlider("diffMaxNotes", false, NOTES); }
            set { SetSlider("diffMaxNotes", "diffMinNotes", false, NOTES, value); }
        }

        [UIValue("MinNPS")]
        public float MinNPS
        {
            get { return GetSlider("diffMinNPS", true, NPS); }
            set { SetSlider("diffMinNPS", "diffMaxNPS", true, NPS, value); }
        }

        [UIValue("MaxNPS")]
        public float MaxNPS
        {
            get { return GetSlider("diffMaxNPS", false, NPS); }
            set { SetSlider("diffMaxNPS", "diffMinNPS", false, NPS, value); }
        }

        [UIValue("MinBombs")]
        public float MinBombs
        {
            get { return GetSlider("diffMinBombs", true, BOMBS); }
            set { SetSlider("diffMinBombs", "diffMaxBombs", true, BOMBS, value); }
        }

        [UIValue("MaxBombs")]
        public float MaxBombs
        {
            get { return GetSlider("diffMaxBombs", false, BOMBS); }
            set { SetSlider("diffMaxBombs", "diffMinBombs", false, BOMBS, value); }
        }

        [UIValue("MinBPS")]
        public float MinBPS
        {
            get { return GetSlider("diffMinBPS", true, BPS); }
            set { SetSlider("diffMinBPS", "diffMaxBPS", true, BPS, value); }
        }

        [UIValue("MaxBPS")]
        public float MaxBPS
        {
            get { return GetSlider("diffMaxBPS", false, BPS); }
            set { SetSlider("diffMaxBPS", "diffMinBPS", false, BPS, value); }
        }

        [UIValue("MinObstacles")]
        public float MinObstacles
        {
            get { return GetSlider("diffMinObstacles", true, OBSTACLES); }
            set { SetSlider("diffMinObstacles", "diffMaxObstacles", true, OBSTACLES, value); }
        }

        [UIValue("MaxObstacles")]
        public float MaxObstacles
        {
            get { return GetSlider("diffMaxObstacles", false, OBSTACLES); }
            set { SetSlider("diffMaxObstacles", "diffMinObstacles", false, OBSTACLES, value); }
        }

        [UIValue("MinOPS")]
        public float MinOPS
        {
            get { return GetSlider("diffMinOPS", true, OPS); }
            set { SetSlider("diffMinOPS", "diffMaxOPS", true, OPS, value); }
        }

        [UIValue("MaxOPS")]
        public float MaxOPS
        {
            get { return GetSlider("diffMaxOPS", false, OPS); }
            set { SetSlider("diffMaxOPS", "diffMinOPS", false, OPS, value); }
        }
        #endregion

        #region TabExtra
        [UIValue("MinStarsScoreSaber")]
        public float MinStarsScoreSaber
        {
            get { return GetSlider("diffMinStarsScoreSaber", true, STARS); }
            set { SetSlider("diffMinStarsScoreSaber", "diffMaxStarsScoreSaber", true, STARS, value); }
        }

        [UIValue("MaxStarsScoreSaber")]
        public float MaxStarsScoreSaber
        {
            get { return GetSlider("diffMaxStarsScoreSaber", false, STARS); }
            set { SetSlider("diffMaxStarsScoreSaber", "diffMinStarsScoreSaber", false, STARS, value); }
        }

        [UIValue("MinStarsBeatLeader")]
        public float MinStarsBeatLeader
        {
            get { return GetSlider("diffMinStarsBeatLeader", true, STARS); }
            set { SetSlider("diffMinStarsBeatLeader", "diffMaxStarsBeatLeader", true, STARS, value); }
        }

        [UIValue("MaxStarsBeatLeader")]
        public float MaxStarsBeatLeader
        {
            get { return GetSlider("diffMaxStarsBeatLeader", false, STARS); }
            set { SetSlider("diffMaxStarsBeatLeader", "diffMinStarsBeatLeader", false, STARS, value); }
        }

        [UIValue("Preset")]
        public string Preset
        {
            get { return GetStringHelper("preset"); }
            set { SetStringHelper("preset", value); }
        }
        #endregion
    }
}