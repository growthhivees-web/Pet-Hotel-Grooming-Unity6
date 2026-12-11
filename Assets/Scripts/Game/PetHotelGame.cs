using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif

namespace PetHotelGrooming
{
    /// <summary>
    /// Pet Hotel &amp; Grooming — poora playable loop.
    /// Owner apne pet ke saath reception par aata hai, check-in hota hai, pet apne room mein jata hai,
    /// khana khata hai, grooming/bath leta hai, play yard mein khelta hai, phir cash counter par checkout:
    /// owner paise deta hai, khush pet tip bhi deta hai.
    /// 8 rooms, 7 pet types, 6 staff, 9 upgrades, 10 quests, din/raat, events, offline earnings, daily bonus.
    /// Duniya, UI aur managers sab runtime par bante hain; assets PetHotel &gt; Build Full Game menu assign karta hai.
    /// Bright pastel look — koi dull brown nahi.
    /// </summary>
    public class PetHotelGame : MonoBehaviour
    {
        public static PetHotelGame I { get; private set; }

        [Header("Assigned by builder")]
        public Material baseMaterial;
        public Font headFont;
        public Font bodyFont;
        public GameObject receptionistPrefab;
        public GameObject groomerPrefab;
        public GameObject vetPrefab;
        public GameObject[] staffPrefabs;
        public GameObject[] ownerPrefabs;
        public GameObject[] petPrefabs;
        public GameObject[] treePrefabs;
        public GameObject[] carPrefabs;
        public GameObject tablePrefab;
        public GameObject tableRoundPrefab;
        public GameObject chairPrefab;
        public GameObject benchPrefab;

        [Header("Icons")]
        public Sprite coinSprite, adSprite, boostSprite, lockSprite, unlockIcon, staffIcon, upgradeIcon, tablesIcon, closeIcon, soundOnIcon, soundOffIcon, settingsIcon, giftIcon;
        public Sprite pawSprite, boneSprite, bowlSprite, heartSprite, brushSprite, ballSprite;

        [Header("Audio")]
        public AudioClip sfxCoin, sfxCoinsPile, sfxBell, sfxCashRegister, sfxClick, sfxUnlock, sfxUpgrade, sfxEvent, sfxServe, sfxThunder, sfxTruckHorn, sfxSizzle, sfxRain, sfxCrickets, sfxTraffic, musicDay, musicNight;

        // ---------------- Game data ----------------
        private class PetDef
        {
            public string name; public int room; public int price; public float care; public int prefab; public bool premium;
        }
        private static PetDef P(string name, int room, int price, float care, int prefab, bool premium = false) =>
            new PetDef { name = name, room = room, price = price, care = care, prefab = prefab, premium = premium };
        // prefab order: 0 dog, 1 cat, 2 bunny, 3 parrot, 4 panda, 5 fox, 6 penguin
        private readonly PetDef[] pets =
        {
            P("Kutta",    3,  60, 6f, 0),
            P("Billi",    2,  50, 5f, 1),
            P("Khargosh", 2,  40, 4f, 2),
            P("Tota",     2,  70, 7f, 3),
            P("Panda",    8, 200, 9f, 4, true),
            P("Lomri",    8, 150, 8f, 5, true),
            P("Penguin",  8, 180, 8f, 6, true),
        };

        private class RoomDef
        {
            public string name; public Color color; public Vector3 pos; public int cost; public bool unlocked;
            public Renderer roomRenderer; public GameObject lockSign; public GameObject landmark;
        }
        private static RoomDef Z(string name, string hex, int cost, float x, float z) =>
            new RoomDef { name = name, color = HexC(hex), cost = cost, pos = new Vector3(x, 0f, z), unlocked = cost == 0 };
        private static Color HexC(string hex) { ColorUtility.TryParseHtmlString(hex, out var c); return c; }
        private readonly RoomDef[] rooms =
        {
            Z("Reception & Lobby",  "#4DD0C4",       0, -9f,  6f),
            Z("Cat Room",           "#FF9FB2",     500, -17f, 22f),
            Z("Dog Kennel",         "#FFC98A",    2000,   9f, 24f),
            Z("Grooming Salon",     "#B388FF",    5000,  15f, 46f),
            Z("Bath & Spa",         "#AEE3FF",   12000, -17f, 40f),
            Z("Play Yard",          "#8FE388",   25000,  18f, -6f),
            Z("Vet Corner",         "#FFD93D",   60000,  18f, 16f),
            Z("Luxury Pet Suites",  "#C77DFF",  150000,  -9f, 54f),
        };
        private const int RoomCount = 8;

        // Upgrades (base cost + multiplier, max level)
        private const int UpTezKhana = 0, UpNaramBistray = 1, UpGroomingKit = 2, UpBaraPlayYard = 3, UpKhushboo = 4, UpAutoFeeder = 5, UpVetKit = 6, UpNeonPaw = 7, UpLuxuryBeds = 8;
        private readonly string[] upgradeNames = { "Tez Khana", "Naram Bistray", "Grooming Kit", "Bara Play Yard", "Khushboo", "Auto Feeder", "Vet Kit", "Neon Paw Sign", "Luxury Beds" };
        private readonly string[] upgradeHints = { "Feeding speed +10%", "Happiness +10%", "Groom speed +15%", "Play speed +15%", "Patience +20%", "Khana auto-serve", "Health +20%", "Raat ki income +15%", "Tip +25%" };
        private readonly int[] upgradeBaseCost = { 100, 250, 400, 600, 800, 2000, 3000, 5000, 8000 };
        private readonly float[] upgradeMult = { 1.15f, 1.18f, 1.17f, 1.2f, 1.18f, 1f, 1.25f, 1.3f, 1.25f };
        private readonly int[] upgradeMax = { 10, 10, 10, 10, 10, 1, 5, 5, 5 };

        // Staff (Ayesha free, shuru se hired)
        private const int StaffAyesha = 0, StaffBilal = 1, StaffSana = 2, StaffImran = 3, StaffJani = 4, StaffChotu = 5;
        private readonly string[] staffNames = { "Ayesha", "Bilal", "Sana", "Dr. Imran", "Jani", "Chotu" };
        private readonly string[] staffJobs = { "Receptionist — check-in khud karti hai", "Feeder — pets ko khana khilata hai", "Groomer — grooming 40% tez", "Vet — pets ki health + sehet", "Cleaner — bath & safai, patience +10%", "Play Attendant — play yard mein khelata hai" };
        private readonly int[] staffCost = { 0, 800, 2000, 5000, 1200, 1500 };

        // Quests (rewards Rs 100–10,000)
        private readonly string[] questNames =
        {
            "5 pets check-in karo", "\"Tez Khana\" upgrade khareedo", "Rs 1,000 kamao (total)",
            "Cat Room unlock karo", "10 pets groom karo", "Feeder (Bilal) hire karo",
            "Raat mein 5 happy checkouts", "Grooming Salon unlock karo",
            "Rs 25,000 kamao (total)", "Luxury Pet Suites unlock karo",
        };
        private readonly int[] questRewards = { 100, 150, 250, 400, 600, 800, 1000, 1500, 5000, 10000 };

        private static readonly string[] TutorialLines =
        {
            "Assalam-o-Alaikum! Ye aapka naya Pet Hotel hai. Chalo shuru karte hain!",
            "Owner apne pet ke saath aa gaya! Reception par check-in karo.",
            "Pet apne room mein ja raha hai — khana, grooming aur play ka khayal rakho!",
            "Checkout par owner paise dega. Cash counter ke paas jao, paise mil jayenge!",
            "Paise se upgrade khareedo, kaam tez hoga.",
            "Shabash! Ab Cat Room unlock karo.",
            "Raat ho gayi! Zyada pets aate hain, aur kamai 1.5x hai.",
        };

        // ---------------- Save ----------------
        [Serializable]
        private class Save
        {
            public float cash = 500f;
            public int gems = 10;
            public int[] levels = new int[9];
            public bool[] staff = { true, false, false, false, false, false };
            public bool[] unlocked = { true, false, false, false, false, false, false, false };
            public bool[] quests = new bool[10];
            public int checkedIn;
            public int groomed;
            public int happyCheckouts;
            public int nightHappy;
            public int checkouts;
            public float earnedTotal;
            public long lastTime;
            public bool soundOn = true;
            public string lastDaily = "";
            public int dailyStreak;
            public int ver = 1;
        }
        private const string SaveKey = "PHG_Game_Save_v1";
        private Save save;

        // ---------------- Runtime state ----------------
        private Transform player;
        private PlayerController playerController;
        private CameraController camController;
        private readonly Dictionary<Color, Material> matCache = new Dictionary<Color, Material>();
        private EconomyManager economy;
        private EventManager events;
        private DayNightCycle dayNight;
        private AudioSource sfxSource, musicSource, ambienceSource;
        private Light sunLight;

        private readonly Vector3 entrancePos = new Vector3(0f, 0f, -16f);
        private readonly Vector3 receptionPos = new Vector3(-9f, 0f, 2f);
        private readonly Vector3 cashCounterPos = new Vector3(-2f, 0f, -2f);
        private readonly Vector3 lobbyBenchPos = new Vector3(-13f, 0f, 2f);
        private const float MinX = -30f, MaxX = 30f, MinZ = -20f, MaxZ = 70f;
        private const string PrivacyPolicyUrl = ""; // TODO: apni hosted privacy policy ka link yahan daalo

        private enum PetState { WalkIn, CheckIn, WalkToRoom, WaitingCare, InCare, WaitingCheckout, Checkout, Leaving, LeavingUnhappy }
        private static readonly string[] StageNames = { "Khana", "Grooming", "Bath", "Play" };
        private class Pet
        {
            public GameObject go; public GameObject ownerGo; public int type; public int room; public Vector3 bedPos;
            public PetState state; public int stage; public float stageProgress, stageDuration;
            public float hunger = 80f, cleanliness = 80f, happiness = 80f;
            public float patience, patienceMax; public float checkInProgress;
            public Text bubble; public Transform patienceFill; public bool counted;
            public float walkBob;
        }
        private readonly List<Pet> activePets = new List<Pet>();
        private float spawnTimer;
        private const float SpawnBase = 6f;

        private class StaffMember
        {
            public GameObject go; public int role; public int state; // 0 idle, 1 pet ki taraf, 2 care kar raha hai
            public Pet target; public float speed = 3.5f; public GameObject prop;
        }
        private readonly List<StaffMember> staffMembers = new List<StaffMember>();

        private class Pad
        {
            public Transform root; public Transform fill; public Text label; public Func<bool> visible; public Func<int> cost;
            public Func<string> title; public Action buy; public float progress; public bool waitExit;
        }
        private readonly List<Pad> pads = new List<Pad>();

        private class BedSpot { public Vector3 pos; public int room; public Pet occupant; public GameObject root; }
        private readonly List<BedSpot> beds = new List<BedSpot>();

        private Transform pointer;
        private Transform targetMarker;
        private Transform pawSign;
        private GameObject cashPileGo;
        private float counterCoins;
        private float boostTimer;
        private int tutStep;
        private bool tutCashShown, tutRoom2Shown;
        private readonly List<GameObject> parkedCars = new List<GameObject>();
        private float hornTimer = 20f;

        // UI
        private Canvas canvas;
        private Text cashText, gemsText, incomeText, objectiveText, toastText, bannerText, boostLabel, dayNightLabel, careLabel;
        private GameObject bannerGo, shopPanel, offlinePanel;
        private readonly List<RectTransform> cards = new List<RectTransform>();
        private Text offlineText;
        private Image soundImage;
        private readonly Image[] barFill = new Image[3];
        private readonly Text[] barText = new Text[3];
        private static readonly string[] BarNames = { "Pets", "Staff", "Khushi" };
        private static readonly string[] BarColors = { "#FF9FB2", "#B388FF", "#FFD93D" };
        private GameObject settingsPanel, privacyPanel, dailyPanel, offerGo;
        private Text dailyText, offerText, adBtnLabel, soundSettingLabel;
        private float offerTimer;
        private int offerAmount, dailyAmount;
        private bool dailyPending, lastModal;
        private float toastTimer;
        private GameObject shopPageUpgrades, shopPageStaff, shopPageZones;
        private readonly List<(Text cost, Button btn, Func<bool> can, Func<string> label)> shopRows = new List<(Text, Button, Func<bool>, Func<string>)>();

        private void Awake()
        {
            I = this;
            Application.targetFrameRate = 60;
            LoadGame();
            SetupManagers();
            SetupAudio();
            BuildWorld();
            BuildUI();
            RestoreProgress();
            ApplyOfflineEarnings();
            CheckDailyBonus();
            ShowTutorial(0);
        }

        // =====================================================================
        // Setup
        // =====================================================================
        private void SetupManagers()
        {
            var managers = new GameObject("Managers");
            economy = EconomyManager.Instance != null ? EconomyManager.Instance : managers.AddComponent<EconomyManager>();
            events = managers.AddComponent<EventManager>();
            events.randomEventDelay = 75f;
            dayNight = managers.AddComponent<DayNightCycle>();
            dayNight.dayLengthSeconds = 120f;
            dayNight.timeOfDay = 0.25f; // subah se shuru
            dayNight.nightIncomeMultiplier = 1.5f;
            dayNight.OnNightChanged += OnNightChanged;
            if (AdManager.Instance == null) new GameObject("AdManager").AddComponent<AdManager>();
            economy.LoadFromSave(new SaveData { cash = save.cash, rickshaws = 1, drivers = HiredStaffCount(), routes = UnlockedRoomCount() });
            economy.OnCashChanged += OnCashChanged;
            events.OnEventStarted += OnEventStarted;
            events.OnEventEnded += OnEventEnded;
        }

        private int HiredStaffCount()
        {
            int n = 0;
            foreach (var b in save.staff) if (b) n++;
            return n;
        }

        private int UnlockedRoomCount()
        {
            int n = 0;
            foreach (var r in rooms) if (r.unlocked) n++;
            return n;
        }

        private void OnCashChanged(float _) { RefreshHud(); }

        private void OnDestroy()
        {
            if (economy != null) economy.OnCashChanged -= OnCashChanged;
            if (dayNight != null) dayNight.OnNightChanged -= OnNightChanged;
            if (I == this) I = null;
        }

        private void SetupAudio()
        {
            sfxSource = gameObject.AddComponent<AudioSource>();
            sfxSource.playOnAwake = false;
            musicSource = gameObject.AddComponent<AudioSource>();
            musicSource.loop = true;
            musicSource.volume = 0.35f;
            ambienceSource = gameObject.AddComponent<AudioSource>();
            ambienceSource.loop = true;
            ambienceSource.volume = 0.25f;
            PlayMusic(musicDay);
            PlayAmbience(sfxTraffic);
            AudioListener.volume = save.soundOn ? 1f : 0f;
        }

        private void PlayMusic(AudioClip clip)
        {
            if (clip == null || musicSource.clip == clip) return;
            musicSource.clip = clip;
            musicSource.Play();
        }

        private void PlayAmbience(AudioClip clip)
        {
            if (clip == null || ambienceSource.clip == clip) return;
            ambienceSource.clip = clip;
            ambienceSource.Play();
        }

