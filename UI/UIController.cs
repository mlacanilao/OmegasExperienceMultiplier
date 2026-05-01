using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using EvilMask.Elin.ModOptions;
using EvilMask.Elin.ModOptions.UI;
using UnityEngine;
using UnityEngine.UI;

namespace OmegasExperienceMultiplier.UI;

internal static class UIController
{
    private const string EnableExperienceMultiplierToggleId = "EnableExperienceMultiplierToggle";
    private const string ExperienceMultiplierInputId = "ExperienceMultiplierInput";
    private const string ExperienceMultiplierPlaceholderId = "config.experience_multiplier.placeholder";
    private const string SelectedMultiplierDropdownId = "ElementMultiplierDropdown";
    private const string RemoveSelectedMultiplierButtonId = "RemoveElementMultiplierButton";
    private const string ClearElementMultipliersButtonId = "ClearElementMultipliersButton";
    private const string ElementSearchInputId = "ElementSearchInput";
    private const string ElementSearchPlaceholderId = "config.element_multipliers.search.placeholder";
    private const string ElementDropdownId = "ElementDropdown";
    private const string ElementMultiplierInputId = "ElementMultiplierInput";
    private const string ElementMultiplierPlaceholderId = "config.element_multipliers.multiplier.placeholder";
    private const string AddElementMultiplierButtonId = "AddElementMultiplierButton";
    private const string NoMatchesTextId = "config.element_multipliers.no_matches";
    private const string NoOverridesTextId = "config.element_multipliers.no_overrides";
    private const string ClearConfirmDialogId = "config.element_multipliers.clear_confirm";
    private const string ClearConfirmFallbackText = "Clear all custom element multipliers?";
    private const string NoMatchesFallbackText = "No matches";
    private const string NoOverridesFallbackText = "No custom multipliers";

    private static readonly string[] DescriptionLabelIds =
    {
        "config.experience_multiplier.description",
        "config.element_multipliers.description",
        "config.element_multipliers.add_update.description"
    };

    private static readonly List<ElementOption> ElementOptions = new List<ElementOption>();
    private static readonly List<ElementOption> FilteredElementOptions = new List<ElementOption>();
    private static readonly List<ElementMultiplierOption> SelectedMultiplierOptions = new List<ElementMultiplierOption>();
    private static int? selectedOverrideEditElementId;
    private static string? noOverridesDisplayText;

    public static void RegisterUI()
    {
        ModOptionController controller = ModOptionController.Register(guid: ModInfo.Guid, tooptipId: "mod.tooltip");
        if (controller == null)
        {
            OmegasExperienceMultiplier.LogDebug(message: "Failed to register Mod Options controller.");
            return;
        }

        string assemblyLocation = Path.GetDirectoryName(path: Assembly.GetExecutingAssembly().Location) ?? string.Empty;
        string xmlPath = Path.Combine(path1: assemblyLocation, path2: "OmegasExperienceMultiplierConfig.xml");
        string xlsxPath = Path.Combine(path1: assemblyLocation, path2: "translations.xlsx");

        OmegasExperienceMultiplierConfig.InitializeXmlPath(xmlPath: xmlPath);
        OmegasExperienceMultiplierConfig.InitializeTranslationXlsxPath(xlsxPath: xlsxPath);

        if (File.Exists(path: OmegasExperienceMultiplierConfig.XmlPath))
        {
            controller.SetPreBuildWithXml(xml: File.ReadAllText(path: OmegasExperienceMultiplierConfig.XmlPath));
        }
        else
        {
            OmegasExperienceMultiplier.LogDebug(message: $"Mod Options XML not found: {xmlPath}");
        }

        if (File.Exists(path: OmegasExperienceMultiplierConfig.TranslationXlsxPath))
        {
            controller.SetTranslationsFromXslx(path: OmegasExperienceMultiplierConfig.TranslationXlsxPath);
        }
        else
        {
            OmegasExperienceMultiplier.LogDebug(message: $"Mod Options translations not found: {xlsxPath}");
        }

        AlignDescriptionLabels(controller: controller);
        RegisterEvents(controller: controller);
    }

    private static void AlignDescriptionLabels(ModOptionController controller)
    {
        controller.OnBuildUI += builder =>
        {
            foreach (string textId in DescriptionLabelIds)
            {
                OptLabel? text = GetRequiredPreBuild<OptLabel>(builder: builder, id: textId);
                if (text == null)
                {
                    continue;
                }

                text.Align = TextAnchor.UpperLeft;
            }
        };
    }

