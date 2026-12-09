using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Assets.Scripts.Ui
{
    public sealed class DriverCustomizationController : MonoBehaviour
    {
        [Serializable]
        public sealed class DriverProfile
        {
            public string id = "kai";
            public string buttonName = "driver-kai";
            public string firstName = "KAI";
            public string lastName = "NOVA";
            public string role = "BALANCED";
            public string tagline = "A BURNED-OUT PILOT RETURNS TO AURELIA TO FIND WHO SABOTAGED THE LAST GRAND PRIX.";
            public List<string> traits = new() { "ALL-ROUNDER", "DRIFT" };
            public string passiveName = "PHASE DRIFT";
            public string passiveDescription = "DRIFTING CHARGES A PHASE SHIELD THAT ABSORBS THE NEXT COLLISION.";
            public int pilotLevel = 14;
            public int masteryLevel = 7;
            [Range(0f, 1f)] public float masteryProgress = 0.88f;
            public string accentClass = "accent-magenta";
            public bool isUnlocked = true;
            public Sprite portrait;
        }

        [Serializable]
        public sealed class WardrobeItem
        {
            public string id;
            public string category = "outfit"; // outfit, helmet, visor, emote, badge
            public string displayName;
            public string setLabel;
            public string rarity = "EPIC";
            public string description;
            public bool isUnlocked = true;
            public string unlockRequirement;
            public string unlockProgressText;
            [Range(0f, 1f)] public float unlockProgress;
            public bool opensShop;
            public Sprite artwork;
        }

        [Header("Renderer")]
        [SerializeField] private PanelRenderer panelRenderer;

        [Header("3D Camera Zoom (Optional)")]
        [SerializeField] private Transform cameraPivot;
        [SerializeField] private float outfitCameraDistance = 4.2f;
        [SerializeField] private float rosterZoomInDistance = 2.4f;
        [SerializeField] private float cameraZoomSpeed = 8f;

        [Header("Drivers")]
        [SerializeField] private List<DriverProfile> drivers = new();

        [Header("Items")]
        [SerializeField] private List<WardrobeItem> items = new();

        [Header("Swatches")]
        [SerializeField]
        private List<Color> swatchColors = new()
        {
            new Color32(0, 229, 255, 255),
            new Color32(255, 46, 176, 255),
            new Color32(255, 190, 0, 255),
            new Color32(70, 255, 160, 255),
            new Color32(236, 244, 255, 255),
            new Color32(30, 38, 56, 255)
        };

        private static readonly string[] CategoryIds = { "outfit", "helmet", "visor", "emote", "badge" };
        private static readonly string[] AccentClasses =
        {
            "accent-magenta", "accent-cyan", "accent-amber", "accent-violet"
        };

        private VisualElement _root;
        private VisualElement _czBody;
        private VisualElement _stageBot;
        private VisualElement _roster;
        private Button _btnOpenRoster;
        private Button _btnConfirmRoster;
        private Button _btnCloseRoster;
        private ScrollView _rosterScroll;
        private Button _btnRosterPrev;
        private Button _btnRosterNext;

        // Active driver HUD elements
        private Label _driverFirst;
        private Label _driverLast;
        private Label _driverRole;

        // Roster ability readout elements
        private VisualElement _rosterInfoRoot;
        private Label _rosterDriverRole;
        private Label _rosterDriverLvl;
        private Label _rosterDriverName;
        private Label _rosterDriverTagline;
        private VisualElement _rosterDriverChips;
        private Label _rosterDriverPassive;
        private Label _rosterDriverPassiveText;

        // Detail hero elements
        private VisualElement _detailRoot;
        private Label _detailIndex;
        private Label _detailCategory;
        private Label _detailName;
        private Label _detailDesc;
        private VisualElement _unlockBox;
        private Label _unlockReq;
        private Label _unlockProg;
        private VisualElement _unlockFill;
        private VisualElement _swatchesContainer;

        // Strip elements
        private Label _stripTitle;
        private Label _stripCount;

        // Action buttons
        private Button _btnGotoShop;
        private Button _btnEquipItem;
        private Button _btnLockedItem;

        // State
        private readonly Dictionary<string, Button> _categoryButtons = new();
        private readonly Dictionary<string, VisualElement> _categoryPages = new();
        private readonly Dictionary<string, ScrollView> _categoryLists = new();
        private readonly Dictionary<string, string> _equippedByCategory = new();
        private readonly Dictionary<Button, Action> _tileClickHandlers = new();
        private readonly List<Button> _filterChips = new();
        private readonly List<Button> _cameraChips = new();
        private readonly List<Button> _previewChips = new();
        private readonly List<Button> _swatchButtons = new();

        private string _activeDriverId;
        private string _previewDriverId;
        private string _activeCategory = "outfit";
        private string _activeFilter = "ALL";
        private string _selectedItemId;
        private int _selectedSwatchIndex;
        private int _lastAppliedVersion = 0;
        private bool _isRosterOpen = false;
        private float _currentCameraDistance;
        private float _targetCameraDistance;

        public event Action<string> OnDriverChanged;
        public event Action<string> OnDriverPreviewed;
        public event Action<string, string> OnItemEquipped;
        public event Action<string> OnCameraPresetChanged;
        public event Action<string> OnPreviewVehicleChanged;
        public event Action OnOpenShopRequested;
        public event Action<bool> OnRosterStateChanged;

        private void Awake()
        {
            _currentCameraDistance = outfitCameraDistance;
            _targetCameraDistance = outfitCameraDistance;
        }

        private void Update()
        {
            if (cameraPivot == null)
                return;

            _currentCameraDistance = Mathf.Lerp(
                _currentCameraDistance,
                _targetCameraDistance,
                Time.unscaledDeltaTime * cameraZoomSpeed
            );

            Vector3 localPos = cameraPivot.localPosition;
            localPos.z = -_currentCameraDistance;
            cameraPivot.localPosition = localPos;
        }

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
            _tileClickHandlers.Clear();

            CacheElements();
            SeedDefaultsIfEmpty();
            BindDriverRoster();
            BindCategoryTabs();
            BindFilterChips();
            BindCameraAndPreviewChips();
            BindSwatches();
            BindActionButtons();

            string targetDriver = !string.IsNullOrEmpty(_activeDriverId)
                ? _activeDriverId
                : (drivers.Count > 0 ? drivers[0].id : null);

            if (!string.IsNullOrEmpty(targetDriver))
                SelectDriver(targetDriver, closeRoster: true);
            else
                SelectCategory(_activeCategory);

            ApplyRosterVisualState(_isRosterOpen, immediate: true);
        }

        private void CacheElements()
        {
            _czBody = _root.Q<VisualElement>("cz-body");
            _stageBot = _root.Q<VisualElement>("stage-bot");
            _roster = _root.Q<VisualElement>("driver-roster");
            _btnOpenRoster = _root.Q<Button>("btn-open-roster");
            _btnConfirmRoster = _root.Q<Button>("btn-confirm-roster");
            _btnCloseRoster = _root.Q<Button>("btn-close-roster");

            _driverFirst = _root.Q<Label>("driver-first");
            _driverLast = _root.Q<Label>("driver-last");
            _driverRole = _root.Q<Label>("driver-role");

            _rosterInfoRoot = _root.Q<VisualElement>("roster-driver-info");
            _rosterDriverRole = _root.Q<Label>("roster-driver-role");
            _rosterDriverLvl = _root.Q<Label>("roster-driver-lvl");
            _rosterDriverName = _root.Q<Label>("roster-driver-name");
            _rosterDriverTagline = _root.Q<Label>("roster-driver-tagline");
            _rosterDriverChips = _root.Q<VisualElement>("roster-driver-chips");
            _rosterDriverPassive = _root.Q<Label>("roster-driver-passive");
            _rosterDriverPassiveText = _root.Q<Label>("roster-driver-passive-text");

            _detailRoot = _root.Q<VisualElement>("detail");
            _detailIndex = _root.Q<Label>("detail-index");
            _detailCategory = _root.Q<Label>("detail-category");
            _detailName = _root.Q<Label>("detail-name");
            _detailDesc = _root.Q<Label>(className: "cz-detail__desc");
            _unlockBox = _root.Q<VisualElement>("unlock-box");
            _unlockReq = _unlockBox?.Q<Label>(className: "unlock-box__req");
            _unlockProg = _unlockBox?.Q<Label>(className: "unlock-box__prog");
            _unlockFill = _unlockBox?.Q<VisualElement>(className: "unlock-box__fill");
            _swatchesContainer = _root.Q<VisualElement>(className: "cz-swatches");

            _stripTitle = _root.Q<Label>("strip-title");
            _stripCount = _root.Q<Label>("strip-count");

            _btnGotoShop = _root.Q<Button>("btn-goto-shop");
            _btnEquipItem = _root.Q<Button>("btn-equip-item");
            _btnLockedItem = _root.Q<Button>("btn-locked-item");
            _rosterScroll = _root.Q<ScrollView>(className: "dc-accordion-scroll");
            _btnRosterPrev = _root.Q<Button>("btn-roster-prev");
            _btnRosterNext = _root.Q<Button>("btn-roster-next");

            _categoryButtons.Clear();
            _categoryPages.Clear();
            _categoryLists.Clear();

            foreach (string cat in CategoryIds)
            {
                Button catBtn = _root.Q<Button>($"cat-{cat}");
                if (catBtn != null)
                    _categoryButtons[cat] = catBtn;

                VisualElement page = _root.Q<VisualElement>($"page-{cat}");
                if (page != null)
                {
                    _categoryPages[cat] = page;
                    ScrollView sv = page.Q<ScrollView>(className: "cz-list");
                    if (sv != null)
                        _categoryLists[cat] = sv;
                }
            }
        }

        private void SeedDefaultsIfEmpty()
        {
            if (drivers.Count == 0)
            {
                drivers.AddRange(new[]
                {
                    new DriverProfile
                    {
                        id = "kai", buttonName = "driver-kai", firstName = "KAI", lastName = "NOVA",
                        role = "BALANCED",
                        tagline = "A BURNED-OUT PILOT RETURNS TO AURELIA TO FIND WHO SABOTAGED THE LAST GRAND PRIX.",
                        traits = new List<string> { "ALL-ROUNDER", "DRIFT" },
                        passiveName = "PHASE DRIFT",
                        passiveDescription = "DRIFTING CHARGES A PHASE SHIELD THAT ABSORBS THE NEXT COLLISION.",
                        pilotLevel = 14, masteryLevel = 7, masteryProgress = 0.88f,
                        accentClass = "accent-magenta", isUnlocked = true
                    },
                    new DriverProfile
                    {
                        id = "mira", buttonName = "driver-mira", firstName = "MIRA", lastName = "VOSS",
                        role = "DRIFTER",
                        tagline = "UNDERGROUND STREET CHAMPION KNOWN FOR RAZOR-THIN APEX LINES.",
                        traits = new List<string> { "HIGH GRIP", "BOOST CHAIN" },
                        passiveName = "SLIPSTREAM SURGE",
                        passiveDescription = "EXITING ANY DRIFT GRANTS AN INSTANT MICRO-THRUST BURST.",
                        pilotLevel = 9, masteryLevel = 4, masteryProgress = 0.55f,
                        accentClass = "accent-cyan", isUnlocked = true
                    },
                    new DriverProfile
                    {
                        id = "zed", buttonName = "driver-zed", firstName = "ZED", lastName = "OKAFOR",
                        role = "ENGINEER",
                        tagline = "FORMER ORBITAL REACTOR TECH WHO OVERCLOCKS EVERY CHASSIS HE TOUCHES.",
                        traits = new List<string> { "OVERCLOCK", "DURABILITY" },
                        passiveName = "THERMAL BYPASS",
                        passiveDescription = "BOOST COOLDOWN RECHARGES 25% FASTER AT CRITICAL HEAT.",
                        pilotLevel = 11, masteryLevel = 5, masteryProgress = 0.70f,
                        accentClass = "accent-amber", isUnlocked = true
                    },
                    new DriverProfile
                    {
                        id = "juno", buttonName = "driver-juno", firstName = "JUNO", lastName = "RYE",
                        role = "VANGUARD",
                        tagline = "SEASON 4 PROTOTYPE TEST PILOT WITH EXPERIMENTAL TELEMETRY GEAR.",
                        traits = new List<string> { "AGGRESSIVE", "SEASON 4 PASS" },
                        passiveName = "SHOCKWAVE WAKE",
                        passiveDescription = "MAX-SPEED BOOSTS EMIT A DISRUPTION PULSE THAT SLOWS NEARBY RIVALS.",
                        pilotLevel = 1, masteryLevel = 0, masteryProgress = 0f,
                        accentClass = "accent-violet", isUnlocked = false
                    }
                });
            }

            if (items.Count == 0)
            {
                items.AddRange(new[]
                {
                    new WardrobeItem { id = "street-racer", category = "outfit", displayName = "STREET RACER", setLabel = "STREET SET", rarity = "COMMON", description = "EVERYDAY CIRCUIT SUIT BUILT FOR DAILY RUNS.", isUnlocked = true },
                    new WardrobeItem { id = "neon-ronin", category = "outfit", displayName = "NEON RONIN", setLabel = "NEON SET", rarity = "RARE", description = "LIGHTWEIGHT NIGHT-RUN JACKET WITH SUBTLE EDGE TRIM.", isUnlocked = true },
                    new WardrobeItem { id = "arctic-ops", category = "outfit", displayName = "ARCTIC OPS", setLabel = "ARCTIC SET", rarity = "RARE", description = "THERMAL-LINED CHASSIS SUIT FOR HIGH-ALTITUDE STAGES.", isUnlocked = true },
                    new WardrobeItem { id = "crimson-pilot", category = "outfit", displayName = "CRIMSON PILOT", setLabel = "CRIMSON SET", rarity = "EPIC", description = "RED AND BLACK RACING SUIT WITH REACTIVE SHOULDER LIGHTS. PART OF THE CRIMSON SET.", isUnlocked = false, unlockRequirement = "REACH MASTERY 8", unlockProgressText = "MASTERY 7 / 8", unlockProgress = 0.88f },
                    new WardrobeItem { id = "void-walker", category = "outfit", displayName = "VOID WALKER", setLabel = "VOID SET", rarity = "LEGENDARY", description = "SEASON PASS SIGNATURE RIG WITH DARK MATTE PLATING.", isUnlocked = false, unlockRequirement = "SEASON 4 PASS", unlockProgressText = "PASS TIER 18 / 30", unlockProgress = 0.60f },
                    new WardrobeItem { id = "gold-elite", category = "outfit", displayName = "GOLD ELITE", setLabel = "ELITE SET", rarity = "LEGENDARY", description = "GOLD-TRIMMED CHAMPIONSHIP SUIT.", isUnlocked = false, unlockRequirement = "2,400 CORES", unlockProgressText = "1,800 / 2,400", unlockProgress = 0.75f, opensShop = true },
                    new WardrobeItem { id = "chrome-cadet", category = "outfit", displayName = "CHROME CADET", setLabel = "CADET SET", rarity = "RARE", description = "POLISHED ALLOY SUIT FOR ACADEMY GRADUATES.", isUnlocked = false, unlockRequirement = "PILOT LVL 20", unlockProgressText = "LVL 14 / 20", unlockProgress = 0.70f }
                });
            }

            foreach (string cat in CategoryIds)
            {
                if (_equippedByCategory.ContainsKey(cat))
                    continue;

                WardrobeItem firstOwned = items.Find(i => i.category == cat && i.isUnlocked);
                if (firstOwned != null)
                    _equippedByCategory[cat] = firstOwned.id;
            }
        }

        private void BindDriverRoster()
        {
            if (_btnOpenRoster != null)
                _btnOpenRoster.clicked += () => SetRosterOpen(true);

            if (_btnConfirmRoster != null)
                _btnConfirmRoster.clicked += ConfirmRosterSelection;

            if (_btnCloseRoster != null)
                _btnCloseRoster.clicked += CancelRosterSelection;

            if (_btnRosterPrev != null)
                _btnRosterPrev.clicked += () => StepPreviewDriver(-1);

            if (_btnRosterNext != null)
                _btnRosterNext.clicked += () => StepPreviewDriver(1);

            foreach (DriverProfile driver in drivers)
            {
                Button btn = _root.Q<Button>(driver.buttonName);
                if (btn == null)
                    continue;

                VisualElement imgEl = btn.Q<VisualElement>(className: "dc-rost__img");
                if (imgEl != null && driver.portrait != null)
                    imgEl.style.backgroundImage = new StyleBackground(driver.portrait);

                btn.EnableInClassList("dc-rost--locked", !driver.isUnlocked);

                // Clicking an accordion card only previews the pilot & shows abilities; OK confirms
                string capturedId = driver.id;
                btn.clicked += () => PreviewDriver(capturedId);
            }
        }
        private void StepPreviewDriver(int delta)
        {
            if (drivers == null || drivers.Count == 0)
                return;

            int currentIndex = drivers.FindIndex(d => d.id == _previewDriverId);
            if (currentIndex < 0)
                currentIndex = 0;

            int nextIndex = (currentIndex + delta + drivers.Count) % drivers.Count;
            DriverProfile nextDriver = drivers[nextIndex];
            PreviewDriver(nextDriver.id);

            Button targetBtn = _root?.Q<Button>(nextDriver.buttonName);
            if (_rosterScroll != null && targetBtn != null)
                _rosterScroll.ScrollTo(targetBtn);
        }
        private void BindCategoryTabs()
        {
            foreach (KeyValuePair<string, Button> kvp in _categoryButtons)
            {
                string cat = kvp.Key;
                kvp.Value.clicked += () => SelectCategory(cat);
            }
        }

        private void BindFilterChips()
        {
            _filterChips.Clear();
            VisualElement stripHead = _root.Q<VisualElement>(className: "cz-strip__head");
            if (stripHead == null)
                return;

            foreach (Button chip in stripHead.Query<Button>(className: "chip").ToList())
            {
                string labelText = chip.Q<Label>(className: "chip__label")?.text?.Trim().ToUpperInvariant() ?? "ALL";
                _filterChips.Add(chip);
                chip.clicked += () => SetFilter(labelText);
            }
        }

        private void BindCameraAndPreviewChips()
        {
            _cameraChips.Clear();
            string[] camNames = { "cam-full", "cam-portrait", "cam-helmet" };
            foreach (string camName in camNames)
            {
                Button btn = _root.Q<Button>(camName);
                if (btn == null)
                    continue;

                _cameraChips.Add(btn);
                string preset = camName.Replace("cam-", "").ToUpperInvariant();
                btn.clicked += () =>
                {
                    foreach (Button c in _cameraChips)
                        c.EnableInClassList("chip--active", c == btn);
                    OnCameraPresetChanged?.Invoke(preset);
                };
            }

            _previewChips.Clear();
            string[] previewNames = { "preview-racer", "preview-fighter" };
            foreach (string pName in previewNames)
            {
                Button btn = _root.Q<Button>(pName);
                if (btn == null)
                    continue;

                _previewChips.Add(btn);
                string vehicleClass = pName.Replace("preview-", "").ToUpperInvariant();
                btn.clicked += () =>
                {
                    foreach (Button c in _previewChips)
                        c.EnableInClassList("chip--active", c == btn);
                    OnPreviewVehicleChanged?.Invoke(vehicleClass);
                };
            }
        }

        private void BindSwatches()
        {
            _swatchButtons.Clear();
            if (_swatchesContainer == null)
                return;

            List<Button> buttons = _swatchesContainer.Query<Button>(className: "swatch").ToList();
            for (int i = 0; i < buttons.Count; i++)
            {
                int index = i;
                Button btn = buttons[i];
                if (i < swatchColors.Count)
                    btn.style.backgroundColor = swatchColors[i];

                _swatchButtons.Add(btn);
                btn.clicked += () => SelectSwatch(index);
            }
        }

        private void BindActionButtons()
        {
            if (_btnEquipItem != null)
                _btnEquipItem.clicked += EquipSelectedItem;

            if (_btnGotoShop != null)
                _btnGotoShop.clicked += () => OnOpenShopRequested?.Invoke();
        }

        public void SetRosterOpen(bool open)
        {
            if (_isRosterOpen == open)
                return;

            _isRosterOpen = open;
            _targetCameraDistance = open ? rosterZoomInDistance : outfitCameraDistance;

            if (open && !string.IsNullOrEmpty(_activeDriverId))
                PreviewDriver(_activeDriverId);

            ApplyRosterVisualState(open, immediate: false);
            OnRosterStateChanged?.Invoke(open);
        }

        private void ApplyRosterVisualState(bool open, bool immediate)
        {
            if (_root != null)
                _root.EnableInClassList("dc-roster-active", open);

            if (_stageBot != null)
                _stageBot.EnableInClassList("dc-stage__bot--hidden", open);

            if (_roster == null)
                return;

            if (open)
            {
                if (immediate)
                {
                    _roster.AddToClassList("dc-roster--open");
                }
                else
                {
                    _roster.RemoveFromClassList("dc-roster--open");
                    _roster.schedule.Execute(() => _roster.AddToClassList("dc-roster--open"));
                }
            }
            else
            {
                _roster.RemoveFromClassList("dc-roster--open");
            }
        }

        public void PreviewDriver(string driverId)
        {
            DriverProfile profile = drivers.Find(d => d.id == driverId);
            if (profile == null)
                return;

            _previewDriverId = profile.id;

            foreach (DriverProfile d in drivers)
            {
                Button btn = _root?.Q<Button>(d.buttonName);
                if (btn != null)
                    btn.EnableInClassList("dc-rost--on", d.id == profile.id);
            }

            if (_czBody != null)
            {
                foreach (string acc in AccentClasses)
                    _czBody.RemoveFromClassList(acc);

                if (!string.IsNullOrEmpty(profile.accentClass))
                    _czBody.AddToClassList(profile.accentClass);
            }

            if (_rosterDriverRole != null) _rosterDriverRole.text = profile.role;
            if (_rosterDriverLvl != null) _rosterDriverLvl.text = profile.isUnlocked ? $"PILOT LVL {profile.pilotLevel:00}" : "LOCKED";
            if (_rosterDriverName != null) _rosterDriverName.text = $"{profile.firstName} {profile.lastName}";
            if (_rosterDriverTagline != null) _rosterDriverTagline.text = profile.tagline;
            if (_rosterDriverPassive != null) _rosterDriverPassive.text = profile.passiveName;
            if (_rosterDriverPassiveText != null) _rosterDriverPassiveText.text = profile.passiveDescription;

            if (_rosterDriverChips != null)
            {
                _rosterDriverChips.Clear();
                if (profile.traits != null)
                {
                    foreach (string trait in profile.traits)
                    {
                        Label chip = new Label(trait);
                        chip.AddToClassList("tag");
                        chip.AddToClassList("tag--accent");
                        chip.pickingMode = PickingMode.Ignore;
                        _rosterDriverChips.Add(chip);
                    }
                }
            }

            // Only allow OK confirmation if the previewed driver is unlocked
            if (_btnConfirmRoster != null)
            {
                _btnConfirmRoster.SetEnabled(profile.isUnlocked);
                _btnConfirmRoster.EnableInClassList("btn-cta--disabled", !profile.isUnlocked);
            }

            OnDriverPreviewed?.Invoke(profile.id);
        }

        private void ConfirmRosterSelection()
        {
            string chosenId = !string.IsNullOrEmpty(_previewDriverId) ? _previewDriverId : _activeDriverId;
            DriverProfile profile = drivers.Find(d => d.id == chosenId);
            if (profile == null || !profile.isUnlocked)
                return;

            SelectDriver(profile.id, closeRoster: true);
        }

        private void CancelRosterSelection()
        {
            if (!string.IsNullOrEmpty(_activeDriverId))
                SelectDriver(_activeDriverId, closeRoster: true);
            else
                SetRosterOpen(false);
        }

        public void SelectDriver(string driverId, bool closeRoster = false)
        {
            DriverProfile profile = drivers.Find(d => d.id == driverId);
            if (profile == null)
                return;

            _activeDriverId = profile.id;
            _previewDriverId = profile.id;

            PreviewDriver(profile.id);

            if (_driverFirst != null) _driverFirst.text = profile.firstName;
            if (_driverLast != null) _driverLast.text = profile.lastName;
            if (_driverRole != null) _driverRole.text = profile.role;

            Label eyebrow = _root?.Q<Label>("screen-eyebrow");
            if (eyebrow != null)
            {
                int ownedCount = items.FindAll(i => i.category == "outfit" && i.isUnlocked).Count;
                int totalCount = items.FindAll(i => i.category == "outfit").Count;
                eyebrow.text = $"{profile.firstName} {profile.lastName}  /  {ownedCount} OF {totalCount} OUTFITS UNLOCKED  /  GEAR WORKS IN EVERY VEHICLE";
            }

            if (closeRoster)
                SetRosterOpen(false);

            RefreshDetailPanel();
            OnDriverChanged?.Invoke(profile.id);
        }

        public void SelectCategory(string categoryId)
        {
            if (string.IsNullOrEmpty(categoryId))
                return;

            _activeCategory = categoryId.ToLowerInvariant();

            foreach (KeyValuePair<string, Button> kvp in _categoryButtons)
                kvp.Value.EnableInClassList("cat--active", kvp.Key == _activeCategory);

            foreach (KeyValuePair<string, VisualElement> kvp in _categoryPages)
                kvp.Value.EnableInClassList("page--hidden", kvp.Key != _activeCategory);

            if (_stripTitle != null)
                _stripTitle.text = _activeCategory.ToUpperInvariant();

            RebuildCategoryTiles(_activeCategory);

            WardrobeItem firstMatching = GetFilteredItems(_activeCategory).Find(_ => true);
            _selectedItemId = firstMatching != null ? firstMatching.id : null;

            RefreshDetailPanel();
        }

        public void SetFilter(string filter)
        {
            _activeFilter = string.IsNullOrEmpty(filter) ? "ALL" : filter;

            foreach (Button chip in _filterChips)
            {
                string labelText = chip.Q<Label>(className: "chip__label")?.text?.Trim().ToUpperInvariant();
                chip.EnableInClassList("chip--active", labelText == _activeFilter);
            }

            RebuildCategoryTiles(_activeCategory);
        }

        private List<WardrobeItem> GetFilteredItems(string category)
        {
            List<WardrobeItem> result = new();
            foreach (WardrobeItem item in items)
            {
                if (!string.Equals(item.category, category, StringComparison.OrdinalIgnoreCase))
                    continue;

                if (_activeFilter == "UNLOCKED" && !item.isUnlocked)
                    continue;

                if (_activeFilter == "LOCKED" && item.isUnlocked)
                    continue;

                result.Add(item);
            }
            return result;
        }

        private void RebuildCategoryTiles(string category)
        {
            List<WardrobeItem> categoryAll = items.FindAll(i =>
                string.Equals(i.category, category, StringComparison.OrdinalIgnoreCase));
            int unlockedCount = categoryAll.FindAll(i => i.isUnlocked).Count;

            if (_stripCount != null)
                _stripCount.text = $"{unlockedCount} / {categoryAll.Count} UNLOCKED";

            if (!_categoryLists.TryGetValue(category, out ScrollView listView) || listView == null)
                return;

            List<Button> existingTiles = listView.Query<Button>(className: "tile").ToList();
            List<WardrobeItem> filtered = GetFilteredItems(category);

            _equippedByCategory.TryGetValue(category, out string equippedId);

            if (existingTiles.Count == categoryAll.Count && _activeFilter == "ALL")
            {
                for (int i = 0; i < categoryAll.Count; i++)
                {
                    WardrobeItem item = categoryAll[i];
                    Button tile = existingTiles[i];
                    tile.style.display = DisplayStyle.Flex;

                    bool isSelected = item.id == _selectedItemId;
                    bool isEquipped = item.id == equippedId;

                    tile.EnableInClassList("tile--selected", isSelected);
                    tile.EnableInClassList("tile--equipped", isEquipped);
                    tile.EnableInClassList("tile--locked", !item.isUnlocked);

                    if (item.artwork != null)
                    {
                        VisualElement portrait = tile.Q<VisualElement>(className: "tile__portrait");
                        if (portrait != null)
                            portrait.style.backgroundImage = new StyleBackground(item.artwork);
                    }

                    BindTileClickOnce(tile, item.id);
                }
                return;
            }

            listView.Clear();
            foreach (WardrobeItem item in filtered)
            {
                Button tile = BuildTile(item, item.id == _selectedItemId, item.id == equippedId);
                listView.Add(tile);
            }
        }

        private void BindTileClickOnce(Button tile, string itemId)
        {
            if (_tileClickHandlers.TryGetValue(tile, out Action prev))
                tile.clicked -= prev;

            Action handler = () => SelectItem(itemId);
            _tileClickHandlers[tile] = handler;
            tile.clicked += handler;
        }

        private Button BuildTile(WardrobeItem item, bool isSelected, bool isEquipped)
        {
            Button tile = new Button();
            tile.AddToClassList("btn");
            tile.AddToClassList("tile");
            tile.AddToClassList("tile--tall");
            tile.AddToClassList($"rarity-{item.rarity.ToLowerInvariant()}");

            if (isSelected) tile.AddToClassList("tile--selected");
            if (isEquipped) tile.AddToClassList("tile--equipped");
            if (!item.isUnlocked) tile.AddToClassList("tile--locked");

            VisualElement art = new VisualElement();
            art.AddToClassList("tile__art");
            art.pickingMode = PickingMode.Ignore;

            VisualElement portrait = new VisualElement();
            portrait.AddToClassList("tile__portrait");
            portrait.pickingMode = PickingMode.Ignore;
            if (item.artwork != null)
                portrait.style.backgroundImage = new StyleBackground(item.artwork);
            art.Add(portrait);

            if (isEquipped)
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

            if (!item.isUnlocked)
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

            VisualElement info = new VisualElement();
            info.AddToClassList("tile__info");
            info.pickingMode = PickingMode.Ignore;

            Label nameLabel = new Label(item.displayName);
            nameLabel.AddToClassList("tile__name");
            nameLabel.pickingMode = PickingMode.Ignore;
            info.Add(nameLabel);

            if (!item.isUnlocked)
            {
                VisualElement reqRow = new VisualElement();
                reqRow.AddToClassList("tile__reqrow");
                reqRow.pickingMode = PickingMode.Ignore;
                reqRow.Add(CreateLockElement(small: true));

                Label reqLabel = new Label(item.unlockRequirement);
                reqLabel.AddToClassList("tile__req");
                reqLabel.pickingMode = PickingMode.Ignore;
                reqRow.Add(reqLabel);
                info.Add(reqRow);
            }
            else
            {
                Label stateLabel = new Label(isEquipped ? "EQUIPPED" : "OWNED");
                stateLabel.AddToClassList("tile__state");
                if (isEquipped)
                    stateLabel.AddToClassList("tile__state--on");
                stateLabel.pickingMode = PickingMode.Ignore;
                info.Add(stateLabel);
            }

            tile.Add(info);

            string capturedId = item.id;
            tile.clicked += () => SelectItem(capturedId);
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

        public void SelectItem(string itemId)
        {
            _selectedItemId = itemId;
            RebuildCategoryTiles(_activeCategory);
            RefreshDetailPanel();
        }

        private void SelectSwatch(int index)
        {
            _selectedSwatchIndex = index;
            for (int i = 0; i < _swatchButtons.Count; i++)
                _swatchButtons[i].EnableInClassList("swatch--on", i == index);
        }

        private void EquipSelectedItem()
        {
            WardrobeItem item = items.Find(i => i.id == _selectedItemId);
            if (item == null || !item.isUnlocked)
                return;

            _equippedByCategory[item.category] = item.id;
            RebuildCategoryTiles(item.category);
            RefreshDetailPanel();
            OnItemEquipped?.Invoke(item.category, item.id);
        }

        private void RefreshDetailPanel()
        {
            WardrobeItem item = items.Find(i => i.id == _selectedItemId);
            if (item == null)
                return;

            int indexInCat = items.FindAll(i => i.category == item.category).FindIndex(i => i.id == item.id);
            if (_detailIndex != null)
                _detailIndex.text = (indexInCat + 1).ToString("00");

            if (_detailCategory != null)
            {
                string catUpper = item.category.ToUpperInvariant();
                _detailCategory.text = string.IsNullOrEmpty(item.setLabel)
                    ? catUpper
                    : $"{catUpper}  /  {item.setLabel}";
            }

            if (_detailName != null) _detailName.text = item.displayName;
            if (_detailDesc != null) _detailDesc.text = item.description;

            Label tagEl = _detailRoot?.Q<Label>(className: "tag");
            if (tagEl != null) tagEl.text = item.rarity.ToUpperInvariant();

            _equippedByCategory.TryGetValue(item.category, out string equippedId);
            bool isEquipped = item.id == equippedId;

            Label stateEl = _detailRoot?.Q<Label>(className: "cz-detail__state");
            if (stateEl != null)
            {
                if (!item.isUnlocked) stateEl.text = "LOCKED";
                else stateEl.text = isEquipped ? "EQUIPPED" : "OWNED";
            }

            if (_unlockBox != null)
            {
                _unlockBox.EnableInClassList("hidden", item.isUnlocked);
                if (!item.isUnlocked)
                {
                    if (_unlockReq != null) _unlockReq.text = item.unlockRequirement;
                    if (_unlockProg != null) _unlockProg.text = item.unlockProgressText;
                    if (_unlockFill != null) _unlockFill.style.width = Length.Percent(Mathf.Clamp01(item.unlockProgress) * 100f);
                }
            }

            if (_btnGotoShop != null)
                _btnGotoShop.EnableInClassList("hidden", item.isUnlocked || !item.opensShop);

            if (_btnEquipItem != null)
            {
                _btnEquipItem.EnableInClassList("hidden", !item.isUnlocked);
                Label equipLabel = _btnEquipItem.Q<Label>(className: "btn-cta__label");
                if (equipLabel != null)
                    equipLabel.text = isEquipped ? "EQUIPPED" : "EQUIP";
            }

            if (_btnLockedItem != null)
                _btnLockedItem.EnableInClassList("hidden", item.isUnlocked);
        }
    }
}