        private void Sfx(AudioClip clip, float vol = 1f)
        {
            if (clip != null) sfxSource.PlayOneShot(clip, vol);
        }

        // =====================================================================
        // Helpers (code-built world + UI)
        // =====================================================================
        private Material Mat(Color c)
        {
            if (matCache.TryGetValue(c, out var m)) return m;
            m = baseMaterial != null ? new Material(baseMaterial) : new Material(Shader.Find("Universal Render Pipeline/Lit"));
            m.color = c;
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.35f);
            matCache[c] = m;
            return m;
        }

        private static Color Hex(string hex)
        {
            ColorUtility.TryParseHtmlString(hex, out var c);
            return c;
        }

        private GameObject Prim(PrimitiveType type, string name, Vector3 pos, Vector3 scale, Color color, Transform parent = null, bool keepCollider = false)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = Mat(color);
            if (!keepCollider) Destroy(go.GetComponent<Collider>());
            return go;
        }

        private GameObject Spawn(GameObject prefab, Vector3 pos, float height, float yRot = 0f, Transform parent = null)
        {
            if (prefab == null) return null;
            var go = Instantiate(prefab, parent);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(0f, yRot, 0f);
            foreach (var c in go.GetComponentsInChildren<Collider>()) Destroy(c);
            if (height > 0f) NormalizeHeight(go, height);
            return go;
        }

        private void RecolorAll(GameObject go, Color c)
        {
            if (go == null) return;
            foreach (var r in go.GetComponentsInChildren<Renderer>())
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++) mats[i] = Mat(c);
                r.sharedMaterials = mats;
            }
        }

        // Kenney nature FBX ke material rang URP mein ajeeb (cyan) aate hain — naam dekh kar sahi rang lagao
        private void RecolorByName(GameObject go, Color leaf)
        {
            if (go == null) return;
            foreach (var r in go.GetComponentsInChildren<Renderer>())
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    string n = mats[i] != null ? mats[i].name.ToLower() : "";
                    mats[i] = Mat(n.Contains("wood") || n.Contains("bark") || n.Contains("trunk") ? Hex("#A67C52") : leaf);
                }
                r.sharedMaterials = mats;
            }
        }

        private static void NormalizeHeight(GameObject go, float height)
        {
            var rends = go.GetComponentsInChildren<Renderer>();
            if (rends.Length == 0) return;
            Bounds b = rends[0].bounds;
            foreach (var r in rends) b.Encapsulate(r.bounds);
            if (b.size.y < 0.0001f) return;
            float s = height / b.size.y;
            go.transform.localScale *= s;
        }

        private Text WorldLabel(string text, Vector3 pos, float size, Color textColor, Color bg, Transform parent)
        {
            var go = new GameObject("Label_" + text);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            var c = go.AddComponent<Canvas>();
            c.renderMode = RenderMode.WorldSpace;
            var rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(text.Length * 34f + 60f, 90f);
            go.transform.localScale = Vector3.one * 0.012f * size;
            go.AddComponent<Billboard>();
            var bgImg = new GameObject("Bg").AddComponent<Image>();
            bgImg.transform.SetParent(go.transform, false);
            bgImg.color = bg;
            Stretch(bgImg.rectTransform);
            var t = MakeText(go.transform, text, 56, textColor, TextAnchor.MiddleCenter, headFont);
            Stretch(t.rectTransform);
            return t;
        }

        // =====================================================================
        // World — pastel pet hotel, sab kuch code-built
        // =====================================================================
        private void BuildWorld()
        {
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.78f, 0.76f, 0.72f);
            RenderSettings.fog = false;

            var world = new GameObject("World").transform;

            // Sun
            sunLight = FindAnyObjectByType<Light>();
            if (sunLight == null) { sunLight = new GameObject("Sun").AddComponent<Light>(); sunLight.type = LightType.Directional; }
            sunLight.color = new Color(1f, 0.93f, 0.8f);
            sunLight.intensity = 1.25f;
            sunLight.shadows = LightShadows.Soft;
            sunLight.transform.rotation = Quaternion.Euler(50f, -35f, 0f);
            dayNight.sun = sunLight;

            // Ground: hari ghaas + mint/cream hotel floor (bright pastel — dull brown nahi)
            // NOTE: flat layers ke beech kam se kam 0.04 ka farq — warna phone (16-bit depth) par z-fighting / flicker hota hai.
            Prim(PrimitiveType.Cube, "Grass", new Vector3(0f, -0.5f, 25f), new Vector3(130f, 1f, 110f), Hex("#8FE388"), world, true);
            Prim(PrimitiveType.Cube, "HotelFloor", new Vector3(0f, -0.06f, 25f), new Vector3(64f, 0.2f, 92f), Hex("#CFF5E5"), world);
            Prim(PrimitiveType.Cube, "CreamPath", new Vector3(0f, -0.02f, 8f), new Vector3(10f, 0.12f, 40f), Hex("#FFF6E5"), world);
            BuildBoundary(world);

            // Entrance road + parking (right side, Kenney Roads/CarKit feel — code-built road)
            BuildRoad(world);

            // Hotel building: mint walls + pink roof + paw sign (reception room ke upar)
            BuildHotelBuilding(world);

            // Rooms + unke landmarks (kennel, bath tub, grooming table, beds, bowls, play yard)
            for (int i = 0; i < rooms.Length; i++) BuildRoom(i, world);

            // Reception desk
            Prim(PrimitiveType.Cube, "ReceptionDesk", receptionPos + new Vector3(0f, 0.55f, 0f), new Vector3(4f, 1.1f, 1.2f), Hex("#4DD0C4"), world, true);
            Prim(PrimitiveType.Cube, "ReceptionTop", receptionPos + new Vector3(0f, 1.15f, 0f), new Vector3(4.4f, 0.12f, 1.6f), Hex("#FFF6E5"), world);
            Prim(PrimitiveType.Sphere, "DeskBell", receptionPos + new Vector3(1.2f, 1.3f, 0f), new Vector3(0.35f, 0.25f, 0.35f), Hex("#FFD93D"), world);
            WorldLabel("RECEPTION", receptionPos + new Vector3(0f, 2.6f, 0f), 0.9f, Color.white, Hex("#4DD0C4"), world);

            // Lobby bench (owners yahan intezar karte hain)
            if (benchPrefab != null) Spawn(benchPrefab, lobbyBenchPos, 0.9f, 90f, world);
            else Prim(PrimitiveType.Cube, "LobbyBench", lobbyBenchPos + new Vector3(0f, 0.45f, 0f), new Vector3(2.4f, 0.9f, 0.8f), Hex("#FFC98A"), world, true);

            // Cash counter (checkout yahan hota hai)
            Prim(PrimitiveType.Cube, "CashCounter", cashCounterPos + new Vector3(0f, 0.55f, 0f), new Vector3(2.6f, 1.1f, 1.2f), Hex("#B388FF"), world, true);
            Prim(PrimitiveType.Cube, "CashTop", cashCounterPos + new Vector3(0f, 1.15f, 0f), new Vector3(3f, 0.12f, 1.6f), Hex("#FFF6E5"), world);
            BuildCashRegister(cashCounterPos + new Vector3(0f, 1.1f, 0f), world);
            WorldLabel("CASH COUNTER", cashCounterPos + new Vector3(0f, 2.4f, 0f), 0.9f, Color.white, Hex("#B388FF"), world);
            cashPileGo = Prim(PrimitiveType.Cylinder, "CoinPile", cashCounterPos + new Vector3(0f, 1.35f, 0f), new Vector3(0.9f, 0.3f, 0.9f), Hex("#FFD93D"), world);
            cashPileGo.SetActive(false);

            // Neon paw sign (raat ko chamakta hai)
            pawSign = new GameObject("PawSign").transform;
            pawSign.SetParent(world, false);
            pawSign.position = rooms[0].pos + new Vector3(0f, 5.2f, -4.5f);
            Prim(PrimitiveType.Cube, "SignBoard", Vector3.zero, new Vector3(10f, 1.8f, 0.3f), Hex("#FF9FB2"), pawSign);
            BuildPawPrint(rooms[0].pos + new Vector3(-3.6f, 5.2f, -4.2f), world);
            WorldLabel("PET HOTEL & GROOMING", rooms[0].pos + new Vector3(1.2f, 5.2f, -4.2f), 1.0f, Color.white, Hex("#FF9FB2"), world);

            // Beds: har room mein 3 bed spots (room 1 reception mein 0 — lobby bench hi kaafi hai)
            for (int i = 1; i < rooms.Length; i++) BuildBeds(i, world);

            // Room unlock pads (room 1 free hai)
            for (int i = 1; i < rooms.Length; i++)
            {
                int z = i;
                Vector3 p = rooms[z].pos + new Vector3(4.5f, 0f, -4.5f);
                AddPad(p, rooms[z].color, () => "Unlock " + rooms[z].name, () => rooms[z].cost, () => UnlockRoom(z),
                    () => !rooms[z].unlocked && rooms[z - 1].unlocked, world);
            }

            // Decoration: trees + parked cars
            var rng = new System.Random(11);
            for (int i = 0; i < 60; i++)
            {
                if (treePrefabs == null || treePrefabs.Length == 0) break;
                float x = (float)(rng.NextDouble() * 2 - 1);
                float z = (float)rng.NextDouble();
                Vector3 p = i % 2 == 0
                    ? new Vector3(Mathf.Sign(x) * (34f + (float)rng.NextDouble() * 12f), 0f, -18f + z * 88f)
                    : new Vector3(x * 40f, 0f, z < 0.5f ? -24f - (float)rng.NextDouble() * 8f : 72f + (float)rng.NextDouble() * 8f);
                var tree = Spawn(treePrefabs[rng.Next(treePrefabs.Length)], p, 3.5f + (float)rng.NextDouble() * 2.5f, rng.Next(360), world);
                RecolorByName(tree, Hex("#4CAF50"));
            }
            if (carPrefabs != null && carPrefabs.Length > 0)
            {
                var c1 = Spawn(carPrefabs[0], new Vector3(20f, 0f, 30f), 1.4f, 90f, world);
                if (c1 != null) { RecolorAll(c1, Hex("#FFD93D")); parkedCars.Add(c1); }
                var c2 = Spawn(carPrefabs[Mathf.Min(1, carPrefabs.Length - 1)], new Vector3(20f, 0f, 38f), 1.4f, 90f, world);
                if (c2 != null) { RecolorAll(c2, Hex("#FF9FB2")); parkedCars.Add(c2); }
            }

            BuildPlayer();

            // Pointer arrow + target marker
            pointer = new GameObject("Pointer").transform;
            Prim(PrimitiveType.Cube, "Shaft", new Vector3(0f, 0f, 0.4f), new Vector3(0.18f, 0.08f, 0.9f), Hex("#FFD93D"), pointer);
            var head = Prim(PrimitiveType.Cube, "Head", new Vector3(0f, 0f, 1.0f), new Vector3(0.6f, 0.08f, 0.6f), Hex("#FFD93D"), pointer);
            head.transform.localRotation = Quaternion.Euler(0f, 45f, 0f);

            targetMarker = new GameObject("TargetMarker").transform;
            Prim(PrimitiveType.Sphere, "Ball", new Vector3(0f, 0f, 0f), Vector3.one * 0.9f, Hex("#FFD93D"), targetMarker);
            Prim(PrimitiveType.Cylinder, "Beam", new Vector3(0f, -2f, 0f), new Vector3(0.12f, 2f, 0.12f), Hex("#FFE27A"), targetMarker);
        }

        private void BuildRoad(Transform world)
        {
            // Road x=24 par, z -20 se 70 tak + parking bays
            Prim(PrimitiveType.Cube, "Road", new Vector3(24f, 0.08f, 25f), new Vector3(6f, 0.08f, 92f), Hex("#5B6B8C"), world);
            for (int d = 0; d < 34; d++)
            {
                float z = -18f + d * 2.6f;
                Prim(PrimitiveType.Cube, "Dash", new Vector3(24f, 0.14f, z), new Vector3(0.18f, 0.04f, 1.1f), Color.white, world);
            }
            Prim(PrimitiveType.Cube, "EdgeL", new Vector3(20.8f, 0.14f, 25f), new Vector3(0.25f, 0.04f, 92f), Hex("#FFD93D"), world);
            Prim(PrimitiveType.Cube, "EdgeR", new Vector3(27.2f, 0.14f, 25f), new Vector3(0.25f, 0.04f, 92f), Hex("#FFD93D"), world);
            for (int k = 0; k < 3; k++)
                Prim(PrimitiveType.Cube, "ParkBay", new Vector3(20f, 0.16f, 28f + k * 8f), new Vector3(3.5f, 0.04f, 0.25f), Color.white, world);
            WorldLabel("PARKING", new Vector3(24f, 0.3f, -14f), 1.0f, Color.white, Hex("#5B6B8C"), world);
        }

        private void BuildHotelBuilding(Transform world)
        {
            Vector3 c = rooms[0].pos;
            // Mint walls + pink roof — hotel ki pehchan
            Prim(PrimitiveType.Cube, "HotelWalls", c + new Vector3(0f, 2f, -6f), new Vector3(12f, 4f, 3f), Hex("#CFF5E5"), world, true);
            Prim(PrimitiveType.Cube, "HotelRoof", c + new Vector3(0f, 4.2f, -6f), new Vector3(13f, 0.5f, 4f), Hex("#FF9FB2"), world);
            Prim(PrimitiveType.Cube, "HotelDoor", c + new Vector3(0f, 1.2f, -4.45f), new Vector3(2.4f, 2.4f, 0.1f), Hex("#4DD0C4"), world);
            for (int k = -1; k <= 1; k += 2)
            {
                Prim(PrimitiveType.Cube, "HotelWindow", c + new Vector3(k * 4f, 2.4f, -4.45f), new Vector3(1.8f, 1.4f, 0.1f), Hex("#AEE3FF"), world);
                Prim(PrimitiveType.Cube, "WindowFrame", c + new Vector3(k * 4f, 2.4f, -4.5f), new Vector3(2f, 1.6f, 0.04f), Color.white, world);
            }
            // Gulabi awning (chhatri) reception ke upar
            Prim(PrimitiveType.Cube, "Awning", c + new Vector3(0f, 3.1f, -3.2f), new Vector3(8f, 0.15f, 2.5f), Hex("#FF9FB2"), world);
        }

        /// <summary>Paw print — code-built: 1 bada pad + 4 chhote toes (gulabi/gold).</summary>
        private void BuildPawPrint(Vector3 pos, Transform parent)
        {
            var paw = new GameObject("PawPrint");
            paw.transform.SetParent(parent, false);
            paw.transform.position = pos;
            Prim(PrimitiveType.Sphere, "Pad", Vector3.zero, new Vector3(0.9f, 0.5f, 0.7f), Hex("#FFD93D"), paw.transform);
            foreach (var o in new[] { new Vector3(-0.45f, 0.35f, 0f), new Vector3(-0.15f, 0.5f, 0f), new Vector3(0.15f, 0.5f, 0f), new Vector3(0.45f, 0.35f, 0f) })
                Prim(PrimitiveType.Sphere, "Toe", o, new Vector3(0.28f, 0.28f, 0.2f), Hex("#FFD93D"), paw.transform);
        }

        private void BuildBoundary(Transform world)
        {
            float cx = (MinX + MaxX) * 0.5f, cz = (MinZ + MaxZ) * 0.5f, w = MaxX - MinX, l = MaxZ - MinZ;
            void Wall(Vector3 c, Vector3 size)
            {
                var g = new GameObject("BoundaryWall");
                g.transform.SetParent(world, false);
                g.transform.position = c;
                g.AddComponent<BoxCollider>().size = size;
            }
            Wall(new Vector3(MinX - 1f, 3f, cz), new Vector3(2f, 6f, l + 4f));
            Wall(new Vector3(MaxX + 1f, 3f, cz), new Vector3(2f, 6f, l + 4f));
            Wall(new Vector3(cx, 3f, MinZ - 1f), new Vector3(w + 4f, 6f, 2f));
            Wall(new Vector3(cx, 3f, MaxZ + 1f), new Vector3(w + 4f, 6f, 2f));
            // Pastel fences (Kenney Suburban fence style — code-built, mint/teal)
            Color fence = Hex("#4DD0C4");
            Prim(PrimitiveType.Cube, "Fence", new Vector3(MinX - 0.3f, 0.5f, cz), new Vector3(0.3f, 1f, l), fence, world);
            Prim(PrimitiveType.Cube, "Fence", new Vector3(MaxX + 0.3f, 0.5f, cz), new Vector3(0.3f, 1f, l), fence, world);
            Prim(PrimitiveType.Cube, "Fence", new Vector3(cx, 0.5f, MinZ - 0.3f), new Vector3(w, 1f, 0.3f), fence, world);
            Prim(PrimitiveType.Cube, "Fence", new Vector3(cx, 0.5f, MaxZ + 0.3f), new Vector3(w, 1f, 0.3f), fence, world);
        }

        private void KeepPlayerInWorld()
        {
            Vector3 p = player.position;
            bool outside = p.y < -2f || p.x < MinX - 3f || p.x > MaxX + 3f || p.z < MinZ - 3f || p.z > MaxZ + 3f;
            if (!outside) return;
            var cc = player.GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;
            player.position = new Vector3(0f, 0.05f, 0f);
            if (cc != null) cc.enabled = true;
            Toast("Manager wapas hotel par aa gaya!", 2f);
        }

        private void BuildRoom(int i, Transform world)
        {
            var z = rooms[i];
            var room = Prim(PrimitiveType.Cylinder, "Room_" + i, z.pos + Vector3.up * 0.12f, new Vector3(8f, 0.08f, 8f), z.color, world);
            z.roomRenderer = room.GetComponent<Renderer>();
            Prim(PrimitiveType.Cylinder, "RoomInner", z.pos + Vector3.up * 0.14f, new Vector3(6.6f, 0.1f, 6.6f), Color.Lerp(z.color, Color.white, 0.55f), world);
            WorldLabel(z.name.ToUpper(), z.pos + new Vector3(0f, 5.4f, 3.5f), 1.0f, Color.white, z.color, world);

            BuildRoomLandmark(i, z.pos, world);

            z.lockSign = new GameObject("Lock_" + i);
            z.lockSign.transform.SetParent(world, false);
            z.lockSign.transform.position = z.pos + Vector3.up * 2.2f;
            Prim(PrimitiveType.Cube, "LockBody", Vector3.zero, new Vector3(1.6f, 1.3f, 0.5f), Hex("#FFD93D"), z.lockSign.transform);
            var shackle = Prim(PrimitiveType.Cylinder, "Shackle", new Vector3(0f, 0.95f, 0f), new Vector3(1.0f, 0.12f, 1.0f), Hex("#95A5A6"), z.lockSign.transform);
            shackle.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            ApplyRoomVisual(i);
        }

        private void ApplyRoomVisual(int i)
        {
            var z = rooms[i];
            z.lockSign.SetActive(!z.unlocked);
            Color c = z.unlocked ? z.color : new Color(0.62f, 0.62f, 0.66f);
            z.roomRenderer.sharedMaterial = Mat(c);
            if (z.landmark != null) z.landmark.SetActive(z.unlocked);
            foreach (var b in beds)
                if (b.room == i + 1 && b.root != null) b.root.SetActive(z.unlocked);
        }

        private void BuildRoomLandmark(int i, Vector3 pos, Transform world)
        {
            var lm = new GameObject("Landmark_" + i);
            lm.transform.SetParent(world, false);
            rooms[i].landmark = lm;
            Vector3 c = pos + new Vector3(0f, 0f, 6f);
            switch (i)
            {
                case 0: // Reception: desk props + plant + rug
                    Prim(PrimitiveType.Cube, "Rug", pos + new Vector3(0f, 0.1f, 2f), new Vector3(5f, 0.04f, 3f), Hex("#FFD9C0"), lm.transform);
                    Prim(PrimitiveType.Cylinder, "PlantPot", pos + new Vector3(4f, 0.4f, -3f), new Vector3(0.7f, 0.8f, 0.7f), Hex("#FF9FB2"), lm.transform);
                    Prim(PrimitiveType.Sphere, "Plant", pos + new Vector3(4f, 1.1f, -3f), new Vector3(0.9f, 0.9f, 0.9f), Hex("#4CAF50"), lm.transform);
                    break;
                case 1: // Cat Room: scratching post + pink beds + toy mouse
                    for (int k = 0; k < 2; k++)
                    {
                        Vector3 sp = pos + new Vector3(-2.5f + k * 5f, 0f, 5f);
                        Prim(PrimitiveType.Cylinder, "ScratchPost", sp + Vector3.up * 0.7f, new Vector3(0.4f, 1.4f, 0.4f), Hex("#FFC98A"), lm.transform, true);
                        Prim(PrimitiveType.Cube, "PostTop", sp + Vector3.up * 1.5f, new Vector3(0.9f, 0.15f, 0.9f), Hex("#FF9FB2"), lm.transform);
                    }
                    Prim(PrimitiveType.Sphere, "ToyMouse", pos + new Vector3(0f, 0.25f, 1f), new Vector3(0.5f, 0.3f, 0.7f), Hex("#B388FF"), lm.transform);
                    break;
                case 2: // Dog Kennel: kennel box + arch + bone
                    Prim(PrimitiveType.Cube, "Kennel", c + new Vector3(0f, 1f, 0f), new Vector3(3f, 2f, 2.5f), Hex("#FFC98A"), lm.transform, true);
                    Prim(PrimitiveType.Cube, "KennelRoof", c + new Vector3(0f, 2.2f, 0f), new Vector3(3.6f, 0.3f, 3f), Hex("#FF9FB2"), lm.transform);
                    Prim(PrimitiveType.Cube, "KennelDoor", c + new Vector3(0f, 0.7f, -1.3f), new Vector3(1.2f, 1.4f, 0.1f), Hex("#4DD0C4"), lm.transform);
                    BuildBone(c + new Vector3(2.5f, 0.2f, -1f), lm.transform);
                    break;
                case 3: // Grooming Salon: grooming table + mirror + brush stand
                    Prim(PrimitiveType.Cube, "GroomTable", pos + new Vector3(0f, 0.8f, 5f), new Vector3(2.6f, 0.25f, 1.4f), Hex("#B388FF"), lm.transform, true);
                    foreach (var o in new[] { new Vector3(-1.1f, 0f, 4.5f), new Vector3(1.1f, 0f, 4.5f), new Vector3(-1.1f, 0f, 5.5f), new Vector3(1.1f, 0f, 5.5f) })
                        Prim(PrimitiveType.Cube, "TableLeg", pos + o + Vector3.up * 0.4f, new Vector3(0.15f, 0.8f, 0.15f), Hex("#8E6B3A"), lm.transform);
                    Prim(PrimitiveType.Cube, "Mirror", pos + new Vector3(0f, 2f, 6.4f), new Vector3(2f, 1.6f, 0.1f), Hex("#AEE3FF"), lm.transform);
                    Prim(PrimitiveType.Sphere, "BrushBall", pos + new Vector3(1.6f, 1.1f, 5f), new Vector3(0.4f, 0.4f, 0.4f), Hex("#FFD93D"), lm.transform);
                    break;
                case 4: // Bath & Spa: rounded tub + bubbles + towel
                    Prim(PrimitiveType.Cube, "BathTub", pos + new Vector3(0f, 0.5f, 5f), new Vector3(3f, 1f, 1.8f), Hex("#AEE3FF"), lm.transform, true);
                    Prim(PrimitiveType.Cube, "TubWater", pos + new Vector3(0f, 0.95f, 5f), new Vector3(2.6f, 0.12f, 1.4f), Hex("#4DD0C4"), lm.transform);
                    for (int k = 0; k < 5; k++)
                        Prim(PrimitiveType.Sphere, "Bubble", pos + new Vector3(-1f + k * 0.5f, 1.15f, 5f + (k % 2) * 0.3f), new Vector3(0.25f, 0.25f, 0.25f), Color.white, lm.transform);
                    Prim(PrimitiveType.Cube, "Towel", pos + new Vector3(2.2f, 0.15f, 5f), new Vector3(0.9f, 0.25f, 0.6f), Hex("#FF9FB2"), lm.transform);
                    break;
                case 5: // Play Yard: ball + toys + tunnel
                    Prim(PrimitiveType.Sphere, "BigBall", pos + new Vector3(-2f, 0.6f, 3f), new Vector3(1.2f, 1.2f, 1.2f), Hex("#FFD93D"), lm.transform);
                    Prim(PrimitiveType.Sphere, "Ball2", pos + new Vector3(2f, 0.45f, 4f), new Vector3(0.9f, 0.9f, 0.9f), Hex("#FF9FB2"), lm.transform);
                    Prim(PrimitiveType.Cylinder, "Tunnel", pos + new Vector3(0f, 0.6f, 6f), new Vector3(1.2f, 1.2f, 2.5f), Hex("#4DD0C4"), lm.transform);
                    Prim(PrimitiveType.Cube, "ToyBone", pos + new Vector3(1f, 0.2f, 1f), new Vector3(0.8f, 0.2f, 0.3f), Color.white, lm.transform);
                    break;
                case 6: // Vet Corner: white desk + cross sign + first-aid box
                    Prim(PrimitiveType.Cube, "VetDesk", pos + new Vector3(0f, 0.55f, 5f), new Vector3(3f, 1.1f, 1.2f), Color.white, lm.transform, true);
                    Prim(PrimitiveType.Cube, "CrossV", pos + new Vector3(0f, 2.6f, 5f), new Vector3(0.4f, 1.2f, 0.1f), Hex("#E74C3C"), lm.transform);
                    Prim(PrimitiveType.Cube, "CrossH", pos + new Vector3(0f, 2.6f, 5f), new Vector3(1.2f, 0.4f, 0.1f), Hex("#E74C3C"), lm.transform);
                    Prim(PrimitiveType.Cube, "FirstAid", pos + new Vector3(1.8f, 1.3f, 5f), new Vector3(0.7f, 0.5f, 0.5f), Hex("#E74C3C"), lm.transform);
                    break;
                default: // Luxury Pet Suites: fancy beds + chandelier + gold trim
                    Prim(PrimitiveType.Cube, "SuiteHouse", c + new Vector3(0f, 2f, 0f), new Vector3(10f, 4f, 4f), Hex("#FFF6E5"), lm.transform, true);
                    Prim(PrimitiveType.Cube, "SuiteRoof", c + new Vector3(0f, 4.2f, 0f), new Vector3(11f, 0.5f, 5f), Hex("#C77DFF"), lm.transform);
                    Prim(PrimitiveType.Cube, "SuiteDoor", c + new Vector3(0f, 1.2f, -2.05f), new Vector3(2.4f, 2.4f, 0.1f), Hex("#FFD93D"), lm.transform);
                    Prim(PrimitiveType.Sphere, "Chandelier", c + new Vector3(0f, 3.4f, -1f), new Vector3(0.5f, 0.5f, 0.5f), Hex("#FFD93D"), lm.transform);
                    break;
            }
        }

        /// <summary>Bone — code-built: 2 knobs + shaft (white).</summary>
        private void BuildBone(Vector3 pos, Transform parent)
        {
            Prim(PrimitiveType.Cube, "BoneShaft", pos, new Vector3(0.9f, 0.25f, 0.25f), Color.white, parent);
            foreach (var o in new[] { new Vector3(-0.45f, 0.15f, 0f), new Vector3(-0.45f, -0.15f, 0f), new Vector3(0.45f, 0.15f, 0f), new Vector3(0.45f, -0.15f, 0f) })
                Prim(PrimitiveType.Sphere, "BoneKnob", pos + o, new Vector3(0.3f, 0.3f, 0.3f), Color.white, parent);
        }

        /// <summary>Cash register — code-built: body + drawer + buttons.</summary>
        private void BuildCashRegister(Vector3 pos, Transform parent)
        {
            Prim(PrimitiveType.Cube, "RegisterBody", pos + Vector3.up * 0.25f, new Vector3(0.6f, 0.5f, 0.5f), Hex("#BDC3C7"), parent);
            Prim(PrimitiveType.Cube, "RegisterTop", pos + new Vector3(0f, 0.55f, -0.1f), new Vector3(0.5f, 0.25f, 0.1f), Hex("#2C3E50"), parent);
            Prim(PrimitiveType.Cube, "RegisterDrawer", pos + new Vector3(0f, 0.12f, 0.3f), new Vector3(0.5f, 0.15f, 0.15f), Hex("#27AE60"), parent);
            for (int k = 0; k < 3; k++)
                Prim(PrimitiveType.Cube, "RegisterBtn", pos + new Vector3(-0.15f + k * 0.15f, 0.52f, 0.1f), new Vector3(0.1f, 0.05f, 0.1f), k == 1 ? Hex("#E74C3C") : Hex("#FFD93D"), parent);
        }

        private void BuildBeds(int roomIdx, Transform world)
        {
            var z = rooms[roomIdx];
            Vector3[] offs = { new Vector3(-2.5f, 0f, 0f), new Vector3(0f, 0f, 1.5f), new Vector3(2.5f, 0f, 0f) };
            Color bedColor = roomIdx == 7 ? Hex("#FFD93D") : Hex("#FF9FB2");
            for (int k = 0; k < 3; k++)
            {
                Vector3 p = z.pos + offs[k];
                var root = new GameObject("Bed_" + roomIdx + "_" + k);
                root.transform.SetParent(world, false);
                root.transform.position = p;
                // Naram bistar: round bed + pillow + food bowl
                Prim(PrimitiveType.Cylinder, "Bed", new Vector3(0f, 0.15f, 0f), new Vector3(1.6f, 0.3f, 1.6f), bedColor, root.transform);
                Prim(PrimitiveType.Cube, "Pillow", new Vector3(0f, 0.35f, -0.5f), new Vector3(0.9f, 0.18f, 0.4f), Color.white, root.transform);
                Prim(PrimitiveType.Cylinder, "Bowl", new Vector3(1.2f, 0.2f, 0.8f), new Vector3(0.5f, 0.25f, 0.5f), Hex("#4DD0C4"), root.transform);
                Prim(PrimitiveType.Cylinder, "Food", new Vector3(1.2f, 0.3f, 0.8f), new Vector3(0.35f, 0.1f, 0.35f), Hex("#FFC98A"), root.transform);
                beds.Add(new BedSpot { pos = p, room = roomIdx + 1, root = root });
            }
        }

        private void AddPad(Vector3 pos, Color color, Func<string> title, Func<int> cost, Action buy, Func<bool> visible, Transform world)
        {
            var root = new GameObject("Pad").transform;
            root.SetParent(world, false);
            root.position = pos;
            Prim(PrimitiveType.Cube, "Border", new Vector3(0f, 0.12f, 0f), new Vector3(3.6f, 0.16f, 3.6f), color, root);
            Prim(PrimitiveType.Cube, "Inner", new Vector3(0f, 0.16f, 0f), new Vector3(3.0f, 0.16f, 3.0f), Color.Lerp(color, Color.white, 0.75f), root);
            var fill = Prim(PrimitiveType.Cube, "Fill", new Vector3(0f, 0.26f, 0f), new Vector3(3.0f, 0.04f, 0.01f), color, root).transform;

            var labelGo = new GameObject("PadLabel");
            labelGo.transform.SetParent(root, false);
            labelGo.transform.localPosition = new Vector3(0f, 2.3f, 0f);
            var c = labelGo.AddComponent<Canvas>();
            c.renderMode = RenderMode.WorldSpace;
            labelGo.GetComponent<RectTransform>().sizeDelta = new Vector2(420f, 170f);
            labelGo.transform.localScale = Vector3.one * 0.011f;
            labelGo.AddComponent<Billboard>();
            var bg = new GameObject("Bg").AddComponent<Image>();
            bg.transform.SetParent(labelGo.transform, false);
            bg.color = new Color(1f, 1f, 1f, 0.92f);
            Stretch(bg.rectTransform);
            var label = MakeText(labelGo.transform, "", 40, Hex("#2C2C54"), TextAnchor.MiddleCenter, headFont);
            Stretch(label.rectTransform);

            pads.Add(new Pad { root = root, fill = fill, label = label, title = title, cost = cost, buy = buy, visible = visible });
        }

        private void UpdatePads()
        {
            foreach (var p in pads)
            {
                bool vis = p.visible();
                if (p.root.gameObject.activeSelf != vis) p.root.gameObject.SetActive(vis);
                if (!vis) continue;
                int cost = p.cost();
                p.label.text = p.title() + "\n<color=#27AE60>Rs " + cost.ToString("N0") + "</color>";
                Vector3 d = player.position - p.root.position; d.y = 0f;
                bool on = Mathf.Abs(d.x) < 1.9f && Mathf.Abs(d.z) < 1.9f;
                if (!on) { p.waitExit = false; p.progress = Mathf.MoveTowards(p.progress, 0f, Time.deltaTime * 2f); }
                else if (!p.waitExit)
                {
                    p.progress += Time.deltaTime / 1.0f;
                    if (p.progress >= 1f)
                    {
                        p.progress = 0f;
                        p.waitExit = true;
                        if (economy.Cash >= cost) p.buy();
                        else { Toast("Paisa kam hai! Rs " + (cost - Mathf.FloorToInt(economy.Cash)).ToString("N0") + " aur chahiye."); Sfx(sfxClick); }
                    }
                }
                float f = Mathf.Clamp01(p.progress);
                p.fill.localScale = new Vector3(3.0f, 0.04f, Mathf.Max(0.01f, 3.0f * f));
                p.fill.localPosition = new Vector3(0f, 0.26f, -1.5f + 1.5f * f);
            }
        }

        private void BuildPlayer()
        {
            var go = new GameObject("Player_Manager");
            go.transform.position = new Vector3(0f, 0.05f, 0f);
            // Manager: Quaternius Casual_Male + teal apron
            GameObject model = null;
            GameObject managerPrefab = staffPrefabs != null && staffPrefabs.Length > 3 ? staffPrefabs[3] : vetPrefab;
            if (managerPrefab != null)
            {
                model = Spawn(managerPrefab, Vector3.zero, 1.7f, 0f, go.transform);
                model.name = "Model";
            }
            else
            {
                model = new GameObject("Model");
                model.transform.SetParent(go.transform, false);
                Prim(PrimitiveType.Capsule, "Body", new Vector3(0f, 1f, 0f), new Vector3(0.7f, 1f, 0.7f), Hex("#4DD0C4"), model.transform);
            }
            Prim(PrimitiveType.Cube, "Apron", new Vector3(0f, 1.0f, 0.28f), new Vector3(0.55f, 0.7f, 0.08f), Hex("#FFF6E5"), model.transform);
            WorldLabel("MANAGER", go.transform.position + new Vector3(0f, 2.3f, 0f), 0.7f, Color.white, Hex("#4DD0C4"), go.transform);
            var cc = go.AddComponent<CharacterController>();
            cc.center = new Vector3(0f, 0.9f, 0f);
            cc.height = 1.8f;
            cc.radius = 0.6f;
            playerController = go.AddComponent<PlayerController>();
            playerController.moveSpeed = 6f;
            playerController.rotationSpeed = 12f;
            player = go.transform;

            var cam = Camera.main;
            if (cam == null) { cam = new GameObject("Main Camera").AddComponent<Camera>(); cam.tag = "MainCamera"; cam.gameObject.AddComponent<AudioListener>(); }
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Hex("#AEE3FF");
            cam.fieldOfView = 45f;
            // Near clip 1 (0.3 nahi) — depth precision behtar, flicker khatam
            cam.nearClipPlane = 1f;
            cam.farClipPlane = 260f;
            camController = cam.GetComponent<CameraController>();
            if (camController == null) camController = cam.gameObject.AddComponent<CameraController>();
            camController.target = player;
            camController.tiltAngle = 50f;
            camController.followDistance = Screen.height > Screen.width ? 30f : 22f; // portrait mein zyada hotel dikhe
            camController.minDistance = 14f;
            camController.maxDistance = 44f;
            camController.lookAtOffset = new Vector3(0f, 0f, 2f);
            camController.SnapToTarget();
        }

        // =====================================================================
        // Update loop
        // =====================================================================
        private void Update()
        {
            if (player == null) return;
            playerController.moveSpeed = 6f;
            if (boostTimer > 0f) boostTimer -= Time.deltaTime;

            hornTimer -= Time.deltaTime;
            if (hornTimer <= 0f) { hornTimer = UnityEngine.Random.Range(15f, 30f); Sfx(sfxTruckHorn, 0.25f); }

            KeepPlayerInWorld();
            HandlePetTap();
            UpdatePets();
            UpdateStaff();
            UpdatePads();
            UpdateCashPile();
            UpdatePointer();
            UpdateHudTick();
        }

        private bool IsNight => dayNight != null && dayNight.IsNight;
        private float BoostMult => boostTimer > 0f ? 2f : 1f;
        private float PetMelaMult => events != null && events.CurrentEvent == EventManager.GameEvent.PetMela ? events.petMelaMultiplier : 1f;
        private float NightPriceMult => IsNight ? 1.5f * (1f + save.levels[UpNeonPaw] * 0.15f) : 1f;
        private int AdCashReward => Mathf.Max(500, Mathf.RoundToInt(IdleIncomePerSecond() * 120f / 50f) * 50);

        private float PetPrice(int petType)
        {
            float p = pets[petType].price;
            return p * NightPriceMult * BoostMult * PetMelaMult;
        }

        private float IdleIncomePerSecond()
        {
            // Offline earnings + ad reward ka estimate: staff + rooms base
            float ips = (1f + staffMembers.Count) * 2f + UnlockedRoomCount() * 1f;
            return ips;
        }

        private bool IsHappy(Pet p) => p.hunger >= 70f && p.cleanliness >= 70f && p.happiness >= 70f;

        private float StageDuration(Pet p)
        {
            float d = pets[p.type].care * 0.6f;
            switch (p.stage)
            {
                case 0: d /= 1f + save.levels[UpTezKhana] * 0.1f; break;
                case 1: d /= 1f + save.levels[UpGroomingKit] * 0.15f; break;
                case 2: d /= 1f + save.levels[UpGroomingKit] * 0.15f; break;
                case 3: d /= 1f + save.levels[UpBaraPlayYard] * 0.15f; break;
            }
            return Mathf.Max(1.5f, d);
        }

        private void MoveCharacter(GameObject go, Vector3 target, float speed)
        {
            Vector3 p = go.transform.position; p.y = 0f;
            Vector3 t = target; t.y = 0f;
            Vector3 d = t - p;
            if (d.sqrMagnitude > 0.01f)
                go.transform.rotation = Quaternion.Slerp(go.transform.rotation, Quaternion.LookRotation(d.normalized), 8f * Time.deltaTime);
            go.transform.position = Vector3.MoveTowards(go.transform.position, new Vector3(t.x, go.transform.position.y, t.z), speed * Time.deltaTime);
        }

        private void BobWalk(GameObject go, ref float bobPhase, float speed)
        {
            bobPhase += Time.deltaTime * speed * 2f;
            float bob = Mathf.Abs(Mathf.Sin(bobPhase)) * 0.08f;
            go.transform.position = new Vector3(go.transform.position.x, bob, go.transform.position.z);
        }

        // ---------------- Pets ----------------
        private BedSpot FreeBed(int roomNo)
        {
            foreach (var b in beds)
                if (b.room == roomNo && b.occupant == null && rooms[roomNo - 1].unlocked) return b;
            return null;
        }

        private void UpdatePets()
        {
            // Spawn: raat ko zyada pets, Weekend Rush / Pet Mela mein demand 2x
            float interval = SpawnBase;
            if (events != null && events.CurrentEvent == EventManager.GameEvent.WeekendRush) interval *= 0.5f;
            if (events != null && events.CurrentEvent == EventManager.GameEvent.PetMela) interval *= 0.5f;
            if (IsNight) interval *= 0.7f;
            spawnTimer += Time.deltaTime;
            if (spawnTimer >= interval)
            {
                spawnTimer = 0f;
                if (activePets.Count < 12) SpawnPet();
            }

            Vector3 pp = player.position; pp.y = 0f;
            for (int i = activePets.Count - 1; i >= 0; i--)
            {
                var p = activePets[i];
                if (p.go == null) { activePets.RemoveAt(i); continue; }
                Vector3 pos = p.go.transform.position;
                // Meters hamesha slowly ghatte hain (khana / safai / khushi)
                if (p.state != PetState.Leaving && p.state != PetState.LeavingUnhappy && p.state != PetState.Checkout)
                {
                    float happyBonus = 1f - save.levels[UpNaramBistray] * 0.05f;
                    p.hunger = Mathf.Max(0f, p.hunger - 1.2f * Time.deltaTime);
                    p.cleanliness = Mathf.Max(0f, p.cleanliness - 0.8f * Time.deltaTime);
                    p.happiness = Mathf.Max(0f, p.happiness - 0.6f * happyBonus * Time.deltaTime);
                }

                switch (p.state)
                {
                    case PetState.WalkIn:
                    {
                        Vector3 dest = receptionPos + new Vector3(0f, 0f, 2f);
                        MoveCharacter(p.go, dest, 3.2f);
                        if (p.ownerGo != null) MoveCharacter(p.ownerGo, dest + new Vector3(1.2f, 0f, 0.5f), 3.2f);
                        BobWalk(p.go, ref p.walkBob, 3.2f);
                        if (Vector3.Distance(new Vector3(pos.x, 0f, pos.z), dest) < 0.4f)
                        {
                            p.state = PetState.CheckIn;
                            p.patienceMax = 30f * (1f + save.levels[UpKhushboo] * 0.2f);
                            p.patience = p.patienceMax;
                            p.bubble.text = pets[p.type].name + "\n<size=32>Check-in...</size>";
                            ShowTutorial(1);
                        }
                        break;
                    }
                    case PetState.CheckIn:
                    {
                        // Manager paas aaye to check-in (0.8 sec); Ayesha hired ho to khud karti hai (2 sec)
                        if (Vector3.Distance(pp, pos) < 2.2f)
                        {
                            p.checkInProgress += Time.deltaTime / 0.8f;
                            p.bubble.text = pets[p.type].name + "\n<size=32>Check-in " + Mathf.FloorToInt(p.checkInProgress * 100f) + "%</size>";
                        }
                        else if (save.staff[StaffAyesha])
                        {
                            p.checkInProgress += Time.deltaTime / 2f;
                            p.bubble.text = pets[p.type].name + "\n<size=32>Ayesha check-in kar rahi hai...</size>";
                        }
                        else
                        {
                            p.checkInProgress = Mathf.Max(0f, p.checkInProgress - Time.deltaTime);
                            p.bubble.text = pets[p.type].name + "\n<size=32>Reception par aao!</size>";
                        }
                        if (p.checkInProgress >= 1f) CompleteCheckIn(p);
                        else DrainPatience(p, i);
                        break;
                    }
                    case PetState.WalkToRoom:
                    {
                        MoveCharacter(p.go, p.bedPos, 3.2f);
                        BobWalk(p.go, ref p.walkBob, 3.2f);
                        if (Vector3.Distance(new Vector3(pos.x, 0f, pos.z), p.bedPos) < 0.4f)
                        {
                            p.state = PetState.WaitingCare;
                            p.stage = 0;
                            p.stageProgress = 0f;
                            p.stageDuration = StageDuration(p);
                            p.bubble.text = pets[p.type].name + "\n<size=32>Bhooka hai — khana chahiye!</size>";
                        }
                        break;
                    }
                    case PetState.WaitingCare:
                    {
                        // Manager paas ho to khud care karo (tez); warna staff ka intezar
                        if (Vector3.Distance(pp, pos) < 2.2f)
                        {
                            p.state = PetState.InCare;
                            p.bubble.text = pets[p.type].name + "\n<size=32>" + StageNames[p.stage] + " ho raha hai...</size>";
                        }
                        else
                        {
                            p.bubble.text = pets[p.type].name + "\n<size=32>" + StageNames[p.stage] + " chahiye — paas jao!</size>";
                            DrainPatience(p, i);
                        }
                        break;
                    }
                    case PetState.InCare:
                    {
                        bool playerNear = Vector3.Distance(pp, pos) < 2.4f;
                        bool staffHere = false;
                        foreach (var s in staffMembers)
                            if (s.target == p && s.state == 2) staffHere = true;
                        if (playerNear || staffHere)
                        {
                            float rate = playerNear ? 1.5f : 1f;
                            if (p.stage == 0 && save.levels[UpAutoFeeder] > 0) rate = 3f; // Auto Feeder
                            p.stageProgress += Time.deltaTime * rate / p.stageDuration;
                            p.bubble.text = pets[p.type].name + "\n<size=32>" + StageNames[p.stage] + " " + Mathf.FloorToInt(p.stageProgress * 100f) + "%</size>";
                            if (p.stageProgress >= 1f) CompleteStage(p);
                        }
                        else
                        {
                            p.state = PetState.WaitingCare;
                            DrainPatience(p, i);
                        }
                        break;
                    }
                    case PetState.WaitingCheckout:
                    {
                        // Owner cash counter ki taraf jata hai, pet peeche chalta hai
                        Vector3 dest = cashCounterPos + new Vector3(0f, 0f, 1.5f);
                        if (p.ownerGo != null) MoveCharacter(p.ownerGo, dest, 3.2f);
                        MoveCharacter(p.go, dest + new Vector3(1f, 0f, 0f), 3.2f);
                        BobWalk(p.go, ref p.walkBob, 3.2f);
                        if (Vector3.Distance(new Vector3(pos.x, 0f, pos.z), dest + new Vector3(1f, 0f, 0f)) < 0.5f)
                        {
                            p.state = PetState.Checkout;
                            CheckoutPet(p);
                        }
                        break;
                    }
                    case PetState.Leaving:
                    case PetState.LeavingUnhappy:
                    {
                        MoveCharacter(p.go, entrancePos, 3.5f);
                        if (p.ownerGo != null) MoveCharacter(p.ownerGo, entrancePos + new Vector3(1f, 0f, 0f), 3.5f);
                        BobWalk(p.go, ref p.walkBob, 3.5f);
                        if (Vector3.Distance(new Vector3(pos.x, 0f, pos.z), entrancePos) < 1f)
                        {
                            if (p.ownerGo != null) Destroy(p.ownerGo);
                            Destroy(p.go);
                            activePets.RemoveAt(i);
                        }
                        break;
                    }
                }
                // Patience bar (upar, sabz -> laal)
                if (p.patienceFill != null && (p.state == PetState.CheckIn || p.state == PetState.WaitingCare))
                {
                    float f = Mathf.Clamp01(p.patience / p.patienceMax);
                    p.patienceFill.localScale = new Vector3(Mathf.Max(0.05f, 1.2f * f), 0.08f, 0.08f);
                    p.patienceFill.GetComponent<Renderer>().sharedMaterial = Mat(Color.Lerp(Hex("#E74C3C"), Hex("#27AE60"), f));
                }
                else if (p.patienceFill != null) p.patienceFill.gameObject.SetActive(false);
            }
        }

        private void SpawnPet()
        {
            // Sirf unlocked rooms ke pets; raat ko premium pets zyada
            var open = new List<int>();
            for (int i = 0; i < pets.Length; i++)
                if (rooms[pets[i].room - 1].unlocked && FreeBed(pets[i].room) != null) open.Add(i);
            if (open.Count == 0) return;
            int type = open[UnityEngine.Random.Range(0, open.Count)];
            if (IsNight && rooms[7].unlocked && UnityEngine.Random.value < 0.35f)
            {
                var prem = new List<int>();
                foreach (int t in open) if (pets[t].premium) prem.Add(t);
                if (prem.Count > 0) type = prem[UnityEngine.Random.Range(0, prem.Count)];
            }
            var bed = FreeBed(pets[type].room);
            if (bed == null) return;

            GameObject go;
            if (petPrefabs != null && petPrefabs.Length > pets[type].prefab && petPrefabs[pets[type].prefab] != null)
                go = Spawn(petPrefabs[pets[type].prefab], entrancePos + new Vector3(UnityEngine.Random.Range(-3f, 3f), 0f, 0f), 0.9f, 0f);
            else
                go = Prim(PrimitiveType.Cube, "Pet", entrancePos + Vector3.up * 0.5f, new Vector3(0.8f, 0.8f, 0.8f), Hex("#FF9FB2"));
            go.name = "Pet_" + pets[type].name;
            bed.occupant = null; // bed tab occupy hogi jab pet room pahunchega — abhi sirf reserve
            var p = new Pet { go = go, type = type, room = pets[type].room, bedPos = bed.pos, state = PetState.WalkIn };
            bed.occupant = p;

            // Owner (Quaternius character) pet ke saath aata hai
            if (ownerPrefabs != null && ownerPrefabs.Length > 0)
            {
                var ogo = Spawn(ownerPrefabs[UnityEngine.Random.Range(0, ownerPrefabs.Length)], entrancePos + new Vector3(1.5f, 0f, 0f), 1.6f, 0f);
                if (ogo != null) { ogo.name = "Owner"; p.ownerGo = ogo; }
            }

            // Bubble (world-space canvas, camera ki taraf)
            var bubbleGo = new GameObject("Bubble");
            bubbleGo.transform.SetParent(go.transform, false);
            bubbleGo.transform.localPosition = new Vector3(0f, 1.6f, 0f);
            var cv = bubbleGo.AddComponent<Canvas>();
            cv.renderMode = RenderMode.WorldSpace;
            bubbleGo.GetComponent<RectTransform>().sizeDelta = new Vector2(360f, 130f);
            bubbleGo.transform.localScale = Vector3.one * 0.011f;
            bubbleGo.AddComponent<Billboard>();
            var bg = new GameObject("Bg").AddComponent<Image>();
            bg.transform.SetParent(bubbleGo.transform, false);
            bg.color = new Color(1f, 1f, 1f, 0.95f);
            Stretch(bg.rectTransform);
            p.bubble = MakeText(bubbleGo.transform, pets[type].name + " aa raha hai...", 44, Hex("#2C2C54"), TextAnchor.MiddleCenter, headFont);
            Stretch(p.bubble.rectTransform);

            // Patience bar
            var bar = Prim(PrimitiveType.Cube, "Patience", new Vector3(0f, 1.3f, 0f), new Vector3(1.2f, 0.08f, 0.08f), Hex("#27AE60"), go.transform);
            p.patienceFill = bar.transform;

            activePets.Add(p);
        }

        private void CompleteCheckIn(Pet p)
        {
            p.state = PetState.WalkToRoom;
            p.checkInProgress = 0f;
            p.patienceMax = 30f * (1f + save.levels[UpKhushboo] * 0.2f);
            p.patience = p.patienceMax;
            save.checkedIn++;
            Sfx(sfxBell);
            ShowTutorial(2);
            CheckQuests();
            SaveGame();
        }

        private void CompleteStage(Pet p)
        {
            switch (p.stage)
            {
                case 0: // Khana
                    p.hunger = 100f;
                    Sfx(sfxServe);
                    break;
                case 1: // Grooming
                    p.cleanliness = Mathf.Min(100f, p.cleanliness + 40f);
                    save.groomed++;
                    Sfx(sfxServe);
                    break;
                case 2: // Bath
                    p.cleanliness = 100f;
                    Sfx(sfxSizzle, 0.7f);
                    break;
                case 3: // Play
                    p.happiness = Mathf.Min(100f, p.happiness + 40f + save.levels[UpNaramBistray] * 2f);
                    Sfx(sfxServe);
                    break;
            }
            p.stage++;
            p.stageProgress = 0f;
            if (p.stage >= 4)
            {
                // Sab stages poori — checkout ke liye tayyar; bed khaali karo
                foreach (var b in beds) if (b.occupant == p) b.occupant = null;
                p.state = PetState.WaitingCheckout;
                p.bubble.text = pets[p.type].name + "\n<size=32>Checkout time!</size>";
                // Owner lobby bench se uth kar counter ki taraf aayega (WaitingCheckout mein move hota hai)
            }
            else
            {
                p.stageDuration = StageDuration(p);
                p.state = PetState.WaitingCare;
                string next = p.stage == 0 ? "Bhooka hai — khana chahiye!" : p.stage == 1 ? "Grooming chahiye!" : p.stage == 2 ? "Bath chahiye!" : "Khelna chahta hai!";
                p.bubble.text = pets[p.type].name + "\n<size=32>" + next + "</size>";
            }
            CheckQuests();
        }

        private void DrainPatience(Pet p, int idx)
        {
            p.patience -= Time.deltaTime;
            if (p.patience > 0f) return;
            // Sabr khatam — naraz pet jaldi chala gaya, bina paise
            p.state = PetState.LeavingUnhappy;
            p.bubble.text = pets[p.type].name + "\n<size=32>Naraz — chala gaya!</size>";
            foreach (var b in beds) if (b.occupant == p) b.occupant = null;
            foreach (var s in staffMembers) if (s.target == p) { s.target = null; s.state = 0; }
            if (p.patienceFill != null) p.patienceFill.gameObject.SetActive(false);
            Toast(pets[p.type].name + " naraz ho kar chala gaya — jaldi care karo!", 2.5f);
        }

        private void CheckoutPet(Pet p)
        {
            float basePay = PetPrice(p.type);
            float pay = basePay;
            bool happy = IsHappy(p);
            float tip = 0f;
            if (happy)
            {
                float tipPct = 0.25f + UnityEngine.Random.value * 0.25f + save.levels[UpLuxuryBeds] * 0.25f;
                tip = basePay * tipPct;
                pay += tip;
            }
            // Paise cash counter par pile ki shakal mein — Manager paas ja kar uthata hai
            counterCoins += pay;
            cashPileGo.SetActive(true);
            Sfx(sfxCashRegister);
            save.checkouts++;
            save.earnedTotal += pay;
            if (happy)
            {
                save.happyCheckouts++;
                if (IsNight) save.nightHappy++;
                p.bubble.text = pets[p.type].name + " khush!\n<size=32>Rs " + Mathf.RoundToInt(pay) + " (tip Rs " + Mathf.RoundToInt(tip) + ")</size>";
            }
            else
            {
                p.bubble.text = pets[p.type].name + "\n<size=32>Rs " + Mathf.RoundToInt(pay) + "</size>";
            }
            p.state = PetState.Leaving;
            if (p.patienceFill != null) p.patienceFill.gameObject.SetActive(false);
            ShowTutorial(3);
            CheckQuests();
            OnCheckoutFinished(pay);
            SaveGame();
        }

        private void OnCheckoutFinished(float pay)
        {
            bool shown = AdManager.Instance != null && AdManager.Instance.OnServeCompleted();
            if (!shown && pay >= 40f) ShowDoubleOffer(Mathf.RoundToInt(pay));
        }

        /// <summary>Pet par tap/click — petting: +10 happiness, dil ka popup.</summary>
        private void HandlePetTap()
        {
            bool tapped = false;
            Vector2 tapPos = Vector2.zero;
#if ENABLE_INPUT_SYSTEM
            // New Input System: mouse click hi kaafi hai (touch drag PlayerController mein hai)
            if (UnityEngine.InputSystem.Mouse.current != null && UnityEngine.InputSystem.Mouse.current.leftButton.wasPressedThisFrame)
            {
                tapped = true;
                tapPos = UnityEngine.InputSystem.Mouse.current.position.ReadValue();
            }
#else
            if (Input.GetMouseButtonDown(0) && !EventSystem.current.IsPointerOverGameObject())
            {
                tapped = true;
                tapPos = Input.mousePosition;
            }
#endif
            if (!tapped) return;
            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) return;
            var cam = Camera.main;
            if (cam == null) return;
            var ray = cam.ScreenPointToRay(tapPos);
            if (!Physics.Raycast(ray, out var hit, 100f)) return;
            Pet pet = null;
            foreach (var p in activePets)
                if (p.go != null && (hit.transform == p.go.transform || hit.transform.IsChildOf(p.go.transform))) { pet = p; break; }
            if (pet == null) return;
            pet.happiness = Mathf.Min(100f, pet.happiness + 10f);
            Popup("+Khushi!", pet.go.transform.position + Vector3.up * 1.5f);
            Sfx(sfxBell, 0.6f);
        }

        // ---------------- Staff ----------------
        private void AddStaffMember(int role)
        {
            var go = new GameObject("Staff_" + staffNames[role]);
            go.transform.position = receptionPos + new Vector3(2f, 0.05f, 0f);
            GameObject prefab = null;
            if (role == StaffAyesha && receptionistPrefab != null) prefab = receptionistPrefab;
            else if (role == StaffSana && groomerPrefab != null) prefab = groomerPrefab;
            else if (role == StaffImran && vetPrefab != null) prefab = vetPrefab;
            else if (staffPrefabs != null && staffPrefabs.Length > role) prefab = staffPrefabs[role];
            GameObject model = null;
            if (prefab != null) { model = Spawn(prefab, Vector3.zero, 1.6f, 0f, go.transform); model.name = "Model"; }
            else Prim(PrimitiveType.Capsule, "Body", new Vector3(0f, 1f, 0f), new Vector3(0.7f, 1f, 0.7f), Hex("#B388FF"), go.transform);
            // Staff ka prop (haath mein): bowl / brush / ball — code-built
            var sm = new StaffMember { go = go, role = role, state = 0, speed = 3.5f };
            sm.prop = BuildStaffProp(role, model != null ? model.transform : go.transform);
            WorldLabel(staffNames[role], go.transform.position + new Vector3(0f, 2.3f, 0f), 0.7f, Color.white, Hex("#B388FF"), go.transform);
            staffMembers.Add(sm);
        }

        private GameObject BuildStaffProp(int role, Transform parent)
        {
            // Haath ke paas chhota prop — role ke mutabiq
            switch (role)
            {
                case StaffBilal: // bowl
                    return Prim(PrimitiveType.Cylinder, "PropBowl", new Vector3(0.4f, 0.9f, 0.3f), new Vector3(0.4f, 0.2f, 0.4f), Hex("#4DD0C4"), parent);
                case StaffSana: // brush (box + bristles)
                    return Prim(PrimitiveType.Cube, "PropBrush", new Vector3(0.4f, 0.9f, 0.3f), new Vector3(0.15f, 0.4f, 0.3f), Hex("#FFD93D"), parent);
                case StaffImran: // first-aid box
                    return Prim(PrimitiveType.Cube, "PropMedKit", new Vector3(0.4f, 0.9f, 0.3f), new Vector3(0.4f, 0.3f, 0.25f), Color.white, parent);
                case StaffJani: // sponge
                    return Prim(PrimitiveType.Cube, "PropSponge", new Vector3(0.4f, 0.9f, 0.3f), new Vector3(0.35f, 0.2f, 0.25f), Hex("#AEE3FF"), parent);
                case StaffChotu: // ball
                    return Prim(PrimitiveType.Sphere, "PropBall", new Vector3(0.4f, 0.9f, 0.3f), new Vector3(0.35f, 0.35f, 0.35f), Hex("#FFD93D"), parent);
                default: // Ayesha — clipboard
                    return Prim(PrimitiveType.Cube, "PropBoard", new Vector3(0.4f, 0.9f, 0.3f), new Vector3(0.3f, 0.4f, 0.05f), Hex("#FF9FB2"), parent);
            }
        }

        private int RoleForStage(int stage)
        {
            switch (stage) { case 0: return StaffBilal; case 1: return StaffSana; case 2: return StaffJani; case 3: return StaffChotu; default: return -1; }
        }

        private void UpdateStaff()
        {
            foreach (var s in staffMembers)
            {
                switch (s.state)
                {
                    case 0: // idle — kaam dhoondo
                    {
                        if (s.role == StaffImran)
                        {
                            // Vet: sab se kam meter wala pet dhoondo, heal karo
                            Pet worst = null; float worstScore = 70f;
                            foreach (var p in activePets)
                            {
                                if (p.state != PetState.WaitingCare && p.state != PetState.InCare) continue;
                                float score = Mathf.Min(p.hunger, p.cleanliness, p.happiness);
                                if (score < worstScore) { worstScore = score; worst = p; }
                            }
                            if (worst != null) { s.target = worst; s.state = 1; break; }
                            break;
                        }
                        if (s.role == StaffAyesha) break; // Ayesha reception par hi rehti hai (check-in auto)
                        int wantRole = s.role;
                        Pet best = null; float bestPatience = float.MaxValue;
                        foreach (var p in activePets)
                        {
                            if (p.state != PetState.WaitingCare) continue;
                            if (RoleForStage(p.stage) != wantRole) continue;
                            bool taken = false;
                            foreach (var o in staffMembers) if (o != s && o.target == p) taken = true;
                            if (taken) continue;
                            if (p.patience < bestPatience) { bestPatience = p.patience; best = p; }
                        }
                        if (best != null) { s.target = best; s.state = 1; }
                        break;
                    }
                    case 1: // pet ki taraf chalo
                    {
                        if (s.target == null || s.target.go == null || (s.target.state != PetState.WaitingCare && s.target.state != PetState.InCare)) { s.target = null; s.state = 0; break; }
                        MoveCharacter(s.go, s.target.go.transform.position, s.speed);
                        float bobPhase = 0f;
                        BobWalk(s.go, ref bobPhase, s.speed);
                        if (Vector3.Distance(s.go.transform.position, s.target.go.transform.position) < 1.6f)
                        {
                            if (s.role == StaffImran)
                            {
                                // Vet heal: saare meters +25 (Vet Kit se +20% zyada)
                                float heal = 25f * (1f + save.levels[UpVetKit] * 0.2f);
                                s.target.hunger = Mathf.Min(100f, s.target.hunger + heal);
                                s.target.cleanliness = Mathf.Min(100f, s.target.cleanliness + heal);
                                s.target.happiness = Mathf.Min(100f, s.target.happiness + heal);
                                s.target.patience = Mathf.Min(s.target.patienceMax, s.target.patience + 8f);
                                Popup("+Sehet!", s.target.go.transform.position + Vector3.up * 1.5f);
                                Sfx(sfxBell, 0.7f);
                                s.target = null; s.state = 0;
                            }
                            else
                            {
                                s.target.state = PetState.InCare;
                                s.state = 2;
                            }
                        }
                        break;
                    }
                    case 2: // care kar raha hai — pet ke paas khada raho
                    {
                        if (s.target == null || s.target.go == null || s.target.state != PetState.InCare)
                        {
                            // Stage poora ho gaya ya pet chala gaya
                            s.target = null; s.state = 0;
                            break;
                        }
                        MoveCharacter(s.go, s.target.go.transform.position + new Vector3(0.8f, 0f, 0.5f), s.speed);
                        break;
                    }
                }
            }
        }

        // ---------------- Cash pile ----------------
        private void UpdateCashPile()
        {
            if (counterCoins <= 0f) return;
            Vector3 pp = player.position; pp.y = 0f;
            if (Vector3.Distance(pp, cashCounterPos) < 2.2f) CollectCounterCoins();
        }

        private void CollectCounterCoins()
        {
            if (counterCoins <= 0f) return;
            float amt = counterCoins;
            counterCoins = 0f;
            cashPileGo.SetActive(false);
            economy.AddCash(amt);
            Popup("+Rs " + Mathf.RoundToInt(amt).ToString("N0"), cashCounterPos + Vector3.up * 2f);
            Sfx(sfxCoinsPile);
            if (!tutCashShown) { tutCashShown = true; ShowTutorial(4); }
            SaveGame();
        }

        private void UpdatePointer()
        {
            Vector3 target = Vector3.zero;
            bool show = false;
            // 1. Check-in wala pet
            foreach (var p in activePets)
                if (p.state == PetState.CheckIn) { target = p.go.transform.position; show = true; break; }
            // 2. Care chahiye
            if (!show)
                foreach (var p in activePets)
                    if (p.state == PetState.WaitingCare) { target = p.go.transform.position; show = true; break; }
            // 3. Cash counter ke paise uthao
            if (!show && counterCoins > 0f) { target = cashCounterPos; show = true; }
            // 4. Room unlock pad
            if (!show)
                foreach (var pad in pads)
                    if (pad.visible()) { target = pad.root.position; show = true; break; }

            Vector3 pp = player.position; pp.y = 0f;
            Vector3 toFinal = target - pp; toFinal.y = 0f;
            bool near = toFinal.magnitude < 4f;
            pointer.gameObject.SetActive(show && !near);
            if (show && !near)
            {
                pointer.position = player.position + Vector3.up * 3.2f;
                pointer.rotation = Quaternion.LookRotation(toFinal.normalized);
            }
            targetMarker.gameObject.SetActive(show);
            if (show) targetMarker.position = target + Vector3.up * (4.2f + Mathf.Sin(Time.time * 3f) * 0.35f);
        }

        // =====================================================================
        // Economy actions
        // =====================================================================
        private int UpgradeCost(int i) => Mathf.RoundToInt(upgradeBaseCost[i] * Mathf.Pow(upgradeMult[i], save.levels[i]));

        private void BuyUpgrade(int i)
        {
            int cost = UpgradeCost(i);
            if (save.levels[i] >= upgradeMax[i] || !economy.SpendCash(cost)) return;
            save.levels[i]++;
            Toast(upgradeNames[i] + " — Level " + save.levels[i] + "/" + upgradeMax[i]);
            Sfx(sfxUpgrade);
            if (i == UpAutoFeeder) Toast("Auto Feeder lag gaya! Khana khud serve hoga.");
            if (i == UpNeonPaw) Toast("Neon Paw Sign lag gaya! Raat ki kamai +" + (save.levels[UpNeonPaw] * 15) + "%");
            CheckQuests();
            SaveGame();
            RefreshHud();
        }

        private void HireStaff(int i)
        {
            if (save.staff[i] || !economy.SpendCash(staffCost[i])) return;
            save.staff[i] = true;
            AddStaffMember(i);
            Toast(staffNames[i] + " hire ho gaya! " + staffJobs[i]);
            Sfx(sfxUpgrade);
            CheckQuests();
            SaveGame();
            RefreshHud();
        }

        private void SpawnStaffVisual(int i)
        {
            AddStaffMember(i);
        }

        private int NextRoom()
        {
            for (int i = 1; i < rooms.Length; i++) if (!rooms[i].unlocked) return rooms[i - 1].unlocked ? i : -1;
            return -1;
        }

        private void UnlockRoom(int z)
        {
            if (rooms[z].unlocked || !economy.SpendCash(rooms[z].cost)) return;
            rooms[z].unlocked = true;
            save.unlocked[z] = true;
            ApplyRoomVisual(z);
            Toast("Naya room khul gaya! " + rooms[z].name + " — naye pets aa sakte hain!", 3.5f);
            Sfx(sfxUnlock);
            if (z == 1 && !tutRoom2Shown) { tutRoom2Shown = true; ShowTutorial(5); }
            CheckQuests();
            SaveGame();
            RefreshHud();
        }

        // =====================================================================
        // Events / din-raat
        // =====================================================================
        private void OnEventStarted(EventManager.GameEvent e)
        {
            bannerGo.SetActive(true);
            bannerText.text = e == EventManager.GameEvent.WeekendRush
                ? "Weekend Rush! Demand 2x — pets bhar bhar ke aa rahe hain!"
                : "Pet Mela! Income 2.5x — festival chal raha hai!";
            Sfx(sfxEvent);
            if (e == EventManager.GameEvent.PetMela) Sfx(sfxThunder, 0.7f);
            else Sfx(sfxTruckHorn, 0.8f);
        }

        private void OnEventEnded(EventManager.GameEvent e)
        {
            bannerGo.SetActive(false);
            Toast("Event khatam — sab normal!");
            RenderSettings.ambientLight = new Color(0.78f, 0.76f, 0.72f);
        }

        private void OnNightChanged(bool isNight)
        {
            if (isNight)
            {
                Toast("Raat ho gayi! Zyada pets aate hain, aur kamai 1.5x hai.", 3.5f);
                PlayMusic(musicNight);
                PlayAmbience(sfxCrickets);
                ShowTutorial(6);
            }
            else
            {
                Toast("Subah ho gayi! Naya din, nayi kamai.");
                PlayMusic(musicDay);
                PlayAmbience(sfxTraffic);
            }
            RefreshHud();
        }

        // =====================================================================
        // Quests + tutorial
        // =====================================================================
        private bool QuestDone(int q)
        {
            switch (q)
            {
                case 0: return save.checkedIn >= 5;
                case 1: return save.levels[UpTezKhana] >= 1;
                case 2: return save.earnedTotal >= 1000f;
                case 3: return rooms[1].unlocked;
                case 4: return save.groomed >= 10;
                case 5: return save.staff[StaffBilal];
                case 6: return save.nightHappy >= 5;
                case 7: return rooms[3].unlocked;
                case 8: return save.earnedTotal >= 25000f;
                case 9: return rooms[7].unlocked;
                default: return false;
            }
        }

        private void CheckQuests()
        {
            for (int q = 0; q < 10; q++)
            {
                if (save.quests[q] || !QuestDone(q)) continue;
                save.quests[q] = true;
                economy.AddCash(questRewards[q]);
                if (q == 9) { save.gems += 5; Toast("Quest poora! " + questNames[q] + " — inaam Rs " + questRewards[q] + " + 5 Gems!", 3.5f); }
                else Toast("Quest poora! " + questNames[q] + " — inaam Rs " + questRewards[q] + "!", 3.5f);
                Sfx(sfxUnlock);
                SaveGame();
            }
        }

        private int CurrentQuest()
        {
            for (int q = 0; q < 10; q++) if (!save.quests[q]) return q;
            return -1;
        }

        private void ShowTutorial(int step)
        {
            if (step != tutStep || step >= TutorialLines.Length) return;
            tutStep++;
            Toast(TutorialLines[step], 4f);
        }

        // =====================================================================
        // Save / offline / daily bonus / ads
        // =====================================================================
        private void RestoreProgress()
        {
            for (int i = 0; i < rooms.Length; i++) { rooms[i].unlocked = save.unlocked[i]; ApplyRoomVisual(i); }
            for (int i = 0; i < save.staff.Length; i++) if (save.staff[i]) SpawnStaffVisual(i);
            RefreshHud();
        }

        private void LoadGame()
        {
            save = null;
            if (PlayerPrefs.HasKey(SaveKey))
            {
                try { save = JsonUtility.FromJson<Save>(PlayerPrefs.GetString(SaveKey)); } catch { save = null; }
            }
            if (save == null) save = new Save();
            if (save.levels == null || save.levels.Length != 9) save.levels = new int[9];
            if (save.staff == null || save.staff.Length != 6) { save.staff = new bool[6]; save.staff[0] = true; }
            if (save.unlocked == null || save.unlocked.Length != RoomCount)
            {
                save.unlocked = new bool[RoomCount];
                save.unlocked[0] = true;
            }
            if (save.quests == null || save.quests.Length != 10) save.quests = new bool[10];
            save.unlocked[0] = true;
            save.staff[0] = true; // Ayesha hamesha hired
            save.cash = Mathf.Max(0f, save.cash);
            if (save.lastDaily == null) save.lastDaily = "";
        }

        private void SaveGame()
        {
            if (economy == null) return;
            save.cash = economy.Cash;
            save.lastTime = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(save));
            PlayerPrefs.Save();
        }

        private void ApplyOfflineEarnings()
        {
            if (save.lastTime <= 0) return;
            float away = Mathf.Min(DateTimeOffset.UtcNow.ToUnixTimeSeconds() - save.lastTime, 2 * 3600f);
            float earned = IdleIncomePerSecond() * away * 0.5f;
            if (away < 60f || earned < 1f) return;
            economy.AddCash(earned);
            offlinePanel.SetActive(true);
            offlineText.text = "Aap door the, hotel chalta raha:\n<size=90><color=#27AE60>Rs " + Mathf.FloorToInt(earned).ToString("N0") + "</color></size>\nWelcome back, Boss!";
        }

        private void OnApplicationPause(bool paused) { if (paused) SaveGame(); }
        private void OnApplicationQuit() { SaveGame(); }

        /// <summary>Editor/debug: save mita kar naya game.</summary>
        public void ResetProgress()
        {
            PlayerPrefs.DeleteKey(SaveKey);
            UnityEngine.SceneManagement.SceneManager.LoadScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene().buildIndex);
        }

        private void OnWatchAd()
        {
            Sfx(sfxClick);
            int amount = AdCashReward;
            AdManager.Instance?.ShowRewardedAd(() =>
            {
                economy.AddCash(amount);
                Toast("Shukriya! Rs " + amount.ToString("N0") + " Free Cash mil gaya!");
                Sfx(sfxCoinsPile);
                SaveGame();
            }, AdNotReady);
        }

        private void OnBoost()
        {
            Sfx(sfxClick);
            if (boostTimer > 0f) { Toast("2x Boost pehle se ON hai!"); return; }
            AdManager.Instance?.ShowRewardedAd(() =>
            {
                boostTimer = 60f;
                Toast("2x Earnings ON — 60 sec!");
                Sfx(sfxUpgrade);
            }, AdNotReady);
        }

        private void AdNotReady() { Toast("Ad abhi tayyar nahi — thodi der baad try karo.", 2.5f); }

        private void ShowDoubleOffer(int amount)
        {
            if (AdManager.Instance == null || !AdManager.Instance.RewardedReady) return;
            offerAmount = amount;
            offerTimer = 7f;
            offerGo.SetActive(true);
        }

        private void OnDoubleOffer()
        {
            Sfx(sfxClick);
            int amount = offerAmount;
            offerGo.SetActive(false);
            offerTimer = 0f;
            AdManager.Instance?.ShowRewardedAd(() =>
            {
                economy.AddCash(amount);
                Toast("Kamai Double! +Rs " + amount.ToString("N0"));
                Sfx(sfxCoinsPile);
                SaveGame();
            }, AdNotReady);
        }

        // =====================================================================
        // UI
        // =====================================================================
        private Text MakeText(Transform parent, string s, int size, Color color, TextAnchor anchor, Font font)
        {
            var go = new GameObject("Text");
            go.transform.SetParent(parent, false);
            var t = go.AddComponent<Text>();
            t.font = font != null ? font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            t.text = s;
            t.fontSize = size;
            t.color = color;
            t.alignment = anchor;
            t.supportRichText = true;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            return t;
        }

        private static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
        }

        private static RectTransform Place(RectTransform rt, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return rt;
        }

        private Image Panel(Transform parent, Color color, string name = "Panel")
        {
            var img = new GameObject(name).AddComponent<Image>();
            img.transform.SetParent(parent, false);
            img.color = color;
            return img;
        }

        private Button MakeButton(Transform parent, string label, Sprite icon, Color color, Vector2 anchor, Vector2 pos, Vector2 size, Action onClick)
        {
            var img = Panel(parent, color, "Btn_" + label);
            Place(img.rectTransform, anchor, new Vector2(0.5f, 0.5f), pos, size);
            var btn = img.gameObject.AddComponent<Button>();
            btn.onClick.AddListener(() => onClick());
            var shadow = img.gameObject.AddComponent<Shadow>();
            shadow.effectDistance = new Vector2(0f, -6f);
            shadow.effectColor = new Color(0f, 0f, 0f, 0.25f);
            float textLeft = 16f;
            if (icon != null)
            {
                var ic = Panel(img.transform, Color.white, "Icon");
                ic.sprite = icon; ic.preserveAspect = true; ic.raycastTarget = false;
                float s = size.y - 28f;
                Place(ic.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(14f, 0f), new Vector2(s, s));
                textLeft = s + 22f;
            }
            var t = MakeText(img.transform, label, 40, Color.white, TextAnchor.MiddleCenter, headFont);
            Stretch(t.rectTransform);
            t.rectTransform.offsetMin = new Vector2(textLeft, 0f);
            t.rectTransform.offsetMax = new Vector2(-10f, 0f);
            var outline = t.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0f, 0f, 0f, 0.35f);
            return btn;
        }

        private void BuildUI()
        {
            if (FindAnyObjectByType<EventSystem>() == null)
            {
                var es = new GameObject("EventSystem");
                es.AddComponent<EventSystem>();
#if ENABLE_INPUT_SYSTEM
                es.AddComponent<InputSystemUIInputModule>();
#else
                es.AddComponent<StandaloneInputModule>();
#endif
            }

            var cgo = new GameObject("GameCanvas");
            canvas = cgo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var scaler = cgo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.matchWidthOrHeight = 0.5f;
            cgo.AddComponent<GraphicRaycaster>();
            var root = cgo.transform;

            // Top cash bar (Rs + Gems)
            var top = Panel(root, new Color(1f, 1f, 1f, 0.94f), "TopBar");
            Place(top.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-40f, -30f), new Vector2(760f, 190f));
            top.gameObject.AddComponent<Shadow>().effectDistance = new Vector2(0f, -6f);
            var coin = Panel(top.transform, Color.white, "Coin");
            coin.sprite = coinSprite; coin.preserveAspect = true;
            Place(coin.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(24f, 18f), new Vector2(110f, 110f));
            cashText = MakeText(top.transform, "Rs 500", 84, Hex("#27AE60"), TextAnchor.MiddleLeft, headFont);
            Place(cashText.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(150f, -10f), new Vector2(330f, 120f));
            gemsText = MakeText(top.transform, "10 Gems", 44, Hex("#B388FF"), TextAnchor.MiddleRight, headFont);
            Place(gemsText.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-20f, -10f), new Vector2(220f, 120f));
            incomeText = MakeText(top.transform, "", 30, Hex("#555577"), TextAnchor.MiddleLeft, bodyFont);
            Place(incomeText.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(150f, 12f), new Vector2(600f, 56f));

            // Sound toggle (top right)
            var snd = Panel(root, new Color(1f, 1f, 1f, 0.94f), "Sound");
            Place(snd.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-24f, -40f), new Vector2(120f, 120f));
            var sndBtn = snd.gameObject.AddComponent<Button>();
            soundImage = Panel(snd.transform, Color.white, "Icon");
            soundImage.raycastTarget = false; soundImage.preserveAspect = true;
            Place(soundImage.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(84f, 84f));
            sndBtn.onClick.AddListener(ToggleSound);

            // Settings (gear)
            var gear = Panel(root, new Color(1f, 1f, 1f, 0.94f), "Settings");
            Place(gear.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-24f, -176f), new Vector2(120f, 120f));
            gear.gameObject.AddComponent<Button>().onClick.AddListener(() => { Sfx(sfxClick); RefreshHud(); settingsPanel.SetActive(true); });
            var gi = Panel(gear.transform, Color.white, "Icon");
            gi.sprite = settingsIcon; gi.raycastTarget = false; gi.preserveAspect = true;
            if (settingsIcon == null) gi.color = Hex("#7F8C8D");
            Place(gi.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(84f, 84f));

            // Din / Raat indicator
            var dn = Panel(root, new Color(0.17f, 0.17f, 0.33f, 0.85f), "DayNight");
            Place(dn.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-84f, -330f), new Vector2(240f, 80f));
            dayNightLabel = MakeText(dn.transform, "Din", 36, Color.white, TextAnchor.MiddleCenter, headFont);
            Stretch(dayNightLabel.rectTransform);

            // Pets / Staff / Khushi bars
            var bars = Panel(root, new Color(1f, 1f, 1f, 0.92f), "StatusBars");
            Place(bars.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-40f, -232f), new Vector2(760f, 84f));
            for (int i = 0; i < 3; i++)
            {
                float x = 14f + i * 248f;
                barText[i] = MakeText(bars.transform, BarNames[i], 26, Hex("#2C2C54"), TextAnchor.MiddleLeft, headFont);
                Place(barText[i].rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(x, -2f), new Vector2(236f, 38f));
                var bg = Panel(bars.transform, new Color(0f, 0f, 0f, 0.15f), "BarBg");
                Place(bg.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(x, 10f), new Vector2(232f, 26f));
                barFill[i] = Panel(bg.transform, Hex(BarColors[i]), "Fill");
                barFill[i].rectTransform.anchorMin = Vector2.zero;
                barFill[i].rectTransform.anchorMax = Vector2.one;
                barFill[i].rectTransform.offsetMin = barFill[i].rectTransform.offsetMax = Vector2.zero;
            }

            // Event banner
            var banner = Panel(root, Hex("#FF9FB2"), "EventBanner");
            Place(banner.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -440f), new Vector2(1000f, 110f));
            bannerText = MakeText(banner.transform, "", 40, Color.white, TextAnchor.MiddleCenter, headFont);
            Stretch(bannerText.rectTransform);
            bannerGo = banner.gameObject;
            bannerGo.SetActive(false);

            // Toast
            toastText = MakeText(root, "", 44, Color.white, TextAnchor.MiddleCenter, headFont);
            Place(toastText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -580f), new Vector2(1000f, 160f));
            var to = toastText.gameObject.AddComponent<Outline>(); to.effectColor = new Color(0f, 0f, 0f, 0.7f); to.effectDistance = new Vector2(3f, -3f);

            // Care hint (kis pet ko kya chahiye)
            careLabel = MakeText(root, "", 36, Hex("#2C2C54"), TextAnchor.MiddleCenter, headFont);
            Place(careLabel.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 680f), new Vector2(700f, 60f));
            var co = careLabel.gameObject.AddComponent<Outline>(); co.effectColor = new Color(1f, 1f, 1f, 0.9f); co.effectDistance = new Vector2(2f, -2f);

            // Objective (current quest)
            var obj = Panel(root, new Color(0.17f, 0.17f, 0.33f, 0.85f), "Objective");
            Place(obj.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 420f), new Vector2(1000f, 100f));
            objectiveText = MakeText(obj.transform, "", 40, Color.white, TextAnchor.MiddleCenter, bodyFont);
            Stretch(objectiveText.rectTransform);

            // Bottom buttons — banner ad (screen ke bilkul neeche) se upar, taake ghalti se ad par click na ho
            const float by = 300f;
            var adBtn = MakeButton(root, "Ad Dekho\nRs 500", adSprite, Hex("#27AE60"), new Vector2(0.5f, 0f), new Vector2(-340f, by), new Vector2(320f, 150f), OnWatchAd);
            adBtnLabel = adBtn.GetComponentInChildren<Text>();
            var boostBtn = MakeButton(root, "2x Boost\n60 sec", boostSprite, Hex("#E67E22"), new Vector2(0.5f, 0f), new Vector2(0f, by), new Vector2(320f, 150f), OnBoost);
            boostLabel = boostBtn.GetComponentInChildren<Text>();
            MakeButton(root, "Shop", tablesIcon, Hex("#3B5BDB"), new Vector2(0.5f, 0f), new Vector2(340f, by), new Vector2(320f, 150f), () => { Sfx(sfxClick); ShowShopPage(0); RefreshShop(); shopPanel.SetActive(true); });

            // Checkout ke baad optional "Kamai Double" (rewarded) offer
            var offerBtn = MakeButton(root, "", adSprite, Hex("#8E44AD"), new Vector2(0.5f, 0f), new Vector2(0f, 560f), new Vector2(760f, 130f), OnDoubleOffer);
            offerText = offerBtn.GetComponentInChildren<Text>();
            offerGo = offerBtn.gameObject;
            offerGo.SetActive(false);

            BuildShop(root);
            BuildOfflinePanel(root);
            BuildSettingsPanel(root);
            BuildPrivacyPanel(root);
            BuildDailyPanel(root);
            RefreshHud();
        }

        private readonly List<GameObject> shopPageRows0 = new List<GameObject>();
        private readonly List<GameObject> shopPageRows1 = new List<GameObject>();
        private readonly List<GameObject> shopPageRows2 = new List<GameObject>();

        private void BuildShop(Transform root)
        {
            var dim = Panel(root, new Color(0f, 0f, 0f, 0.55f), "ShopPanel");
            Stretch(dim.rectTransform);
            shopPanel = dim.gameObject;
            var card = Panel(dim.transform, Hex("#FFF8E7"), "Card");
            Place(card.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(960f, 1500f));
            cards.Add(card.rectTransform);
            var title = MakeText(card.transform, "SHOP", 80, Hex("#FF9FB2"), TextAnchor.MiddleCenter, headFont);
            Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -20f), new Vector2(900f, 120f));
            MakeButton(card.transform, "", closeIcon, Hex("#E74C3C"), new Vector2(1f, 1f), new Vector2(-70f, -70f), new Vector2(100f, 100f), () => { Sfx(sfxClick); shopPanel.SetActive(false); });

            // Tabs: Upgrades / Staff / Rooms
            MakeButton(card.transform, "Upgrades", upgradeIcon, Hex("#27AE60"), new Vector2(0.5f, 1f), new Vector2(-310f, -200f), new Vector2(280f, 90f), () => { Sfx(sfxClick); ShowShopPage(0); });
            MakeButton(card.transform, "Staff", staffIcon, Hex("#8E44AD"), new Vector2(0.5f, 1f), new Vector2(0f, -200f), new Vector2(280f, 90f), () => { Sfx(sfxClick); ShowShopPage(1); });
            MakeButton(card.transform, "Rooms", unlockIcon, Hex("#E67E22"), new Vector2(0.5f, 1f), new Vector2(310f, -200f), new Vector2(280f, 90f), () => { Sfx(sfxClick); ShowShopPage(2); });

            // Page 0 — 9 upgrades (row 130px, step 140, start -300)
            float y = -300f;
            for (int i = 0; i < 9; i++)
            {
                int k = i;
                shopPageRows0.Add(AddShopRow(card.transform, y, 130f, upgradeIcon,
                    () => upgradeNames[k] + "  <size=30>(Lv " + save.levels[k] + "/" + upgradeMax[k] + ")</size>\n<size=28>" + upgradeHints[k] + "</size>",
                    () => save.levels[k] >= upgradeMax[k] ? "MAX" : "Rs " + UpgradeCost(k).ToString("N0"),
                    () => save.levels[k] < upgradeMax[k] && economy.Cash >= UpgradeCost(k),
                    () => { BuyUpgrade(k); RefreshShop(); }));
                y -= 140f;
            }
            // Page 1 — 6 staff
            y = -300f;
            for (int i = 0; i < 6; i++)
            {
                int k = i;
                shopPageRows1.Add(AddShopRow(card.transform, y, 130f, staffIcon,
                    () => staffNames[k] + (save.staff[k] ? "  <size=30>(Hired)</size>" : "") + "\n<size=28>" + staffJobs[k] + "</size>",
                    () => save.staff[k] ? "Hired" : "Rs " + staffCost[k].ToString("N0"),
                    () => !save.staff[k] && economy.Cash >= staffCost[k],
                    () => { HireStaff(k); RefreshShop(); }));
                y -= 140f;
            }
            // Page 2 — 8 rooms
            y = -300f;
            for (int i = 0; i < 8; i++)
            {
                int k = i;
                shopPageRows2.Add(AddShopRow(card.transform, y, 130f, unlockIcon,
                    () => rooms[k].name + (rooms[k].unlocked ? "  <size=30>(Khula)</size>" : "") + "\n<size=28>" + RoomPets(k + 1) + "</size>",
                    () => rooms[k].unlocked ? "Khula" : "Rs " + rooms[k].cost.ToString("N0"),
                    () => !rooms[k].unlocked && (k == 0 || rooms[k - 1].unlocked) && economy.Cash >= rooms[k].cost,
                    () => { UnlockRoom(k); RefreshShop(); }));
                y -= 140f;
            }
            shopPanel.SetActive(false);
        }

        private string RoomPets(int roomNo)
        {
            var names = new List<string>();
            foreach (var d in pets) if (d.room == roomNo) names.Add(d.name + " Rs" + d.price);
            return names.Count > 0 ? string.Join("  •  ", names) : "Lobby — owners intezar karte hain";
        }

        private void ShowShopPage(int page)
        {
            foreach (var r in shopPageRows0) r.SetActive(page == 0);
            foreach (var r in shopPageRows1) r.SetActive(page == 1);
            foreach (var r in shopPageRows2) r.SetActive(page == 2);
            RefreshShop();
        }

        private GameObject AddShopRow(Transform card, float y, float h, Sprite icon, Func<string> label, Func<string> costLabel, Func<bool> can, Action buy)
        {
            var row = Panel(card, Color.white, "Row");
            Place(row.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, y), new Vector2(900f, h));
            var ic = Panel(row.transform, Color.white, "Icon");
            ic.sprite = icon; ic.preserveAspect = true;
            Place(ic.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(16f, 0f), new Vector2(100f, 100f));
            var t = MakeText(row.transform, "", 36, Hex("#2C2C54"), TextAnchor.MiddleLeft, headFont);
            Place(t.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(130f, 0f), new Vector2(500f, h));
            var btn = MakeButton(row.transform, "", null, Hex("#27AE60"), new Vector2(1f, 0.5f), new Vector2(-120f, 0f), new Vector2(210f, 100f), () => { Sfx(sfxClick); buy(); });
            var bt = btn.GetComponentInChildren<Text>();
            shopRows.Add((bt, btn, can, costLabel));
            shopRows.Add((t, null, null, label));
            return row.gameObject;
        }

        private void RefreshShop()
        {
            foreach (var r in shopRows)
            {
                r.cost.text = r.label();
                if (r.btn != null)
                {
                    bool ok = r.can();
                    r.btn.interactable = ok;
                    r.btn.GetComponent<Image>().color = ok ? Hex("#27AE60") : new Color(0.7f, 0.7f, 0.72f);
                }
            }
        }

        private void BuildOfflinePanel(Transform root)
        {
            var dim = Panel(root, new Color(0f, 0f, 0f, 0.6f), "OfflinePanel");
            Stretch(dim.rectTransform);
            offlinePanel = dim.gameObject;
            var card = Panel(dim.transform, Hex("#FFF8E7"), "Card");
            Place(card.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(860f, 640f));
            cards.Add(card.rectTransform);
            offlineText = MakeText(card.transform, "", 52, Hex("#2C2C54"), TextAnchor.MiddleCenter, headFont);
            Place(offlineText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -40f), new Vector2(800f, 400f));
            MakeButton(card.transform, "Shukriya!", coinSprite, Hex("#27AE60"), new Vector2(0.5f, 0f), new Vector2(0f, 110f), new Vector2(420f, 140f), () => { Sfx(sfxCoinsPile); offlinePanel.SetActive(false); if (dailyPending) { dailyPending = false; dailyPanel.SetActive(true); } });
            offlinePanel.SetActive(false);
        }

        private void ToggleSound()
        {
            Sfx(sfxClick);
            save.soundOn = !save.soundOn;
            AudioListener.volume = save.soundOn ? 1f : 0f;
            RefreshHud();
            SaveGame();
        }

        private RectTransform ModalCard(Transform root, string name, Vector2 size, out GameObject panel)
        {
            var dim = Panel(root, new Color(0f, 0f, 0f, 0.6f), name);
            Stretch(dim.rectTransform);
            panel = dim.gameObject;
            var card = Panel(dim.transform, Hex("#FFF8E7"), "Card");
            Place(card.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, size);
            cards.Add(card.rectTransform);
            return card.rectTransform;
        }

        private void BuildSettingsPanel(Transform root)
        {
            var card = ModalCard(root, "SettingsPanel", new Vector2(860f, 1080f), out settingsPanel);
            var title = MakeText(card, "SETTINGS", 76, Hex("#FF9FB2"), TextAnchor.MiddleCenter, headFont);
            Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -20f), new Vector2(800f, 120f));
            MakeButton(card, "", closeIcon, Hex("#E74C3C"), new Vector2(1f, 1f), new Vector2(-70f, -70f), new Vector2(100f, 100f), () => { Sfx(sfxClick); settingsPanel.SetActive(false); });

            var snd = MakeButton(card, "Sound: ON", soundOnIcon, Hex("#27AE60"), new Vector2(0.5f, 1f), new Vector2(0f, -230f), new Vector2(680f, 130f), ToggleSound);
            soundSettingLabel = snd.GetComponentInChildren<Text>();
            MakeButton(card, "Privacy Policy", null, Hex("#3B5BDB"), new Vector2(0.5f, 1f), new Vector2(0f, -390f), new Vector2(680f, 130f), () => { Sfx(sfxClick); privacyPanel.SetActive(true); });
            MakeButton(card, "Privacy / Ads Consent", null, Hex("#8E44AD"), new Vector2(0.5f, 1f), new Vector2(0f, -550f), new Vector2(680f, 130f), () =>
            {
                Sfx(sfxClick);
                var ads = AdManager.Instance;
                if (ads == null) return;
                if (!ads.PrivacyOptionsRequired) { Toast("Aapke ilaqe mein ads consent form ki zaroorat nahi.", 2.5f); return; }
                ads.ShowPrivacyOptions(err => { if (!string.IsNullOrEmpty(err)) Toast("Form nahi khula: " + err, 2.5f); });
            });
            var info = MakeText(card, "Pet Hotel & Grooming  v" + Application.version + "\nDigital Brand Hive\n<size=28>Ads: " + (AdManager.IsTestMode ? "TEST mode" : "Live") + "</size>", 34, Hex("#555577"), TextAnchor.MiddleCenter, bodyFont);
            Place(info.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 60f), new Vector2(800f, 220f));
            settingsPanel.SetActive(false);
        }

        private void BuildPrivacyPanel(Transform root)
        {
            var card = ModalCard(root, "PrivacyPanel", new Vector2(940f, 1500f), out privacyPanel);
            var title = MakeText(card, "PRIVACY POLICY", 64, Hex("#FF9FB2"), TextAnchor.MiddleCenter, headFont);
            Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -20f), new Vector2(860f, 110f));
            var body = MakeText(card,
                "<b>Pet Hotel &amp; Grooming</b> — Digital Brand Hive\n\n" +
                "• Game ka progress sirf aapke phone par save hota hai. Hum naam, phone number, contacts ya photos jama nahi karte.\n\n" +
                "• Ads ke liye Google AdMob use hota hai. AdMob ads dikhane, frequency aur fraud rokne ke liye device ka Advertising ID, IP address, approx location aur device info le sakta hai.\n\n" +
                "• EEA / UK users se pehli baar Google ka consent form poochta hai. Settings > Privacy / Ads Consent se faisla badal sakte hain. Phone settings se Advertising ID reset / delete kar sakte hain.\n\n" +
                "• Reward wale ads hamesha aap ki marzi se chalte hain.\n\n" +
                "• Game 13 saal se kam umar ke bachon ke liye nahi banayi gayi.\n\n" +
                "• Google ki policy: policies.google.com/privacy\n" +
                "• Sawaal: Play Store listing par diye gaye developer email par rabta karein.",
                31, Hex("#2C2C54"), TextAnchor.UpperLeft, bodyFont);
            Place(body.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -140f), new Vector2(860f, 1050f));
            MakeButton(card, "Poori Policy (Online)", null, Hex("#3B5BDB"), new Vector2(0.5f, 0f), new Vector2(-215f, 100f), new Vector2(400f, 120f), () =>
            {
                Sfx(sfxClick);
                if (string.IsNullOrEmpty(PrivacyPolicyUrl)) Toast("Online policy link jald aa raha hai.", 2f);
                else Application.OpenURL(PrivacyPolicyUrl);
            });
            MakeButton(card, "Wapas", null, Hex("#27AE60"), new Vector2(0.5f, 0f), new Vector2(215f, 100f), new Vector2(400f, 120f), () => { Sfx(sfxClick); privacyPanel.SetActive(false); });
            privacyPanel.SetActive(false);
        }

        private void BuildDailyPanel(Transform root)
        {
            var card = ModalCard(root, "DailyPanel", new Vector2(860f, 760f), out dailyPanel);
            if (giftIcon != null)
            {
                var g = Panel(card, Color.white, "Gift");
                g.sprite = giftIcon; g.preserveAspect = true;
                Place(g.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -30f), new Vector2(170f, 170f));
            }
            dailyText = MakeText(card, "", 50, Hex("#2C2C54"), TextAnchor.MiddleCenter, headFont);
            Place(dailyText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -210f), new Vector2(800f, 280f));
            MakeButton(card, "Le lo", coinSprite, Hex("#27AE60"), new Vector2(0.5f, 0f), new Vector2(-205f, 110f), new Vector2(380f, 140f), () => ClaimDaily(false));
            MakeButton(card, "2x — Ad dekho", adSprite, Hex("#8E44AD"), new Vector2(0.5f, 0f), new Vector2(205f, 110f), new Vector2(380f, 140f), () => ClaimDaily(true));
            dailyPanel.SetActive(false);
        }

        private void CheckDailyBonus()
        {
            string today = DateTime.Now.ToString("yyyyMMdd");
            if (save.lastDaily == today) return;
            string yesterday = DateTime.Now.AddDays(-1).ToString("yyyyMMdd");
            save.dailyStreak = save.lastDaily == yesterday ? Mathf.Min(save.dailyStreak + 1, 7) : 1;
            dailyAmount = 100 + save.dailyStreak * 100; // Din 1 = Rs 200 ... Din 7 = Rs 800
            dailyText.text = "DAILY BONUS — Din " + save.dailyStreak + "/7\n<size=96><color=#27AE60>Rs " + dailyAmount.ToString("N0") + "</color></size>\n<size=32>Roz aao, bonus badhta jaye!</size>";
            dailyPending = true;
            if (!offlinePanel.activeSelf) { dailyPanel.SetActive(true); dailyPending = false; }
        }

        private void ClaimDaily(bool doubled)
        {
            Sfx(sfxClick);
            Action give = () =>
            {
                int amt = doubled ? dailyAmount * 2 : dailyAmount;
                economy.AddCash(amt);
                save.lastDaily = DateTime.Now.ToString("yyyyMMdd");
                if (save.dailyStreak >= 7) { save.gems += 2; Toast("Daily Bonus: +Rs " + amt.ToString("N0") + " + 2 Gems!", 2.5f); }
                else Toast("Daily Bonus: +Rs " + amt.ToString("N0") + "!", 2.5f);
                dailyPanel.SetActive(false);
                Sfx(sfxCoinsPile);
                SaveGame();
            };
            if (!doubled) { give(); return; }
            AdManager.Instance?.ShowRewardedAd(give, AdNotReady);
        }

        private void RefreshHud()
        {
            if (cashText == null || economy == null) return;
            cashText.text = "Rs " + Mathf.FloorToInt(economy.Cash).ToString("N0");
            if (gemsText != null) gemsText.text = save.gems + " Gems";
            float ips = IdleIncomePerSecond() * BoostMult;
            incomeText.text = "Staff " + staffMembers.Count + " | Pets " + activePets.Count + " | ~Rs " + Mathf.RoundToInt(ips * 60f).ToString("N0") + "/min";
            if (soundImage != null) soundImage.sprite = save.soundOn ? soundOnIcon : soundOffIcon;
            if (soundSettingLabel != null) soundSettingLabel.text = save.soundOn ? "Sound: ON" : "Sound: OFF";
            if (shopPanel != null && shopPanel.activeSelf) RefreshShop();
        }

        private float hudTimer;
        private void UpdateHudTick()
        {
            if (toastTimer > 0f)
            {
                toastTimer -= Time.deltaTime;
                var c = toastText.color; c.a = Mathf.Clamp01(toastTimer * 2f); toastText.color = c;
            }

            int q = CurrentQuest();
            if (q >= 0)
                objectiveText.text = "Quest: <color=#FFD93D>" + questNames[q] + "</color> — inaam Rs " + questRewards[q];
            else if (counterCoins > 0f)
                objectiveText.text = "Cash counter par paise hain — paas jao, collect karo!";
            else if (activePets.Count > 0)
                objectiveText.text = "Pets ki care karo — khana, grooming, bath aur play!";
            else
                objectiveText.text = "Pets aa rahe hain...";

            // Din / raat label + paw sign
            if (dayNightLabel != null)
                dayNightLabel.text = IsNight ? "Raat • 1.5x" : "Din";
            if (pawSign != null)
            {
                var signRend = pawSign.GetComponentInChildren<Renderer>();
                if (signRend != null)
                    signRend.sharedMaterial = Mat(IsNight ? Hex("#FF6EC7") : Hex("#FF9FB2"));
                if (IsNight && save.levels[UpNeonPaw] > 0)
                    pawSign.localScale = Vector3.one * (1f + Mathf.Sin(Time.time * 3f) * 0.04f);
                else
                    pawSign.localScale = Vector3.one;
            }

            // Tutorial step 4 (upgrade hint) — pehle 3 steps ke baad
            if (tutStep == 4) ShowTutorial(4);

            // Panels chhoti/landscape screen par bhi poore dikhen
            var cr = ((RectTransform)canvas.transform).rect;
            foreach (var c in cards)
            {
                float k = Mathf.Min(1f, cr.height * 0.94f / c.sizeDelta.y, cr.width * 0.96f / c.sizeDelta.x);
                c.localScale = Vector3.one * k;
            }

            // Care hint: sab se zaroori pet
            Pet needy = null;
            foreach (var p in activePets)
                if (p.state == PetState.CheckIn) { needy = p; break; }
            if (needy == null)
                foreach (var p in activePets)
                    if (p.state == PetState.WaitingCare) { needy = p; break; }
            if (needy != null)
                careLabel.text = pets[needy.type].name + " ko " + (needy.state == PetState.CheckIn ? "check-in" : StageNames[needy.stage]) + " chahiye — paas jao ya pet par tap karo!";
            else if (counterCoins > 0f)
                careLabel.text = "Cash counter par Rs " + Mathf.RoundToInt(counterCoins).ToString("N0") + " — collect karo!";
            else
                careLabel.text = "";
            boostLabel.text = boostTimer > 0f ? "2x ON\n" + Mathf.CeilToInt(boostTimer) + "s" : "2x Boost\n60 sec";
            bool adReady = AdManager.Instance == null || AdManager.Instance.RewardedReady;
            adBtnLabel.text = adReady ? "Ad Dekho\nRs " + AdCashReward.ToString("N0") : "Ad aa raha\nhai...";

            // Pets / Staff / Khushi bars
            int occupiedBeds = 0;
            foreach (var b in beds) if (b.occupant != null) occupiedBeds++;
            float happySum = 0f;
            foreach (var p in activePets) happySum += (p.hunger + p.cleanliness + p.happiness) / 3f;
            float[] vals = { beds.Count > 0 ? occupiedBeds * 100f / beds.Count : 0f, HiredStaffCount() * 100f / 6f, activePets.Count > 0 ? happySum / activePets.Count : 100f };
            for (int i = 0; i < 3; i++)
            {
                float v = Mathf.Clamp01(vals[i] / 100f);
                barFill[i].rectTransform.anchorMax = new Vector2(v, 1f);
                barFill[i].color = Hex(BarColors[i]);
                barText[i].text = BarNames[i] + " " + Mathf.FloorToInt(vals[i]) + "%";
            }

            // Checkout ke baad double offer
            if (offerTimer > 0f)
            {
                offerTimer -= Time.deltaTime;
                offerText.text = "Kamai Double! +Rs " + offerAmount.ToString("N0") + "\n<size=30>Ad dekho (" + Mathf.CeilToInt(offerTimer) + "s)</size>";
                if (offerTimer <= 0f) offerGo.SetActive(false);
            }

            // Koi panel khula ho to banner chhupa do (policy: banner content ke upar/paas na ho)
            bool modal = shopPanel.activeSelf || offlinePanel.activeSelf || settingsPanel.activeSelf || privacyPanel.activeSelf || dailyPanel.activeSelf;
            if (modal != lastModal && AdManager.Instance != null)
            {
                lastModal = modal;
                if (modal) AdManager.Instance.HideBanner(); else AdManager.Instance.ShowBanner();
            }

            hudTimer += Time.deltaTime;
            if (hudTimer > 0.5f) { hudTimer = 0f; RefreshHud(); }
        }

        private void Toast(string msg, float time = 2.5f)
        {
            if (toastText == null) return;
            toastText.text = msg;
            toastTimer = time;
            toastText.color = Color.white;
        }

        private void Popup(string text, Vector3 worldPos)
        {
            var t = MakeText(canvas.transform, text, 76, Hex("#FFD93D"), TextAnchor.MiddleCenter, headFont);
            t.rectTransform.sizeDelta = new Vector2(600f, 120f);
            var o = t.gameObject.AddComponent<Outline>(); o.effectColor = Hex("#7A4E00"); o.effectDistance = new Vector2(4f, -4f);
            var fp = t.gameObject.AddComponent<FloatingPopup>();
            fp.worldPos = worldPos;
        }
    }

    /// <summary>World-space label hamesha camera ki taraf.</summary>
    public class Billboard : MonoBehaviour
    {
        private void LateUpdate()
        {
            var cam = Camera.main;
            if (cam != null) transform.rotation = cam.transform.rotation;
        }
    }

    /// <summary>"+Rs" popup jo upar uth kar gayab hota hai.</summary>
    public class FloatingPopup : MonoBehaviour
    {
        public Vector3 worldPos;
        private float t;
        private Text text;
        private void Awake() { text = GetComponent<Text>(); }
        private void LateUpdate()
        {
            t += Time.deltaTime;
            var cam = Camera.main;
            if (cam == null) return;
            Vector3 sp = cam.WorldToScreenPoint(worldPos + Vector3.up * t * 2.5f);
            var canvasRt = (RectTransform)transform.parent;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRt, sp, null, out var local);
            ((RectTransform)transform).anchoredPosition = local;
            transform.localScale = Vector3.one * (t < 0.15f ? Mathf.Lerp(0.5f, 1.2f, t / 0.15f) : 1f);
            var c = text.color; c.a = Mathf.Clamp01(1.6f - t); text.color = c;
            if (t > 1.6f) Destroy(gameObject);
        }
    }
}