    private static void RegisterEvents(ModOptionController controller)
    {
        controller.OnBuildUI += builder =>
        {
            SetSelectedOverrideEditElement(elementId: null, addButton: null);

            OptDropdown? selectedDropdown = GetRequiredPreBuild<OptDropdown>(builder: builder, id: SelectedMultiplierDropdownId);
            OptInput? elementMultiplierInput = GetRequiredPreBuild<OptInput>(builder: builder, id: ElementMultiplierInputId);
            OptDropdown? elementDropdown = GetRequiredPreBuild<OptDropdown>(builder: builder, id: ElementDropdownId);
            OptButton? addButton = GetRequiredPreBuild<OptButton>(builder: builder, id: AddElementMultiplierButtonId);
            noOverridesDisplayText = controller.Tr(contentId: NoOverridesTextId);

            BindEnableExperienceMultiplierToggle(
                toggle: GetRequiredPreBuild<OptToggle>(builder: builder, id: EnableExperienceMultiplierToggleId));
            BindMultiplierInput(
                input: GetRequiredPreBuild<OptInput>(builder: builder, id: ExperienceMultiplierInputId),
                placeholderText: controller.Tr(contentId: ExperienceMultiplierPlaceholderId),
                getCurrentValue: () => OmegasExperienceMultiplierConfig.ExperienceMultiplier.Value,
                setValue: value => OmegasExperienceMultiplierConfig.ExperienceMultiplier.Value = value);

            PopulateElementOptions(options: ElementOptions, rows: GetAllElementRows());
            RefreshSelectedMultiplierDropdown(dropdown: selectedDropdown);
            ConfigureSelectedMultiplierDropdown(dropdown: selectedDropdown, multiplierInput: elementMultiplierInput, addButton: addButton);
            ConfigureRemoveSelectedButton(
                button: GetRequiredPreBuild<OptButton>(builder: builder, id: RemoveSelectedMultiplierButtonId),
                selectedDropdown: selectedDropdown,
                multiplierInput: elementMultiplierInput,
                addButton: addButton);
            ConfigureClearButton(
                button: GetRequiredPreBuild<OptButton>(builder: builder, id: ClearElementMultipliersButtonId),
                selectedDropdown: selectedDropdown,
                multiplierInput: elementMultiplierInput,
                addButton: addButton,
                clearConfirmText: controller.Tr(contentId: ClearConfirmDialogId));
            ConfigureElementSearchInput(
                input: GetRequiredPreBuild<OptInput>(builder: builder, id: ElementSearchInputId),
                placeholderText: controller.Tr(contentId: ElementSearchPlaceholderId),
                noMatchesText: controller.Tr(contentId: NoMatchesTextId),
                dropdown: elementDropdown,
                addButton: addButton);
            ConfigureElementDropdown(dropdown: elementDropdown, addButton: addButton);
            ConfigureElementMultiplierInput(
                input: elementMultiplierInput,
                placeholderText: controller.Tr(contentId: ElementMultiplierPlaceholderId),
                getFallbackValue: () => GetElementMultiplierInputFallback(selectedDropdown: selectedDropdown, elementDropdown: elementDropdown));
            ConfigureAddOrUpdateButton(
                button: addButton,
                elementDropdown: elementDropdown,
                multiplierInput: elementMultiplierInput,
                selectedDropdown: selectedDropdown);
            FillMultiplierInputFromSelected(dropdown: selectedDropdown, multiplierInput: elementMultiplierInput, addButton: addButton);
        };
    }

    private static void BindEnableExperienceMultiplierToggle(OptToggle? toggle)
    {
        if (toggle == null)
        {
            return;
        }

        toggle.Checked = OmegasExperienceMultiplierConfig.EnableExperienceMultiplier.Value;
        toggle.OnValueChanged += value =>
        {
            OmegasExperienceMultiplierConfig.EnableExperienceMultiplier.Value = value;
        };
    }

    private static void BindMultiplierInput(
        OptInput? input,
        string? placeholderText,
        Func<float> getCurrentValue,
        Action<float> setValue)
    {
        if (input == null)
        {
            return;
        }

        input.ContentType = InputField.ContentType.Standard;
        input.CharacterLimit = 32;
        input.Text = FormatMultiplier(value: getCurrentValue());
        if (string.IsNullOrWhiteSpace(value: placeholderText) == false)
        {
            input.Placeholder = placeholderText;
        }

        if (input.Base == null)
        {
            return;
        }

        input.Base.onEndEdit.AddListener(value =>
        {
            if (TryParseFiniteFloat(value: value, parsedValue: out float parsedValue) == true)
            {
                setValue(obj: parsedValue);
            }

            input.Text = FormatMultiplier(value: getCurrentValue());
        });
    }

