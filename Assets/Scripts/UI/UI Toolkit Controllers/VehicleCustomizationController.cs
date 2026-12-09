using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Assets.Scripts.Ui
{
    public sealed class VehicleCustomizationController : MonoBehaviour
    {
        [Serializable]
        public sealed class VehiclePartItem
        {
            public string id;
            public string category = "paint"; // paint, wrap, exhaust, trail, glow, aero, core, perf, loadout
            public string subType = "METALLIC"; // SOLID, METALLIC, SPECIAL, etc.
            public string displayName;
            public string rarity = "EPIC"; // COMMON, RARE, EPIC, LEGENDARY
            public string description;
            public bool isUnlocked = true;
            public string unlockRequirement;
            public string unlockProgressText;
            [Range(0f, 1f)] public float unlockProgress;
            public bool opensShop;
            public Color swatchColor = new Color32(150, 80, 255, 255);
            public Sprite artwork;
        }

        [Serializable]
        public sealed class SavedLookPreset
        {
            public string id;
            public string name;
            public string scope = "THIS RACER"; // THIS RACER or ALL RACERS
            public Dictionary<string, string> equippedByCategory = new();
        }

        [Header("Renderer & Vehicle Context")]
        [SerializeField] private PanelRenderer panelRenderer;
        [SerializeField] private string vehicleClassLabel = "RACER";
        [SerializeField] private string vehicleModelName = "ZEPHYR GT-X";
        [SerializeField] private string vehicleAccentClass = "accent-cyan";

        [Header("Parts")]
        [SerializeField] private List<VehiclePartItem> parts = new();

        [Header("Finish Options")]
        [SerializeField] private List<string> finishOptions = new() { "GLOSS", "MATTE", "METALLIC", "HOLO" };

        [Header("Max Saved Looks")]
        [SerializeField] private int maxSavedLooks = 12;

        private static readonly string[] CategoryIds =
        {
            "paint", "wrap", "exhaust", "trail", "glow", "aero", "core", "perf", "loadout"
        };

        private static readonly string[] RarityClasses =
        {
            "rarity-common", "rarity-rare", "rarity-epic", "rarity-legendary"
        };

        private static readonly string[] AccentClasses =
        {
            "accent-cyan", "accent-amber", "accent-red", "accent-magenta", "accent-violet"
        };

        private VisualElement _root;
        private VisualElement _looksDrawer;
        private VisualElement _hud;

        // Detail card elements
        private VisualElement _detailCard;
        private Label _detailCategory;
        private Label _detailRarityTag;
        private Label _detailState;
        private Label _detailName;
        private Label _detailDesc;
        private VisualElement _detailOptRow;
        private VisualElement _detailUnlockBox;
        private Label _detailUnlockReq;
        private VisualElement _detailUnlockFill;
        private Label _detailUnlockProg;
        private Button _btnGotoShop;
        private Button _btnEquipItem;
        private Button _btnLockedItem;

        // Current Look card elements
        private Label _lookCountLabel;
        private ScrollView _lookChangesScroll;
        private Label _lookEmptyLabel;
        private Button _btnRevertLook;
        private Button _btnSaveLook;
        private Button _btnOpenLooks;
        private Label _looksCountLabel;

        // Strip elements
        private Label _stripTitle;
        private Label _stripCount;
        private VisualElement _stripPages;
        private ScrollView _activeStripList;

        // Looks drawer elements
        private Button _btnCloseLooks;
        private TextField _lookNameInput;
        private Button _btnScopeVehicle;
        private Button _btnScopeClass;
        private Button _btnDrawerSaveLook;
        private ScrollView _looksDrawerList;

        // State
        private readonly Dictionary<string, Button> _categoryButtons = new();
        private readonly Dictionary<string, string> _committedByCategory = new();
        private readonly Dictionary<string, string> _stagedByCategory = new();
        private readonly List<SavedLookPreset> _savedLooks = new();
        private readonly List<Button> _subTabChips = new();
        private readonly List<Button> _ownershipChips = new();
        private readonly List<Button> _finishChips = new();
        private readonly List<Button> _camButtons = new();

        private string _activeCategory = "paint";
        private string _activeSubTypeFilter = "ALL TYPES";
        private string _activeOwnershipFilter = "ALL";
        private string _selectedFinish = "METALLIC";
        private string _selectedPartId;
        private string _lookScope = "THIS RACER";
        private bool _autoRotateEnabled;
        private bool _uiHidden;
        private int _lastAppliedVersion;

        public event Action<string> OnCategorySelected;
        public event Action<string, VehiclePartItem> OnPartPreviewed;
        public event Action<string, string> OnPartStagedToLook;
        public event Action<Dictionary<string, string>> OnLookSaved;
        public event Action<Dictionary<string, string>> OnLookReverted;
        public event Action<string> OnCameraViewSelected;
        public event Action<bool> OnAutoRotateToggled;
        public event Action OnCaptureRequested;
        public event Action OnOpenShopRequested;

        private void OnEnable()
        {
            if (panelRenderer == null)
                panelRenderer = GetComponent<PanelRenderer>();

            if (panelRenderer == null)
                return;

            _lastAppliedVersion = 0;
            panelRenderer.RegisterUIReloadCallback(OnUIReload);
        }

        private void OnDisable()
        {
            if (panelRenderer != null)
                panelRenderer.UnregisterUIReloadCallback(OnUIReload);

            _lastAppliedVersion = 0;
        }

        private void OnUIReload(PanelRenderer sender, VisualElement rootElement, int version)
        {
            if (rootElement == null)
                return;

            if (version == _lastAppliedVersion && _root == rootElement)
                return;

            _lastAppliedVersion = version;
            _root = rootElement;

            CacheElements();
            SeedDefaultsIfEmpty();
            ApplyVehicleAccent();
            UpdateHeaderEyebrow();

            BindCategories();
            BindFinishChips();
            BindDetailActions();
            BindLookPanel();
            BindLooksDrawer();
            BindStripFiltersAndCams();

            SelectCategory(_activeCategory);
            RefreshLookPanel();
            RefreshLooksLibraryCount();
        }

        private void CacheElements()
        {
            _hud = _root.Q<VisualElement>("hud");
            _looksDrawer = _root.Q<VisualElement>("looks-drawer");

            _detailCard = _root.Q<VisualElement>(className: "vc-info");
            _detailCategory = _root.Q<Label>("detail-category");
            _detailRarityTag = _detailCard?.Q<Label>(className: "tag");
            _detailState = _root.Q<Label>("detail-state");
            _detailName = _root.Q<Label>("detail-name");
            _detailDesc = _detailCard?.Q<Label>(className: "vc-info__desc");
            _detailOptRow = _detailCard?.Q<VisualElement>(className: "vc-info__opt");
            _detailUnlockBox = _detailCard?.Q<VisualElement>(className: "vc-info__unlock");
            _detailUnlockReq = _detailUnlockBox?.Q<Label>(className: "vc-info__req");
            _detailUnlockFill = _detailUnlockBox?.Q<VisualElement>(className: "vc-info__fill");
            _detailUnlockProg = _detailUnlockBox?.Q<Label>(className: "vc-info__prog");

            _btnGotoShop = _root.Q<Button>("btn-goto-shop");
            _btnEquipItem = _root.Q<Button>("btn-equip-item");
            _btnLockedItem = _root.Q<Button>("btn-locked-item");

            _lookCountLabel = _root.Q<Label>("look-count");
            _lookChangesScroll = _root.Q<ScrollView>("look-changes");
            _lookEmptyLabel = _root.Q<Label>("look-empty");
            _btnRevertLook = _root.Q<Button>("btn-revert-look");
            _btnSaveLook = _root.Q<Button>("btn-save-look");
            _btnOpenLooks = _root.Q<Button>("btn-open-looks");
            _looksCountLabel = _root.Q<Label>("looks-count");

            _stripTitle = _root.Q<Label>("strip-title");
            _stripCount = _root.Q<Label>("strip-count");
            _stripPages = _root.Q<VisualElement>(className: "cz-strip__pages");
            _activeStripList = _stripPages?.Q<ScrollView>(className: "cz-list");

            _btnCloseLooks = _root.Q<Button>("btn-close-looks");
            _lookNameInput = _root.Q<TextField>("look-name-input");
            _btnScopeVehicle = _root.Q<Button>("scope-vehicle");
            _btnScopeClass = _root.Q<Button>("scope-class");
            _btnDrawerSaveLook = _root.Q<Button>("btn-drawer-save-look");
            _looksDrawerList = _root.Q<ScrollView>("looks-list");

            _categoryButtons.Clear();
            foreach (string cat in CategoryIds)
            {
                Button btn = _root.Q<Button>($"cat-{cat}");
                if (btn != null)
                    _categoryButtons[cat] = btn;
            }
        }

        private void SeedDefaultsIfEmpty()
        {
            if (parts.Count == 0)
            {
                parts.AddRange(new[]
                {
                    new VehiclePartItem { id = "paint-void-blue", category = "paint", subType = "METALLIC", displayName = "VOID BLUE", rarity = "RARE", description = "DEEP ORBITAL BLUE FINISH WITH SUBTLE CLEARCOAT REFLECTION.", isUnlocked = true, swatchColor = new Color32(20, 40, 120, 255) },
                    new VehiclePartItem { id = "paint-neon-cyan", category = "paint", subType = "SOLID", displayName = "NEON CYAN", rarity = "COMMON", description = "HIGH-CONTRAST SYNTHETIC CYAN COATING.", isUnlocked = true, swatchColor = new Color32(0, 229, 255, 255) },
                    new VehiclePartItem { id = "paint-hot-pink", category = "paint", subType = "SOLID", displayName = "HOT PINK", rarity = "COMMON", description = "VIBRANT CIRCUIT MAGENTA-PINK PIGMENT.", isUnlocked = true, swatchColor = new Color32(255, 46, 176, 255) },
                    new VehiclePartItem { id = "paint-solar-gold", category = "paint", subType = "METALLIC", displayName = "SOLAR GOLD", rarity = "RARE", description = "WARM METALLIC ALLOY GOLD FOR SHOWROOM RUNS.", isUnlocked = true, swatchColor = new Color32(255, 190, 0, 255) },
                    new VehiclePartItem { id = "paint-toxic-green", category = "paint", subType = "SOLID", displayName = "TOXIC GREEN", rarity = "COMMON", description = "ACID RADIATION GREEN WITH SHARP SPECULAR HIGHLIGHTS.", isUnlocked = true, swatchColor = new Color32(70, 255, 160, 255) },
                    new VehiclePartItem { id = "paint-chrome-silver", category = "paint", subType = "METALLIC", displayName = "CHROME SILVER", rarity = "EPIC", description = "MIRRORED TITANIUM-CHROME REFLECTIVE COAT.", isUnlocked = true, swatchColor = new Color32(200, 210, 225, 255) },
                    new VehiclePartItem { id = "paint-obsidian", category = "paint", subType = "SOLID", displayName = "OBSIDIAN", rarity = "RARE", description = "STEALTH CARBON-DARK BASE COAT.", isUnlocked = true, swatchColor = new Color32(14, 18, 30, 255) },
                    new VehiclePartItem { id = "paint-plasma-violet", category = "paint", subType = "SPECIAL", displayName = "PLASMA VIOLET", rarity = "EPIC", description = "DEEP VIOLET WITH A PLASMA SHEEN THAT BRIGHTENS UNDER BOOST.", isUnlocked = false, unlockRequirement = "PILOT LEVEL 18", unlockProgressText = "14 / 18", unlockProgress = 0.78f, swatchColor = new Color32(150, 80, 255, 255) },
                    new VehiclePartItem { id = "paint-crimson-flare", category = "paint", subType = "SPECIAL", displayName = "CRIMSON FLARE", rarity = "EPIC", description = "REACTIVE SCARLET CLEARCOAT AWARDED IN NEON GP EVENTS.", isUnlocked = false, unlockRequirement = "EVENT: NEON GP", unlockProgressText = "0 / 1", unlockProgress = 0f, swatchColor = new Color32(255, 60, 80, 255) },
                    new VehiclePartItem { id = "paint-glacier-white", category = "paint", subType = "METALLIC", displayName = "GLACIER WHITE", rarity = "RARE", description = "CRISP POLAR WHITE WITH FROSTED PEARL MICRO-FLAKE.", isUnlocked = false, unlockRequirement = "SHOP", unlockProgressText = "AVAILABLE", unlockProgress = 0f, opensShop = true, swatchColor = new Color32(240, 248, 255, 255) },
                    new VehiclePartItem { id = "trail-ember-streak", category = "trail", subType = "SPECIAL", displayName = "EMBER STREAK", rarity = "RARE", description = "TRAILING SPARKS AND WARM TURBINE EMBERS ON BOOST.", isUnlocked = true, swatchColor = new Color32(255, 120, 40, 255) },
                    new VehiclePartItem { id = "glow-magenta-pulse", category = "glow", subType = "SPECIAL", displayName = "MAGENTA PULSE", rarity = "RARE", description = "PULSING UNDER-CHASSIS NEON EMITTER.", isUnlocked = true, swatchColor = new Color32(255, 46, 176, 255) }
                });
            }

            if (_committedByCategory.Count == 0)
            {
                _committedByCategory["paint"] = "paint-void-blue";
                _committedByCategory["trail"] = "trail-ember-streak";
                _committedByCategory["glow"] = "glow-magenta-pulse";
            }

            if (_stagedByCategory.Count == 0)
            {
                foreach (KeyValuePair<string, string> kvp in _committedByCategory)
                    _stagedByCategory[kvp.Key] = kvp.Value;
            }
        }

        private void ApplyVehicleAccent()
        {
            if (_root == null || string.IsNullOrEmpty(vehicleAccentClass))
                return;

            foreach (string acc in AccentClasses)
                _root.RemoveFromClassList(acc);

            _root.AddToClassList(vehicleAccentClass);
        }

        private void UpdateHeaderEyebrow()
        {
            Label eyebrow = _root?.Q<Label>("screen-eyebrow");
            if (eyebrow == null)
                return;

            int unlocked = parts.FindAll(p => p.isUnlocked).Count;
            eyebrow.text = $"{vehicleClassLabel}  /  {vehicleModelName}  /  {unlocked} PARTS UNLOCKED OF {parts.Count}";
        }

        private void BindCategories()
        {
            foreach (KeyValuePair<string, Button> kvp in _categoryButtons)
            {
                string cat = kvp.Key;
                kvp.Value.clicked += () => SelectCategory(cat);
            }
        }

        private void BindFinishChips()
        {
            _finishChips.Clear();
            if (_detailOptRow == null)
                return;

            List<Button> chips = _detailOptRow.Query<Button>(className: "chip").ToList();
            for (int i = 0; i < chips.Count; i++)
            {
                Button chip = chips[i];
                string label = i < finishOptions.Count
                    ? finishOptions[i]
                    : (chip.Q<Label>(className: "chip__label")?.text?.Trim().ToUpperInvariant() ?? "METALLIC");

                Label lblEl = chip.Q<Label>(className: "chip__label");
                if (lblEl != null)
                    lblEl.text = label;

                chip.EnableInClassList("chip--active", label == _selectedFinish);
                _finishChips.Add(chip);
                chip.clicked += () => SelectFinish(label);
            }
        }

        private void BindDetailActions()
        {
            if (_btnEquipItem != null)
                _btnEquipItem.clicked += StageSelectedPartToLook;

            if (_btnGotoShop != null)
                _btnGotoShop.clicked += () => OnOpenShopRequested?.Invoke();
        }

        private void BindLookPanel()
        {
            if (_btnRevertLook != null)
                _btnRevertLook.clicked += RevertLookChanges;

            if (_btnSaveLook != null)
                _btnSaveLook.clicked += SaveCurrentLook;

            if (_btnOpenLooks != null)
                _btnOpenLooks.clicked += () => SetLooksDrawerOpen(true);
        }

        private void BindLooksDrawer()
        {
            if (_btnCloseLooks != null)
                _btnCloseLooks.clicked += () => SetLooksDrawerOpen(false);

            if (_btnScopeVehicle != null)
            {
                _btnScopeVehicle.clicked += () =>
                {
                    _lookScope = "THIS RACER";
                    _btnScopeVehicle.EnableInClassList("chip--active", true);
                    _btnScopeClass?.EnableInClassList("chip--active", false);
                };
            }

            if (_btnScopeClass != null)
            {
                _btnScopeClass.clicked += () =>
                {
                    _lookScope = "ALL RACERS";
                    _btnScopeClass.EnableInClassList("chip--active", true);
                    _btnScopeVehicle?.EnableInClassList("chip--active", false);
                };
            }

            if (_btnDrawerSaveLook != null)
            {
                _btnDrawerSaveLook.clicked += () =>
                {
                    string customName = _lookNameInput?.value?.Trim();
                    if (string.IsNullOrEmpty(customName))
                        customName = $"LOOK {(_savedLooks.Count + 1):00}";

                    CreatePreset(customName, _lookScope);
                    if (_lookNameInput != null)
                        _lookNameInput.value = string.Empty;
                };
            }
        }

        private void BindStripFiltersAndCams()
        {
            _subTabChips.Clear();
            VisualElement subTabsRoot = _root.Q<VisualElement>("strip-subtabs");
            if (subTabsRoot != null)
            {
                foreach (Button chip in subTabsRoot.Query<Button>(className: "chip").ToList())
                {
                    string filterName = chip.Q<Label>(className: "chip__label")?.text?.Trim().ToUpperInvariant() ?? "ALL TYPES";
                    _subTabChips.Add(chip);
                    chip.clicked += () => SetSubTypeFilter(filterName);
                }
            }

            _ownershipChips.Clear();
            VisualElement stripHead = _root.Q<VisualElement>(className: "vc-strip__head");
            VisualElement rightChips = stripHead?.Q<VisualElement>(className: "chips");
            if (rightChips != null)
            {
                foreach (Button chip in rightChips.Query<Button>(className: "chip").ToList())
                {
                    string ownName = chip.Q<Label>(className: "chip__label")?.text?.Trim().ToUpperInvariant() ?? "ALL";
                    _ownershipChips.Add(chip);
                    chip.clicked += () => SetOwnershipFilter(ownName);
                }
            }

            _camButtons.Clear();
            string[] camNames = { "cam-front", "cam-side", "cam-rear", "cam-detail" };
            foreach (string camName in camNames)
            {
                Button btn = _root.Q<Button>(camName);
                if (btn == null)
                    continue;

                _camButtons.Add(btn);
                string viewId = camName.Replace("cam-", "").ToUpperInvariant();
                btn.clicked += () =>
                {
                    foreach (Button c in _camButtons)
                        c.EnableInClassList("chip--active", c == btn);
                    OnCameraViewSelected?.Invoke(viewId);
                };
            }

            Button autoRotBtn = _root.Q<Button>("btn-autorotate");
            if (autoRotBtn != null)
            {
                autoRotBtn.clicked += () =>
                {
                    _autoRotateEnabled = !_autoRotateEnabled;
                    autoRotBtn.EnableInClassList("chip--active", _autoRotateEnabled);
                    OnAutoRotateToggled?.Invoke(_autoRotateEnabled);
                };
            }

            Button hideUiBtn = _root.Q<Button>("btn-hide-ui");
            if (hideUiBtn != null)
            {
                hideUiBtn.clicked += () =>
                {
                    _uiHidden = !_uiHidden;
                    _hud?.EnableInClassList("hud--hidden", _uiHidden);
                };
            }

            Button captureBtn = _root.Q<Button>("btn-capture");
            if (captureBtn != null)
                captureBtn.clicked += () => OnCaptureRequested?.Invoke();
        }

        public void SelectCategory(string categoryId)
        {
            if (string.IsNullOrEmpty(categoryId))
                return;

            _activeCategory = categoryId.ToLowerInvariant();

            foreach (KeyValuePair<string, Button> kvp in _categoryButtons)
                kvp.Value.EnableInClassList("cat--active", kvp.Key == _activeCategory);

            if (_stripTitle != null)
                _stripTitle.text = _activeCategory.ToUpperInvariant();

            List<VehiclePartItem> matching = GetFilteredParts(_activeCategory);
            if (matching.Count > 0 && !matching.Exists(p => p.id == _selectedPartId))
                _selectedPartId = matching[0].id;
            else if (matching.Count == 0)
                _selectedPartId = null;

            RebuildStripTiles();
            RefreshDetailCard();
            OnCategorySelected?.Invoke(_activeCategory);
        }

        public void SetSubTypeFilter(string subType)
        {
            _activeSubTypeFilter = string.IsNullOrEmpty(subType) ? "ALL TYPES" : subType;
            foreach (Button chip in _subTabChips)
            {
                string label = chip.Q<Label>(className: "chip__label")?.text?.Trim().ToUpperInvariant();
                chip.EnableInClassList("chip--active", label == _activeSubTypeFilter);
            }
            RebuildStripTiles();
        }

        public void SetOwnershipFilter(string ownership)
        {
            _activeOwnershipFilter = string.IsNullOrEmpty(ownership) ? "ALL" : ownership;
            foreach (Button chip in _ownershipChips)
            {
                string label = chip.Q<Label>(className: "chip__label")?.text?.Trim().ToUpperInvariant();
                chip.EnableInClassList("chip--active", label == _activeOwnershipFilter);
            }
            RebuildStripTiles();
        }

        private List<VehiclePartItem> GetFilteredParts(string category)
        {
            List<VehiclePartItem> list = new();
            foreach (VehiclePartItem part in parts)
            {
                if (!string.Equals(part.category, category, StringComparison.OrdinalIgnoreCase))
                    continue;

                if (_activeOwnershipFilter == "UNLOCKED" && !part.isUnlocked)
                    continue;

                if (_activeOwnershipFilter == "LOCKED" && part.isUnlocked)
                    continue;

                if (_activeSubTypeFilter != "ALL TYPES")
                {
                    string normalizedTab = _activeSubTypeFilter.EndsWith("S") && _activeSubTypeFilter != "SOLIDS"
                        ? _activeSubTypeFilter
                        : (_activeSubTypeFilter == "SOLIDS" ? "SOLID" : _activeSubTypeFilter);

                    if (!string.Equals(part.subType, normalizedTab, StringComparison.OrdinalIgnoreCase))
                        continue;
                }

                list.Add(part);
            }
            return list;
        }

        private void RebuildStripTiles()
        {
            List<VehiclePartItem> allInCategory = parts.FindAll(p =>
                string.Equals(p.category, _activeCategory, StringComparison.OrdinalIgnoreCase));
            int unlockedCount = allInCategory.FindAll(p => p.isUnlocked).Count;

            if (_stripCount != null)
                _stripCount.text = $"{unlockedCount} / {allInCategory.Count} UNLOCKED";

            if (_activeStripList == null)
                return;

            _activeStripList.Clear();
            _stagedByCategory.TryGetValue(_activeCategory, out string stagedId);
            _committedByCategory.TryGetValue(_activeCategory, out string committedId);
            string activeId = !string.IsNullOrEmpty(stagedId) ? stagedId : committedId;

            foreach (VehiclePartItem part in GetFilteredParts(_activeCategory))
            {
                Button tile = BuildPartTile(part, part.id == _selectedPartId, part.id == activeId);
                _activeStripList.Add(tile);
            }
        }

        private Button BuildPartTile(VehiclePartItem part, bool isSelected, bool isActiveInLook)
        {
            Button tile = new Button();
            tile.AddToClassList("btn");
            tile.AddToClassList("tile");
            tile.AddToClassList($"rarity-{part.rarity.ToLowerInvariant()}");

            if (isSelected) tile.AddToClassList("tile--selected");
            if (isActiveInLook && part.isUnlocked) tile.AddToClassList("tile--equipped");
            if (!part.isUnlocked) tile.AddToClassList("tile--locked");

            VisualElement bar = new VisualElement();
            bar.AddToClassList("tile__bar");
            bar.pickingMode = PickingMode.Ignore;
            tile.Add(bar);

            VisualElement art = new VisualElement();
            art.AddToClassList("tile__art");
            art.pickingMode = PickingMode.Ignore;

            VisualElement swatch = new VisualElement();
            swatch.AddToClassList("tile__swatch");
            swatch.pickingMode = PickingMode.Ignore;
            if (part.artwork != null)
                swatch.style.backgroundImage = new StyleBackground(part.artwork);
            else
                swatch.style.backgroundColor = part.swatchColor;

            VisualElement shine = new VisualElement();
            shine.AddToClassList("tile__shine");
            shine.pickingMode = PickingMode.Ignore;
            swatch.Add(shine);
            art.Add(swatch);

            if (isActiveInLook && part.isUnlocked)
            {
                VisualElement badge = new VisualElement();
                badge.AddToClassList("tile__badge");
                badge.pickingMode = PickingMode.Ignore;
                VisualElement check = new VisualElement();
                check.AddToClassList("check");
                check.pickingMode = PickingMode.Ignore;
                badge.Add(check);
                art.Add(badge);
            }

            if (!part.isUnlocked)
            {
                VisualElement veil = new VisualElement();
                veil.AddToClassList("tile__veil");
                veil.pickingMode = PickingMode.Ignore;
                art.Add(veil);

                VisualElement lockWrap = new VisualElement();
                lockWrap.AddToClassList("tile__lock");
                lockWrap.pickingMode = PickingMode.Ignore;
                lockWrap.Add(CreateLockElement(small: false));
                art.Add(lockWrap);
            }

            tile.Add(art);

            VisualElement sheen = new VisualElement();
            sheen.AddToClassList("sheen");
            sheen.pickingMode = PickingMode.Ignore;
            tile.Add(sheen);

            VisualElement info = new VisualElement();
            info.AddToClassList("tile__info");
            info.pickingMode = PickingMode.Ignore;

            Label nameLbl = new Label(part.displayName);
            nameLbl.AddToClassList("tile__name");
            nameLbl.pickingMode = PickingMode.Ignore;
            info.Add(nameLbl);

            if (!part.isUnlocked)
            {
                VisualElement reqRow = new VisualElement();
                reqRow.AddToClassList("tile__reqrow");
                reqRow.pickingMode = PickingMode.Ignore;
                reqRow.Add(CreateLockElement(small: true));

                Label reqLbl = new Label(part.unlockRequirement);
                reqLbl.AddToClassList("tile__req");
                reqLbl.pickingMode = PickingMode.Ignore;
                reqRow.Add(reqLbl);
                info.Add(reqRow);
            }
            else
            {
                Label stateLbl = new Label(isActiveInLook ? "EQUIPPED" : "OWNED");
                stateLbl.AddToClassList("tile__state");
                if (isActiveInLook)
                    stateLbl.AddToClassList("tile__state--on");
                stateLbl.pickingMode = PickingMode.Ignore;
                info.Add(stateLbl);
            }

            tile.Add(info);

            string capturedId = part.id;
            tile.clicked += () => SelectPart(capturedId);
            return tile;
        }

        private static VisualElement CreateLockElement(bool small)
        {
            VisualElement lockEl = new VisualElement();
            lockEl.AddToClassList("lock");
            if (small) lockEl.AddToClassList("lock--sm");
            lockEl.pickingMode = PickingMode.Ignore;

            VisualElement shackle = new VisualElement();
            shackle.AddToClassList("lock__shackle");
            shackle.pickingMode = PickingMode.Ignore;

            VisualElement body = new VisualElement();
            body.AddToClassList("lock__body");
            body.pickingMode = PickingMode.Ignore;

            lockEl.Add(shackle);
            lockEl.Add(body);
            return lockEl;
        }

        public void SelectPart(string partId)
        {
            _selectedPartId = partId;
            RebuildStripTiles();
            RefreshDetailCard();

            VehiclePartItem item = parts.Find(p => p.id == partId);
            if (item != null)
                OnPartPreviewed?.Invoke(_activeCategory, item);
        }

        private void SelectFinish(string finish)
        {
            _selectedFinish = finish;
            foreach (Button chip in _finishChips)
            {
                string label = chip.Q<Label>(className: "chip__label")?.text?.Trim().ToUpperInvariant();
                chip.EnableInClassList("chip--active", label == _selectedFinish);
            }
        }

        private void StageSelectedPartToLook()
        {
            VehiclePartItem item = parts.Find(p => p.id == _selectedPartId);
            if (item == null || !item.isUnlocked)
                return;

            _stagedByCategory[item.category] = item.id;
            RebuildStripTiles();
            RefreshDetailCard();
            RefreshLookPanel();
            OnPartStagedToLook?.Invoke(item.category, item.id);
        }

        private void RevertLookChanges()
        {
            _stagedByCategory.Clear();
            foreach (KeyValuePair<string, string> kvp in _committedByCategory)
                _stagedByCategory[kvp.Key] = kvp.Value;

            RebuildStripTiles();
            RefreshDetailCard();
            RefreshLookPanel();
            OnLookReverted?.Invoke(new Dictionary<string, string>(_committedByCategory));
        }

        private void SaveCurrentLook()
        {
            foreach (KeyValuePair<string, string> kvp in _stagedByCategory)
                _committedByCategory[kvp.Key] = kvp.Value;

            CreatePreset($"LOOK {(_savedLooks.Count + 1):00}", _lookScope);
            RebuildStripTiles();
            RefreshDetailCard();
            RefreshLookPanel();
            OnLookSaved?.Invoke(new Dictionary<string, string>(_committedByCategory));
        }

        private void CreatePreset(string presetName, string scope)
        {
            if (_savedLooks.Count >= maxSavedLooks)
                return;

            SavedLookPreset preset = new SavedLookPreset
            {
                id = Guid.NewGuid().ToString("N"),
                name = presetName.ToUpperInvariant(),
                scope = scope,
                equippedByCategory = new Dictionary<string, string>(_stagedByCategory)
            };

            _savedLooks.Add(preset);
            RefreshLooksLibraryCount();
            RebuildLooksDrawerList();
        }

        private void SetLooksDrawerOpen(bool open)
        {
            if (_looksDrawer == null)
                return;

            _looksDrawer.EnableInClassList("vc-drawer--open", open);
            if (open)
                RebuildLooksDrawerList();
        }

        private void RefreshLooksLibraryCount()
        {
            if (_looksCountLabel != null)
                _looksCountLabel.text = $"{_savedLooks.Count} / {maxSavedLooks}";
        }

        private void RebuildLooksDrawerList()
        {
            if (_looksDrawerList == null)
                return;

            _looksDrawerList.Clear();
            foreach (SavedLookPreset preset in _savedLooks)
            {
                Button rowBtn = new Button();
                rowBtn.AddToClassList("btn");
                rowBtn.AddToClassList("vc-chg");

                Label nameLbl = new Label(preset.name);
                nameLbl.AddToClassList("vc-chg__cat");
                nameLbl.pickingMode = PickingMode.Ignore;

                Label scopeLbl = new Label(preset.scope);
                scopeLbl.AddToClassList("vc-chg__val");
                scopeLbl.pickingMode = PickingMode.Ignore;

                VisualElement spacer = new VisualElement();
                spacer.AddToClassList("spacer");
                spacer.pickingMode = PickingMode.Ignore;

                rowBtn.Add(nameLbl);
                rowBtn.Add(spacer);
                rowBtn.Add(scopeLbl);

                Dictionary<string, string> snapshot = new Dictionary<string, string>(preset.equippedByCategory);
                rowBtn.clicked += () =>
                {
                    _stagedByCategory.Clear();
                    _committedByCategory.Clear();
                    foreach (KeyValuePair<string, string> kvp in snapshot)
                    {
                        _stagedByCategory[kvp.Key] = kvp.Value;
                        _committedByCategory[kvp.Key] = kvp.Value;
                    }

                    RebuildStripTiles();
                    RefreshDetailCard();
                    RefreshLookPanel();
                    SetLooksDrawerOpen(false);
                    OnLookSaved?.Invoke(new Dictionary<string, string>(_committedByCategory));
                };

                _looksDrawerList.Add(rowBtn);
            }
        }

        private void RefreshLookPanel()
        {
            List<(string category, VehiclePartItem part)> diffs = new();
            foreach (string cat in CategoryIds)
            {
                _committedByCategory.TryGetValue(cat, out string committedId);
                _stagedByCategory.TryGetValue(cat, out string stagedId);

                if (!string.IsNullOrEmpty(stagedId) && stagedId != committedId)
                {
                    VehiclePartItem part = parts.Find(p => p.id == stagedId);
                    if (part != null)
                        diffs.Add((cat, part));
                }
            }

            if (_lookCountLabel != null)
                _lookCountLabel.text = $"{diffs.Count} {(diffs.Count == 1 ? "CHANGE" : "CHANGES")}";

            if (_lookEmptyLabel != null)
                _lookEmptyLabel.EnableInClassList("hidden", diffs.Count > 0);

            if (_lookChangesScroll != null)
            {
                _lookChangesScroll.Clear();
                foreach ((string cat, VehiclePartItem part) in diffs)
                {
                    VisualElement row = new VisualElement();
                    row.AddToClassList("vc-chg");

                    Label catLbl = new Label(cat.ToUpperInvariant());
                    catLbl.AddToClassList("vc-chg__cat");
                    catLbl.pickingMode = PickingMode.Ignore;

                    Label valLbl = new Label(part.displayName);
                    valLbl.AddToClassList("vc-chg__val");
                    valLbl.pickingMode = PickingMode.Ignore;

                    VisualElement spacer = new VisualElement();
                    spacer.AddToClassList("spacer");
                    spacer.pickingMode = PickingMode.Ignore;

                    Button removeBtn = new Button();
                    removeBtn.AddToClassList("btn");
                    removeBtn.AddToClassList("vc-chg__x");

                    Label xLbl = new Label("X");
                    xLbl.AddToClassList("vc-chg__x-t");
                    xLbl.pickingMode = PickingMode.Ignore;
                    removeBtn.Add(xLbl);

                    string capturedCat = cat;
                    removeBtn.clicked += () =>
                    {
                        if (_committedByCategory.TryGetValue(capturedCat, out string origId))
                            _stagedByCategory[capturedCat] = origId;
                        else
                            _stagedByCategory.Remove(capturedCat);

                        RebuildStripTiles();
                        RefreshDetailCard();
                        RefreshLookPanel();
                    };

                    row.Add(catLbl);
                    row.Add(valLbl);
                    row.Add(spacer);
                    row.Add(removeBtn);
                    _lookChangesScroll.Add(row);
                }
            }
        }

        private void RefreshDetailCard()
        {
            VehiclePartItem item = parts.Find(p => p.id == _selectedPartId);
            if (item == null)
                return;

            if (_detailCard != null)
            {
                foreach (string rClass in RarityClasses)
                    _detailCard.RemoveFromClassList(rClass);
                _detailCard.AddToClassList($"rarity-{item.rarity.ToLowerInvariant()}");
            }

            if (_detailCategory != null)
                _detailCategory.text = item.category.ToUpperInvariant();

            if (_detailRarityTag != null)
                _detailRarityTag.text = item.rarity.ToUpperInvariant();

            _stagedByCategory.TryGetValue(item.category, out string stagedId);
            _committedByCategory.TryGetValue(item.category, out string committedId);
            bool isEquipped = item.id == committedId || item.id == stagedId;

            if (_detailState != null)
            {
                if (!item.isUnlocked) _detailState.text = "LOCKED";
                else _detailState.text = isEquipped ? "EQUIPPED" : "OWNED";
            }

            if (_detailName != null) _detailName.text = item.displayName;
            if (_detailDesc != null) _detailDesc.text = item.description;

            if (_detailUnlockBox != null)
            {
                _detailUnlockBox.EnableInClassList("hidden", item.isUnlocked);
                if (!item.isUnlocked)
                {
                    if (_detailUnlockReq != null) _detailUnlockReq.text = item.unlockRequirement;
                    if (_detailUnlockProg != null) _detailUnlockProg.text = item.unlockProgressText;
                    if (_detailUnlockFill != null)
                        _detailUnlockFill.style.width = Length.Percent(Mathf.Clamp01(item.unlockProgress) * 100f);
                }
            }

            if (_btnGotoShop != null)
                _btnGotoShop.EnableInClassList("hidden", item.isUnlocked || !item.opensShop);

            if (_btnEquipItem != null)
            {
                _btnEquipItem.EnableInClassList("hidden", !item.isUnlocked);
                Label equipLabel = _btnEquipItem.Q<Label>(className: "btn-cta__label");
                if (equipLabel != null)
                    equipLabel.text = isEquipped ? "IN LOOK" : "ADD TO LOOK";
            }

            if (_btnLockedItem != null)
                _btnLockedItem.EnableInClassList("hidden", item.isUnlocked);
        }
    }
}

