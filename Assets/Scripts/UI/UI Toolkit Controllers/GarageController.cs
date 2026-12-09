using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Assets.Scripts.Ui
{
    public sealed class GarageController : MonoBehaviour
    {
        [Serializable]
        public sealed class StatEntry
        {
            public string label = "HULL";
            [Range(0, 100)] public int baseValue = 62;
            [Range(-50, 50)] public int deltaValue = 4;
        }

        [Serializable]
        public sealed class SlotEntry
        {
            public string slotName = "slot-primary";
            public string slotLabel = "PRIMARY";
            public string slotValue = "TWIN PULSE CANNON";
            public bool showColorChip;
            public Color chipColor = Color.cyan;
        }

        [Serializable]
        public sealed class VehicleEntry
        {
            public string id;
            public string buttonName; // e.g. fighter-0 or racer-0
            public string displayName;
            public string classEyebrow = "INTERCEPTOR  /  MK IV";
            public string roleOrCore = "INTERCEPTOR";
            public string signatureTag = "KAI NOVA SIGNATURE";
            public string rarity = "EPIC"; // COMMON, RARE, EPIC, LEGENDARY
            public string powerLabel = "COMBAT POWER";
            public string rankBadge = "I";
            public int powerValue = 1260;
            public int powerDelta = 84;
            public bool isOwned = true;
            public bool isEquipped;
            public string unlockRequirement = "UNLOCK MIRA OR 4,800";
            public int powerBudgetUsed = 84;
            public int powerBudgetMax = 100;
            public List<StatEntry> stats = new();
            public List<SlotEntry> hardpoints = new();
            public List<SlotEntry> skills = new();
            public Sprite previewSprite;
        }

        [Serializable]
        public sealed class DriverEntry
        {
            public string id;
            public string buttonName; // e.g. driver-0
            public string displayName;
            public string roleEyebrow = "VANGUARD  /  DRIVES EVERY CLASS";
            public string roleLabel = "VANGUARD";
            public string rarity = "EPIC";
            public int masteryLevel = 7;
            public int masteryXp = 3420;
            public int masteryXpMax = 5000;
            public string signatureRacerName = "ZEPHYR GT-X";
            public bool signatureRacerUnlocked = true;
            public string signatureFighterName = "VANGUARD MK-IV";
            public bool signatureFighterUnlocked = true;
            public bool isOwned = true;
            public bool isEquipped;
            public string unlockRequirement = "UNLOCK IN SHOP";
            public List<StatEntry> stats = new();
            public List<SlotEntry> gearSlots = new();
            public Sprite portrait;
        }

        [Header("Renderer")]
        [SerializeField] private PanelRenderer panelRenderer;

        [Header("Starfighters")]
        [SerializeField] private List<VehicleEntry> starfighters = new();

        [Header("Racers")]
        [SerializeField] private List<VehicleEntry> racers = new();

        [Header("Drivers")]
        [SerializeField] private List<DriverEntry> drivers = new();

        private static readonly string[] RarityClasses =
        {
            "rarity-common", "rarity-rare", "rarity-epic", "rarity-legendary"
        };

        private VisualElement _root;

        // Top bar
        private Button _btnModeDriver;
        private Button _btnClassRacer;
        private Button _btnClassFighter;
        private Label _subDriver;
        private Label _subRacer;
        private Label _subFighter;

        // Panes
        private VisualElement _paneRacer;
        private VisualElement _paneFighter;
        private VisualElement _paneDriver;

        // Fighter pane elements
        private Label _fighterName;
        private Label _fighterPiValue;
        private Label _fighterPiDelta;
        private VisualElement _fighterStatsContainer;
        private Button _tabFighterHard;
        private Button _tabFighterSkills;
        private VisualElement _rpFighterHard;
        private VisualElement _rpFighterSkills;
        private Label _budgetVal;
        private VisualElement _budgetFill;
        private ScrollView _fighterSlotsScroll;
        private ScrollView _fighterSkillsScroll;
        private ScrollView _fighterCarousel;
        private Label _fighterCarouselCount;
        private Button _btnEquipFighter;
        private Button _btnUnlockFighter;
        private Button _btnEditLoadout;
        private Button _btnCustomizeFighter;
        private Button _btnEditSkills;

        // Racer pane elements
        private Label _racerName;
        private Label _racerPiValue;
        private Label _racerPiDelta;
        private VisualElement _racerStatsContainer;
        private Button _tabRacerParts;
        private Button _tabRacerAbil;
        private VisualElement _rpRacerParts;
        private VisualElement _rpRacerAbil;
        private Button _btnRulesAbilities;
        private Button _btnRulesPure;
        private ScrollView _racerCarousel;
        private Label _racerCarouselCount;
        private Button _btnEquipRacer;
        private Button _btnUnlockRacer;
        private Button _btnCustomizeRacer;
        private Button _btnSwapCore;

        // Driver pane elements
        private Label _driverName;
        private ScrollView _driverCarousel;
        private Label _driverCarouselCount;
        private Button _btnDriverPrev;
        private Button _btnDriverNext;
        private Button _btnEquipDriver;
        private Button _btnUnlockDriver;
        private Button _btnCustomizeDriver;

        // State
        private string _activeTopMode = "racer"; // "racer", "fighter", "driver"
        private string _activeFighterId;
        private string _selectedFighterId;
        private string _fighterOwnershipFilter = "ALL";

        private string _activeRacerId;
        private string _selectedRacerId;
        private string _racerOwnershipFilter = "ALL";

        private string _activeDriverId;
        private string _selectedDriverId;
        private string _driverOwnershipFilter = "ALL";

        private bool _pureRulesetEnabled;
        private int _lastAppliedVersion;

        public event Action<string> OnTopModeChanged;
        public event Action<string> OnStarfighterSelected;
        public event Action<string> OnStarfighterEquipped;
        public event Action<string> OnStarfighterUnlockRequested;
        public event Action<string> OnEditStarfighterLoadoutRequested;
        public event Action<string> OnCustomizeStarfighterLookRequested;
        public event Action<string> OnEditStarfighterSkillsRequested;
        public event Action<string, string> OnHardpointSlotClicked;
        public event Action<string, string> OnSkillSlotClicked;
        public event Action<bool> OnPureRulesetToggled;

        public event Action<string> OnRacerSelected;
        public event Action<string> OnRacerEquipped;
        public event Action<string> OnRacerUnlockRequested;
        public event Action<string> OnSwapRacerCoreRequested;

        public event Action<string> OnDriverSelected;
        public event Action<string> OnDriverEquipped;
        public event Action<string> OnDriverUnlockRequested;
        public event Action<string> OnCustomizeDriverRequested;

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
            BindTopBar();
            BindRacerPane();
            BindFighterPane();
            BindDriverPane();

            SetTopMode(_activeTopMode);
            RefreshAllPanes();
        }

        private void CacheElements()
        {
            _btnModeDriver = _root.Q<Button>("mode-driver-btn");
            _btnClassRacer = _root.Q<Button>("class-racer-btn");
            _btnClassFighter = _root.Q<Button>("class-fighter-btn");

            _subDriver = _btnModeDriver?.Q<Label>(className: "gx-tabbar__sub");
            _subRacer = _btnClassRacer?.Q<Label>(className: "gx-tabbar__sub");
            _subFighter = _btnClassFighter?.Q<Label>(className: "gx-tabbar__sub");

            _paneRacer = _root.Q<VisualElement>("pane-racer");
            _paneFighter = _root.Q<VisualElement>("pane-fighter");
            _paneDriver = _root.Q<VisualElement>("pane-driver");

            // Fighter
            _fighterName = _root.Q<Label>("fighter-name");
            _fighterPiValue = _root.Q<Label>("fighter-pi-value");
            _fighterPiDelta = _root.Q<Label>("fighter-pi-delta");
            _fighterStatsContainer = _paneFighter?.Q<VisualElement>(className: "stats");
            _tabFighterHard = _root.Q<Button>("tab-fighter-hard");
            _tabFighterSkills = _root.Q<Button>("tab-fighter-skills");
            _rpFighterHard = _root.Q<VisualElement>("rp-fighter-hard");
            _rpFighterSkills = _root.Q<VisualElement>("rp-fighter-skills");
            _budgetVal = _root.Q<Label>("budget-val");
            _budgetFill = _root.Q<VisualElement>(className: "budget__fill");
            _fighterSlotsScroll = _root.Q<ScrollView>("fighter-slots");
            _fighterSkillsScroll = _root.Q<ScrollView>("fighter-skills");
            _fighterCarousel = _root.Q<ScrollView>("fighter-carousel");
            _fighterCarouselCount = _paneFighter?.Q<Label>(className: "carousel-count");
            _btnEquipFighter = _root.Q<Button>("btn-equip-fighter");
            _btnUnlockFighter = _root.Q<Button>("btn-unlock-fighter");
            _btnEditLoadout = _root.Q<Button>("btn-edit-loadout");
            _btnCustomizeFighter = _root.Q<Button>("btn-customize-fighter");
            _btnEditSkills = _root.Q<Button>("btn-edit-skills");

            // Racer
            _racerName = _root.Q<Label>("racer-name");
            _racerPiValue = _root.Q<Label>("racer-pi-value");
            _racerPiDelta = _root.Q<Label>("racer-pi-delta");
            _racerStatsContainer = _paneRacer?.Q<VisualElement>(className: "stats");
            _tabRacerParts = _root.Q<Button>("tab-racer-parts");
            _tabRacerAbil = _root.Q<Button>("tab-racer-abil");
            _rpRacerParts = _root.Q<VisualElement>("rp-racer-parts");
            _rpRacerAbil = _root.Q<VisualElement>("rp-racer-abil");
            _btnRulesAbilities = _root.Q<Button>("panel-rules-abilities");
            _btnRulesPure = _root.Q<Button>("panel-rules-pure");
            _racerCarousel = _root.Q<ScrollView>("racer-carousel");
            _racerCarouselCount = _paneRacer?.Q<Label>(className: "carousel-count");
            _btnEquipRacer = _root.Q<Button>("btn-equip-racer");
            _btnUnlockRacer = _root.Q<Button>("btn-unlock-racer");
            _btnCustomizeRacer = _root.Q<Button>("btn-customize-racer");
            _btnSwapCore = _root.Q<Button>("btn-swap-core");

            // Driver
            _driverName = _root.Q<Label>("driver-name");
            _driverCarousel = _root.Q<ScrollView>("driver-carousel");
            _driverCarouselCount = _paneDriver?.Q<Label>(className: "carousel-count");
            _btnDriverPrev = _root.Q<Button>("btn-driver-prev");
            _btnDriverNext = _root.Q<Button>("btn-driver-next");
            _btnEquipDriver = _root.Q<Button>("btn-equip-driver");
            _btnUnlockDriver = _root.Q<Button>("btn-unlock-driver");
            _btnCustomizeDriver = _root.Q<Button>("btn-customize-driver");
        }

        private void SeedDefaultsIfEmpty()
        {
            if (starfighters.Count == 0)
            {
                starfighters.AddRange(new[]
                {
                    new VehicleEntry
                    {
                        id = "vanguard-mk4", buttonName = "fighter-0", displayName = "VANGUARD MK-IV",
                        classEyebrow = "INTERCEPTOR  /  MK IV", roleOrCore = "INTERCEPTOR",
                        signatureTag = "KAI NOVA SIGNATURE", rarity = "EPIC",
                        powerLabel = "COMBAT POWER", rankBadge = "I", powerValue = 1260, powerDelta = 84,
                        isOwned = true, isEquipped = true, powerBudgetUsed = 84, powerBudgetMax = 100,
                        stats = new List<StatEntry>
                        {
                            new() { label = "HULL", baseValue = 62, deltaValue = 4 },
                            new() { label = "SHIELD", baseValue = 70, deltaValue = 10 },
                            new() { label = "AGILITY", baseValue = 84, deltaValue = 0 },
                            new() { label = "FIREPOWER", baseValue = 66, deltaValue = 12 },
                            new() { label = "ENERGY", baseValue = 58, deltaValue = 6 }
                        },
                        hardpoints = new List<SlotEntry>
                        {
                            new() { slotName = "slot-primary", slotLabel = "PRIMARY", slotValue = "TWIN PULSE CANNON" },
                            new() { slotName = "slot-secondary", slotLabel = "SECONDARY", slotValue = "HOMING MISSILE" },
                            new() { slotName = "slot-ordnance", slotLabel = "ORDNANCE", slotValue = "SWARM MICRO-MISSILES" },
                            new() { slotName = "slot-utility", slotLabel = "UTILITY", slotValue = "BOOST DASH" },
                            new() { slotName = "slot-shield", slotLabel = "SHIELD CORE", slotValue = "PHASE BARRIER" }
                        },
                        skills = new List<SlotEntry>
                        {
                            new() { slotName = "slot-skill-a1", slotLabel = "ACTIVE I", slotValue = "EMP BURST" },
                            new() { slotName = "slot-skill-a2", slotLabel = "ACTIVE II", slotValue = "EVASIVE ROLL" },
                            new() { slotName = "slot-skill-p", slotLabel = "PASSIVE", slotValue = "OVERCHARGE" }
                        }
                    },
                    new VehicleEntry
                    {
                        id = "wraith", buttonName = "fighter-1", displayName = "WRAITH",
                        classEyebrow = "STEALTH STRIKER  /  MK II", roleOrCore = "STEALTH STRIKER",
                        signatureTag = "", rarity = "RARE",
                        powerLabel = "COMBAT POWER", rankBadge = "S", powerValue = 1190, powerDelta = 40,
                        isOwned = true, isEquipped = false, powerBudgetUsed = 76, powerBudgetMax = 100,
                        stats = new List<StatEntry>
                        {
                            new() { label = "HULL", baseValue = 52, deltaValue = 0 },
                            new() { label = "SHIELD", baseValue = 60, deltaValue = 5 },
                            new() { label = "AGILITY", baseValue = 92, deltaValue = 4 },
                            new() { label = "FIREPOWER", baseValue = 72, deltaValue = 0 },
                            new() { label = "ENERGY", baseValue = 74, deltaValue = 6 }
                        }
                    },
                    new VehicleEntry
                    {
                        id = "tempest", buttonName = "fighter-2", displayName = "TEMPEST",
                        classEyebrow = "HEAVY BOMBER  /  MK III", roleOrCore = "HEAVY BOMBER",
                        signatureTag = "DAX SIGNATURE", rarity = "RARE",
                        powerLabel = "COMBAT POWER", rankBadge = "H", powerValue = 1310, powerDelta = 50,
                        isOwned = true, isEquipped = false, powerBudgetUsed = 92, powerBudgetMax = 100,
                        stats = new List<StatEntry>
                        {
                            new() { label = "HULL", baseValue = 88, deltaValue = 6 },
                            new() { label = "SHIELD", baseValue = 82, deltaValue = 4 },
                            new() { label = "AGILITY", baseValue = 54, deltaValue = 0 },
                            new() { label = "FIREPOWER", baseValue = 90, deltaValue = 8 },
                            new() { label = "ENERGY", baseValue = 62, deltaValue = 0 }
                        }
                    },
                    new VehicleEntry
                    {
                        id = "aegis", buttonName = "fighter-3", displayName = "AEGIS",
                        classEyebrow = "SUPPORT  /  MK I", roleOrCore = "SUPPORT",
                        signatureTag = "", rarity = "COMMON",
                        powerLabel = "COMBAT POWER", rankBadge = "U", powerValue = 1050, powerDelta = 0,
                        isOwned = true, isEquipped = false, powerBudgetUsed = 68, powerBudgetMax = 100
                    },
                    new VehicleEntry
                    {
                        id = "banshee", buttonName = "fighter-4", displayName = "BANSHEE",
                        classEyebrow = "ASSAULT  /  VX", roleOrCore = "ASSAULT",
                        signatureTag = "MIRA SIGNATURE", rarity = "EPIC",
                        powerLabel = "COMBAT POWER", rankBadge = "A", powerValue = 1380, powerDelta = 95,
                        isOwned = false, isEquipped = false, unlockRequirement = "UNLOCK MIRA OR 4,800",
                        powerBudgetUsed = 88, powerBudgetMax = 100
                    },
                    new VehicleEntry
                    {
                        id = "leviathan", buttonName = "fighter-5", displayName = "LEVIATHAN",
                        classEyebrow = "CAPITAL CLASS  /  OMEGA", roleOrCore = "CAPITAL CLASS",
                        signatureTag = "", rarity = "LEGENDARY",
                        powerLabel = "COMBAT POWER", rankBadge = "C", powerValue = 1540, powerDelta = 120,
                        isOwned = false, isEquipped = false, unlockRequirement = "SEASON 04 PASS",
                        powerBudgetUsed = 96, powerBudgetMax = 100
                    }
                });
            }

            if (racers.Count == 0)
            {
                racers.AddRange(new[]
                {
                    new VehicleEntry
                    {
                        id = "zephyr-gtx", buttonName = "racer-0", displayName = "ZEPHYR GT-X",
                        classEyebrow = "CLASS S  /  HYPERCAR", roleOrCore = "SLIPSTREAM CORE",
                        signatureTag = "KAI NOVA SIGNATURE", rarity = "EPIC",
                        powerLabel = "PERFORMANCE INDEX", rankBadge = "S", powerValue = 842, powerDelta = 36,
                        isOwned = true, isEquipped = true,
                        stats = new List<StatEntry>
                        {
                            new() { label = "SPEED", baseValue = 74, deltaValue = 8 },
                            new() { label = "ACCELERATION", baseValue = 68, deltaValue = 0 },
                            new() { label = "HANDLING", baseValue = 81, deltaValue = 5 },
                            new() { label = "BOOST", baseValue = 62, deltaValue = 7 }
                        }
                    },
                    new VehicleEntry
                    {
                        id = "vanta-r9", buttonName = "racer-1", displayName = "VANTA R9",
                        classEyebrow = "CLASS A  /  TRACK PROTOTYPE", roleOrCore = "SLIPSTREAM CORE",
                        signatureTag = "", rarity = "RARE",
                        powerLabel = "PERFORMANCE INDEX", rankBadge = "A", powerValue = 790, powerDelta = 12,
                        isOwned = true, isEquipped = false
                    },
                    new VehicleEntry
                    {
                        id = "helix-88", buttonName = "racer-2", displayName = "HELIX 88",
                        classEyebrow = "CLASS A  /  RALLY GT", roleOrCore = "IRON GRIP CORE",
                        signatureTag = "DAX SIGNATURE", rarity = "RARE",
                        powerLabel = "PERFORMANCE INDEX", rankBadge = "A", powerValue = 765, powerDelta = 0,
                        isOwned = true, isEquipped = false
                    },
                    new VehicleEntry
                    {
                        id = "nomad-lx", buttonName = "racer-3", displayName = "NOMAD LX",
                        classEyebrow = "CLASS B  /  STREET COUPE", roleOrCore = "IRON GRIP CORE",
                        signatureTag = "", rarity = "COMMON",
                        powerLabel = "PERFORMANCE INDEX", rankBadge = "B", powerValue = 695, powerDelta = 0,
                        isOwned = true, isEquipped = false
                    },
                    new VehicleEntry
                    {
                        id = "obsidian-king", buttonName = "racer-4", displayName = "OBSIDIAN KING",
                        classEyebrow = "CLASS S  /  HYPERCAR", roleOrCore = "PHASE CORE",
                        signatureTag = "MIRA SIGNATURE", rarity = "EPIC",
                        powerLabel = "PERFORMANCE INDEX", rankBadge = "S", powerValue = 868, powerDelta = 45,
                        isOwned = false, isEquipped = false, unlockRequirement = "UNLOCK MIRA OR 3,200"
                    },
                    new VehicleEntry
                    {
                        id = "aurora-one", buttonName = "racer-5", displayName = "AURORA ONE",
                        classEyebrow = "CLASS X  /  CONCEPT", roleOrCore = "PHASE CORE",
                        signatureTag = "", rarity = "LEGENDARY",
                        powerLabel = "PERFORMANCE INDEX", rankBadge = "X", powerValue = 915, powerDelta = 60,
                        isOwned = false, isEquipped = false, unlockRequirement = "SEASON 04 PASS"
                    }
                });
            }

            if (drivers.Count == 0)
            {
                drivers.AddRange(new[]
                {
                    new DriverEntry { id = "kai", buttonName = "driver-0", displayName = "KAI NOVA", roleLabel = "VANGUARD", rarity = "EPIC", isOwned = true, isEquipped = true },
                    new DriverEntry { id = "dax", buttonName = "driver-1", displayName = "DAX OROZCO", roleLabel = "BRUISER", rarity = "RARE", isOwned = true, isEquipped = false },
                    new DriverEntry { id = "juno", buttonName = "driver-2", displayName = "JUNO PARK", roleLabel = "SCOUT", rarity = "COMMON", isOwned = true, isEquipped = false },
                    new DriverEntry { id = "mira", buttonName = "driver-3", displayName = "MIRA VOSS", roleLabel = "DRIFTER", rarity = "EPIC", isOwned = false, unlockRequirement = "UNLOCK IN SHOP" },
                    new DriverEntry { id = "lyra", buttonName = "driver-4", displayName = "LYRA QUINN", roleLabel = "TECHNICIAN", rarity = "RARE", isOwned = false, unlockRequirement = "3,200" },
                    new DriverEntry { id = "zero", buttonName = "driver-5", displayName = "ZERO", roleLabel = "WILDCARD", rarity = "LEGENDARY", isOwned = false, unlockRequirement = "SEASON 04 PASS" }
                });
            }

            if (string.IsNullOrEmpty(_activeFighterId))
                _activeFighterId = starfighters.Find(s => s.isEquipped)?.id ?? starfighters[0].id;
            if (string.IsNullOrEmpty(_selectedFighterId))
                _selectedFighterId = _activeFighterId;

            if (string.IsNullOrEmpty(_activeRacerId))
                _activeRacerId = racers.Find(r => r.isEquipped)?.id ?? racers[0].id;
            if (string.IsNullOrEmpty(_selectedRacerId))
                _selectedRacerId = _activeRacerId;

            if (string.IsNullOrEmpty(_activeDriverId))
                _activeDriverId = drivers.Find(d => d.isEquipped)?.id ?? drivers[0].id;
            if (string.IsNullOrEmpty(_selectedDriverId))
                _selectedDriverId = _activeDriverId;
        }

        private void BindTopBar()
        {
            if (_btnClassRacer != null)
                _btnClassRacer.clicked += () => SetTopMode("racer");

            if (_btnClassFighter != null)
                _btnClassFighter.clicked += () => SetTopMode("fighter");

            if (_btnModeDriver != null)
                _btnModeDriver.clicked += () => SetTopMode("driver");
        }

        private void BindRacerPane()
        {
            if (_tabRacerParts != null)
            {
                _tabRacerParts.clicked += () =>
                {
                    _tabRacerParts.AddToClassList("gx-tab--on");
                    _tabRacerAbil?.RemoveFromClassList("gx-tab--on");
                    _rpRacerParts?.RemoveFromClassList("page--hidden");
                    _rpRacerAbil?.AddToClassList("page--hidden");
                };
            }

            if (_tabRacerAbil != null)
            {
                _tabRacerAbil.clicked += () =>
                {
                    _tabRacerAbil.AddToClassList("gx-tab--on");
                    _tabRacerParts?.RemoveFromClassList("gx-tab--on");
                    _rpRacerAbil?.RemoveFromClassList("page--hidden");
                    _rpRacerParts?.AddToClassList("page--hidden");
                };
            }

            if (_btnRulesAbilities != null)
                _btnRulesAbilities.clicked += () => SetPureRuleset(false);

            if (_btnRulesPure != null)
                _btnRulesPure.clicked += () => SetPureRuleset(true);

            BindCarouselFilterChips(_paneRacer, f =>
            {
                _racerOwnershipFilter = f;
                RefreshRacerCarousel();
            });

            foreach (VehicleEntry r in racers)
            {
                Button btn = _root.Q<Button>(r.buttonName);
                if (btn == null) continue;
                ApplyVehiclePreviewSprite(btn, r.previewSprite);
                string capturedId = r.id;
                btn.clicked += () => SelectRacer(capturedId);
            }

            if (_btnEquipRacer != null)
                _btnEquipRacer.clicked += EquipSelectedRacer;

            if (_btnUnlockRacer != null)
                _btnUnlockRacer.clicked += () => OnRacerUnlockRequested?.Invoke(_selectedRacerId);

            if (_btnCustomizeRacer != null)
                _btnCustomizeRacer.clicked += () => OnCustomizeStarfighterLookRequested?.Invoke(_selectedRacerId);

            if (_btnSwapCore != null)
                _btnSwapCore.clicked += () => OnSwapRacerCoreRequested?.Invoke(_selectedRacerId);
        }

        private void BindFighterPane()
        {
            if (_tabFighterHard != null)
            {
                _tabFighterHard.clicked += () =>
                {
                    _tabFighterHard.AddToClassList("gx-tab--on");
                    _tabFighterSkills?.RemoveFromClassList("gx-tab--on");
                    _rpFighterHard?.RemoveFromClassList("page--hidden");
                    _rpFighterSkills?.AddToClassList("page--hidden");
                };
            }

            if (_tabFighterSkills != null)
            {
                _tabFighterSkills.clicked += () =>
                {
                    _tabFighterSkills.AddToClassList("gx-tab--on");
                    _tabFighterHard?.RemoveFromClassList("gx-tab--on");
                    _rpFighterSkills?.RemoveFromClassList("page--hidden");
                    _rpFighterHard?.AddToClassList("page--hidden");
                };
            }

            BindCarouselFilterChips(_paneFighter, f =>
            {
                _fighterOwnershipFilter = f;
                RefreshFighterCarousel();
            });

            foreach (VehicleEntry fighter in starfighters)
            {
                Button btn = _root.Q<Button>(fighter.buttonName);
                if (btn == null) continue;
                ApplyVehiclePreviewSprite(btn, fighter.previewSprite);
                string capturedId = fighter.id;
                btn.clicked += () => SelectStarfighter(capturedId);
            }

            if (_fighterSlotsScroll != null)
            {
                foreach (Button slotBtn in _fighterSlotsScroll.Query<Button>(className: "slot").ToList())
                {
                    string slotName = slotBtn.name;
                    slotBtn.clicked += () => OnHardpointSlotClicked?.Invoke(_selectedFighterId, slotName);
                }
            }

            if (_fighterSkillsScroll != null)
            {
                foreach (Button skillBtn in _fighterSkillsScroll.Query<Button>(className: "slot").ToList())
                {
                    string skillName = skillBtn.name;
                    skillBtn.clicked += () => OnSkillSlotClicked?.Invoke(_selectedFighterId, skillName);
                }
            }

            if (_btnEquipFighter != null)
                _btnEquipFighter.clicked += EquipSelectedStarfighter;

            if (_btnUnlockFighter != null)
                _btnUnlockFighter.clicked += () => OnStarfighterUnlockRequested?.Invoke(_selectedFighterId);

            if (_btnEditLoadout != null)
                _btnEditLoadout.clicked += () => OnEditStarfighterLoadoutRequested?.Invoke(_selectedFighterId);

            if (_btnCustomizeFighter != null)
                _btnCustomizeFighter.clicked += () => OnCustomizeStarfighterLookRequested?.Invoke(_selectedFighterId);

            if (_btnEditSkills != null)
                _btnEditSkills.clicked += () => OnEditStarfighterSkillsRequested?.Invoke(_selectedFighterId);
        }


        private void BindDriverPane()
        {
            BindCarouselFilterChips(_paneDriver, f =>
            {
                _driverOwnershipFilter = f;
                RefreshDriverCarousel();
            });

            if (_btnDriverPrev != null)
                _btnDriverPrev.clicked += () => StepDriver(-1);

            if (_btnDriverNext != null)
                _btnDriverNext.clicked += () => StepDriver(1);

            foreach (DriverEntry drv in drivers)
            {
                Button btn = _root.Q<Button>(drv.buttonName);
                if (btn == null) continue;

                VisualElement portraitEl = btn.Q<VisualElement>(className: "dc-rost__img");
                if (portraitEl != null && drv.portrait != null)
                    portraitEl.style.backgroundImage = new StyleBackground(drv.portrait);

                string capturedId = drv.id;
                btn.clicked += () => SelectDriver(capturedId);
            }

            if (_btnEquipDriver != null)
                _btnEquipDriver.clicked += EquipSelectedDriver;

            if (_btnUnlockDriver != null)
                _btnUnlockDriver.clicked += () => OnDriverUnlockRequested?.Invoke(_selectedDriverId);

            if (_btnCustomizeDriver != null)
                _btnCustomizeDriver.clicked += () => OnCustomizeDriverRequested?.Invoke(_selectedDriverId);
        }
        private void StepDriver(int delta)
        {
            if (drivers == null || drivers.Count == 0)
                return;

            int currentIndex = drivers.FindIndex(d => d.id == _selectedDriverId);
            if (currentIndex < 0)
                currentIndex = 0;

            int nextIndex = (currentIndex + delta + drivers.Count) % drivers.Count;
            DriverEntry nextDriver = drivers[nextIndex];
            SelectDriver(nextDriver.id);

            Button targetBtn = _root?.Q<Button>(nextDriver.buttonName);
            if (_driverCarousel != null && targetBtn != null)
                _driverCarousel.ScrollTo(targetBtn);
        }

        private static void ApplyVehiclePreviewSprite(Button cardBtn, Sprite sprite)
        {
            if (sprite == null) return;
            VisualElement preview = cardBtn.Q<VisualElement>(className: "car__preview");
            if (preview != null)
                preview.style.backgroundImage = new StyleBackground(sprite);
        }

        private void BindCarouselFilterChips(VisualElement pane, Action<string> onFilterChanged)
        {
            if (pane == null) return;

            foreach (Button chip in pane.Query<Button>(className: "filter-chip").ToList())
            {
                string filterKey = (chip.userData as string) ?? chip.text?.Trim().ToUpperInvariant() ?? "ALL";
                chip.clicked += () =>
                {
                    foreach (Button other in pane.Query<Button>(className: "filter-chip").ToList())
                        other.EnableInClassList("filter-chip--on", other == chip);

                    onFilterChanged?.Invoke(filterKey);
                };
            }
        }

        private void SetTopMode(string mode)
        {
            _activeTopMode = mode;

            bool isRacer = mode == "racer";
            bool isFighter = mode == "fighter";
            bool isDriver = mode == "driver";

            _paneRacer?.EnableInClassList("page--hidden", !isRacer);
            _paneFighter?.EnableInClassList("page--hidden", !isFighter);
            _paneDriver?.EnableInClassList("page--hidden", !isDriver);

            _btnClassRacer?.EnableInClassList("gx-tab--on", isRacer);
            _btnClassFighter?.EnableInClassList("gx-tab--on", isFighter);
            _btnModeDriver?.EnableInClassList("gx-tab--on", isDriver);

            OnTopModeChanged?.Invoke(_activeTopMode);
        }
        private void SetPureRuleset(bool pure)
        {
            _pureRulesetEnabled = pure;
            _btnRulesPure?.EnableInClassList("gx-pill--on", pure);
            _btnRulesAbilities?.EnableInClassList("gx-pill--on", !pure);
            OnPureRulesetToggled?.Invoke(_pureRulesetEnabled);
        }
        public void SelectRacer(string id)
        {
            if (string.IsNullOrEmpty(id)) return;
            _selectedRacerId = id;
            RefreshRacerPane();
            OnRacerSelected?.Invoke(_selectedRacerId);
        }

        public void EquipSelectedRacer()
        {
            VehicleEntry target = racers.Find(r => r.id == _selectedRacerId);
            if (target == null || !target.isOwned) return;

            foreach (VehicleEntry r in racers)
                r.isEquipped = r.id == target.id;

            _activeRacerId = target.id;
            RefreshRacerPane();
            OnRacerEquipped?.Invoke(_activeRacerId);
        }

        public void SelectStarfighter(string id)
        {
            if (string.IsNullOrEmpty(id)) return;
            _selectedFighterId = id;
            RefreshFighterPane();
            OnStarfighterSelected?.Invoke(_selectedFighterId);
        }

        public void EquipSelectedStarfighter()
        {
            VehicleEntry target = starfighters.Find(f => f.id == _selectedFighterId);
            if (target == null || !target.isOwned) return;

            foreach (VehicleEntry f in starfighters)
                f.isEquipped = f.id == target.id;

            _activeFighterId = target.id;
            RefreshFighterPane();
            OnStarfighterEquipped?.Invoke(_activeFighterId);
        }

        public void SelectDriver(string id)
        {
            if (string.IsNullOrEmpty(id)) return;
            _selectedDriverId = id;
            RefreshDriverPane();
            OnDriverSelected?.Invoke(_selectedDriverId);
        }

        public void EquipSelectedDriver()
        {
            DriverEntry target = drivers.Find(d => d.id == _selectedDriverId);
            if (target == null || !target.isOwned) return;

            foreach (DriverEntry d in drivers)
                d.isEquipped = d.id == target.id;

            _activeDriverId = target.id;
            RefreshDriverPane();
            OnDriverEquipped?.Invoke(_activeDriverId);
        }

        private void RefreshAllPanes()
        {
            RefreshRacerPane();
            RefreshFighterPane();
            RefreshDriverPane();
        }

        private void RefreshRacerPane()
        {
            VehicleEntry active = racers.Find(r => r.id == _activeRacerId) ?? (racers.Count > 0 ? racers[0] : null);
            VehicleEntry selected = racers.Find(r => r.id == _selectedRacerId) ?? active;

            if (_subRacer != null && active != null)
                _subRacer.text = active.displayName;

            if (selected != null)
            {
                if (_racerName != null) _racerName.text = selected.displayName;
                if (_racerPiValue != null) _racerPiValue.text = selected.powerValue.ToString("N0");
                if (_racerPiDelta != null)
                    _racerPiDelta.text = selected.powerDelta > 0 ? $"+{selected.powerDelta}" : string.Empty;

                ApplyRarityClass(_paneRacer, selected.rarity);
                ApplyStats(_racerStatsContainer, selected.stats);
                UpdateActionButtons(_btnEquipRacer, _btnUnlockRacer, selected.isOwned, selected.isEquipped);
            }

            RefreshRacerCarousel();
        }

        private void RefreshFighterPane()
        {
            VehicleEntry active = starfighters.Find(f => f.id == _activeFighterId) ?? (starfighters.Count > 0 ? starfighters[0] : null);
            VehicleEntry selected = starfighters.Find(f => f.id == _selectedFighterId) ?? active;

            if (_subFighter != null && active != null)
                _subFighter.text = active.displayName;

            if (selected != null)
            {
                if (_fighterName != null) _fighterName.text = selected.displayName;
                if (_fighterPiValue != null) _fighterPiValue.text = selected.powerValue.ToString("N0");
                if (_fighterPiDelta != null)
                    _fighterPiDelta.text = selected.powerDelta > 0 ? $"+{selected.powerDelta}" : string.Empty;

                if (_budgetVal != null)
                    _budgetVal.text = $"{selected.powerBudgetUsed} / {selected.powerBudgetMax}";
                if (_budgetFill != null && selected.powerBudgetMax > 0)
                {
                    float pct = Mathf.Clamp01((float)selected.powerBudgetUsed / selected.powerBudgetMax) * 100f;
                    _budgetFill.style.width = Length.Percent(pct);
                }

                ApplyRarityClass(_paneFighter, selected.rarity);
                ApplyStats(_fighterStatsContainer, selected.stats);
                ApplySlots(_fighterSlotsScroll, selected.hardpoints);
                ApplySlots(_fighterSkillsScroll, selected.skills);
                UpdateActionButtons(_btnEquipFighter, _btnUnlockFighter, selected.isOwned, selected.isEquipped);
            }

            RefreshFighterCarousel();
        }

        private void RefreshDriverPane()
        {
            DriverEntry active = drivers.Find(d => d.id == _activeDriverId) ?? (drivers.Count > 0 ? drivers[0] : null);
            DriverEntry selected = drivers.Find(d => d.id == _selectedDriverId) ?? active;

            if (_subDriver != null && active != null)
                _subDriver.text = active.displayName;

            if (selected != null)
            {
                if (_driverName != null) _driverName.text = selected.displayName;
                ApplyRarityClass(_paneDriver, selected.rarity);
                ApplyStats(_paneDriver?.Q<VisualElement>(className: "stats"), selected.stats);
                ApplySlots(_paneDriver?.Q<ScrollView>("driver-slots"), selected.gearSlots);
                UpdateActionButtons(_btnEquipDriver, _btnUnlockDriver, selected.isOwned, selected.isEquipped);
            }

            RefreshDriverCarousel();
        }

        private void RefreshRacerCarousel()
        {
            if (_root == null) return;
            int ownedCount = 0;
            int lockedCount = 0;

            foreach (VehicleEntry r in racers)
            {
                if (r.isOwned) ownedCount++;
                else lockedCount++;

                Button btn = _root.Q<Button>(r.buttonName);
                if (btn == null) continue;

                bool visible = MatchesFilter(r.isOwned, _racerOwnershipFilter);
                btn.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
                btn.EnableInClassList("car--active", r.id == _selectedRacerId);
                btn.EnableInClassList("car--locked", !r.isOwned);
                ApplyRarityClass(btn, r.rarity);
            }

            if (_racerCarouselCount != null)
                _racerCarouselCount.text = $"{ownedCount} OWNED  /  {lockedCount} LOCKED";
        }

        private void RefreshFighterCarousel()
        {
            if (_root == null) return;
            int ownedCount = 0;
            int lockedCount = 0;

            foreach (VehicleEntry f in starfighters)
            {
                if (f.isOwned) ownedCount++;
                else lockedCount++;

                Button btn = _root.Q<Button>(f.buttonName);
                if (btn == null) continue;

                bool visible = MatchesFilter(f.isOwned, _fighterOwnershipFilter);
                btn.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
                btn.EnableInClassList("car--active", f.id == _selectedFighterId);
                btn.EnableInClassList("car--locked", !f.isOwned);
                ApplyRarityClass(btn, f.rarity);
            }

            if (_fighterCarouselCount != null)
                _fighterCarouselCount.text = $"{ownedCount} OWNED  /  {lockedCount} LOCKED";
        }

        private void RefreshDriverCarousel()
        {
            if (_root == null) return;
            int ownedCount = 0;
            int lockedCount = 0;

            foreach (DriverEntry d in drivers)
            {
                if (d.isOwned) ownedCount++;
                else lockedCount++;

                Button btn = _root.Q<Button>(d.buttonName);
                if (btn == null) continue;

                bool visible = MatchesFilter(d.isOwned, _driverOwnershipFilter);
                btn.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;

                bool isSelected = d.id == _selectedDriverId;
                btn.EnableInClassList("dc-rost--on", isSelected);
                btn.EnableInClassList("dc-rost--selected", isSelected);
                btn.EnableInClassList("dc-rost--equipped", d.isEquipped);
                btn.EnableInClassList("dc-rost--locked", !d.isOwned);
                ApplyRarityClass(btn, d.rarity);
            }

            if (_driverCarouselCount != null)
                _driverCarouselCount.text = $"{ownedCount} OWNED  /  {lockedCount} LOCKED";
        }

        private static bool MatchesFilter(bool isOwned, string filter)
        {
            return filter switch
            {
                "OWNED" or "UNLOCKED" => isOwned,
                "LOCKED" => !isOwned,
                _ => true
            };
        }

        private static void ApplyRarityClass(VisualElement target, string rarity)
        {
            if (target == null) return;
            foreach (string cls in RarityClasses)
                target.RemoveFromClassList(cls);

            string normalized = (rarity ?? "COMMON").ToLowerInvariant();
            string rarityClass = $"rarity-{normalized}";
            target.AddToClassList(rarityClass);
        }

        private static void ApplyStats(VisualElement statsContainer, List<StatEntry> entries)
        {
            if (statsContainer == null || entries == null || entries.Count == 0) return;

            List<VisualElement> statRows = statsContainer.Query<VisualElement>(className: "stat").ToList();
            for (int i = 0; i < statRows.Count && i < entries.Count; i++)
            {
                VisualElement row = statRows[i];
                StatEntry entry = entries[i];

                Label labelEl = row.Q<Label>(className: "stat__label");
                Label valueEl = row.Q<Label>(className: "stat__value");
                Label deltaEl = row.Q<Label>(className: "stat__delta");
                VisualElement fillEl = row.Q<VisualElement>(className: "stat__fill");
                VisualElement deltaFillEl = row.Q<VisualElement>(className: "stat__delta-fill");

                int total = Mathf.Clamp(entry.baseValue + Mathf.Max(0, entry.deltaValue), 0, 100);
                if (labelEl != null && !string.IsNullOrEmpty(entry.label)) labelEl.text = entry.label;
                if (valueEl != null) valueEl.text = total.ToString();
                if (deltaEl != null)
                    deltaEl.text = entry.deltaValue > 0 ? $"+{entry.deltaValue}" : string.Empty;

                if (fillEl != null)
                    fillEl.style.width = Length.Percent(Mathf.Clamp(entry.baseValue, 0, 100));

                if (deltaFillEl != null)
                {
                    if (entry.deltaValue > 0)
                    {
                        deltaFillEl.style.display = DisplayStyle.Flex;
                        deltaFillEl.style.left = Length.Percent(Mathf.Clamp(entry.baseValue, 0, 100));
                        deltaFillEl.style.width = Length.Percent(Mathf.Clamp(entry.deltaValue, 0, 100 - entry.baseValue));
                    }
                    else
                    {
                        deltaFillEl.style.display = DisplayStyle.None;
                    }
                }
            }
        }

        private static void ApplySlots(ScrollView scroll, List<SlotEntry> entries)
        {
            if (scroll == null || entries == null || entries.Count == 0) return;

            foreach (SlotEntry entry in entries)
            {
                if (string.IsNullOrEmpty(entry.slotName)) continue;
                Button slotBtn = scroll.Q<Button>(entry.slotName);
                if (slotBtn == null) continue;

                Label labelEl = slotBtn.Q<Label>(className: "slot__label");
                Label valueEl = slotBtn.Q<Label>(className: "slot__value");
                VisualElement chipEl = slotBtn.Q<VisualElement>(className: "slot__chip");

                if (labelEl != null && !string.IsNullOrEmpty(entry.slotLabel)) labelEl.text = entry.slotLabel;
                if (valueEl != null && !string.IsNullOrEmpty(entry.slotValue)) valueEl.text = entry.slotValue;
                if (chipEl != null)
                {
                    chipEl.style.display = entry.showColorChip ? DisplayStyle.Flex : DisplayStyle.None;
                    if (entry.showColorChip)
                        chipEl.style.backgroundColor = entry.chipColor;
                }
            }
        }

        private static void UpdateActionButtons(Button equipBtn, Button unlockBtn, bool isOwned, bool isEquipped)
        {
            if (equipBtn != null)
            {
                equipBtn.EnableInClassList("hidden", !isOwned);
                equipBtn.EnableInClassList("is-equipped", isOwned && isEquipped);
                equipBtn.SetEnabled(isOwned && !isEquipped);

                Label lbl = equipBtn.Q<Label>(className: "btn-cta__label");
                if (lbl != null)
                    lbl.text = isEquipped ? "EQUIPPED" : "EQUIP";
                else
                    equipBtn.text = isEquipped ? "EQUIPPED" : "EQUIP";
            }

            if (unlockBtn != null)
                unlockBtn.EnableInClassList("hidden", isOwned);
        }
    }
}