    private static void ConfigureSelectedMultiplierDropdown(OptDropdown? dropdown, OptInput? multiplierInput, OptButton? addButton)
    {
        if (dropdown == null)
        {
            return;
        }

        dropdown.OnValueChanged += _ =>
        {
            FillMultiplierInputFromSelected(dropdown: dropdown, multiplierInput: multiplierInput, addButton: addButton);
        };
    }

    private static void ConfigureElementMultiplierInput(OptInput? input, string? placeholderText, Func<float> getFallbackValue)
    {
        if (input == null)
        {
            return;
        }

        input.ContentType = InputField.ContentType.Standard;
        input.CharacterLimit = 32;
        input.Text = FormatMultiplier(value: getFallbackValue());
        if (string.IsNullOrWhiteSpace(value: placeholderText) == false)
        {
            input.Placeholder = placeholderText;
        }

        if (input.Base == null)
        {
            return;
        }

        input.Base.onEndEdit.AddListener(value =>
        {
            if (TryParseFiniteFloat(value: value, parsedValue: out float parsedValue) == true)
            {
                input.Text = FormatMultiplier(value: parsedValue);
                return;
            }

            input.Text = FormatMultiplier(value: getFallbackValue());
        });
    }

    private static void ConfigureRemoveSelectedButton(OptButton? button, OptDropdown? selectedDropdown, OptInput? multiplierInput, OptButton? addButton)
    {
        if (button == null)
        {
            return;
        }

        button.OnClicked += () =>
        {
            ElementMultiplierOption? selectedOption = GetSelectedMultiplierOption(dropdown: selectedDropdown);
            if (selectedOption == null)
            {
                return;
            }

            OmegasExperienceMultiplierConfig.RemoveElementMultiplier(elementId: selectedOption.Value.ElementId);
            RefreshSelectedMultiplierDropdown(dropdown: selectedDropdown);
            FillMultiplierInputFromSelected(dropdown: selectedDropdown, multiplierInput: multiplierInput, addButton: addButton);
        };
    }

    private static void ConfigureClearButton(
        OptButton? button,
        OptDropdown? selectedDropdown,
        OptInput? multiplierInput,
        OptButton? addButton,
        string? clearConfirmText)
    {
        if (button == null)
        {
            return;
        }

        button.OnClicked += () =>
        {
            if (OmegasExperienceMultiplierConfig.HasElementMultiplierConfigText() == false)
            {
                return;
            }

            string dialogText = string.IsNullOrWhiteSpace(value: clearConfirmText)
                ? ClearConfirmFallbackText
                : clearConfirmText!;
            Dialog.YesNo(
                langDetail: dialogText,
                actionYes: delegate
                {
                    OmegasExperienceMultiplierConfig.ClearElementMultipliers();
                    RefreshSelectedMultiplierDropdown(dropdown: selectedDropdown);
                    FillMultiplierInputFromSelected(dropdown: selectedDropdown, multiplierInput: multiplierInput, addButton: addButton);
                },
                actionNo: null,
                langYes: "yes",
                langNo: "no");
        };
    }

    private static void ConfigureElementSearchInput(
        OptInput? input,
        string? placeholderText,
        string? noMatchesText,
        OptDropdown? dropdown,
        OptButton? addButton)
    {
        RefreshFilteredElementDropdown(
            dropdown: dropdown,
            searchText: input?.Text,
            noMatchesText: noMatchesText,
            addButton: addButton);

        if (input == null)
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(value: placeholderText) == false)
        {
            input.Placeholder = placeholderText;
        }

        input.OnValueChanged += searchText =>
        {
            SetSelectedOverrideEditElement(elementId: null, addButton: addButton);
            RefreshFilteredElementDropdown(
                dropdown: dropdown,
                searchText: searchText,
                noMatchesText: noMatchesText,
                addButton: addButton);
        };
    }

    private static void ConfigureElementDropdown(OptDropdown? dropdown, OptButton? addButton)
    {
        if (dropdown == null)
        {
            return;
        }

        dropdown.OnValueChanged += _ =>
        {
            SetSelectedOverrideEditElement(elementId: null, addButton: addButton);
        };
    }

    private static void ConfigureAddOrUpdateButton(
        OptButton? button,
        OptDropdown? elementDropdown,
        OptInput? multiplierInput,
        OptDropdown? selectedDropdown)
    {
        if (button == null || elementDropdown == null || multiplierInput == null)
        {
            return;
        }

        button.OnClicked += () =>
        {
            if (TryParseFiniteFloat(value: multiplierInput.Text, parsedValue: out float multiplier) == false)
            {
                multiplierInput.Text = FormatMultiplier(value: GetElementMultiplierInputFallback(selectedDropdown: selectedDropdown, elementDropdown: elementDropdown));
                return;
            }

            if (TryGetAddOrUpdateElementId(elementDropdown: elementDropdown, elementId: out int elementId) == false)
            {
                return;
            }

            OmegasExperienceMultiplierConfig.SetElementMultiplier(elementId: elementId, multiplier: multiplier);
            RefreshSelectedMultiplierDropdown(dropdown: selectedDropdown, selectedElementId: elementId);
            SetSelectedOverrideEditElement(elementId: elementId, addButton: button);
            multiplierInput.Text = FormatMultiplier(value: multiplier);
        };
    }

    private static bool TryGetAddOrUpdateElementId(OptDropdown elementDropdown, out int elementId)
    {
        if (selectedOverrideEditElementId.HasValue == true)
        {
            elementId = selectedOverrideEditElementId.Value;
            return true;
        }

        int selectedIndex = elementDropdown.Value;
        if (selectedIndex < 0 || selectedIndex >= FilteredElementOptions.Count)
        {
            elementId = 0;
            return false;
        }

        elementId = FilteredElementOptions[index: selectedIndex].ElementId;
        return true;
    }

    private static void PopulateElementOptions(List<ElementOption> options, IEnumerable<SourceElement.Row> rows)
    {
        options.Clear();

        foreach (SourceElement.Row row in rows)
        {
            options.Add(item: CreateElementOption(row: row));
        }

        options.Sort(comparison: CompareElementOptions);
    }

    private static IEnumerable<SourceElement.Row> GetAllElementRows()
    {
        if (EClass.sources?.elements?.rows == null)
        {
            OmegasExperienceMultiplier.LogDebug(message: "No element rows found in EClass.sources.elements.rows.");
            return Enumerable.Empty<SourceElement.Row>();
        }

        return EClass.sources.elements.rows;
    }

    private static ElementOption CreateElementOption(SourceElement.Row row)
    {
        string displayName = GetElementDisplayName(row: row);
        string text = row.id.ToString(provider: CultureInfo.InvariantCulture);
        if (string.IsNullOrWhiteSpace(value: displayName) == false)
        {
            text = $"{row.id} - {displayName}";
        }

        if (string.IsNullOrWhiteSpace(value: row.alias) == false)
        {
            text = $"{text} ({row.alias})";
        }

        return new ElementOption(
            elementId: row.id,
            alias: row.alias ?? string.Empty,
            name: row.name ?? string.Empty,
            nameJp: row.name_JP ?? string.Empty,
            altName: row.altname ?? string.Empty,
            altNameJp: row.altname_JP ?? string.Empty,
            localizedName: row.GetName() ?? string.Empty,
            text: text);
    }

    private static string GetElementText(int elementId)
    {
        if (EClass.sources?.elements?.map != null &&
            EClass.sources.elements.map.TryGetValue(key: elementId, value: out SourceElement.Row row) == true)
        {
            return CreateElementOption(row: row).Text;
        }

        return elementId.ToString(provider: CultureInfo.InvariantCulture);
    }

    private static string GetElementDisplayName(SourceElement.Row row)
    {
        string displayName = row.GetName();
        if (string.IsNullOrWhiteSpace(value: displayName) == true)
        {
            displayName = row.name;
        }

        if (string.IsNullOrWhiteSpace(value: displayName) == true)
        {
            displayName = row.name_JP;
        }

        return displayName ?? string.Empty;
    }

    private static int CompareElementOptions(ElementOption left, ElementOption right)
    {
        return string.Compare(strA: left.Text, strB: right.Text, comparisonType: StringComparison.CurrentCultureIgnoreCase);
    }

    private static int CompareElementMultiplierOptions(ElementMultiplierOption left, ElementMultiplierOption right)
    {
        return string.Compare(strA: left.Text, strB: right.Text, comparisonType: StringComparison.CurrentCultureIgnoreCase);
    }

    private static IEnumerable<ElementOption> FilterElementOptions(string? searchText)
    {
        if (string.IsNullOrWhiteSpace(value: searchText) == true)
        {
            return ElementOptions;
        }

        string normalizedSearchText = searchText!.Trim();
        return ElementOptions
            .Where(predicate: option => option.Matches(searchText: normalizedSearchText));
    }

    private static void RefreshFilteredElementDropdown(OptDropdown? dropdown, string? searchText, string? noMatchesText, OptButton? addButton)
    {
        FilteredElementOptions.Clear();
        FilteredElementOptions.AddRange(collection: FilterElementOptions(searchText: searchText));
        RefreshAddOrUpdateButtonState(addButton: addButton);

        string noMatchesDisplayText = string.IsNullOrWhiteSpace(value: noMatchesText)
            ? NoMatchesFallbackText
            : noMatchesText!;
        IEnumerable<string> optionTexts = FilteredElementOptions.Count == 0
            ? new[] { noMatchesDisplayText }
            : FilteredElementOptions.Select(selector: option => option.Text);
        SetDropdownOptions(dropdown: dropdown, texts: optionTexts);
    }

    private static void RefreshSelectedMultiplierDropdown(OptDropdown? dropdown, int? selectedElementId = null)
    {
        SelectedMultiplierOptions.Clear();
        foreach (KeyValuePair<int, float> pair in OmegasExperienceMultiplierConfig.GetElementMultipliers())
        {
            string text = $"{GetElementText(elementId: pair.Key)} x {FormatMultiplier(value: pair.Value)}";
            SelectedMultiplierOptions.Add(item: new ElementMultiplierOption(elementId: pair.Key, multiplier: pair.Value, text: text));
        }

        SelectedMultiplierOptions.Sort(comparison: CompareElementMultiplierOptions);

        int selectedIndex = 0;
        if (selectedElementId.HasValue == true)
        {
            int foundIndex = SelectedMultiplierOptions.FindIndex(match: option => option.ElementId == selectedElementId.Value);
            if (foundIndex >= 0)
            {
                selectedIndex = foundIndex;
            }
        }

        string noOverridesText = NoOverridesFallbackText;
        if (string.IsNullOrWhiteSpace(value: noOverridesDisplayText) == false)
        {
            noOverridesText = noOverridesDisplayText!;
        }

        IEnumerable<string> optionTexts = SelectedMultiplierOptions.Count == 0
            ? new[] { noOverridesText }
            : SelectedMultiplierOptions.Select(selector: option => option.Text);
        SetDropdownOptions(dropdown: dropdown, texts: optionTexts, selectedIndex: selectedIndex);
    }

    private static ElementMultiplierOption? GetSelectedMultiplierOption(OptDropdown? dropdown)
    {
        if (dropdown == null)
        {
            return null;
        }

        int selectedIndex = dropdown.Value;
        if (selectedIndex < 0 || selectedIndex >= SelectedMultiplierOptions.Count)
        {
            return null;
        }

        return SelectedMultiplierOptions[index: selectedIndex];
    }

    private static void FillMultiplierInputFromSelected(OptDropdown? dropdown, OptInput? multiplierInput, OptButton? addButton)
    {
        if (multiplierInput == null)
        {
            return;
        }

        ElementMultiplierOption? selectedOption = GetSelectedMultiplierOption(dropdown: dropdown);
        if (selectedOption == null)
        {
            SetSelectedOverrideEditElement(elementId: null, addButton: addButton);
            multiplierInput.Text = FormatMultiplier(value: OmegasExperienceMultiplierConfig.ExperienceMultiplier.Value);
            return;
        }

        SetSelectedOverrideEditElement(elementId: selectedOption.Value.ElementId, addButton: addButton);
        multiplierInput.Text = FormatMultiplier(value: selectedOption.Value.Multiplier);
    }

    private static void SetSelectedOverrideEditElement(int? elementId, OptButton? addButton)
    {
        selectedOverrideEditElementId = elementId;
        RefreshAddOrUpdateButtonState(addButton: addButton);
    }

    private static void RefreshAddOrUpdateButtonState(OptButton? addButton)
    {
        if (addButton == null)
        {
            return;
        }

        addButton.Enabled = selectedOverrideEditElementId.HasValue == true || FilteredElementOptions.Count > 0;
    }

    private static float GetElementMultiplierInputFallback(OptDropdown? selectedDropdown, OptDropdown? elementDropdown)
    {
        if (selectedOverrideEditElementId.HasValue == true)
        {
            ElementMultiplierOption? selectedOption = GetSelectedMultiplierOption(dropdown: selectedDropdown);
            if (selectedOption != null)
            {
                return selectedOption.Value.Multiplier;
            }
        }

        if (elementDropdown != null)
        {
            int selectedIndex = elementDropdown.Value;
            if (selectedIndex >= 0 && selectedIndex < FilteredElementOptions.Count)
            {
                int elementId = FilteredElementOptions[index: selectedIndex].ElementId;
                if (OmegasExperienceMultiplierConfig.TryGetElementMultiplier(elementId: elementId, multiplier: out float multiplier) == true)
                {
                    return multiplier;
                }
            }
        }

        return OmegasExperienceMultiplierConfig.ExperienceMultiplier.Value;
    }

    private static bool TryParseFiniteFloat(string? value, out float parsedValue)
    {
        if (value == null || string.IsNullOrWhiteSpace(value: value) == true)
        {
            parsedValue = 0f;
            return false;
        }

        string trimmedValue = value.Trim();
        if (float.TryParse(
                s: trimmedValue,
                style: NumberStyles.Float,
                provider: CultureInfo.InvariantCulture,
                result: out parsedValue) == false)
        {
            return false;
        }

        if (float.IsNaN(f: parsedValue) == true || float.IsInfinity(f: parsedValue) == true)
        {
            return false;
        }

        return true;
    }

    private static string FormatMultiplier(float value)
    {
        return OmegasExperienceMultiplierConfig.FormatMultiplier(value: value);
    }

    private static void SetDropdownOptions(OptDropdown? dropdown, IEnumerable<string> texts, int selectedIndex = 0)
    {
        if (dropdown?.Base == null)
        {
            return;
        }

        List<string> optionTexts = texts.ToList();
        dropdown.Base.options.Clear();
        foreach (string text in optionTexts)
        {
            dropdown.Base.options.Add(item: new Dropdown.OptionData(text: text));
        }

        if (optionTexts.Count == 0)
        {
            dropdown.Value = 0;
        }
        else
        {
            dropdown.Value = Mathf.Clamp(value: selectedIndex, min: 0, max: optionTexts.Count - 1);
        }

        dropdown.Base.RefreshShownValue();
    }

    private static T? GetRequiredPreBuild<T>(OptionUIBuilder builder, string id) where T : OptUIElement
    {
        T? element = builder.GetPreBuild<T>(id: id);
        if (element == null)
        {
            OmegasExperienceMultiplier.LogDebug(message: $"Missing Mod Options prebuilt element: {id}");
        }

        return element;
    }

    private readonly struct ElementOption
    {
        internal ElementOption(
            int elementId,
            string alias,
            string name,
            string nameJp,
            string altName,
            string altNameJp,
            string localizedName,
            string text)
        {
            ElementId = elementId;
            Alias = alias;
            Name = name;
            NameJp = nameJp;
            AltName = altName;
            AltNameJp = altNameJp;
            LocalizedName = localizedName;
            Text = text;
        }

        internal int ElementId { get; }

        internal string Alias { get; }

        internal string Name { get; }

        internal string NameJp { get; }

        internal string AltName { get; }

        internal string AltNameJp { get; }

        internal string LocalizedName { get; }

        internal string Text { get; }

        internal bool Matches(string searchText)
        {
            if (ElementId.ToString(provider: CultureInfo.InvariantCulture).Contains(value: searchText) == true)
            {
                return true;
            }

            return Alias.Contains(value: searchText, comparisonType: StringComparison.CurrentCultureIgnoreCase) ||
                   Name.Contains(value: searchText, comparisonType: StringComparison.CurrentCultureIgnoreCase) ||
                   NameJp.Contains(value: searchText, comparisonType: StringComparison.CurrentCultureIgnoreCase) ||
                   AltName.Contains(value: searchText, comparisonType: StringComparison.CurrentCultureIgnoreCase) ||
                   AltNameJp.Contains(value: searchText, comparisonType: StringComparison.CurrentCultureIgnoreCase) ||
                   LocalizedName.Contains(value: searchText, comparisonType: StringComparison.CurrentCultureIgnoreCase) ||
                   Text.Contains(value: searchText, comparisonType: StringComparison.CurrentCultureIgnoreCase);
        }
    }

    private readonly struct ElementMultiplierOption
    {
        internal ElementMultiplierOption(int elementId, float multiplier, string text)
        {
            ElementId = elementId;
            Multiplier = multiplier;
            Text = text;
        }

        internal int ElementId { get; }

        internal float Multiplier { get; }

        internal string Text { get; }
    }
}
