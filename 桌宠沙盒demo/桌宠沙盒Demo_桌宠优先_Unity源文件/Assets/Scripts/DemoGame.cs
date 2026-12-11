using System;
using System.Collections.Generic;
using UnityEngine;

public sealed class DemoGame : MonoBehaviour
{
    private const int BaseWidth = 1920;
    private const int BaseHeight = 1080;
    private const int Cell = 32;
    private const int GridColumns = 60;
    private const int BlockedLeftCells = 3;
    private const int BlockedRightCells = 3;
    private const float BlockedTopCells = 2.75f;
    private const int BlockedBottomCells = 2;
    private const int SoilCells = 8;
    private const int GrassCells = 1;
    private const int ExploreEdgeCells = 3;
    private const float DemoMinuteSeconds = 10f;

    private const int MenuX = 1484;
    private const int MenuY = 252;
    private const int MenuW = 362;
    private const int MenuH = 586;

    private static readonly Color Sky = Rgb(207, 232, 235);
    private static readonly Color Soil = Rgb(154, 121, 79);
    private static readonly Color Grass = Rgb(80, 164, 82);
    private static readonly Color Grid = Rgba(213, 126, 111, 80);
    private static readonly Color Orange = Rgb(221, 119, 18);
    private static readonly Color LightOrange = Rgb(255, 218, 139);
    private static readonly Color PanelOrange = Rgb(255, 196, 80);
    private static readonly Color SelectGreen = Rgb(50, 164, 74);
    private static readonly Color RemoveRed = Rgb(185, 48, 18);

    private readonly Dictionary<Vector2Int, PlacedItem> solids = new Dictionary<Vector2Int, PlacedItem>();
    private readonly Dictionary<Vector2Int, PlacedItem> walls = new Dictionary<Vector2Int, PlacedItem>();
    private readonly Dictionary<string, int> inventory = new Dictionary<string, int>();
    private readonly Dictionary<string, ItemDef> itemById = new Dictionary<string, ItemDef>();
    private readonly List<ItemDef> items = new List<ItemDef>();
    private readonly List<PetProfile> pets = new List<PetProfile>();
    private readonly List<SpecialEventDef> specialEvents = new List<SpecialEventDef>();
    private readonly List<Vector2Int> roomRed = new List<Vector2Int>();
    private readonly List<Vector2Int> roomYellow = new List<Vector2Int>();
    private readonly List<Vector2Int> roomProblemCells = new List<Vector2Int>();
    private readonly List<Vector2> petRoute = new List<Vector2>();
    private readonly Dictionary<PetStateType, PetStateBehaviour> petStateBehaviours = new Dictionary<PetStateType, PetStateBehaviour>();
    private RoomInfo[] petRooms = new RoomInfo[0];
    private Vector2[] petRoomCenters = new Vector2[0];
    private float[] petExploreCooldowns = new float[0];
    private float[] petEnergies = new float[0];
    private float[] petCleans = new float[0];
    private float[] petHungers = new float[0];
    private float[] petMoods = new float[0];
    private readonly Stack<WorldSnapshot> undoBuild = new Stack<WorldSnapshot>();
    private readonly Stack<WorldSnapshot> redoBuild = new Stack<WorldSnapshot>();

    private Texture2D pixel;
    private Texture2D checker;
    private GUIStyle label;
    private GUIStyle labelCenter;
    private GUIStyle smallCenter;
    private GUIStyle tinyRight;
    private GUIStyle helpTitle;
    private GUIStyle helpSubtitle;
    private GUIStyle helpSectionTitle;
    private GUIStyle helpBody;
    private GUIStyle helpMeta;
    private GUIStyle helpButtonText;
    private GUIStyle tooltipTitleStyle;
    private GUIStyle tooltipBodyStyle;

    private Rect menuRect = new Rect(MenuX, MenuY, MenuW, MenuH);
    private Rect destinationRect = new Rect(96, 250, 328, 310);
    private Rect recallRect = new Rect(760, 260, 400, 180);
    private Vector2 virtualMouse;
    private Rect screenRect;
    private float scale;

    private bool buildMode;
    private MainMenuMode menuMode = MainMenuMode.Build;
    private Category category = Category.Block;
    private ItemDef selectedItem;
    private string selectedDestination = "";
    private bool draggingMenu;
    private Vector2 menuDragOffset;
    private bool destinationPanel;
    private bool destinationPanelCollapsed;
    private bool draggingDestinationPanel;
    private Vector2 destinationDragOffset;
    private bool recallPanel;
    private bool recallPanelCollapsed;
    private bool roomProbeMode;
    private bool helpPanelOpen;
    private bool helpPanelCollapsed;
    private bool buildMenuCollapsed;
    private bool roomReportCollapsed;
    private bool tutorialPanelCollapsed;
    private int helpPage;
    private string currentBackdropId = "";
    private string toast = "";
    private float toastTimer;
    private float saveCooldown;
    private string tooltipTitle = "";
    private string tooltipBody = "";

    private PetProfile activePet;
    private int activePetIndex;
    private Vector2 petPos = new Vector2(360, 620);
    private Vector2 petTarget;
    private bool draggingPet;
    private Vector2 petDragOffset;
    private Vector2 petDragStart;
    private bool petDragMoved;
    private bool gridPaintStroke;
    private bool gridPaintSnapshotTaken;
    private Vector2Int lastPaintCell = new Vector2Int(int.MinValue, int.MinValue);
    private PetStateType petState = PetStateType.Idle;
    private float petStateTimer;
    private float petBasicTimer;
    private float petIdleDuration = 2f;
    private float petVerticalVelocity;
    private float petLandingImpact;
    private string petBubble = "Basic";
    private float petBubbleTimer;
    private float petEnergy = 100f;
    private float petClean = 100f;
    private float petHunger = 100f;
    private float petMood = 70f;
    private float manualRecoveryGraceTimer;
    private float mouseStillTimer;
    private float mouseResponseCooldown;
    private float autonomousCareCooldown;
    private float worldClockMinutes = 8f * 60f;
    private Vector2 lastVirtualMouse;
    private Vector2 previousVirtualMouse;
    private bool pointerInitialized;
    private float mouseSpeed;
    private float scareCooldown;
    private float heartTimer;
    private float petHoverTimer;
    private float lastPetClickTime = -10f;
    private string activeFurnitureId = "";
    private int petRouteIndex;
    private bool petRouteBlocked;
    private bool activeDoorAssigned;
    private bool activeDoorOpen;
    private bool activeDoorOpenLeft;
    private Vector2Int activeDoorOrigin;
    private float activeDoorCloseTimer;
    private bool toyAimMode;
    private bool toyActive;
    private Vector2 toyPos;
    private float toySpin;
    private float playerIdleTimer;
    private float petTapTimer;
    private int petTapCount;

    private bool exploring;
    private float exploreTimer;
    private float exploreDuration;
    private int explorationSide;
    private string exploreDestination = "";
    private bool specialRolled;
    private SpecialEventDef pendingSpecialEvent;
    private float exploreCooldown;
    private float lastExploreDuration;
    private int exploringPetIndex = -1;
    private bool exploredOnce;
    private bool rewardClaimedOnce;
    private string lastRewardTitle = "";
    private string lastRewardBody = "";
    private SpecialEventDef lastRewardEvent;
    private float rewardCardTimer;

    private RoomInfo lastRoom = RoomInfo.None;
    private bool roomReportVisible;
    private bool roomReportClosed;
    private bool roomReportDoor;
    private bool roomReportSize;
    private bool roomReportWalls;
    private bool roomReportLight;
    private bool roomReportComfort;
    private bool roomReportStanding;
    private int roomReportSizeValue;
    private string roomReportMessage = "";
    private bool dailyTasksCollapsed;
    private float comfortBehaviorCooldown;
    private bool storyIntroDone;
    private float storyIntroTimer;
    private bool[] petUnlocked = new bool[0];
    private string storyNoticeTitle = "";
    private string storyNoticeBody = "";
    private float storyNoticeTimer;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        if (FindAnyObjectByType<DemoGame>() == null)
        {
            new GameObject("Desktop Pet Sandbox Config Demo").AddComponent<DemoGame>();
        }
    }

    private void Awake()
    {
        Application.targetFrameRate = 60;
        pixel = MakePixel(Color.white);
        checker = MakeChecker();
        BuildConfig();
        EnsurePetRuntimeArrays();
        BuildPetStateMachine();
        BuildGround();
        LoadWorld();
        storyIntroDone = PlayerPrefs.GetInt("DPSD.StoryIntroDone", 0) == 1;
        helpPanelOpen = storyIntroDone && PlayerPrefs.GetInt("DPSD.HelpSeen", 0) == 0;
        LoadPetUnlocks();
        activePetIndex = Mathf.Clamp(PlayerPrefs.GetInt("DPSD.ActivePetIndex", 0), 0, pets.Count - 1);
        if (!IsPetUnlocked(activePetIndex)) activePetIndex = 0;
        activePet = pets[activePetIndex];
        LoadActivePetStats();
        dailyTasksCollapsed = PlayerPrefs.GetInt("DPSD.TodayCollapsed", 0) == 1;
        petPos = new Vector2(petPos.x, SurfaceCenterYAt(petPos.x));
        if (!storyIntroDone)
        {
            buildMode = false;
            petPos = new Vector2(BaseWidth * 0.5f, 160);
            petBubble = "???";
            petBubbleTimer = 10f;
        }
        ChangePetState(PetStateType.Idle, "Idle");
    }

    private void Update()
    {
        UpdateVirtualMouseFromInput();
        UpdatePointerInteractions(Time.deltaTime);
        storyNoticeTimer = Mathf.Max(0f, storyNoticeTimer - Time.deltaTime);

        if (!storyIntroDone)
        {
            UpdateStoryIntro(Time.deltaTime);
            if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return) || Input.GetMouseButtonDown(0))
            {
                CompleteStoryIntro();
            }
            return;
        }

        if (Input.GetKeyDown(KeyCode.F8) && !destinationPanel && !recallPanel)
        {
            SetBuildMode(!buildMode);
        }

        if (Input.GetKeyDown(KeyCode.Escape))
        {
            destinationPanel = false;
            recallPanel = false;
            CloseHelpPanel(false);
            SetBuildMode(false);
        }

        if (buildMode && Input.GetKeyDown(KeyCode.Alpha1)) category = Category.Block;
        if (buildMode && Input.GetKeyDown(KeyCode.Alpha2)) category = Category.Furniture;
        if (buildMode && Input.GetKeyDown(KeyCode.Alpha3)) category = Category.Wall;
        if (buildMode && Input.GetKeyDown(KeyCode.Alpha4)) category = Category.Background;
        if (buildMode && Input.GetKeyDown(KeyCode.Alpha5)) category = Category.Consumable;
        if (buildMode && Input.GetKeyDown(KeyCode.Alpha6)) category = Category.House;
        if (buildMode && Input.GetKey(KeyCode.LeftControl) && Input.GetKeyDown(KeyCode.Z)) UndoBuildAction();
        if (buildMode && Input.GetKey(KeyCode.LeftControl) && Input.GetKeyDown(KeyCode.Y)) RedoBuildAction();

        toastTimer = Mathf.Max(0f, toastTimer - Time.deltaTime);
        rewardCardTimer = Mathf.Max(0f, rewardCardTimer - Time.deltaTime);
        UpdatePetCooldowns(Time.deltaTime);
        scareCooldown = Mathf.Max(0f, scareCooldown - Time.deltaTime);
        heartTimer = Mathf.Max(0f, heartTimer - Time.deltaTime);
        comfortBehaviorCooldown = Mathf.Max(0f, comfortBehaviorCooldown - Time.deltaTime);
        mouseResponseCooldown = Mathf.Max(0f, mouseResponseCooldown - Time.deltaTime);
        autonomousCareCooldown = Mathf.Max(0f, autonomousCareCooldown - Time.deltaTime);
        worldClockMinutes += Time.deltaTime * 2.5f;
        toySpin += Time.deltaTime * 7f;
        playerIdleTimer += Time.deltaTime;

        if (saveCooldown > 0f)
        {
            saveCooldown -= Time.deltaTime;
            if (saveCooldown <= 0f)
            {
                SaveWorld();
            }
        }

        UpdateMouseIdle(Time.deltaTime);
        UpdateDoorState(Time.deltaTime);
        UpdatePetStateMachine(Time.deltaTime);
    }

    private void OnGUI()
    {
        if (label == null)
        {
            BuildStyles();
        }

        PrepareVirtualCanvas();
        GUI.matrix = Matrix4x4.TRS(new Vector3(screenRect.x, screenRect.y, 0), Quaternion.identity, new Vector3(scale, scale, 1));
        ClearTooltip();

        DrawScene();
        DrawPlacedItems();
        DrawPet();
        DrawBuildGhost();
        DrawTopHud();
        DrawPetSelector();

        if (buildMode)
        {
            DrawDailyTasks();
            DrawRoomReport();
        }
        else
        {
            DrawDesktopPetPanel();
        }

        if (buildMode)
        {
            DrawBuildMenu();
            DrawExploreEdgeMask();
        }

        if (destinationPanel) DrawDestinationPanel();
        if (recallPanel) DrawRecallPanel();
        DrawToyButton();
        DrawHelpButton();
        if (helpPanelOpen) DrawHelpPanel();
        DrawToy();
        DrawExploringPetIcon();
        DrawRewardCard();
        if (buildMode) DrawTutorialGuide();
        DrawStoryNotice();
        if (!storyIntroDone) DrawStoryIntro();
        DrawToast();
        DrawTooltip();

        HandleInput(Event.current);
    }

    private void BuildConfig()
    {
        items.Clear();
        itemById.Clear();
        inventory.Clear();
        pets.Clear();
        specialEvents.Clear();

        AddItem("0101", Category.Block, "Wood Block", 999, "1;1", 1, "0", 1, Tag.Forest, Cost("0103", 1, "0105", 1));
        AddItem("0102", Category.Block, "Wood Platform", 999, "1;1", 2, "0", 1, Tag.Forest, Cost("0101", 1));
        AddItem("0103", Category.Block, "Dirt Block", 999, "1;1", 1, "0", 1, Tag.Cave, Cost("0103", 1, "0105", 1));
        AddItem("0104", Category.Block, "Ceramic Platform", 999, "1;1", 2, "0", 1, Tag.Cave, Cost("0101", 1));
        AddItem("0105", Category.Block, "Stone Block", 999, "1;1", 1, "0", 1, Tag.Cliff, Cost("0103", 1, "0105", 1));
        AddItem("0106", Category.Block, "Stone Platform", 999, "1;1", 2, "0", 1, Tag.Cliff, Cost("0101", 1));

        AddItem("0201", Category.Furniture, "Wood Door Closed", 99, "1;3", 1, "2", 3, Tag.Forest, Cost("0101", 3));
        AddItem("0202", Category.Furniture, "Wood Door Open", 99, "2;3", 0, "2", 3, Tag.Forest, null);
        AddItem("0203", Category.Furniture, "Wood Torch", 999, "1;1", 0, "1;2;4", 1, Tag.Forest, Cost("0101", 1));
        AddItem("0204", Category.Furniture, "Wood Table", 99, "3;2", 2, "2", 3, Tag.Forest, Cost("0101", 5));
        AddItem("0205", Category.Furniture, "Wood Chair", 99, "1;2", 0, "2", 2, Tag.Forest, Cost("0101", 3));
        AddItem("0206", Category.Furniture, "Wood Hanging Lamp", 99, "3;2", 0, "3", 5, Tag.Forest, Cost("0101", 5, "0203", 1));
        AddItem("0207", Category.Furniture, "Wood Bed", 99, "4;2", 0, "2", 10, Tag.Forest, Cost("0101", 10));
        AddItem("0208", Category.Furniture, "Wood Bowl", 99, "1;1", 0, "2", 3, Tag.Forest, Cost("0101", 3));
        AddItem("0209", Category.Furniture, "Wood Sofa", 99, "3;2", 0, "2", 10, Tag.Forest, Cost("0101", 10));
        AddItem("0210", Category.Furniture, "Wood Wash Tub", 99, "2;1", 0, "2", 4, Tag.Forest, Cost("0101", 4, "0501", 1));

        AddSet("02", "Ceramic", Tag.Cave, "0101");
        AddSet("02", "Stone", Tag.Cliff, "0101", 20);

        AddItem("0301", Category.Wall, "Wood Wall", 999, "1;1", 0, "0", 1, Tag.Forest, Cost("0101", 1));
        AddItem("0302", Category.Wall, "Ceramic Wall", 999, "1;1", 0, "0", 1, Tag.Cave, Cost("0101", 1));
        AddItem("0303", Category.Wall, "Stone Wall", 999, "1;1", 0, "0", 1, Tag.Cliff, Cost("0101", 1));

        AddItem("0401", Category.Background, "Forest Backdrop", 1, "0", 0, "", 0, Tag.None, Cost("0101", 100, "0103", 100, "0105", 100));
        AddItem("0402", Category.Background, "Cave Backdrop", 1, "0", 0, "", 0, Tag.None, Cost("0101", 100, "0103", 100, "0105", 100));
        AddItem("0403", Category.Background, "Cliff Backdrop", 1, "0", 0, "", 0, Tag.None, Cost("0101", 100, "0103", 100, "0105", 100));
        AddItem("0501", Category.Consumable, "Water Fee", 100, "0", 0, "", 0, Tag.None, Cost("0101", 1));
        AddItem("0502", Category.Consumable, "Electric Fee", 100, "0", 0, "", 0, Tag.None, Cost("0101", 1));
        AddItem("0503", Category.Consumable, "Pet Food", 100, "0", 0, "", 0, Tag.None, Cost("0101", 1));

        foreach (ItemDef item in items)
        {
            inventory[item.Id] = 0;
        }

        inventory["0101"] = 35;
        inventory["0103"] = 35;
        inventory["0105"] = 35;
        inventory["0501"] = 100;
        inventory["0502"] = 100;
        inventory["0503"] = 100;
        inventory["0301"] = 40;
        inventory["0201"] = 2;
        inventory["0203"] = 2;
        inventory["0204"] = 1;
        inventory["0207"] = 1;
        inventory["0208"] = 1;
        inventory["0210"] = 1;

                pets.Add(new PetProfile("001", "\u62a4\u4e3b\u72ac", Tag.Forest, Tag.Cave, Tag.None));
                pets.Add(new PetProfile("002", "\u5c0f\u5730\u9f20", Tag.Cave, Tag.Cliff, Tag.Cave));
                pets.Add(new PetProfile("003", "\u96ea\u7ed2\u9e1f", Tag.Cliff, Tag.Forest, Tag.Cliff));

        AddSpecial("001", Tag.Forest, StatType.Energy, 100, "Forest Sun", "{0}\u5728\u68ee\u6797\u91cc\u6652\u4e86\u4f1a\u513f\u592a\u9633\uff0c\u7cbe\u529b\u66f4\u5145\u6c9b\u4e86\uff01", "\u7cbe\u529b\u56de\u6ee1");
        AddSpecial("001", Tag.Cave, StatType.Clean, -30, "Muddy Cave", "\u6d1e\u7a74\u91cc\u6ee1\u662f\u6ce5\u571f\uff0c{0}\u8eab\u4e0a\u66f4\u810f\u4e86\uff01", "\u6e05\u6d01\u5ea6 -30");
        AddSpecial("001", Tag.Cliff, StatType.Energy, -30, "High Cliff", "\u5ced\u58c1\u592a\u9ad8\u4e86\uff0c{0}\u8d39\u5c3d\u7cbe\u529b\uff0c\u600e\u4e48\u4e5f\u4e0a\u4e0d\u53bb\u3002", "\u7cbe\u529b\u503c -30");
        AddSpecial("002", Tag.Forest, StatType.Clean, -30, "Pond Trouble", "{0}\u6389\u8fdb\u5c0f\u6c60\u5858\u4e86\uff0c\u8d39\u4e86\u597d\u5927\u52b2\u624d\u6e38\u56de\u5cb8\u8fb9\u3002", "\u6e05\u6d01\u5ea6 -30");
        AddSpecial("002", Tag.Cave, StatType.Hunger, 100, "Cave Mushrooms", "{0}\u5728\u6d1e\u7a74\u627e\u4e86\u4e9b\u8611\u83c7\u5403\uff0c\u597d\u6491\uff01", "\u9965\u997f\u503c\u56de\u6ee1");
        AddSpecial("002", Tag.Cliff, StatType.Energy, -30, "High Cliff", "\u5ced\u58c1\u592a\u9ad8\u4e86\uff0c{0}\u8d39\u5c3d\u7cbe\u529b\uff0c\u600e\u4e48\u4e5f\u4e0a\u4e0d\u53bb\u3002", "\u7cbe\u529b\u503c -30");
        AddSpecial("003", Tag.Forest, StatType.Energy, -30, "Lost Woods", "\u68ee\u6797\u91cc\u7684\u6811\u53c8\u9ad8\u53c8\u5bc6\uff0c{0}\u8ff7\u8def\u4e86\u597d\u4e00\u4f1a\u513f\u3002", "\u7cbe\u529b\u503c -30");
        AddSpecial("003", Tag.Cave, StatType.Clean, -30, "Muddy Cave", "\u6d1e\u7a74\u91cc\u6ee1\u662f\u6ce5\u571f\uff0c{0}\u8eab\u4e0a\u66f4\u810f\u4e86\uff01", "\u6e05\u6d01\u5ea6 -30");
        AddSpecial("003", Tag.Cliff, StatType.Clean, 100, "Cliff Spring", "\u5ced\u58c1\u4e0a\u6709\u4e00\u5904\u5c71\u6cc9\uff0c{0}\u7528\u6cc9\u6c34\u6d17\u4e86\u4e2a\u6fa1\u3002", "\u6e05\u6d01\u5ea6\u56de\u6ee1");
    }

    private void AddSet(string categoryPrefix, string name, Tag tag, string costId, int idOffset = 10)
    {
        int baseId = tag == Tag.Cave ? 211 : 221;
        AddItem(baseId.ToString("0000"), Category.Furniture, name + " Door Closed", 99, "1;3", 1, "2", 3, tag, Cost("0101", 3));
        AddItem((baseId + 1).ToString("0000"), Category.Furniture, name + " Door Open", 99, "2;3", 0, "2", 3, tag, null);
        AddItem((baseId + 2).ToString("0000"), Category.Furniture, name + " Torch", 999, "1;1", 0, "1;2;4", 1, tag, Cost("0101", 1));
        AddItem((baseId + 3).ToString("0000"), Category.Furniture, name + " Table", 99, "3;2", 2, "2", 3, tag, Cost("0101", 5));
        AddItem((baseId + 4).ToString("0000"), Category.Furniture, name + " Chair", 99, "1;2", 0, "2", 2, tag, Cost("0101", 3));
        AddItem((baseId + 5).ToString("0000"), Category.Furniture, name + " Hanging Lamp", 99, "3;2", 0, "3", 5, tag, Cost("0101", 5, "0203", 1));
        AddItem((baseId + 6).ToString("0000"), Category.Furniture, name + " Bed", 99, "4;2", 0, "2", 10, tag, Cost("0101", 10));
        AddItem((baseId + 7).ToString("0000"), Category.Furniture, name + " Bowl", 99, "1;1", 0, "2", 3, tag, Cost("0101", 3));
        AddItem((baseId + 8).ToString("0000"), Category.Furniture, name + " Sofa", 99, "3;2", 0, "2", 10, tag, Cost("0101", 10));
        AddItem((baseId + 9).ToString("0000"), Category.Furniture, name + " Wash Tub", 99, "2;1", 0, "2", 4, tag, Cost("0101", 4, "0501", 1));
    }

    private CostDef Cost(string id1, int n1, string id2 = "", int n2 = 0, string id3 = "", int n3 = 0)
    {
        CostDef cost = new CostDef();
        cost.Add(id1, n1);
        if (!string.IsNullOrEmpty(id2)) cost.Add(id2, n2);
        if (!string.IsNullOrEmpty(id3)) cost.Add(id3, n3);
        return cost;
    }

    private void AddItem(string id, Category category, string name, int stack, string size, int collision, string support, int comfort, Tag comfortTag, CostDef cost)
    {
        Vector2Int parsedSize = ParseSize(size);
        ItemDef item = new ItemDef(id, category, name, stack, parsedSize, collision, support, comfort, comfortTag, cost);
        items.Add(item);
        itemById[id] = item;
    }

    private void AddSpecial(string petId, Tag area, StatType stat, int value, string title, string text, string effectText)
    {
        specialEvents.Add(new SpecialEventDef(petId, area, stat, value, title, text, effectText));
    }

    private void EnsurePetRuntimeArrays()
    {
        if (petRooms == null || petRooms.Length != pets.Count)
        {
            petRooms = new RoomInfo[pets.Count];
            for (int i = 0; i < petRooms.Length; i++) petRooms[i] = RoomInfo.None;
        }

        if (petRoomCenters == null || petRoomCenters.Length != pets.Count)
        {
            petRoomCenters = new Vector2[pets.Count];
        }

        if (petExploreCooldowns == null || petExploreCooldowns.Length != pets.Count)
        {
            petExploreCooldowns = new float[pets.Count];
        }

        EnsurePetStatArray(ref petEnergies, 100f);
        EnsurePetStatArray(ref petCleans, 100f);
        EnsurePetStatArray(ref petHungers, 100f);
        EnsurePetStatArray(ref petMoods, 70f);
    }

    private void EnsurePetStatArray(ref float[] values, float initialValue)
    {
        if (values != null && values.Length == pets.Count) return;
        float[] previous = values;
        values = new float[pets.Count];
        for (int i = 0; i < values.Length; i++)
        {
            values[i] = previous != null && i < previous.Length ? previous[i] : initialValue;
        }
    }

    private void UpdatePetCooldowns(float dt)
    {
        EnsurePetRuntimeArrays();
        for (int i = 0; i < petExploreCooldowns.Length; i++)
        {
            petExploreCooldowns[i] = Mathf.Max(0f, petExploreCooldowns[i] - dt);
        }
        exploreCooldown = ActiveExploreCooldown();
    }

    private float ActiveExploreCooldown()
    {
        EnsurePetRuntimeArrays();
        if (activePetIndex < 0 || activePetIndex >= petExploreCooldowns.Length) return 0f;
        return petExploreCooldowns[activePetIndex];
    }

    private void BuildGround()
    {
        ItemDef soil = itemById["0103"];
        ItemDef grass = itemById["0101"];
        for (int x = 0; x < GridColumns; x++)
        {
            for (int y = 0; y < BlockedBottomCells + SoilCells; y++)
            {
                solids[new Vector2Int(x, y)] = new PlacedItem(soil, true);
            }

            solids[new Vector2Int(x, BlockedBottomCells + SoilCells)] = new PlacedItem(grass, true);
        }
    }

    private void DrawScene()
    {
        DrawRect(new Rect(0, 0, BaseWidth, BaseHeight), Sky);
        DrawBackdropTint();
        int grassTop = BaseHeight - (BlockedBottomCells + SoilCells + GrassCells) * Cell;
        int soilTop = BaseHeight - (BlockedBottomCells + SoilCells) * Cell;
        DrawRect(new Rect(0, grassTop, BaseWidth, GrassCells * Cell), Grass);
        DrawRect(new Rect(0, soilTop, BaseWidth, (BlockedBottomCells + SoilCells) * Cell), Soil);
        if (buildMode) DrawGrid();

        if (buildMode)
        {
            DrawRect(new Rect(0, 0, BlockedLeftCells * Cell, BaseHeight), Rgba(255, 255, 255, 34));
            DrawRect(new Rect(BaseWidth - BlockedRightCells * Cell, 0, BlockedRightCells * Cell, BaseHeight), Rgba(255, 255, 255, 34));
            DrawRect(new Rect(0, 0, BaseWidth, BlockedTopCells * Cell), Rgba(255, 255, 255, 34));
        }
    }

    private void DrawBackdropTint()
    {
        if (currentBackdropId == "0401") DrawRect(new Rect(0, 0, BaseWidth, BaseHeight), Rgba(91, 178, 126, 36));
        if (currentBackdropId == "0402") DrawRect(new Rect(0, 0, BaseWidth, BaseHeight), Rgba(92, 88, 115, 46));
        if (currentBackdropId == "0403") DrawRect(new Rect(0, 0, BaseWidth, BaseHeight), Rgba(190, 164, 110, 42));
    }

    private void DrawGrid()
    {
        for (int x = 0; x <= BaseWidth; x += Cell) DrawRect(new Rect(x, 0, 1, BaseHeight), Grid);
        for (int y = 0; y <= BaseHeight; y += Cell) DrawRect(new Rect(0, y, BaseWidth, 1), Grid);
    }

    private void DrawPlacedItems()
    {
        foreach (var pair in walls)
        {
            DrawItemShape(CellRect(pair.Key, pair.Value.Def.Size), pair.Value.Def, false, 0.72f);
        }

        foreach (var pair in solids)
        {
            if (pair.Value.SystemGenerated) continue;
            if (pair.Value.Def.IsDoor && IsDoorOpen(pair.Key) && itemById.TryGetValue((int.Parse(pair.Value.Def.Id) + 1).ToString("0000"), out ItemDef openDoor))
            {
                Vector2Int drawOrigin = activeDoorOpenLeft ? pair.Key + Vector2Int.left : pair.Key;
                DrawItemShape(CellRect(drawOrigin, openDoor.Size), openDoor, false, 1f);
            }
            else
            {
                DrawItemShape(CellRect(pair.Key, pair.Value.Def.Size), pair.Value.Def, false, 1f);
            }
        }

        foreach (var cell in roomRed) DrawRect(CellRect(cell, Vector2Int.one), Rgba(60, 190, 90, 42));
        foreach (var cell in roomYellow) DrawRect(CellRect(cell, Vector2Int.one), Rgba(255, 220, 0, 90));
        foreach (var cell in roomProblemCells)
        {
            Rect r = CellRect(cell, Vector2Int.one);
            DrawRect(r, Rgba(255, 40, 24, 92));
            DrawBorder(r, Rgba(170, 20, 12, 190), 2);
        }
    }

    private void DrawPet()
    {
        if (petState == PetStateType.HangOut || petState == PetStateType.Back) return;

        float drawX = petPos.x;
        float drawY = petPos.y;
        float scaleX = 1f;
        float scaleY = 1f;
        if (petState == PetStateType.Dance)
        {
            drawX += Mathf.Sin(petStateTimer * 20f) * 8f;
            drawY -= Mathf.Abs(Mathf.Sin(petStateTimer * 14f)) * 10f;
        }
        if (activePet.Id == "003" && (petState == PetStateType.Walk || petState == PetStateType.Move || petState == PetStateType.MouseApproach || petState == PetStateType.ToyChase))
        {
            drawY -= 10f + Mathf.Abs(Mathf.Sin(petStateTimer * 9f)) * 8f;
        }
        if (activePet.Id == "002" && (petState == PetStateType.Walk || petState == PetStateType.Move))
        {
            scaleY *= 0.92f;
            drawY += 4f;
        }
        if (petState == PetStateType.LandingBounce)
        {
            float t = Mathf.Clamp01(petStateTimer / 0.52f);
            float squash = Mathf.Sin(Mathf.Clamp01(t / 0.22f) * Mathf.PI);
            float rebound = Mathf.Sin(Mathf.Clamp01((t - 0.18f) / 0.34f) * Mathf.PI);
            float strength = Mathf.Clamp01(petLandingImpact / 900f);
            scaleX = 1f + 0.34f * squash * strength - 0.12f * rebound * strength;
            scaleY = 1f - 0.28f * squash * strength + 0.18f * rebound * strength;
            drawY -= 20f * rebound * strength;
        }
        if (petState == PetStateType.Rest)
        {
            scaleX *= 1.26f;
            scaleY *= 0.58f;
            drawY += 18f;
        }
        else if (petState == PetStateType.Eat)
        {
            float chew = Mathf.Abs(Mathf.Sin(petStateTimer * 8f));
            scaleX *= 1.04f + chew * 0.04f;
            scaleY *= 0.90f - chew * 0.03f;
            drawY += 6f + chew * 3f;
        }
        else if (petState == PetStateType.Shower)
        {
            float scrub = Mathf.Sin(petStateTimer * 12f);
            drawX += scrub * 5f;
            scaleX *= 1f + Mathf.Abs(scrub) * 0.08f;
            scaleY *= 1f - Mathf.Abs(scrub) * 0.05f;
        }

        Color fur = PetStateColor();
        Color furDark = Darken(fur, 0.72f);
        Color furLight = Lighten(fur, 1.14f);

        Rect body = DrawPetShape(drawX, drawY, scaleX, scaleY, fur, furDark, furLight);
        DrawActivityPose(body, drawX, drawY, fur, furDark);

        if (petState == PetStateType.Tired)
        {
            GUI.Label(new Rect(drawX + 24, drawY - 70, 54, 24), "Zzz", smallCenter);
        }

        if (petState == PetStateType.Hungry)
        {
            DrawRect(new Rect(drawX + 28, drawY - 58, 22, 14), Rgb(238, 170, 86));
            DrawRect(new Rect(drawX + 34, drawY - 66, 10, 8), Rgb(110, 176, 86));
            DrawBorder(new Rect(drawX + 28, drawY - 58, 22, 14), Rgb(133, 82, 28), 2);
        }

        if (petState == PetStateType.Dirty)
        {
            DrawRect(new Rect(body.x + body.width * 0.2f, body.y + body.height * 0.35f, 7, 7), Rgba(88, 64, 36, 180));
            DrawRect(new Rect(body.x + body.width * 0.55f, body.y + body.height * 0.5f, 8, 6), Rgba(88, 64, 36, 160));
            DrawRect(new Rect(body.x + body.width * 0.38f, body.y + body.height * 0.18f, 5, 5), Rgba(88, 64, 36, 150));
        }

        if (petState == PetStateType.Award)
        {
            DrawRect(new Rect(body.x - 16, body.y + 15, 18, 24), Rgb(118, 82, 48));
            DrawBorder(new Rect(body.x - 16, body.y + 15, 18, 24), Rgb(76, 48, 28), 2);
        }

        if (petState == PetStateType.LandingBounce && petStateTimer < 0.22f)
        {
            float a = 1f - petStateTimer / 0.22f;
            DrawRect(new Rect(petPos.x - 38, petPos.y + 28, 18, 4), Rgba(120, 70, 20, Mathf.RoundToInt(160 * a)));
            DrawRect(new Rect(petPos.x + 20, petPos.y + 28, 18, 4), Rgba(120, 70, 20, Mathf.RoundToInt(160 * a)));
        }

        if (petState == PetStateType.Award)
        {
            DrawRect(new Rect(petPos.x - 7, drawY - 58, 14, 23), Rgb(255, 233, 72));
            DrawRect(new Rect(petPos.x - 4, drawY - 31, 8, 5), Rgb(255, 233, 72));
            GUI.Label(new Rect(petPos.x - 72, drawY - 88, 144, 24), "\u70b9\u51fb\u5956\u52b1\u5305", smallCenter);
        }

        if (heartTimer > 0f)
        {
            float heartAlpha = Mathf.Clamp01(heartTimer);
            DrawRect(new Rect(petPos.x - 26, drawY - 58 - heartTimer * 8f, 10, 10), Rgba(238, 82, 120, Mathf.RoundToInt(220 * heartAlpha)));
            DrawRect(new Rect(petPos.x + 18, drawY - 66 - heartTimer * 10f, 8, 8), Rgba(238, 82, 120, Mathf.RoundToInt(190 * heartAlpha)));
        }

        if (petState == PetStateType.Happy)
        {
            float pulse = Mathf.Abs(Mathf.Sin(petStateTimer * 7f));
            DrawRect(new Rect(drawX - 46, drawY - 58 - pulse * 10f, 8, 8), Rgba(255, 226, 70, 190));
            DrawRect(new Rect(drawX + 38, drawY - 62 - pulse * 8f, 7, 7), Rgba(255, 226, 70, 170));
        }

        if (petState == PetStateType.Scared)
        {
            GUI.Label(new Rect(drawX - 16, drawY - 72, 32, 32), "!", labelCenter);
        }

        if (petState == PetStateType.LookUp)
        {
            GUI.Label(new Rect(drawX - 18, drawY - 74, 36, 30), "?", labelCenter);
        }

        if (petState == PetStateType.Idea)
        {
            DrawRect(new Rect(drawX - 9, drawY - 76, 18, 18), Rgb(255, 226, 70));
            DrawRect(new Rect(drawX - 5, drawY - 58, 10, 5), Rgb(130, 88, 36));
            DrawBorder(new Rect(drawX - 9, drawY - 76, 18, 18), Rgb(160, 104, 28), 2);
        }

        if (petState == PetStateType.Annoyed)
        {
            GUI.Label(new Rect(drawX - 22, drawY - 74, 44, 30), "...", labelCenter);
        }

        if (petState == PetStateType.Dizzy)
        {
            GUI.Label(new Rect(drawX - 22, drawY - 74, 44, 30), "@@", labelCenter);
        }

        if (petState == PetStateType.Wave)
        {
                        GUI.Label(new Rect(drawX + 18, drawY - 72, 48, 28), "Hi", smallCenter);
        }

        if (petState == PetStateType.Dance)
        {
                        GUI.Label(new Rect(drawX - 64, drawY - 76, 42, 28), "*", labelCenter);
                        GUI.Label(new Rect(drawX + 30, drawY - 70, 42, 28), "*", labelCenter);
        }

        if (petState == PetStateType.UseFurniture || petState == PetStateType.Rest || petState == PetStateType.Eat || petState == PetStateType.Shower)
        {
            DrawFurnitureEffect(drawY);
        }

        if (petBubbleTimer > 0f || petState == PetStateType.Hungry || petState == PetStateType.Dirty || petState == PetStateType.Tired)
        {
            Rect bubble = PetBubbleRect(drawY);
            DrawRect(bubble, Rgba(255, 246, 212, 235));
            DrawBorder(bubble, Orange, 2);
            GUI.Label(bubble, petBubble, smallCenter);
        }

        DrawPetStatBar(new Rect(petPos.x - 54, petPos.y + 36, 108, 10), "\u7cbe", petEnergy, Rgb(83, 141, 214), petState == PetStateType.Rest);
        DrawPetStatBar(new Rect(petPos.x - 54, petPos.y + 50, 108, 10), "\u6d01", petClean, Rgb(75, 180, 167), petState == PetStateType.Shower);
        DrawPetStatBar(new Rect(petPos.x - 54, petPos.y + 64, 108, 10), "\u9971", petHunger, Rgb(232, 142, 57), petState == PetStateType.Eat);
    }

    private void DrawActivityPose(Rect body, float drawX, float drawY, Color fur, Color furDark)
    {
        if (petState == PetStateType.Rest)
        {
            DrawRect(new Rect(drawX - 15, drawY - 27, 11, 7), fur);
            DrawRect(new Rect(drawX + 4, drawY - 27, 11, 7), fur);
            DrawRect(new Rect(drawX - 13, drawY - 24, 8, 2), furDark);
            DrawRect(new Rect(drawX + 6, drawY - 24, 8, 2), furDark);
            DrawRect(new Rect(body.x - 3, body.y + body.height * 0.52f, body.width + 6, body.height * 0.42f), Rgba(108, 151, 207, 215));
            DrawRect(new Rect(body.x - 3, body.y + body.height * 0.52f, body.width + 6, 4), Rgba(222, 238, 255, 220));
        }
        else if (petState == PetStateType.Eat)
        {
            float crumb = Mathf.Repeat(petStateTimer * 18f, 18f);
            DrawRect(new Rect(drawX - 22 - crumb * 0.25f, drawY - 12 + crumb * 0.18f, 4, 4), Rgb(238, 176, 86));
            DrawRect(new Rect(drawX + 19 + crumb * 0.18f, drawY - 8 + crumb * 0.12f, 3, 3), Rgb(238, 176, 86));
            DrawRect(new Rect(drawX - 17, drawY + 8, 34, 10), Rgb(163, 103, 43));
            DrawRect(new Rect(drawX - 13, drawY + 5, 26, 7), Rgb(239, 180, 88));
        }
        else if (petState == PetStateType.Shower)
        {
            DrawRect(new Rect(body.x - 7, body.y + body.height * 0.48f, body.width + 14, body.height * 0.52f + 8), Rgba(91, 177, 201, 210));
            DrawRect(new Rect(body.x - 9, body.y + body.height * 0.46f, body.width + 18, 6), Rgba(212, 245, 250, 235));
            float bubble = Mathf.Abs(Mathf.Sin(petStateTimer * 5f));
            DrawRect(new Rect(drawX - 29, drawY - 42 - bubble * 10f, 9, 9), Rgba(224, 250, 255, 210));
            DrawRect(new Rect(drawX + 22, drawY - 54 - bubble * 7f, 12, 12), Rgba(224, 250, 255, 190));
            DrawRect(new Rect(drawX + 34, drawY - 30 - bubble * 13f, 7, 7), Rgba(224, 250, 255, 175));
        }
    }

    private Rect DrawPetShape(float drawX, float drawY, float scaleX, float scaleY, Color fur, Color furDark, Color furLight)
    {
        if (activePet.Id == "002") return DrawMoleShape(drawX, drawY, scaleX, scaleY, fur, furDark, furLight);
        if (activePet.Id == "003") return DrawBirdShape(drawX, drawY, scaleX, scaleY, fur, furDark, furLight);
        return DrawDogShape(drawX, drawY, scaleX, scaleY, fur, furDark, furLight);
    }

    private Rect PetBubbleRect(float drawY)
    {
        const float width = 152f;
        const float height = 30f;
        float x = Mathf.Clamp(petPos.x - width * 0.5f, 8f, BaseWidth - width - 8f);
        bool furnitureStatusVisible = petState == PetStateType.Rest || petState == PetStateType.Eat ||
            petState == PetStateType.Shower || petState == PetStateType.UseFurniture;
        float y = drawY - (furnitureStatusVisible ? 166f : 128f);
        if (y < 8f)
        {
            x = Mathf.Clamp(petPos.x + 42f, 8f, BaseWidth - width - 8f);
            y = Mathf.Clamp(drawY - 78f, 8f, BaseHeight - height - 8f);
        }
        return new Rect(x, y, width, height);
    }

    private Rect DrawDogShape(float drawX, float drawY, float scaleX, float scaleY, Color fur, Color furDark, Color furLight)
    {
        Rect body = new Rect(drawX - 20f * scaleX, drawY - 20f * scaleY, 40f * scaleX, 40f * scaleY);
        Rect head = new Rect(drawX - 22f * scaleX, drawY - 54f * scaleY, 44f * scaleX, 38f * scaleY);
        DrawRect(new Rect(drawX - 28, petPos.y + 25, 56, 7), Rgba(80, 50, 20, 80));
        DrawRect(new Rect(body.x - 16 * scaleX, body.y + 12 * scaleY, 18 * scaleX, 10 * scaleY), furDark);
        DrawRect(new Rect(head.x + 4 * scaleX, head.y - 12 * scaleY, 13 * scaleX, 18 * scaleY), furDark);
        DrawRect(new Rect(head.x + 27 * scaleX, head.y - 12 * scaleY, 13 * scaleX, 18 * scaleY), furDark);
        DrawRect(new Rect(head.x + 7 * scaleX, head.y - 7 * scaleY, 7 * scaleX, 9 * scaleY), Rgb(255, 218, 150));
        DrawRect(new Rect(head.x + 30 * scaleX, head.y - 7 * scaleY, 7 * scaleX, 9 * scaleY), Rgb(255, 218, 150));
        DrawRect(body, fur);
        DrawRect(new Rect(body.x + 9 * scaleX, body.y + 12 * scaleY, 22 * scaleX, 22 * scaleY), furLight);
        DrawRect(head, fur);
        DrawRect(new Rect(head.x + 8 * scaleX, head.y + 21 * scaleY, 28 * scaleX, 13 * scaleY), Rgb(255, 228, 168));
        DrawRect(new Rect(head.x + 10 * scaleX, head.y + 13 * scaleY, 6 * scaleX, 7 * scaleY), Rgb(55, 42, 32));
        DrawRect(new Rect(head.x + 28 * scaleX, head.y + 13 * scaleY, 6 * scaleX, 7 * scaleY), Rgb(55, 42, 32));
        DrawRect(new Rect(head.x + 21 * scaleX, head.y + 23 * scaleY, 4 * scaleX, 3 * scaleY), Rgb(80, 50, 35));
        DrawRect(new Rect(head.x + 11 * scaleX, head.y + 26 * scaleY, 6 * scaleX, 4 * scaleY), Rgba(240, 95, 100, 150));
        DrawRect(new Rect(head.x + 27 * scaleX, head.y + 26 * scaleY, 6 * scaleX, 4 * scaleY), Rgba(240, 95, 100, 150));
        DrawRect(new Rect(body.x + 5 * scaleX, body.y + 35 * scaleY, 9 * scaleX, 7 * scaleY), furDark);
        DrawRect(new Rect(body.x + 26 * scaleX, body.y + 35 * scaleY, 9 * scaleX, 7 * scaleY), furDark);
        return body;
    }

    private Rect DrawMoleShape(float drawX, float drawY, float scaleX, float scaleY, Color fur, Color furDark, Color furLight)
    {
        Rect body = new Rect(drawX - 26f * scaleX, drawY - 16f * scaleY, 52f * scaleX, 34f * scaleY);
        Rect head = new Rect(drawX - 20f * scaleX, drawY - 48f * scaleY, 40f * scaleX, 34f * scaleY);
        DrawRect(new Rect(drawX - 30, petPos.y + 25, 60, 7), Rgba(60, 38, 22, 90));
        DrawRect(body, fur);
        DrawRect(new Rect(body.x + 10 * scaleX, body.y + 14 * scaleY, 32 * scaleX, 16 * scaleY), furLight);
        DrawRect(head, fur);
        DrawRect(new Rect(head.x + 6 * scaleX, head.y - 5 * scaleY, 8 * scaleX, 9 * scaleY), furDark);
        DrawRect(new Rect(head.x + 26 * scaleX, head.y - 5 * scaleY, 8 * scaleX, 9 * scaleY), furDark);
        DrawRect(new Rect(head.x + 9 * scaleX, head.y + 13 * scaleY, 5 * scaleX, 5 * scaleY), Rgb(35, 26, 22));
        DrawRect(new Rect(head.x + 27 * scaleX, head.y + 13 * scaleY, 5 * scaleX, 5 * scaleY), Rgb(35, 26, 22));
        DrawRect(new Rect(head.x + 18 * scaleX, head.y + 22 * scaleY, 7 * scaleX, 5 * scaleY), Rgb(245, 143, 140));
        DrawRect(new Rect(body.x + 2 * scaleX, body.y + 26 * scaleY, 10 * scaleX, 6 * scaleY), Rgb(245, 210, 160));
        DrawRect(new Rect(body.x + 40 * scaleX, body.y + 26 * scaleY, 10 * scaleX, 6 * scaleY), Rgb(245, 210, 160));
        DrawRect(new Rect(body.x + 6 * scaleX, body.y + 32 * scaleY, 8 * scaleX, 4 * scaleY), furDark);
        DrawRect(new Rect(body.x + 38 * scaleX, body.y + 32 * scaleY, 8 * scaleX, 4 * scaleY), furDark);
        return body;
    }

    private Rect DrawBirdShape(float drawX, float drawY, float scaleX, float scaleY, Color fur, Color furDark, Color furLight)
    {
        Rect body = new Rect(drawX - 22f * scaleX, drawY - 24f * scaleY, 44f * scaleX, 44f * scaleY);
        Rect head = new Rect(drawX - 20f * scaleX, drawY - 58f * scaleY, 40f * scaleX, 36f * scaleY);
        DrawRect(new Rect(drawX - 26, petPos.y + 25, 52, 7), Rgba(60, 70, 90, 70));
        DrawRect(new Rect(body.x - 12 * scaleX, body.y + 8 * scaleY, 18 * scaleX, 26 * scaleY), furDark);
        DrawRect(new Rect(body.x + 38 * scaleX, body.y + 8 * scaleY, 18 * scaleX, 26 * scaleY), furDark);
        DrawRect(body, fur);
        DrawRect(new Rect(body.x + 9 * scaleX, body.y + 12 * scaleY, 26 * scaleX, 24 * scaleY), furLight);
        DrawRect(head, fur);
        DrawRect(new Rect(head.x + 16 * scaleX, head.y - 10 * scaleY, 8 * scaleX, 10 * scaleY), furDark);
        DrawRect(new Rect(head.x + 11 * scaleX, head.y + 13 * scaleY, 6 * scaleX, 7 * scaleY), Rgb(40, 50, 68));
        DrawRect(new Rect(head.x + 25 * scaleX, head.y + 13 * scaleY, 6 * scaleX, 7 * scaleY), Rgb(40, 50, 68));
        DrawRect(new Rect(head.x + 18 * scaleX, head.y + 23 * scaleY, 8 * scaleX, 6 * scaleY), Rgb(238, 154, 58));
        DrawRect(new Rect(head.x + 10 * scaleX, head.y + 26 * scaleY, 6 * scaleX, 4 * scaleY), Rgba(115, 175, 220, 150));
        DrawRect(new Rect(head.x + 27 * scaleX, head.y + 26 * scaleY, 6 * scaleX, 4 * scaleY), Rgba(115, 175, 220, 150));
        DrawRect(new Rect(body.x + 9 * scaleX, body.y + 38 * scaleY, 8 * scaleX, 5 * scaleY), Rgb(238, 154, 58));
        DrawRect(new Rect(body.x + 27 * scaleX, body.y + 38 * scaleY, 8 * scaleX, 5 * scaleY), Rgb(238, 154, 58));
        return body;
    }

    private void DrawFurnitureEffect(float drawY)
    {
        string kind = FurnitureKind(activeFurnitureId);
        if (petState == PetStateType.Rest) kind = "Bed";
        if (petState == PetStateType.Eat) kind = "Bowl";
        if (petState == PetStateType.Shower) kind = "WashTub";
        if (kind == "Bed")
        {
            GUI.Label(new Rect(petPos.x + 22, drawY - 76, 70, 24), "Zzz", smallCenter);
            DrawFurnitureStatus(new Rect(petPos.x - 76, drawY - 122, 152, 34), "\u7761\u89c9  +\u7cbe\u529b", petEnergy, Rgb(83, 141, 214));
        }
        else if (kind == "Bowl")
        {
            DrawRect(new Rect(petPos.x + 24, drawY - 12, 18, 12), Rgb(235, 174, 82));
            DrawBorder(new Rect(petPos.x + 24, drawY - 12, 18, 12), Rgb(133, 82, 28), 2);
            DrawFurnitureStatus(new Rect(petPos.x - 76, drawY - 122, 152, 34), "\u5403\u996d  +\u9971\u8179", petHunger, Rgb(232, 142, 57));
        }
        else if (kind == "WashTub")
        {
            DrawRect(new Rect(petPos.x + 24, drawY - 18, 24, 10), Rgb(105, 190, 205));
            DrawRect(new Rect(petPos.x + 28, drawY - 32, 6, 6), Rgba(215, 245, 255, 190));
            DrawRect(new Rect(petPos.x + 40, drawY - 38, 5, 5), Rgba(215, 245, 255, 170));
            DrawFurnitureStatus(new Rect(petPos.x - 76, drawY - 122, 152, 34), "\u6d17\u6fa1  +\u6e05\u6d01", petClean, Rgb(75, 180, 167));
        }
        else if (kind == "Torch" || kind == "Lamp")
        {
            DrawRect(new Rect(petPos.x + 24, drawY - 48, 10, 18), Rgb(255, 235, 82));
        }
        else
        {
            DrawRect(new Rect(petPos.x + 26, drawY - 46, 14, 14), Rgb(255, 226, 70));
        }
    }

    private void DrawFurnitureStatus(Rect r, string text, float value, Color barColor)
    {
        DrawRect(r, Rgba(255, 246, 212, 235));
        DrawBorder(r, Orange, 2);
        GUI.Label(new Rect(r.x + 8, r.y + 2, r.width - 16, 17), text, tooltipBodyStyle);
        Rect bar = new Rect(r.x + 10, r.y + 22, r.width - 20, 6);
        DrawRect(bar, Rgba(60, 45, 28, 85));
        DrawRect(new Rect(bar.x, bar.y, bar.width * Mathf.Clamp01(value / 100f), bar.height), barColor);
    }

    private void DrawPetStatBar(Rect r, string labelText, float value, Color color, bool recovering)
    {
        GUI.Label(new Rect(r.x - 28, r.y - 5, 24, 18), labelText, tinyRight);
        DrawRect(r, Rgba(60, 45, 28, 90));
        DrawRect(new Rect(r.x, r.y, r.width * Mathf.Clamp01(value / 100f), r.height), color);
        GUI.Label(new Rect(r.x + r.width + 4, r.y - 5, 42, 18), Mathf.RoundToInt(value).ToString(), tooltipBodyStyle);
        if (recovering)
        {
            float pulse = 0.55f + 0.45f * Mathf.Abs(Mathf.Sin(Time.time * 8f));
            GUI.Label(new Rect(r.x + r.width + 34, r.y - 7, 22, 18), "+", smallCenter);
            DrawRect(new Rect(r.x, r.y - 2, r.width, 2), Rgba(255, 246, 180, Mathf.RoundToInt(180 * pulse)));
        }
        Rect hover = new Rect(r.x - 30, r.y - 6, r.width + 90, 22);
        string title = labelText == "\u7cbe" ? "\u7cbe\u529b " : labelText == "\u6d01" ? "\u6e05\u6d01\u5ea6 " : "\u9971\u8179\u5ea6 ";
        string method = labelText == "\u7cbe" ? "\u5728\u5e8a\u4e0a\u7761\u89c9\uff0c\u6d88\u8017\u7535\u529b\u6062\u590d\u3002" :
            labelText == "\u6d01" ? "\u5728\u6d74\u76c6\u91cc\u6d17\u6fa1\uff0c\u6d88\u8017\u6c34\u6062\u590d\u3002" :
            "\u5728\u996d\u7897\u65c1\u5403\u996d\uff0c\u6d88\u8017\u5ba0\u7269\u7cae\u6062\u590d\u3002";
        QueueTooltip(hover, title + Mathf.RoundToInt(value) + "/100", method);
    }

    private void DrawBuildGhost()
    {
        if (!buildMode || selectedItem == null || IsPointerOverBuildMenu(virtualMouse)) return;
        if (destinationPanel && DestinationHitRect().Contains(virtualMouse)) return;

        if (selectedItem.Category == Category.Background)
        {
            DrawRect(new Rect(0, 0, BaseWidth, BaseHeight), Rgba(255, 196, 80, 50));
            return;
        }

        Vector2Int cell = MouseCell();
        Rect r = CellRect(cell, selectedItem.Size);
        PlacementState state = ValidatePlacement(cell, selectedItem);
        Color c = state == PlacementState.Valid ? Rgba(41, 190, 86, 120) :
            state == PlacementState.Outside ? Rgba(120, 120, 120, 120) : Rgba(220, 32, 28, 120);
        DrawItemShape(r, selectedItem, true, 0.42f);
        DrawRect(r, c);
    }

    private void DrawTopHud()
    {
        Rect badge = new Rect(788, 0, 236, 64);
        DrawRect(badge, buildMode ? Rgb(255, 224, 148) : Rgb(225, 241, 222));
        DrawBorder(badge, buildMode ? Orange : Rgb(72, 145, 90), 3);
        GUI.Label(new Rect(badge.x, badge.y + 10, badge.width, 32),
            buildMode ? "\u5efa\u9020\u6a21\u5f0f (F8)" : "\u684c\u5ba0\u65e5\u5e38 (F8)", labelCenter);

        int totalMinutes = Mathf.FloorToInt(worldClockMinutes);
        int day = totalMinutes / 1440 + 1;
        int minuteOfDay = ((totalMinutes % 1440) + 1440) % 1440;
        GUI.Label(new Rect(1036, 8, 160, 22), "\u7b2c " + day + " \u5929", smallCenter);
        GUI.Label(new Rect(1044, 34, 110, 34), (minuteOfDay / 60).ToString("00") + ":" + (minuteOfDay % 60).ToString("00"), labelCenter);
        GUI.Label(new Rect(1170, 14, 230, 24), activePet.Name + "  " + PetStateLabel(petState), smallCenter);
        RoomInfo room = ActivePetRoom();
        GUI.Label(new Rect(1170, 40, 270, 24),
            buildMode ? "\u623f\u95f4\uff1a" + AreaName(room.Label) + "  \u8212\u9002 " + EffectiveRoomComfort() :
            "\u5fc3\u60c5 " + Mathf.RoundToInt(petMood) + "  \u00b7  \u70b9\u51fb\u6216\u62d6\u52a8\u4e92\u52a8", smallCenter);
        DrawResourceHud();
    }

    private void DrawResourceHud()
    {
        DrawResourcePill(new Rect(1446, 8, 72, 48), "0501", "\u6c34");
        DrawResourcePill(new Rect(1522, 8, 72, 48), "0502", "\u7535");
        DrawResourcePill(new Rect(1598, 8, 72, 48), "0503", "\u7cae");
    }

    private void DrawResourcePill(Rect rect, string id, string shortName)
    {
        DrawRect(rect, Rgba(255, 239, 198, 235));
        DrawBorder(rect, Orange, 2);
        GUI.Label(new Rect(rect.x, rect.y + 2, rect.width, 20), shortName, smallCenter);
        GUI.Label(new Rect(rect.x, rect.y + 22, rect.width, 22), Count(id).ToString(), smallCenter);
        string use = id == "0501" ? "\u6d17\u6fa1\u65f6\u6062\u590d\u6e05\u6d01\u5ea6\u3002" :
            id == "0502" ? "\u7761\u89c9\u65f6\u6062\u590d\u7cbe\u529b\u3002" :
            "\u5403\u996d\u65f6\u6062\u590d\u9971\u8179\u5ea6\u3002";
        QueueTooltip(rect, shortName + "\u8d44\u6e90", use + "\n\u901a\u8fc7\u63a2\u7d22\u5e26\u56de\u57fa\u7840\u6750\u6599\uff0c\u518d\u5728\u5151\u6362\u9875\u8865\u5145\u3002");
    }

    private void DrawPetSelector()
    {
        float x = 32;
        float y = 18;
        for (int i = 0; i < pets.Count; i++)
        {
            Rect r = new Rect(x + i * 112, y, 104, 42);
            bool selected = i == activePetIndex;
            bool unlocked = IsPetUnlocked(i);
            DrawRect(r, !unlocked ? Rgb(198, 184, 160) : selected ? Rgb(255, 215, 126) : Rgb(255, 236, 184));
            DrawBorder(r, selected ? Rgb(210, 105, 12) : Rgb(225, 154, 48), selected ? 3 : 2);
            GUI.Label(r, unlocked ? pets[i].Name : "\u672a\u89e3\u9501", smallCenter);
            QueueTooltip(r, unlocked ? pets[i].Name : pets[i].Name + "\uff08\u672a\u89e3\u9501\uff09", unlocked ? PetProfileTooltip(pets[i]) : PetUnlockRequirementText(pets[i]));
        }
    }

    private void DrawDailyTasks()
    {
        if (dailyTasksCollapsed)
        {
            Rect button = DailyTasksToggleRect();
            DrawRect(button, Rgb(255, 224, 148));
            DrawBorder(button, Orange, 3);
            GUI.Label(button, "\u4eca\u65e5 +", helpButtonText);
            QueueTooltip(button, "\u4eca\u65e5\u4efb\u52a1", "\u5c55\u5f00\u4eca\u5929\u8981\u5b8c\u6210\u7684\u57fa\u7840\u76ee\u6807\u3002");
            return;
        }

        Rect panel = new Rect(32, 72, 382, 184);
        DrawRect(panel, Rgba(255, 244, 211, 220));
        DrawBorder(panel, Rgb(210, 118, 24), 3);
        GUI.Label(new Rect(panel.x + 14, panel.y + 8, panel.width - 28, 26), "\u4eca\u65e5\u4efb\u52a1", helpSectionTitle);
        Rect collapse = DailyTasksCollapseRect();
        DrawRect(collapse, Rgb(255, 224, 148));
        DrawBorder(collapse, Orange, 2);
        GUI.Label(collapse, "-", helpButtonText);
        QueueTooltip(collapse, "\u6536\u8d77", "\u9690\u85cf\u4eca\u65e5\u4efb\u52a1\u6e05\u5355\u3002");
        GUI.Label(new Rect(panel.x + 14, panel.y + 38, panel.width - 28, 22), "\u5148\u5efa\u623f\uff0c\u7167\u987e\u5ba0\u7269\uff0c\u518d\u6d3e\u5b83\u51fa\u53bb\u63a2\u7d22\u3002", tooltipBodyStyle);

        int placedBlocks = CountUserPlaced(Category.Block);
        bool roomOk = lastRoom.Valid;
        bool homeKit = HasPlacedFurnitureKind("Bed") && HasPlacedFurnitureKind("Bowl") &&
            HasPlacedFurnitureKind("WashTub") && HasPlacedLight();
        DrawTaskLine(panel.x + 18, panel.y + 66, placedBlocks >= 3, "\u653e\u7f6e 3 \u4e2a\u65b9\u5757  " + Mathf.Min(placedBlocks, 3) + "/3");
        DrawTaskLine(panel.x + 18, panel.y + 88, roomOk, "\u68c0\u6d4b\u51fa\u4e00\u95f4\u5408\u683c\u623f\u95f4");
        DrawTaskLine(panel.x + 18, panel.y + 110, homeKit, "\u653e\u7f6e\u706f\u3001\u5e8a\u3001\u996d\u7897\u3001\u6d74\u76c6");
        DrawTaskLine(panel.x + 18, panel.y + 132, exploredOnce, "\u6d3e\u5ba0\u7269\u5916\u51fa\u63a2\u7d22");
        DrawTaskLine(panel.x + 18, panel.y + 154, rewardClaimedOnce, "\u6253\u5f00\u8fd4\u56de\u5956\u52b1\u5305");
    }

    private Rect DailyTasksToggleRect()
    {
        return new Rect(32, 72, 116, 38);
    }

    private Rect DailyTasksCollapseRect()
    {
        return new Rect(32 + 382 - 42, 72 + 8, 28, 28);
    }

    private void DrawTaskLine(float x, float y, bool done, string text)
    {
        Rect mark = new Rect(x, y + 2, 14, 14);
        DrawRect(mark, done ? SelectGreen : Rgb(255, 236, 184));
        DrawBorder(mark, done ? Rgb(35, 120, 58) : Rgb(210, 118, 24), 2);
        GUI.Label(new Rect(x + 22, y - 2, 320, 22), (done ? "\u5b8c\u6210  " : "\u5f85\u505a  ") + text, tooltipBodyStyle);
    }

    private void DrawStoryIntro()
    {
        float t = Mathf.Clamp01(storyIntroTimer / 5.5f);
        DrawRect(new Rect(0, 0, BaseWidth, BaseHeight), Rgba(32, 42, 56, Mathf.RoundToInt(110 * (1f - t * 0.35f))));
        float cx = BaseWidth * 0.5f;
        float cy = 250 + Mathf.Sin(Time.time * 3f) * 8f;
        for (int i = 0; i < 7; i++)
        {
            float w = 220 - i * 24;
            float h = 150 - i * 16;
            Color c = i % 2 == 0 ? Rgba(72, 142, 230, 80) : Rgba(255, 210, 92, 70);
            DrawBorder(new Rect(cx - w * 0.5f, cy - h * 0.5f, w, h), c, 4);
        }
        Rect panel = new Rect(cx - 430, 690, 860, 180);
        DrawRect(new Rect(panel.x + 8, panel.y + 10, panel.width, panel.height), Rgba(80, 48, 16, 90));
        DrawRect(panel, Rgb(255, 244, 211));
        DrawBorder(panel, Orange, 4);
        GUI.Label(new Rect(panel.x + 24, panel.y + 18, panel.width - 48, 32), "\u65c1\u767d", helpSectionTitle);
        GUI.Label(new Rect(panel.x + 24, panel.y + 58, panel.width - 48, 70), "\u7535\u8111\u684c\u9762\u88ab\u6e38\u620f\u573a\u666f\u66ff\u4ee3\u4e86\u3002\u7b2c\u4e00\u53ea\u5c0f\u5ba0\u7269\u4ece\u65f6\u7a7a\u88c2\u9699\u91cc\u8df3\u51fa\u6765\uff0c\u5b83\u51c6\u5907\u628a\u8fd9\u91cc\u5f53\u6210\u65b0\u5bb6\u3002", helpBody);
        GUI.Label(new Rect(panel.x + 24, panel.y + 130, panel.width - 48, 28), "\u70b9\u51fb\u4efb\u610f\u4f4d\u7f6e\u6216\u6309 Space \u5f00\u59cb\u6559\u7a0b", helpMeta);
    }

    private void DrawStoryNotice()
    {
        if (storyNoticeTimer <= 0f || string.IsNullOrEmpty(storyNoticeTitle)) return;
        float bodyHeight = Mathf.Max(42f, tooltipBodyStyle.CalcHeight(new GUIContent(storyNoticeBody), 584f));
        Rect r = new Rect(BaseWidth * 0.5f - 310, 86, 620, 62f + bodyHeight);
        DrawRect(new Rect(r.x + 8, r.y + 8, r.width, r.height), Rgba(80, 48, 16, 80));
        DrawRect(r, Rgb(255, 244, 211));
        DrawBorder(r, Orange, 4);
        GUI.Label(new Rect(r.x + 18, r.y + 12, r.width - 36, 28), storyNoticeTitle, tooltipTitleStyle);
        GUI.Label(new Rect(r.x + 18, r.y + 46, r.width - 36, bodyHeight), storyNoticeBody, tooltipBodyStyle);
    }

    private void DrawRoomReport()
    {
        if (!roomReportVisible) return;
        Rect panel = RoomReportPanelRect();
        DrawRect(panel, Rgba(255, 244, 211, 228));
        DrawBorder(panel, lastRoom.Valid ? SelectGreen : RemoveRed, 3);
        bool structureOk = roomReportClosed && roomReportDoor && roomReportSize && roomReportWalls;
        string reportTitle = lastRoom.Valid ? "\u623f\u95f4\u68c0\u6d4b\uff1a\u53ef\u5165\u4f4f" :
            structureOk ? "\u623f\u95f4\u68c0\u6d4b\uff1a\u7ed3\u6784\u5408\u683c" : "\u623f\u95f4\u68c0\u6d4b\uff1a\u9700\u8981\u4fee\u6b63";
        GUI.Label(new Rect(panel.x + 14, panel.y + 8, panel.width - 66, 26), reportTitle, helpSectionTitle);
        DrawPanelCollapseButton(RoomReportCollapseRect(), roomReportCollapsed);
        if (roomReportCollapsed) return;
        DrawReportLine(panel.x + 18, panel.y + 42, roomReportClosed, "\u5916\u8f6e\u5ed3\u5c01\u95ed");
        DrawReportLine(panel.x + 18, panel.y + 64, roomReportDoor, "\u5165\u53e3\u95e8\u53ef\u901a\u884c");
        DrawReportLine(panel.x + 18, panel.y + 86, roomReportSize, "\u9762\u79ef 60-300 \u683c  (" + roomReportSizeValue + ")");
        DrawReportLine(panel.x + 18, panel.y + 108, roomReportWalls, "\u5185\u90e8\u80cc\u666f\u5899\u5b8c\u6574");
        DrawReportLine(panel.x + 18, panel.y + 130, roomReportLight, "\u6709\u706b\u628a\u6216\u706f");
        DrawReportLine(panel.x + 18, panel.y + 152, roomReportComfort, "\u6709\u5e8a/\u6905\u5b50/\u6c99\u53d1");
        DrawReportLine(panel.x + 18, panel.y + 174, roomReportStanding, "\u6709\u53ef\u7ad9\u7acb\u7a7a\u95f4");
        GUI.Label(new Rect(panel.x + 18, panel.y + 202, panel.width - 36, 48), roomReportMessage, tooltipBodyStyle);
    }

    private void DrawReportLine(float x, float y, bool ok, string text)
    {
        DrawRect(new Rect(x, y + 3, 14, 14), ok ? SelectGreen : RemoveRed);
        GUI.Label(new Rect(x + 22, y - 2, 326, 22), (ok ? "\u5408\u683c  " : "\u7f3a\u5c11  ") + text, tooltipBodyStyle);
    }

    private void DrawTutorialGuide()
    {
        int step = TutorialStepIndex();
        Rect panelBounds = TutorialPanelRect(step >= 7);
        DrawRect(panelBounds, Rgba(255, 244, 211, step >= 7 ? 218 : 232));
        DrawBorder(panelBounds, step >= 7 ? SelectGreen : Rgb(74, 126, 190), 3);
        GUI.Label(new Rect(panelBounds.x + 14, panelBounds.y + 8, panelBounds.width - 66, 26),
            step >= 7 ? "\u81ea\u7531\u5efa\u8bbe\u65f6\u671f" : "\u65c1\u767d\u6559\u7a0b  \u7b2c " + (step + 1) + "/7 \u6b65", helpSectionTitle);
        DrawPanelCollapseButton(TutorialCollapseRect(step >= 7), tutorialPanelCollapsed);
        if (tutorialPanelCollapsed) return;

        if (step >= 7)
        {
            GUI.Label(new Rect(panelBounds.x + 14, panelBounds.y + 42, panelBounds.width - 28, 72), "\u7ee7\u7eed\u63a2\u7d22\u62ff\u6750\u6599\uff0c\u5efa\u66f4\u591a\u623f\u95f4\uff0c\u5e03\u7f6e\u4e0d\u540c\u6807\u7b7e\u7684\u73af\u5883\uff0c\u5438\u5f15\u65b0\u5ba0\u7269\u5165\u4f4f\u3002", tooltipBodyStyle);
            return;
        }
        GUI.Label(new Rect(panelBounds.x + 14, panelBounds.y + 40, panelBounds.width - 28, 36), TutorialStepTitle(step), tooltipTitleStyle);
        GUI.Label(new Rect(panelBounds.x + 14, panelBounds.y + 78, panelBounds.width - 28, 78), TutorialStepBody(step), tooltipBodyStyle);
    }

    private int TutorialStepIndex()
    {
        if (CountUserPlaced(Category.Block) < 3) return 0;
        if (!HasPlacedFurnitureKind("Door")) return 1;
        if (CountUserPlaced(Category.Wall) < 20) return 2;
        if (!HasPlacedFurnitureKind("Bed") || !HasPlacedFurnitureKind("Bowl") ||
            !HasPlacedFurnitureKind("WashTub") || !HasPlacedLight()) return 3;
        if (!lastRoom.Valid) return 4;
        if (!exploredOnce) return 5;
        if (!rewardClaimedOnce) return 6;
        return 7;
    }

    private string TutorialStepTitle(int step)
    {
        switch (step)
        {
            case 0: return "\u5148\u642d\u51e0\u5757\u7ed3\u6784\u65b9\u5757";
            case 1: return "\u7ed9\u623f\u95f4\u7559\u4e00\u4e2a\u95e8";
            case 2: return "\u94fa\u4e0a\u80cc\u666f\u5899";
            case 3: return "\u653e\u7f6e\u5ba0\u7269\u8bbe\u65bd";
            case 4: return "\u8fdb\u884c\u623f\u95f4\u68c0\u6d4b";
            case 5: return "\u6d3e\u5ba0\u7269\u51fa\u53bb\u63a2\u7d22";
            case 6: return "\u6253\u5f00\u8fd4\u56de\u5956\u52b1\u5305";
            default: return "";
        }
    }

    private string TutorialStepBody(int step)
    {
        switch (step)
        {
            case 0: return "\u6253\u5f00 \u5efa\u9020 > \u65b9\u5757\uff0c\u9009\u62e9\u5b9e\u5fc3\u65b9\u5757\uff0c\u7136\u540e\u5728\u7f51\u683c\u4e0a\u70b9\u51fb\u653e\u7f6e\uff0c\u81f3\u5c11\u653e 3 \u5757\u3002";
            case 1: return "\u5207\u5230 \u5bb6\u5177\uff0c\u653e\u4e00\u4e2a\u95e8\u3002\u5408\u683c\u623f\u95f4\u5fc5\u987b\u6709\u5165\u53e3\u3002";
            case 2: return "\u5207\u5230 \u5899\u58c1\uff0c\u628a\u623f\u95f4\u5185\u90e8\u94fa\u4e0a\u80cc\u666f\u5899\uff1b\u7f3a\u5899\u7684\u4f4d\u7f6e\u4f1a\u88ab\u6807\u7ea2\u3002";
            case 3: return "\u653e\u4e0b\u706b\u628a\u6216\u706f\uff0c\u518d\u653e\u5e8a\u3001\u996d\u7897\u548c\u6d74\u76c6\u3002\u7167\u660e\u548c\u8212\u9002\u5bb6\u5177\u662f\u5ba0\u7269\u5165\u4f4f\u7684\u5fc5\u8981\u6761\u4ef6\u3002";
            case 4: return "\u5207\u5230 \u623f\u95f4\uff0c\u70b9 ?\uff0c\u518d\u70b9\u51fb\u623f\u95f4\u5185\u90e8\u3002\u62a5\u544a\u4f1a\u544a\u8bc9\u4f60\u54ea\u91cc\u4e0d\u5408\u683c\u3002";
            case 5: return "\u628a\u5ba0\u7269\u62d6\u5230\u5c4f\u5e55\u5de6\u4fa7\u6216\u53f3\u4fa7\u8fb9\u7f18\uff0c\u9009\u62e9\u68ee\u6797\u3001\u6d1e\u7a74\u6216\u5ced\u58c1\uff0c\u7136\u540e\u518d\u6b21\u70b9\u51fb\u6d3e\u51fa\u3002";
            case 6: return "\u5ba0\u7269\u56de\u6765\u540e\uff0c\u70b9\u51fb\u5ba0\u7269\u5934\u4e0a\u7684\u5956\u52b1\u5305\uff0c\u9886\u53d6\u6750\u6599\u548c\u63a2\u7d22\u4e8b\u4ef6\u3002";
            default: return "";
        }
    }

    private void DrawTutorialFocus(int step)
    {
        if (step == 5)
        {
            DrawFocusRect(new Rect(0, 0, ExploreEdgeCells * Cell, BaseHeight), "\u63a2\u7d22\u8fb9\u7f18");
            DrawFocusRect(new Rect(BaseWidth - ExploreEdgeCells * Cell, 0, ExploreEdgeCells * Cell, BaseHeight), "\u63a2\u7d22\u8fb9\u7f18");
            return;
        }
        if (step == 6)
        {
            DrawFocusRect(RectAround(petPos, 110, 118), "\u70b9\u51fb\u5ba0\u7269");
            return;
        }
        if (!buildMode)
        {
            DrawFocusRect(new Rect(788, 0, 236, 64), "\u6309 F8");
            return;
        }
        if (step == 0) DrawFocusRect(new Rect(menuRect.x - 54, menuRect.y + 24, menuRect.width + 64, 118), "\u65b9\u5757");
        else if (step == 1 || step == 3) DrawFocusRect(new Rect(menuRect.x - 54, menuRect.y + 66, menuRect.width + 64, 164), "\u5bb6\u5177");
        else if (step == 2) DrawFocusRect(new Rect(menuRect.x - 54, menuRect.y + 108, menuRect.width + 64, 164), "\u5899\u58c1");
        else if (step == 4) DrawFocusRect(new Rect(menuRect.x - 54, menuRect.y + 232, menuRect.width + 64, 164), "\u623f\u95f4\u68c0\u6d4b");
    }

    private void DrawFocusRect(Rect r, string labelText)
    {
        DrawRect(r, Rgba(74, 126, 190, 32));
        DrawBorder(r, Rgb(74, 126, 190), 5);
        GUI.Label(new Rect(r.x + 8, Mathf.Max(0, r.y - 28), Mathf.Min(190, r.width), 24), labelText, smallCenter);
    }

    private void DrawBuildMenu()
    {
        if (buildMenuCollapsed)
        {
            Rect compact = BuildMenuCompactRect();
            DrawRect(compact, LightOrange);
            DrawBorder(compact, Orange, 3);
            GUI.Label(new Rect(compact.x + 14, compact.y + 4, compact.width - 88, compact.height - 8), "\u5efa\u9020\u83dc\u5355", helpSectionTitle);
            DrawPanelCollapseButton(BuildMenuCollapseRect(), true);
            DrawButtonFrame(BuildMenuCloseRect(), "X", false);
            return;
        }

        DrawRect(menuRect, Orange);
        DrawRect(Shrink(menuRect, 8), LightOrange);
        DrawBorder(Shrink(menuRect, 16), Rgb(238, 151, 35), 3);

        DrawModeButton(BuildModeButtonRect(0), MainMenuMode.Build, "\u5efa\u9020");
        DrawModeButton(BuildModeButtonRect(1), MainMenuMode.Remove, "\u62c6\u9664");
        DrawModeButton(BuildModeButtonRect(2), MainMenuMode.Exchange, "\u5151\u6362");
        DrawButtonFrame(ClearBuildButtonRect(), "\u6e05\u7a7a", false);
        DrawPanelCollapseButton(BuildMenuCollapseRect(), false);
        DrawButtonFrame(BuildMenuCloseRect(), "X", false);

        DrawCategoryButton(Category.Block, "\u65b9\u5757", 0);
        DrawCategoryButton(Category.Furniture, "\u5bb6\u5177", 1);
        DrawCategoryButton(Category.Wall, "\u5899\u58c1", 2);
        DrawCategoryButton(Category.Background, "\u80cc\u666f", 3);
        DrawCategoryButton(Category.Consumable, "\u9053\u5177", 4);
        DrawCategoryButton(Category.House, "\u623f\u95f4", 5);

        if (category == Category.House)
        {
            DrawHouseTab();
        }
        else
        {
            DrawItemGrid();
            DrawSelectedItemInfo();
        }
        DrawButtonFrame(UndoBuildButtonRect(), "\u64a4\u9500", undoBuild.Count > 0);
        DrawButtonFrame(RedoBuildButtonRect(), "\u91cd\u505a", redoBuild.Count > 0);
        QueueTooltip(UndoBuildButtonRect(), "\u64a4\u9500  Ctrl+Z", "\u6062\u590d\u4e0a\u4e00\u6b21\u653e\u7f6e\u3001\u62c6\u9664\u3001\u5151\u6362\u6216\u6e05\u7a7a\u64cd\u4f5c\u3002");
        QueueTooltip(RedoBuildButtonRect(), "\u91cd\u505a  Ctrl+Y", "\u91cd\u65b0\u6267\u884c\u521a\u624d\u64a4\u9500\u7684\u5efa\u9020\u64cd\u4f5c\u3002");
    }

    private void DrawModeButton(Rect rect, MainMenuMode mode, string text)
    {
        DrawRect(rect, menuMode == mode ? Orange : Rgb(238, 151, 35));
        GUI.Label(rect, text, smallCenter);
        QueueTooltip(rect, text, ModeTooltip(mode));
    }

    private void DrawCategoryButton(Category cat, string text, int index)
    {
        Rect r = new Rect(menuRect.x - 47, menuRect.y + 30 + index * 42, 49, 36);
        DrawRect(r, category == cat ? Orange : Rgb(245, 177, 57));
        GUI.Label(r, text, smallCenter);
        QueueTooltip(r, text, CategoryTooltip(cat));
    }

    private void DrawHouseTab()
    {
        Rect content = new Rect(menuRect.x + 32, menuRect.y + 32, menuRect.width - 64, menuRect.height - 76);
        DrawRect(new Rect(content.x, content.y, content.width, content.height), Rgba(255, 244, 211, 125));
        DrawBorder(content, Rgb(238, 151, 35), 3);
        GUI.Label(new Rect(content.x + 16, content.y + 18, content.width - 32, 34), "\u623f\u95f4\u68c0\u6d4b", labelCenter);
        Rect probeButton = new Rect(content.x + 98, content.y + 70, 110, 50);
        DrawButtonFrame(probeButton, "?", roomProbeMode);
        QueueTooltip(probeButton, "\u623f\u95f4\u68c0\u6d4b", "\u70b9\u51fb\u540e\uff0c\u518d\u70b9\u51fb\u623f\u95f4\u5185\u90e8\u4efb\u610f\u7a7a\u683c\u3002");
        GUI.Label(new Rect(content.x + 18, content.y + 142, content.width - 36, 104), "\u64cd\u4f5c\uff1a\u5148\u70b9\u4e0a\u9762\u7684 ?\uff0c\u518d\u70b9\u51fb\u623f\u95f4\u5185\u90e8\u3002\n\u7ed3\u6784\u6761\u4ef6\uff1a\u8f6e\u5ed3\u5c01\u95ed\u3001\u95e8\u53ef\u901a\u884c\u3001\u80cc\u666f\u5899\u5b8c\u6574\u3001\u9762\u79ef 60-300 \u683c\u3002\n\u5165\u4f4f\u6761\u4ef6\uff1a\u6709\u7167\u660e\u3001\u8212\u9002\u5bb6\u5177\u548c\u53ef\u7ad9\u7acb\u7a7a\u95f4\u3002", tooltipBodyStyle);
        Rect status = new Rect(content.x + 18, content.y + 260, content.width - 36, 142);
        DrawRect(status, Rgba(255, 236, 184, 190));
        DrawBorder(status, lastRoom.Valid ? SelectGreen : Orange, 2);
        GUI.Label(new Rect(status.x + 14, status.y + 10, status.width - 28, 28), lastRoom.Valid ? "\u4e0a\u6b21\u68c0\u6d4b\uff1a\u623f\u95f4\u5408\u683c" : "\u4e0a\u6b21\u68c0\u6d4b\uff1a\u8fd8\u6ca1\u6709\u5408\u683c\u623f\u95f4", tooltipTitleStyle);
        GUI.Label(new Rect(status.x + 14, status.y + 44, status.width - 28, 84), "\u6807\u7b7e\uff1a" + AreaName(lastRoom.Label) + "\n\u539f\u59cb\u8212\u9002\u5ea6\uff1a" + lastRoom.Comfort + "\n\u5f53\u524d\u5ba0\u7269\u6709\u6548\u8212\u9002\u5ea6\uff1a" + EffectiveRoomComfort() + "\n\u9762\u79ef\uff1a" + roomReportSizeValue + " \u683c", tooltipBodyStyle);
    }

    private void DrawItemGrid()
    {
        List<ItemDef> visible = VisibleItems();
        int rows = 4;
        int slotW = 106;
        int slotH = 106;
        int startX = Mathf.RoundToInt(menuRect.x + 31);
        int startY = Mathf.RoundToInt(menuRect.y + 27);

        for (int col = 0; col < 3; col++)
        {
            for (int row = 0; row < rows; row++)
            {
                Rect slot = new Rect(startX + col * slotW, startY + row * slotH, slotW, slotH);
                DrawRect(slot, Rgba(255, 238, 174, 160));
                DrawBorder(slot, Rgb(222, 144, 39), 3);
            }
        }

        for (int i = 0; i < visible.Count && i < rows * 3; i++)
        {
            int col = i / rows;
            int row = i % rows;
            ItemDef item = visible[i];
            Rect slot = new Rect(startX + col * slotW, startY + row * slotH, slotW, slotH);
            Rect icon = new Rect(slot.x + 22, slot.y + 18, 62, 62);

            bool affordable = CanExchange(item);
            float alpha = menuMode == MainMenuMode.Exchange && !affordable ? 0.28f : 1f;
            DrawItemShape(icon, item, false, alpha);
            if (selectedItem == item) DrawBorder(new Rect(icon.x - 8, icon.y - 8, icon.width + 16, icon.height + 16), SelectGreen, 8);
            if (menuMode == MainMenuMode.Exchange && !affordable) DrawRect(slot, Rgba(120, 120, 120, 90));

            int count = Count(item.Id);
            if (item.StackNum > 1) GUI.Label(new Rect(slot.x + 45, slot.y + 76, 50, 20), count.ToString(), tinyRight);
            QueueTooltip(slot, ItemDisplayName(item) + "  [" + item.Id + "]", ItemTooltip(item));
        }
    }

    private void DrawSelectedItemInfo()
    {
        Rect box = new Rect(menuRect.x + 28, menuRect.y + 458, menuRect.width - 56, 112);
        DrawRect(box, Rgba(255, 244, 211, 210));
        DrawBorder(box, Rgb(222, 144, 39), 2);

        if (selectedItem == null)
        {
            GUI.Label(new Rect(box.x + 12, box.y + 12, box.width - 24, 28), "\u8bf7\u9009\u62e9\u7269\u54c1", helpSectionTitle);
            GUI.Label(new Rect(box.x + 12, box.y + 42, box.width - 24, 58), "\u8fd9\u91cc\u4f1a\u663e\u793a\u7269\u54c1\u7684\u7528\u9014\u3001\u5c3a\u5bf8\u3001\u5e93\u5b58\u548c\u623f\u95f4\u6548\u679c\u3002", tooltipBodyStyle);
            return;
        }

        GUI.Label(new Rect(box.x + 12, box.y + 8, box.width - 24, 24), ItemDisplayName(selectedItem) + "  [" + selectedItem.Id + "]", tooltipTitleStyle);
        string role = ItemRoleText(selectedItem);
        string meta = "\u7c7b\u578b\uff1a" + CategoryLabel(selectedItem.Category) + "    \u5c3a\u5bf8\uff1a" + SizeText(selectedItem.Size) + "    \u5e93\u5b58\uff1a" + Count(selectedItem.Id) + "\n" +
            "\u623f\u95f4\u4f5c\u7528\uff1a" + RoomRoleText(selectedItem) + "    \u8212\u9002\uff1a" + selectedItem.Comfort + " " + AreaName(selectedItem.ComfortTag) + "\n" +
            role;
        GUI.Label(new Rect(box.x + 12, box.y + 34, box.width - 24, 72), meta, tooltipBodyStyle);
    }

    private List<ItemDef> VisibleItems()
    {
        List<ItemDef> list = new List<ItemDef>();
        foreach (ItemDef item in items)
        {
            if (item.Category != category) continue;
            if (menuMode == MainMenuMode.Exchange)
            {
                if (item.Cost != null) list.Add(item);
            }
            else if (menuMode == MainMenuMode.Remove)
            {
                list.Add(item);
            }
            else if (Count(item.Id) > 0 || item.Category == Category.House)
            {
                list.Add(item);
            }
        }

        list.Sort((a, b) => string.CompareOrdinal(a.Id, b.Id));
        return list;
    }

    private void DrawDestinationPanel()
    {
        if (destinationPanelCollapsed)
        {
            Rect compact = DestinationCompactRect();
            DrawRect(compact, LightOrange);
            DrawBorder(compact, Orange, 3);
            GUI.Label(new Rect(compact.x + 14, compact.y + 4, compact.width - 88, compact.height - 8), "\u63a2\u7d22\u76ee\u7684\u5730", helpSectionTitle);
            DrawPanelCollapseButton(DestinationCollapseRect(), true);
            DrawButtonFrame(DestinationCloseRect(), "X", false);
            return;
        }
        DrawRect(destinationRect, Orange);
        DrawRect(Shrink(destinationRect, 8), LightOrange);
        GUI.Label(new Rect(destinationRect.x, destinationRect.y + 18, destinationRect.width, 32), "\u9009\u62e9\u63a2\u7d22\u76ee\u7684\u5730", labelCenter);
        DrawPanelCollapseButton(DestinationCollapseRect(), false);
        DrawButtonFrame(DestinationCloseRect(), "X", false);
        DrawDestinationButton("Forest", 0);
        DrawDestinationButton("Cave", 1);
        DrawDestinationButton("Cliff", 2);
    }

    private void DrawDestinationButton(string destination, int index)
    {
        Rect r = new Rect(destinationRect.x + 54, destinationRect.y + 76 + index * 62, 220, 44);
        DrawRect(r, PanelOrange);
        DrawBorder(r, selectedDestination == destination ? RemoveRed : Orange, selectedDestination == destination ? 5 : 2);
        GUI.Label(r, AreaName(AreaTag(destination)), labelCenter);
    }

    private void DrawRecallPanel()
    {
        if (recallPanelCollapsed)
        {
            Rect compact = RecallCompactRect();
            DrawRect(compact, LightOrange);
            DrawBorder(compact, Orange, 3);
            GUI.Label(new Rect(compact.x + 14, compact.y + 4, compact.width - 88, compact.height - 8), "\u53ec\u56de\u5ba0\u7269", helpSectionTitle);
            DrawPanelCollapseButton(RecallCollapseRect(), true);
            DrawButtonFrame(RecallCloseRect(), "X", false);
            return;
        }
        DrawRect(recallRect, Orange);
        DrawRect(Shrink(recallRect, 8), LightOrange);
        GUI.Label(new Rect(recallRect.x + 24, recallRect.y + 20, recallRect.width - 112, 36), "\u53ec\u56de " + activePet.Name + "\uff1f", labelCenter);
        DrawPanelCollapseButton(RecallCollapseRect(), false);
        DrawButtonFrame(RecallCloseRect(), "X", false);
        GUI.Label(new Rect(recallRect.x, recallRect.y + 62, recallRect.width, 28), "\u5df2\u63a2\u7d22 " + Mathf.FloorToInt(exploreTimer / DemoMinuteSeconds) + " \u5206\u949f", smallCenter);
        DrawButtonFrame(new Rect(recallRect.x + 72, recallRect.y + 112, 110, 42), "\u53d6\u6d88", false);
        DrawButtonFrame(new Rect(recallRect.x + 218, recallRect.y + 112, 110, 42), "\u53ec\u56de", false);
    }

    private void DrawRewardCard()
    {
        if (petState == PetStateType.Award)
        {
            Rect r = new Rect(petPos.x - 150, petPos.y - 148, 300, 74);
            r.x = Mathf.Clamp(r.x, 20, BaseWidth - r.width - 20);
            DrawRect(r, Rgba(255, 244, 211, 235));
            DrawBorder(r, Orange, 3);
            GUI.Label(new Rect(r.x + 12, r.y + 8, r.width - 24, 24), "\u63a2\u7d22\u5956\u52b1\u5305", tooltipTitleStyle);
            GUI.Label(new Rect(r.x + 12, r.y + 34, r.width - 24, 34), "Click the pet to unpack rewards.", tooltipBodyStyle);
            return;
        }

        if (rewardCardTimer <= 0f || string.IsNullOrEmpty(lastRewardTitle)) return;
        bool hasEvent = lastRewardEvent != null;
        Rect card = hasEvent ? new Rect(BaseWidth * 0.5f - 360, 72, 720, 214) : new Rect(BaseWidth * 0.5f - 250, 86, 500, 122);
        DrawRect(new Rect(card.x + 8, card.y + 8, card.width, card.height), Rgba(80, 48, 16, 80));
        DrawRect(card, Rgb(255, 244, 211));
        DrawBorder(card, Orange, 4);
        GUI.Label(new Rect(card.x + 18, card.y + 12, card.width - 36, 28), lastRewardTitle, tooltipTitleStyle);

        if (!hasEvent)
        {
            GUI.Label(new Rect(card.x + 18, card.y + 44, card.width - 36, 66), lastRewardBody, tooltipBodyStyle);
            return;
        }

        Rect art = new Rect(card.x + 18, card.y + 48, 188, 128);
        DrawSpecialEventIllustration(art, lastRewardEvent);
        GUI.Label(new Rect(card.x + 226, card.y + 46, card.width - 246, 26), lastRewardEvent.Title + "  /  " + AreaName(lastRewardEvent.Area), tooltipTitleStyle);
        GUI.Label(new Rect(card.x + 226, card.y + 78, card.width - 246, 54), FormatSpecialEventText(lastRewardEvent), tooltipBodyStyle);
        DrawSpecialEffectBadge(new Rect(card.x + 226, card.y + 142, 190, 36), lastRewardEvent);
        GUI.Label(new Rect(card.x + 226, card.y + 180, card.width - 246, 24), lastRewardBody, tooltipBodyStyle);
    }

    private void DrawSpecialEventIllustration(Rect r, SpecialEventDef evt)
    {
        DrawRect(r, Rgb(226, 238, 218));
        DrawBorder(r, Rgb(178, 112, 32), 3);
        Rect inner = Shrink(r, 5);

        if (evt.Area == Tag.Forest)
        {
            DrawRect(inner, Rgb(130, 200, 126));
            DrawRect(new Rect(inner.x, inner.y, inner.width, inner.height * 0.34f), Rgb(176, 226, 192));
            DrawRect(new Rect(inner.x + 14, inner.y + 56, 20, 58), Rgb(114, 72, 35));
            DrawRect(new Rect(inner.x + 4, inner.y + 28, 50, 38), Rgb(68, 150, 75));
            DrawRect(new Rect(inner.x + 126, inner.y + 52, 18, 60), Rgb(114, 72, 35));
            DrawRect(new Rect(inner.x + 106, inner.y + 22, 58, 42), Rgb(64, 142, 70));
            DrawRect(new Rect(inner.x + 70, inner.y + 20, 28, 28), Rgb(255, 220, 94));
        }
        else if (evt.Area == Tag.Cave)
        {
            DrawRect(inner, Rgb(92, 84, 108));
            DrawRect(new Rect(inner.x, inner.y + inner.height * 0.56f, inner.width, inner.height * 0.44f), Rgb(92, 68, 48));
            DrawRect(new Rect(inner.x + 16, inner.y + 22, 46, 28), Rgb(116, 108, 132));
            DrawRect(new Rect(inner.x + 116, inner.y + 34, 44, 34), Rgb(122, 112, 138));
            DrawRect(new Rect(inner.x + 66, inner.y + 82, 62, 18), Rgb(86, 54, 32));
            DrawRect(new Rect(inner.x + 82, inner.y + 55, 16, 18), Rgb(230, 180, 88));
        }
        else
        {
            DrawRect(inner, Rgb(190, 214, 226));
            DrawRect(new Rect(inner.x, inner.y + inner.height * 0.68f, inner.width, inner.height * 0.32f), Rgb(126, 110, 92));
            DrawRect(new Rect(inner.x + 18, inner.y + 42, 62, 70), Rgb(132, 118, 100));
            DrawRect(new Rect(inner.x + 76, inner.y + 60, 48, 52), Rgb(158, 142, 116));
            DrawRect(new Rect(inner.x + 126, inner.y + 20, 24, 92), Rgb(160, 148, 128));
            DrawRect(new Rect(inner.x + 112, inner.y + 64, 22, 42), Rgb(84, 178, 210));
            DrawRect(new Rect(inner.x + 104, inner.y + 100, 42, 10), Rgb(106, 196, 222));
        }

        DrawEventPetIcon(new Rect(inner.x + 70, inner.y + 62, 44, 44), evt.PetId);
        DrawStatChangeIcon(new Rect(inner.x + 132, inner.y + 82, 34, 34), evt);
    }

    private void DrawEventPetIcon(Rect r, string petId)
    {
        Color body = petId == "001" ? Rgb(214, 164, 92) : petId == "002" ? Rgb(140, 112, 82) : Rgb(230, 236, 236);
        Color accent = petId == "001" ? Rgb(112, 74, 42) : petId == "002" ? Rgb(236, 176, 132) : Rgb(170, 184, 194);
        DrawRect(new Rect(r.x + 8, r.y + 14, 28, 24), body);
        DrawRect(new Rect(r.x + 11, r.y + 4, 22, 20), body);
        DrawRect(new Rect(r.x + 7, r.y + 10, 8, 12), accent);
        DrawRect(new Rect(r.x + 30, r.y + 10, 8, 12), accent);
        DrawRect(new Rect(r.x + 15, r.y + 12, 4, 4), Rgb(42, 38, 36));
        DrawRect(new Rect(r.x + 25, r.y + 12, 4, 4), Rgb(42, 38, 36));
        DrawRect(new Rect(r.x + 20, r.y + 20, 5, 4), petId == "003" ? Rgb(238, 154, 58) : Rgb(80, 50, 35));
    }

    private void DrawStatChangeIcon(Rect r, SpecialEventDef evt)
    {
        Color c = evt.Stat == StatType.Energy ? Rgb(83, 141, 214) : evt.Stat == StatType.Clean ? Rgb(75, 180, 167) : Rgb(232, 142, 57);
        DrawRect(r, Rgba(255, 246, 212, 220));
        DrawBorder(r, c, 2);
        DrawRect(new Rect(r.x + 8, r.y + 8, 18, 18), c);
        GUI.Label(new Rect(r.x, r.y + 16, r.width, 18), evt.Value >= 100 ? "^" : "v", smallCenter);
    }

    private void DrawSpecialEffectBadge(Rect r, SpecialEventDef evt)
    {
        Color c = evt.Value >= 100 ? Rgb(72, 166, 86) : Rgb(198, 78, 50);
        DrawRect(r, Rgba(255, 236, 184, 230));
        DrawBorder(r, c, 3);
        GUI.Label(r, evt.EffectText, helpMeta);
    }

    private void DrawExploringPetIcon()
    {
        if (!exploring) return;
        float x = explorationSide < 0 ? 30 : BaseWidth - 70;
        float y = BaseHeight - BlockedBottomCells * Cell - 160;
        Rect icon = new Rect(x, y, 42, 42);
        DrawRect(icon, Rgb(230, 202, 72));
        DrawBorder(icon, Orange, 3);
        string text = petState == PetStateType.Back ? "Back " + Mathf.CeilToInt(5f - petStateTimer) + "s" :
            exploreDestination + " " + Mathf.CeilToInt(exploreDuration - exploreTimer) + "s";
        GUI.Label(new Rect(x - 68, y - 28, 178, 24), text, smallCenter);
    }

    private void DrawExploreEdgeMask()
    {
        if (!draggingPet) return;
        DrawRect(new Rect(0, 0, ExploreEdgeCells * Cell, BaseHeight), Rgba(255, 255, 255, 90));
        DrawRect(new Rect(BaseWidth - ExploreEdgeCells * Cell, 0, ExploreEdgeCells * Cell, BaseHeight), Rgba(255, 255, 255, 90));
    }

    private void DrawHelpButton()
    {
        Rect r = HelpButtonRect();
        DrawRect(r, helpPanelOpen ? Rgb(206, 102, 6) : Rgb(255, 224, 148));
        DrawBorder(r, Rgb(197, 103, 18), 3);
        GUI.Label(r, "\u8bf4\u660e", helpButtonText);
        QueueTooltip(r, "\u6e38\u620f\u8bf4\u660e", "\u67e5\u770b\u684c\u5ba0\u4e92\u52a8\u3001\u7167\u6599\u3001\u63a2\u7d22\u548c\u5efa\u9020\u65b9\u6cd5\u3002");
    }

    private void DrawToyButton()
    {
        Rect r = ToyButtonRect();
        DrawRect(r, toyAimMode ? Rgb(255, 200, 111) : Rgb(255, 224, 148));
        DrawBorder(r, Rgb(197, 103, 18), 3);
        GUI.Label(r, "\u73a9\u7403", helpButtonText);
        QueueTooltip(r, "\u73a9\u7403", toyAimMode ? "\u70b9\u5730\u9762\u628a\u7403\u4e22\u8fc7\u53bb\u3002" : "\u5148\u70b9\u73a9\u7403\uff0c\u518d\u70b9\u5730\u9762\uff0c\u5ba0\u7269\u4f1a\u8ffd\u8fc7\u53bb\u3002");
    }

    private void DrawToy()
    {
        if (!toyActive && !toyAimMode) return;
        if (toyAimMode)
        {
            Vector2 p = new Vector2(Mathf.Clamp(virtualMouse.x, 120, BaseWidth - 120), SurfaceCenterYAt(virtualMouse.x) + 26);
            DrawRect(new Rect(p.x - 10, p.y - 10, 20, 20), Rgba(64, 150, 222, 120));
            DrawBorder(new Rect(p.x - 10, p.y - 10, 20, 20), Rgb(40, 98, 160), 2);
            return;
        }

        float bob = Mathf.Sin(toySpin) * 2f;
        Rect ball = new Rect(toyPos.x - 12, toyPos.y - 12 + bob, 24, 24);
        DrawRect(ball, Rgb(62, 146, 222));
        DrawRect(new Rect(ball.x + 6, ball.y + 4, 5, 16), Rgb(255, 236, 128));
        DrawBorder(ball, Rgb(35, 88, 150), 2);
    }

    private void DrawHelpPanel()
    {
        if (helpPanelCollapsed)
        {
            Rect compact = HelpCollapsedRect();
            DrawRect(new Rect(compact.x + 8, compact.y + 8, compact.width, compact.height), Rgba(78, 44, 8, 70));
            DrawRect(compact, Rgb(255, 218, 142));
            DrawBorder(compact, Rgb(214, 111, 16), 4);
            GUI.Label(new Rect(compact.x + 20, compact.y + 8, compact.width - 130, compact.height - 16), "\u6e38\u620f\u8bf4\u660e", helpSectionTitle);
            DrawPanelCollapseButton(HelpCollapseRect(), true);
            DrawButtonFrame(HelpCloseRect(), "X", false);
            return;
        }
        Rect r = HelpPanelRect();
        DrawRect(new Rect(0, 0, BaseWidth, BaseHeight), Rgba(70, 48, 24, 88));
        DrawRect(new Rect(r.x + 12, r.y + 16, r.width, r.height), Rgba(78, 44, 8, 70));
        DrawRect(r, Rgb(255, 241, 204));
        DrawBorder(r, Rgb(214, 111, 16), 6);
        DrawRect(new Rect(r.x + 6, r.y + 6, r.width - 12, 82), Rgb(255, 218, 142));
        DrawRect(new Rect(r.x + 6, r.y + 88, r.width - 12, 3), Rgb(230, 151, 43));
        GUI.Label(new Rect(r.x + 42, r.y + 20, 360, 38), "\u684c\u5ba0\u6e38\u620f\u8bf4\u660e", helpTitle);
        GUI.Label(new Rect(r.x + 44, r.y + 56, 760, 24), "\u5148\u966a\u4f34\u548c\u7167\u6599\u5ba0\u7269\uff0c\u9700\u8981\u65b0\u5bb6\u5177\u65f6\u518d\u8fdb\u5165\u5efa\u9020\u3002", helpSubtitle);
        DrawHelpPill(new Rect(r.x + 820, r.y + 28, 94, 34), "F8 \u5efa\u9020");
        DrawHelpPill(new Rect(r.x + 924, r.y + 28, 88, 34), "Esc \u5173\u95ed");
        DrawHelpPill(new Rect(r.x + 1022, r.y + 28, 104, 34), "\u81ea\u52a8\u5b58\u6863");
        DrawPanelCollapseButton(HelpCollapseRect(), false);
        DrawButtonFrame(HelpCloseRect(), "X", false);
        DrawHelpTabs(r);
        DrawHelpPageV2(new Rect(r.x + 32, r.y + 152, r.width - 64, r.height - 232));
        GUI.Label(new Rect(r.x + 46, r.y + r.height - 68, 820, 28), "\u63a8\u8350\u6d41\u7a0b\uff1a\u6478\u6478 / \u73a9\u7403 / \u7167\u6599 -> \u63a2\u7d22 -> \u9700\u8981\u65b0\u5bb6\u5177\u65f6\u6309 F8 \u5efa\u9020\u3002", helpMeta);
        DrawButtonFrame(HelpStartRect(), "\u5f00\u59cb\u6e38\u620f", false);
    }

    private void DrawHelpTabs(Rect panel)
    {
        string[] names = { "\u5165\u95e8", "\u5efa\u623f", "\u5ba0\u7269", "\u63a2\u7d22", "\u5151\u6362", "\u89e3\u9501" };
        for (int i = 0; i < names.Length; i++)
        {
            Rect tab = HelpTabRect(i);
            DrawRect(tab, helpPage == i ? Orange : Rgb(255, 231, 174));
            DrawBorder(tab, Rgb(211, 124, 28), 2);
            GUI.Label(tab, names[i], helpButtonText);
        }
    }

    private void DrawDesktopPetPanel()
    {
        Rect panel = DesktopPetPanelRect();
        DrawRect(panel, Rgba(255, 244, 211, 230));
        DrawBorder(panel, Rgb(210, 118, 24), 3);

        GUI.Label(new Rect(panel.x + 14, panel.y + 8, 210, 24),
            activePet.Name + " · " + PetStateLabel(petState), helpSectionTitle);
        GUI.Label(new Rect(panel.x + 14, panel.y + 38, 210, 20),
            "\u559c\u6b22\uff1a" + AreaName(activePet.LikeTag) + "    \u5fc3\u60c5 " + Mathf.RoundToInt(petMood), tooltipBodyStyle);

        Rect moodBack = new Rect(panel.x + 14, panel.y + 66, 194, 12);
        DrawRect(moodBack, Rgb(225, 213, 184));
        DrawRect(new Rect(moodBack.x, moodBack.y, moodBack.width * Mathf.Clamp01(petMood / 100f), moodBack.height), Rgb(225, 127, 115));
        DrawBorder(moodBack, Rgb(177, 112, 56), 1);

        string[] labels = {
            "\u6478\u6478", "\u73a9\u7403", "\u5582\u98df", "\u6d17\u6fa1",
            "\u4f11\u606f", "\u63a2\u7d22", "\u5efa\u9020"
        };
        string[] tips = {
            "\u8f7b\u70b9\u5ba0\u7269\uff0c\u63d0\u5347\u5fc3\u60c5\u3002",
            "\u70b9\u51fb\u540e\u518d\u70b9\u5730\u9762\uff0c\u5ba0\u7269\u4f1a\u8ffd\u7403\u3002",
            "\u4f7f\u7528\u5ba0\u7269\u7cae\u6062\u590d\u9971\u8179\u3002\u6709\u996d\u7897\u65f6\u4f1a\u4e3b\u52a8\u8d70\u8fc7\u53bb\u3002",
            "\u4f7f\u7528\u6c34\u6062\u590d\u6e05\u6d01\u3002\u6709\u6d74\u76c6\u65f6\u4f1a\u4e3b\u52a8\u8d70\u8fc7\u53bb\u3002",
            "\u4f7f\u7528\u7535\u529b\u6062\u590d\u7cbe\u529b\u3002\u6709\u5e8a\u65f6\u4f1a\u4e3b\u52a8\u8d70\u8fc7\u53bb\u3002",
            "\u9009\u62e9\u68ee\u6797\u3001\u6d1e\u7a74\u6216\u5ced\u58c1\uff0c\u8ba9\u5ba0\u7269\u5916\u51fa\u5e26\u56de\u6750\u6599\u3002",
            "\u6309 F8 \u8fdb\u5165\u5efa\u9020\uff0c\u4e3a\u5ba0\u7269\u6269\u5efa\u751f\u6d3b\u7a7a\u95f4\u3002"
        };

        for (int i = 0; i < labels.Length; i++)
        {
            Rect button = DesktopPetActionRect(i);
            DrawButtonFrame(button, labels[i], i == 1 && toyAimMode);
            QueueTooltip(button, labels[i], tips[i]);
        }

        GUI.Label(new Rect(panel.x + 232, panel.y + 62, panel.width - 248, 24),
            "\u65e5\u5e38\u6a21\u5f0f\u53ef\u76f4\u63a5\u966a\u4f34\u548c\u7167\u6599\uff1b\u5bb6\u5177\u4f1a\u8ba9\u5ba0\u7269\u5b66\u4f1a\u81ea\u4e3b\u751f\u6d3b\u3002", helpSubtitle);
    }

    private Rect DesktopPetPanelRect()
    {
        return new Rect(32, 72, 812, 94);
    }

    private Rect DesktopPetActionRect(int index)
    {
        Rect panel = DesktopPetPanelRect();
        return new Rect(panel.x + 232 + index * 80, panel.y + 14, 72, 38);
    }

    private bool HandleDesktopPetPanelClick()
    {
        if (buildMode) return false;
        for (int i = 0; i < 7; i++)
        {
            if (!DesktopPetActionRect(i).Contains(virtualMouse)) continue;
            if (i == 0)
            {
                TriggerPetting();
            }
            else if (i == 1)
            {
                toyAimMode = !toyAimMode;
                Toast(toyAimMode ? "\u70b9\u5730\u9762\u628a\u7403\u4e22\u8fc7\u53bb" : "\u5df2\u53d6\u6d88\u73a9\u7403");
            }
            else if (i == 2)
            {
                StartDesktopCare(PetStateType.Eat, "Bowl", "0503", "\u5ba0\u7269\u7cae");
            }
            else if (i == 3)
            {
                StartDesktopCare(PetStateType.Shower, "WashTub", "0501", "\u6c34");
            }
            else if (i == 4)
            {
                StartDesktopCare(PetStateType.Rest, "Bed", "0502", "\u7535\u529b");
            }
            else if (i == 5)
            {
                OpenDestinationPanel(petPos.x < BaseWidth * 0.5f ? -1 : 1);
            }
            else
            {
                SetBuildMode(true);
            }
            return true;
        }
        return DesktopPetPanelRect().Contains(virtualMouse);
    }

    private void StartDesktopCare(PetStateType recovery, string furnitureKind, string resourceId, string resourceName)
    {
        if (exploring)
        {
            Toast("\u5ba0\u7269\u8fd8\u5728\u63a2\u7d22\uff0c\u5148\u628a\u5b83\u53ec\u56de\u6765");
            return;
        }
        if (Count(resourceId) <= 0)
        {
            Toast(resourceName + "\u4e0d\u8db3\uff0c\u53ef\u4ee5\u7528\u63a2\u7d22\u6750\u6599\u5151\u6362");
            return;
        }

        if (TryPickFurnitureTargetByKind(furnitureKind, out petTarget, out activeFurnitureId))
        {
            ChangePetState(PetStateType.FurnitureApproach, FurnitureApproachLabel(activeFurnitureId));
            return;
        }

        activeFurnitureId = "";
        ChangePetState(recovery,
            recovery == PetStateType.Eat ? "\u5403\u70b9\u5fc3  +\u9971\u8179" :
            recovery == PetStateType.Shower ? "\u7b80\u5355\u6e05\u6d01  +\u6e05\u6d01" :
            "\u539f\u5730\u5c0f\u7761  +\u7cbe\u529b");
    }

    private void DrawHelpPage(Rect area)
    {
        float gap = 22;
        float colW = (area.width - gap) * 0.5f;
        Rect left = new Rect(area.x, area.y, colW, area.height);
        Rect right = new Rect(area.x + colW + gap, area.y, colW, area.height);

        if (helpPage == 2)
        {
            DrawManualLines(left, "\u5ba0\u7269\u72b6\u6001", new string[] {
                "\u7cbe\uff1a\u7cbe\u529b\u3002\u6563\u6b65\u548c\u63a2\u7d22\u4f1a\u4e0b\u964d\uff0c\u7761\u89c9\u53ef\u6062\u590d\u3002",
                "\u6d01\uff1a\u6e05\u6d01\u5ea6\u3002\u6d3b\u52a8\u548c\u5916\u51fa\u4f1a\u4e0b\u964d\uff0c\u6d17\u6fa1\u53ef\u6062\u590d\u3002",
                "\u9971\uff1a\u9971\u8179\u5ea6\u3002\u6570\u503c\u8d8a\u4f4e\u8d8a\u997f\uff0c\u5403\u996d\u53ef\u6062\u590d\u3002",
                "\u6bcf\u53ea\u5ba0\u7269\u90fd\u6709\u72ec\u7acb\u72b6\u6001\uff0c\u5207\u6362\u5ba0\u7269\u4e0d\u4f1a\u4e92\u76f8\u8986\u76d6\u3002",
                "\u5ba0\u7269\u4f1a\u6309\u65f6\u95f4\u4e3b\u52a8\u5403\u996d\u3001\u6d17\u6fa1\u548c\u7761\u89c9\u3002",
                "\u60ac\u505c\u5728\u5ba0\u7269\u4e0b\u65b9\u7684\u72b6\u6001\u6761\u4e0a\uff0c\u53ef\u67e5\u770b\u6570\u503c\u548c\u6062\u590d\u65b9\u6cd5\u3002"
            });
            DrawManualLines(right, "\u8d44\u6e90\u5bf9\u5e94\u5173\u7cfb", new string[] {
                "\u5e8a + \u7535\u529b\uff1a\u7761\u89c9\uff0c\u6062\u590d\u7cbe\u529b\u3002",
                "\u996d\u7897 + \u5ba0\u7269\u7cae\uff1a\u5403\u996d\uff0c\u6062\u590d\u9971\u8179\u5ea6\u3002",
                "\u6d74\u76c6 + \u6c34\uff1a\u6d17\u6fa1\uff0c\u6062\u590d\u6e05\u6d01\u5ea6\u3002",
                "\u9876\u90e8\u201c\u6c34 / \u7535 / \u7cae\u201d\u4f1a\u5b9e\u65f6\u663e\u793a\u5f53\u524d\u5e93\u5b58\u3002",
                "\u8d44\u6e90\u4e0d\u8db3\u65f6\uff0c\u5230\u5151\u6362\u9875\u4f7f\u7528\u63a2\u7d22\u5e26\u56de\u7684\u6750\u6599\u8fdb\u884c\u8865\u5145\u3002",
                "\u6062\u590d\u8fdb\u884c\u65f6\uff0c\u72b6\u6001\u6761\u4f1a\u663e\u793a + \u53f7\u548c\u5b9e\u65f6\u589e\u957f\u7684\u6570\u503c\u3002"
            });
            return;
        }

        if (helpPage == 0)
        {
            DrawManualLines(left, "\u4ece\u96f6\u5f00\u59cb", new string[] {
                "1. 按 F8 进入建造模式，右侧会打开建造菜单。",
                "2. 先放方块围出外框：地板、左右墙、屋顶。",
                "3. 放一扇门，再切到墙壁，把房间内部铺满背景墙。",
                "4. 切到房间页，点 ?，再点房间内部做检测。",
                "5. 合格后宠物会把这里当成房间，家具也会开始有意义。",
                "6. 把宠物拖到边缘去探索，带回材料，再继续扩建。"
            });
            DrawManualLines(right, "\u5e38\u7528\u64cd\u4f5c", new string[] {
                "拖宠物：按住宠物移动，日常模式和建造模式都可以拖。",
                "点击宠物：抚摸它，连续点会触发更明显的反应。",
                "拖到高处松手：宠物会下落，落地有反弹动作。",
                "鼠标停住：宠物会主动走向鼠标并互动。",
                "右上角 ?：随时打开本说明。",
                "Esc：关闭当前面板或退出建造模式。"
            });
        }
        else if (helpPage == 1)
        {
            DrawManualLines(left, "\u5408\u683c\u623f\u95f4", new string[] {
                "外轮廓必须封闭：可用实心方块、门、平台围住。",
                "必须有门：没有门会提示房间无法进出。",
                "内部要铺背景墙：连续缺墙会判定为少背景墙。",
                "大小限制：内部面积需要 60 到 300 格。",
                "点房间页的 ?，再点室内空格，才会进行检测。",
                "检测合格后，当前宠物会尝试入住这个房间。"
            });
            DrawManualLines(right, "\u653e\u7f6e\u989c\u8272", new string[] {
                "绿色预览：当前位置可以放置。",
                "红色预览：重叠、缺支撑，或家具条件不满足。",
                "灰色预览：超出可建造区域。",
                "门：要放在地板或草地上，不能和方块重叠。",
                "床、碗、浴盆：放好后可让宠物恢复状态。",
                "舒适家具越多，宠物解锁的行为越多。"
            });
        }
        else if (helpPage == 2)
        {
            DrawManualLines(left, "\u4e09\u6761\u72b6\u6001", new string[] {
                "精：精力。蓝色条，探索、奔跑会消耗。",
                "洁：清洁度。绿色条，外出或活动会慢慢下降。",
                "饱：饱腹值。橙色条，越低表示越饿。",
                "条右侧显示具体数值，恢复时会出现 +。",
                "低于 10 时会进入疲惫、饥饿或脏脏状态。",
                "拖到对应家具上松手，可手动触发恢复。"
            });
            DrawManualLines(right, "\u6062\u590d\u65b9\u6cd5", new string[] {
                "床：恢复精力，消耗水费。",
                "饭碗：恢复饱腹，消耗宠物粮。",
                "浴盆：恢复清洁，消耗电费。",
                "恢复不是免费：每恢复 1 点会消耗 1 份资源。",
                "如果没恢复，通常是舒适度不够或资源不足。",
                "合格房间舒适度越高，宠物越会主动使用家具。"
            });
        }
        else if (helpPage == 3)
        {
            DrawManualLines(left, "\u600e\u4e48\u83b7\u5f97\u6750\u6599", new string[] {
                "把宠物拖到屏幕左边或右边 3 格边缘。",
                "弹出目的地菜单后，先点一次目的地选中。",
                "再点同一个目的地，宠物才会真正出发。",
                "宠物离开后边缘会显示探索图标。",
                "回来后点奖励包，获得材料和可能的事件。",
                "拆除已放置物品也会把物品收回库存。"
            });
            DrawManualLines(right, "\u4e09\u4e2a\u533a\u57df", new string[] {
                "森林：木块多，土块中等，石块少。",
                "洞穴：土块多，石块中等，木块少。",
                "峭壁：石块多，木块中等，土块少。",
                "护主犬喜欢森林，探索效率更高。",
                "小地鼠喜欢洞穴，探索效率更高。",
                "雪绒鸟喜欢峭壁，探索效率更高。"
            });
        }
        else if (helpPage == 4)
        {
            DrawManualLines(left, "\u5151\u6362\u662f\u4ec0\u4e48", new string[] {
                "兑换就是用已有材料合成新物品。",
                "点建造菜单顶部的“兑换”进入兑换模式。",
                "左侧分类仍然有效：方块、家具、墙壁、背景、道具。",
                "点击物品后，如果材料够，会扣材料并增加该物品。",
                "材料不够的物品会变灰，点击不会成功。",
                "兑换后再切回建造，把新物品放进场景。"
            });
            DrawManualLines(right, "\u5e38\u89c1\u7528\u9014", new string[] {
                "木、土、石是基础材料，主要来自探索。",
                "方块和平台用来扩建房屋结构。",
                "墙壁用于填充房间内部背景墙。",
                "床、碗、浴盆用于恢复宠物状态。",
                "灯、桌椅、沙发提高舒适度。",
                "水费、电费、宠物粮是恢复状态的消耗资源。"
            });
        }
        else
        {
            DrawManualLines(left, "\u5ba0\u7269\u89e3\u9501", new string[] {
                "护主犬：默认拥有，适合森林探索。",
                "小地鼠：需要检测出合格的洞穴标签房间。",
                "雪绒鸟：需要检测出合格的洞穴标签房间。",
                "房间标签来自房间内物品舒适度标签。",
                "某类标签舒适度占比达到 60%，房间会成为该标签。",
                "解锁后点左上角宠物按钮即可切换。"
            });
            DrawManualLines(right, "\u623f\u95f4\u6807\u7b7e\u548c\u52a0\u6210", new string[] {
                "森林标签：护主犬喜欢，雪绒鸟讨厌。",
                "洞穴标签：小地鼠喜欢，护主犬讨厌。",
                "峭壁标签：雪绒鸟喜欢，小地鼠讨厌。",
                "住在喜欢标签房间：探索效率和有效舒适度提高。",
                "住在讨厌标签房间：探索效率和有效舒适度降低。",
                "检测房间成功后，当前宠物会被分配到该房间。"
            });
        }
    }

    private void DrawHelpPageV2(Rect area)
    {
        float gap = 22f;
        float colW = (area.width - gap) * 0.5f;
        Rect left = new Rect(area.x, area.y, colW, area.height);
        Rect right = new Rect(area.x + colW + gap, area.y, colW, area.height);

        if (helpPage == 0)
        {
            DrawManualLines(left, "\u5148\u966a\u5ba0\u7269", new string[] {
                "1. \u70b9\u5ba0\u7269\u662f\u6478\u6478\uff0c\u53cc\u51fb\u4f1a\u770b\u5230\u7279\u6b8a\u53cd\u5e94\u3002",
                "2. \u6309\u4f4f\u53ef\u62d6\u52a8\uff0c\u9ad8\u5904\u677e\u624b\u4f1a\u4e0b\u843d\u5e76\u53cd\u5f39\u3002",
                "3. \u70b9\u201c\u73a9\u7403\u201d\u540e\u518d\u70b9\u5730\u9762\uff0c\u5b83\u4f1a\u8ffd\u8fc7\u53bb\u3002",
                "4. \u9f20\u6807\u505c\u4f4f\u4e00\u4f1a\u513f\uff0c\u5b83\u4f1a\u4e3b\u52a8\u6765\u627e\u4f60\u3002",
                "5. \u65e5\u5e38\u9762\u677f\u53ef\u76f4\u63a5\u5582\u98df\u3001\u6d17\u6fa1\u3001\u4f11\u606f\u548c\u63a2\u7d22\u3002",
                "6. \u4e0d\u9700\u8981\u5148\u5efa\u597d\u623f\u5b50\uff0c\u6253\u5f00\u6e38\u620f\u5c31\u80fd\u966a\u4f34\u5ba0\u7269\u3002"
            });
            DrawManualLines(right, "\u65e5\u5e38\u64cd\u4f5c", new string[] {
                "\u6478\u6478\uff1a\u589e\u52a0\u5fc3\u60c5\uff1b\u8fde\u7eed\u70b9\u592a\u591a\u4f1a\u60f9\u5b83\u70e6\u3002",
                "\u5582\u98df\uff1a\u6d88\u8017\u5ba0\u7269\u7cae\uff0c\u6062\u590d\u6a59\u8272\u9971\u8179\u6761\u3002",
                "\u6d17\u6fa1\uff1a\u6d88\u8017\u6c34\uff0c\u6062\u590d\u7eff\u8272\u6e05\u6d01\u6761\u3002",
                "\u4f11\u606f\uff1a\u6d88\u8017\u7535\u529b\uff0c\u6062\u590d\u84dd\u8272\u7cbe\u529b\u6761\u3002",
                "\u63a2\u7d22\uff1a\u9009\u62e9\u5730\u70b9\uff0c\u7b49\u5b83\u5e26\u56de\u6750\u6599\u548c\u5c0f\u6545\u4e8b\u3002",
                "F8\uff1a\u53ea\u5728\u60f3\u4e3a\u5ba0\u7269\u5e03\u7f6e\u65b0\u5bb6\u65f6\u8fdb\u5165\u5efa\u9020\u3002"
            });
        }
        else if (helpPage == 1)
        {
            DrawManualLines(left, "\u5408\u683c\u623f\u95f4", new string[] {
                "\u7528\u65b9\u5757\u505a\u5730\u677f\u3001\u5de6\u53f3\u5899\u548c\u5c4b\u9876\uff0c\u8f6e\u5ed3\u5fc5\u987b\u5c01\u95ed\u3002",
                "\u95e8\u662f 1x3 \u683c\uff0c\u8981\u843d\u5730\u3001\u5d4c\u5899\uff0c\u5185\u5916\u90fd\u80fd\u7ad9\u7acb\u3002",
                "\u5185\u90e8\u94fa\u80cc\u666f\u5899\uff0c\u4e0d\u80fd\u7559\u8fde\u7eed 5 \u683c\u7684\u5927\u6d1e\u3002",
                "\u623f\u95f4\u5185\u90e8\u9762\u79ef\u9700\u8981 60 \u5230 300 \u683c\u3002",
                "\u653e\u706f\u548c\u5e8a/\u6905\u5b50/\u6c99\u53d1\uff0c\u5e76\u7559\u51fa\u53ef\u7ad9\u7acb\u4f4d\u7f6e\u3002",
                "\u5230\u201c\u623f\u95f4\u201d\u9875\u70b9\u201c\uff1f\u201d\uff0c\u518d\u70b9\u5ba4\u5185\u68c0\u6d4b\u3002"
            });
            DrawManualLines(right, "\u5efa\u9020\u4e0e\u5ba0\u7269", new string[] {
                "\u7eff\u8272\u9884\u89c8\u53ef\u653e\uff1b\u7ea2\u8272\u8868\u793a\u91cd\u53e0\u6216\u7f3a\u652f\u6491\uff1b\u7070\u8272\u8868\u793a\u8d8a\u754c\u3002",
                "\u5b9e\u5fc3\u5899\u4f1a\u6321\u4f4f\u5ba0\u7269\uff0c\u5b83\u53ea\u4f1a\u4ece\u6709\u6548\u95e8\u8fdb\u623f\u3002",
                "\u5e8a\u3001\u996d\u7897\u548c\u6d74\u76c6\u8ba9\u5ba0\u7269\u5b66\u4f1a\u81ea\u4e3b\u7167\u6599\u3002",
                "\u706f\u3001\u6905\u5b50\u548c\u6c99\u53d1\u63d0\u9ad8\u8212\u9002\u5ea6\uff0c\u89e3\u9501\u66f4\u591a\u884c\u4e3a\u3002",
                "\u623f\u95f4\u73af\u5883\u6807\u7b7e\u4f1a\u6539\u53d8\u5ba0\u7269\u7684\u63a2\u7d22\u6548\u7387\u3002",
                "\u5efa\u9020\u662f\u6539\u5584\u684c\u5ba0\u751f\u6d3b\u7684\u624b\u6bb5\uff0c\u4e0d\u662f\u5fc5\u505a\u7684\u95ef\u5173\u3002"
            });
        }
        else if (helpPage == 2)
        {
            DrawManualLines(left, "\u4e09\u6761\u72b6\u6001", new string[] {
                "\u84dd\u8272\u201c\u7cbe\u201d\uff1a\u7cbe\u529b\uff0c\u6563\u6b65\u548c\u63a2\u7d22\u4f1a\u6d88\u8017\u3002",
                "\u7eff\u8272\u201c\u6d01\u201d\uff1a\u6e05\u6d01\uff0c\u6d3b\u52a8\u548c\u67d0\u4e9b\u4e8b\u4ef6\u4f1a\u964d\u4f4e\u3002",
                "\u6a59\u8272\u201c\u9971\u201d\uff1a\u9971\u8179\uff0c\u6570\u503c\u8d8a\u4f4e\u8d8a\u997f\u3002",
                "\u72b6\u6001\u4f4e\u65f6\u5ba0\u7269\u4f1a\u663e\u793a\u9700\u6c42\uff0c\u4e5f\u4f1a\u5c1d\u8bd5\u81ea\u5df1\u7167\u6599\u3002",
                "\u4e09\u53ea\u5ba0\u7269\u5404\u81ea\u4fdd\u5b58\u72b6\u6001\uff0c\u5207\u6362\u540e\u4e0d\u4f1a\u4e32\u8054\u3002",
                "\u5fc3\u60c5\u7531\u6478\u6478\u3001\u73a9\u7403\u548c\u8212\u9002\u5bb6\u5177\u63d0\u5347\u3002"
            });
            DrawManualLines(right, "\u7167\u6599\u65b9\u5f0f", new string[] {
                "\u65e5\u5e38\u9762\u677f\u53ef\u4ee5\u968f\u65f6\u7167\u6599\uff0c\u6ca1\u6709\u5bb6\u5177\u4e5f\u80fd\u4f7f\u7528\u3002",
                "\u6709\u996d\u7897\u65f6\uff0c\u70b9\u5582\u98df\u4f1a\u5148\u8d70\u5230\u996d\u7897\u65c1\u3002",
                "\u6709\u6d74\u76c6\u65f6\uff0c\u70b9\u6d17\u6fa1\u4f1a\u5148\u8d70\u5230\u6d74\u76c6\u65c1\u3002",
                "\u6709\u5e8a\u65f6\uff0c\u70b9\u4f11\u606f\u4f1a\u5148\u8d70\u5230\u5e8a\u8fb9\u3002",
                "\u653e\u5bf9\u5bb6\u5177\u540e\uff0c\u5ba0\u7269\u4f1a\u6309\u65f6\u95f4\u548c\u9700\u6c42\u81ea\u4e3b\u4f7f\u7528\u3002",
                "\u9876\u90e8\u201c\u6c34 / \u7535 / \u7cae\u201d\u663e\u793a\u5f53\u524d\u7167\u6599\u8d44\u6e90\u3002"
            });
        }
        else if (helpPage == 3)
        {
            DrawManualLines(left, "\u600e\u4e48\u63a2\u7d22", new string[] {
                "\u70b9\u65e5\u5e38\u9762\u677f\u7684\u201c\u63a2\u7d22\u201d\uff0c\u6216\u628a\u5ba0\u7269\u62d6\u5230\u5c4f\u5e55\u8fb9\u7f18\u3002",
                "\u5728\u5f39\u51fa\u9762\u677f\u4e2d\u9009\u68ee\u6797\u3001\u6d1e\u7a74\u6216\u5ced\u58c1\u3002",
                "\u5ba0\u7269\u79bb\u5f00\u540e\uff0c\u5c4f\u5e55\u8fb9\u7f18\u4f1a\u4fdd\u7559\u63a2\u7d22\u56fe\u6807\u3002",
                "\u70b9\u56fe\u6807\u53ef\u63d0\u524d\u53ec\u56de\uff1b\u8ba1\u65f6\u7ed3\u675f\u4e5f\u4f1a\u81ea\u52a8\u56de\u6765\u3002",
                "\u5f52\u6765\u540e\u70b9\u5956\u52b1\u5361\uff0c\u6536\u53d6\u6728\u3001\u571f\u3001\u77f3\u6750\u6599\u3002",
                "\u6bcf\u6b21\u63a2\u7d22\u6700\u591a\u51fa\u73b0\u4e00\u4e2a\u7279\u6b8a\u4e8b\u4ef6\u3002"
            });
            DrawManualLines(right, "\u4e09\u4e2a\u533a\u57df", new string[] {
                "\u68ee\u6797\uff1a\u6728\u6750\u591a\uff0c\u62a4\u4e3b\u72ac\u6548\u7387\u66f4\u9ad8\u3002",
                "\u6d1e\u7a74\uff1a\u571f\u6750\u591a\uff0c\u5c0f\u5730\u9f20\u6548\u7387\u66f4\u9ad8\u3002",
                "\u5ced\u58c1\uff1a\u77f3\u6750\u591a\uff0c\u96ea\u7ed2\u9e1f\u6548\u7387\u66f4\u9ad8\u3002",
                "\u559c\u6b22\u7684\u73af\u5883\u4f1a\u63d0\u9ad8\u63a2\u7d22\u6548\u7387\u548c\u623f\u95f4\u8212\u9002\u5ea6\u3002",
                "\u8ba8\u538c\u7684\u73af\u5883\u4f1a\u964d\u4f4e\u63a2\u7d22\u6548\u7387\u548c\u8212\u9002\u5ea6\u3002",
                "\u4e09\u53ea\u5ba0\u7269\u7684\u63a2\u7d22\u51b7\u5374\u5206\u522b\u8bb0\u5f55\u3002"
            });
        }
        else if (helpPage == 4)
        {
            DrawManualLines(left, "\u5151\u6362\u662f\u4ec0\u4e48", new string[] {
                "\u5151\u6362\u662f\u7528\u63a2\u7d22\u6750\u6599\u6362\u5bb6\u5177\u3001\u65b9\u5757\u548c\u7167\u6599\u8d44\u6e90\u3002",
                "\u6309 F8\uff0c\u70b9\u5efa\u9020\u9762\u677f\u9876\u90e8\u7684\u201c\u5151\u6362\u201d\u3002",
                "\u5de6\u4fa7\u5206\u7c7b\u53ef\u5207\u6362\u65b9\u5757\u3001\u5bb6\u5177\u3001\u5899\u58c1\u3001\u80cc\u666f\u548c\u9053\u5177\u3002",
                "\u6ee1\u8db3\u914d\u65b9\u540e\u70b9\u7269\u54c1\uff0c\u6750\u6599\u51cf\u5c11\uff0c\u7269\u54c1\u5e93\u5b58\u589e\u52a0\u3002",
                "\u6750\u6599\u4e0d\u8db3\u65f6\u6309\u94ae\u7f6e\u7070\uff0c\u60ac\u505c\u53ef\u770b\u5230\u5177\u4f53\u9700\u6c42\u3002",
                "\u6c34\u3001\u7535\u529b\u548c\u5ba0\u7269\u7cae\u4e5f\u5728\u201c\u9053\u5177\u201d\u9875\u8865\u5145\u3002"
            });
            DrawManualLines(right, "\u5efa\u9020\u7684\u610f\u4e49", new string[] {
                "\u5e8a\u3001\u996d\u7897\u3001\u6d74\u76c6\u8ba9\u5ba0\u7269\u81ea\u4e3b\u7761\u89c9\u3001\u5403\u996d\u548c\u6d17\u6fa1\u3002",
                "\u706f\u3001\u6905\u5b50\u548c\u6c99\u53d1\u63d0\u9ad8\u623f\u95f4\u8212\u9002\u5ea6\u3002",
                "\u623f\u95f4\u73af\u5883\u4f1a\u6539\u53d8\u5ba0\u7269\u7684\u63a2\u7d22\u6548\u7387\u3002",
                "\u8212\u9002\u5ea6\u63d0\u9ad8\u540e\uff0c\u5ba0\u7269\u4f1a\u89e3\u9501\u66f4\u591a\u81ea\u4e3b\u52a8\u4f5c\u3002",
                "\u5efa\u9020\u4e0d\u662f\u72ec\u7acb\u76ee\u6807\uff0c\u800c\u662f\u6539\u5584\u684c\u5ba0\u751f\u6d3b\u7684\u624b\u6bb5\u3002",
                "\u4e0d\u60f3\u5efa\u9020\u65f6\uff0c\u6309 F8 \u6216 Esc \u7acb\u5373\u56de\u5230\u65e5\u5e38\u966a\u4f34\u3002"
            });
        }
        else
        {
            DrawManualLines(left, "\u5ba0\u7269\u89e3\u9501", new string[] {
                "\u62a4\u4e3b\u72ac\uff1a\u9ed8\u8ba4\u62e5\u6709\uff0c\u559c\u6b22\u68ee\u6797\uff0c\u64c5\u957f\u627e\u6728\u6750\u3002",
                "\u5c0f\u5730\u9f20\uff1a\u9700\u8981\u5408\u683c\u7684\u6d1e\u7a74\u6807\u7b7e\u623f\u95f4\u3002",
                "\u96ea\u7ed2\u9e1f\uff1a\u9700\u8981\u5408\u683c\u7684\u5ced\u58c1\u6807\u7b7e\u623f\u95f4\u3002",
                "\u89e3\u9501\u540e\u70b9\u5de6\u4e0a\u89d2\u7684\u5ba0\u7269\u540d\u79f0\u5373\u53ef\u5207\u6362\u3002",
                "\u6bcf\u53ea\u5ba0\u7269\u7684\u6570\u503c\u3001\u623f\u95f4\u548c\u63a2\u7d22\u51b7\u5374\u90fd\u72ec\u7acb\u3002",
                "\u5ba0\u7269\u4f1a\u6309\u5404\u81ea\u6027\u683c\u4f7f\u7528\u5bb6\u5177\u548c\u56de\u5e94\u9f20\u6807\u3002"
            });
            DrawManualLines(right, "\u623f\u95f4\u6807\u7b7e", new string[] {
                "\u68ee\u6797\uff1a\u62a4\u4e3b\u72ac\u559c\u6b22\uff0c\u96ea\u7ed2\u9e1f\u8ba8\u538c\u3002",
                "\u6d1e\u7a74\uff1a\u5c0f\u5730\u9f20\u559c\u6b22\uff0c\u62a4\u4e3b\u72ac\u8ba8\u538c\u3002",
                "\u5ced\u58c1\uff1a\u96ea\u7ed2\u9e1f\u559c\u6b22\uff0c\u5c0f\u5730\u9f20\u8ba8\u538c\u3002",
                "\u67d0\u7c7b\u8212\u9002\u5ea6\u5360\u6bd4\u8fbe 60%\uff0c\u623f\u95f4\u83b7\u5f97\u8be5\u6807\u7b7e\u3002",
                "\u4f4f\u559c\u6b22\u7684\u623f\u95f4\uff1a\u63a2\u7d22\u6548\u7387\u548c\u8212\u9002\u5ea6 x1.5\u3002",
                "\u4f4f\u8ba8\u538c\u7684\u623f\u95f4\uff1a\u63a2\u7d22\u6548\u7387\u548c\u8212\u9002\u5ea6 x0.5\u3002"
            });
        }
    }

    private void DrawHelpPill(Rect r, string text)
    {
        DrawRect(r, Rgb(255, 239, 198));
        DrawBorder(r, Rgb(220, 142, 34), 2);
        GUI.Label(r, text, helpMeta);
    }

    private void DrawManualLines(Rect r, string title, string[] lines)
    {
        DrawRect(r, Rgba(255, 249, 226, 210));
        DrawBorder(r, Rgb(224, 143, 34), 2);
        GUI.Label(new Rect(r.x + 18, r.y + 14, r.width - 36, 28), title, helpSectionTitle);

        float y = r.y + 58;
        for (int i = 0; i < lines.Length; i++)
        {
            float lineHeight = Mathf.Max(34f, helpBody.CalcHeight(new GUIContent(lines[i]), r.width - 40));
            GUI.Label(new Rect(r.x + 20, y, r.width - 40, lineHeight), lines[i], helpBody);
            y += lineHeight + 10f;
        }
    }

    private void DrawToast()
    {
        if (toastTimer <= 0f || string.IsNullOrEmpty(toast)) return;
        Rect r = new Rect(520, BaseHeight - 118, 880, 44);
        DrawRect(r, Rgba(255, 245, 210, 230));
        DrawBorder(r, Orange, 2);
        GUI.Label(r, toast, labelCenter);
    }

    private void ClearTooltip()
    {
        tooltipTitle = "";
        tooltipBody = "";
    }

    private void QueueTooltip(Rect area, string title, string body)
    {
        if (!area.Contains(virtualMouse) || string.IsNullOrEmpty(body)) return;
        tooltipTitle = title;
        tooltipBody = body;
    }

    private void DrawTooltip()
    {
        if (string.IsNullOrEmpty(tooltipTitle) || draggingPet || draggingMenu || draggingDestinationPanel) return;
        float titleHeight = Mathf.Max(26f, tooltipTitleStyle.CalcHeight(new GUIContent(tooltipTitle), 358f));
        float bodyHeight = Mathf.Max(54f, tooltipBodyStyle.CalcHeight(new GUIContent(tooltipBody), 358f));
        Rect r = new Rect(virtualMouse.x + 18, virtualMouse.y + 18, 390, titleHeight + bodyHeight + 34f);
        if (r.xMax > BaseWidth - 8) r.x = virtualMouse.x - r.width - 18;
        if (r.yMax > BaseHeight - 8) r.y = virtualMouse.y - r.height - 18;
        r.x = Mathf.Clamp(r.x, 8, BaseWidth - r.width - 8);
        r.y = Mathf.Clamp(r.y, 8, BaseHeight - r.height - 8);
        DrawRect(new Rect(r.x + 6, r.y + 8, r.width, r.height), Rgba(80, 48, 16, 90));
        DrawRect(r, Rgb(255, 244, 211));
        DrawBorder(r, Rgb(210, 118, 24), 3);
        GUI.Label(new Rect(r.x + 16, r.y + 10, r.width - 32, titleHeight), tooltipTitle, tooltipTitleStyle);
        GUI.Label(new Rect(r.x + 16, r.y + 16 + titleHeight, r.width - 32, bodyHeight), tooltipBody, tooltipBodyStyle);
    }

    private string ModeTooltip(MainMenuMode mode)
    {
        if (mode == MainMenuMode.Build) return "\u9009\u62e9\u7269\u54c1\u540e\uff0c\u5728\u7f51\u683c\u4e2d\u70b9\u51fb\u653e\u7f6e\u3002";
        if (mode == MainMenuMode.Remove) return "\u70b9\u51fb\u5df2\u653e\u7f6e\u7684\u7269\u54c1\u8fdb\u884c\u62c6\u9664\uff0c\u7269\u54c1\u4f1a\u8fd4\u56de\u5e93\u5b58\u3002";
        return "\u6d88\u8017\u5df2\u6709\u6750\u6599\uff0c\u5151\u6362\u65b0\u7684\u5efa\u9020\u7269\u548c\u751f\u6d3b\u8d44\u6e90\u3002";
    }
    private string CategoryTooltip(Category cat)
    {
        switch (cat)
        {
            case Category.Block: return "\u5b9e\u5fc3\u65b9\u5757\u7528\u4e8e\u5730\u677f\u3001\u4fa7\u5899\u548c\u5c4b\u9876\uff1b\u5e73\u53f0\u53ef\u4ee5\u7ad9\u7acb\u3002";
            case Category.Furniture: return "\u95e8\u3001\u5e8a\u3001\u996d\u7897\u3001\u706f\u3001\u684c\u6905\u3001\u6c99\u53d1\u548c\u6d74\u76c6\u3002";
            case Category.Wall: return "\u94fa\u5728\u623f\u95f4\u5185\u90e8\u7684\u80cc\u666f\u5899\uff0c\u5408\u683c\u623f\u95f4\u5fc5\u987b\u6709\u3002";
            case Category.Background: return "\u6539\u53d8\u6574\u4e2a\u573a\u666f\u7684\u4e3b\u9898\uff0c\u4e0d\u7b97\u623f\u95f4\u80cc\u666f\u5899\u3002";
            case Category.Consumable: return "\u6c34\u3001\u7535\u529b\u548c\u5ba0\u7269\u7cae\uff0c\u7528\u4e8e\u6062\u590d\u5ba0\u7269\u72b6\u6001\u3002";
            case Category.House: return "\u68c0\u6d4b\u5c01\u95ed\u7a7a\u95f4\u662f\u5426\u53ef\u4f9b\u5ba0\u7269\u5165\u4f4f\u3002";
            default: return "";
        }
    }
    private string PetProfileTooltip(PetProfile pet)
    {
        if (pet.Id == "001") return "\u62a4\u4e3b\u578b\u5ba0\u7269\uff0c\u53cd\u5e94\u5feb\uff0c\u559c\u6b22\u68ee\u6797\u623f\u95f4\uff0c\u63a2\u7d22\u65f6\u66f4\u64c5\u957f\u5e26\u56de\u6728\u6750\u3002";
        if (pet.Id == "002") return "\u5730\u7a74\u578b\u5ba0\u7269\uff0c\u79fb\u52a8\u7a0d\u6162\u4f46\u66f4\u7231\u4f7f\u7528\u5bb6\u5177\uff0c\u559c\u6b22\u6d1e\u7a74\u623f\u95f4\u3002";
        if (pet.Id == "003") return "\u8f7b\u76c8\u578b\u5ba0\u7269\uff0c\u4f1a\u5c0f\u8df3\u79fb\u52a8\uff0c\u559c\u6b22\u5ced\u58c1\u623f\u95f4\uff0c\u64c5\u957f\u5e26\u56de\u77f3\u6750\u3002";
        return "";
    }
    private string ItemTooltip(ItemDef item)
    {
        string size = item.Size.x > 0 && item.Size.y > 0 ? "\u5c3a\u5bf8 " + item.Size.x + "x" + item.Size.y + "\u3002" : "";
        string count = "\u5e93\u5b58 " + Count(item.Id) + "\u3002";
        string cost = item.Cost != null && menuMode == MainMenuMode.Exchange ? "\u9700\u8981\uff1a" + CostText(item.Cost) + "\u3002" : "";
        return ItemUseText(item) + "\n" + size + count + cost;
    }

    private string ItemDisplayName(ItemDef item)
    {
        if (item == null) return "\u672a\u9009\u62e9";
        switch (item.Id)
        {
            case "0101": return "\u6728\u65b9\u5757";
            case "0102": return "\u6728\u5e73\u53f0";
            case "0103": return "\u571f\u65b9\u5757";
            case "0104": return "\u9676\u5236\u5e73\u53f0";
            case "0105": return "\u77f3\u65b9\u5757";
            case "0106": return "\u77f3\u5e73\u53f0";
            case "0301": return "\u6728\u80cc\u666f\u5899";
            case "0302": return "\u9676\u5236\u80cc\u666f\u5899";
            case "0303": return "\u77f3\u80cc\u666f\u5899";
            case "0401": return "\u68ee\u6797\u80cc\u666f";
            case "0402": return "\u6d1e\u7a74\u80cc\u666f";
            case "0403": return "\u5ced\u58c1\u80cc\u666f";
            case "0501": return "\u6c34";
            case "0502": return "\u7535\u529b";
            case "0503": return "\u5ba0\u7269\u7cae";
        }

        string material = item.ComfortTag == Tag.Cave ? "\u9676\u5236" : item.ComfortTag == Tag.Cliff ? "\u77f3\u5236" : "\u6728\u5236";
        switch (FurnitureKind(item.Id))
        {
            case "Door": return material + "\u95e8";
            case "Torch": return material + "\u706b\u628a";
            case "Table": return material + "\u684c\u5b50";
            case "Chair": return material + "\u6905\u5b50";
            case "Lamp": return material + "\u540a\u706f";
            case "Bed": return material + "\u5e8a";
            case "Bowl": return material + "\u996d\u7897";
            case "Sofa": return material + "\u6c99\u53d1";
            case "WashTub": return material + "\u6d74\u76c6";
            default: return item.Name;
        }
    }

    private string CategoryLabel(Category cat)
    {
        switch (cat)
        {
            case Category.Block: return "\u65b9\u5757";
            case Category.Furniture: return "\u5bb6\u5177";
            case Category.Wall: return "\u5899\u58c1";
            case Category.Background: return "\u80cc\u666f";
            case Category.Consumable: return "\u9053\u5177";
            case Category.House: return "\u623f\u95f4";
            default: return "-";
        }
    }

    private string ItemUseText(ItemDef item)
    {
        if (item.Category == Category.Block && item.Collision == 1) return "\u5b9e\u5fc3\u65b9\u5757\uff1a\u7528\u4e8e\u5730\u677f\u3001\u4fa7\u5899\u3001\u5c4b\u9876\u548c\u623f\u95f4\u8f6e\u5ed3\u3002";
        if (item.Category == Category.Block && item.Collision == 2) return "\u5e73\u53f0\uff1a\u5ba0\u7269\u53ef\u4ee5\u7ad9\u5728\u4e0a\u9762\uff0c\u4f46\u4e0d\u80fd\u4f5c\u4e3a\u5b8c\u6574\u4fa7\u5899\u3002";
        if (item.Category == Category.Wall) return "\u80cc\u666f\u5899\uff1a\u94fa\u6ee1\u5408\u683c\u623f\u95f4\u5185\u90e8\u3002";
        if (item.Category == Category.Background) return "\u573a\u666f\u80cc\u666f\uff1a\u53ea\u6539\u53d8\u4e16\u754c\u4e3b\u9898\u3002";
        if (item.Category == Category.Consumable) return item.Id == "0501" ? "\u6c34\uff1a\u6d17\u6fa1\u65f6\u6062\u590d\u6e05\u6d01\u5ea6\u3002" : item.Id == "0502" ? "\u7535\u529b\uff1a\u7761\u89c9\u65f6\u6062\u590d\u7cbe\u529b\u3002" : "\u5ba0\u7269\u7cae\uff1a\u5403\u996d\u65f6\u6062\u590d\u9971\u8179\u5ea6\u3002";
        if (item.IsDoor) return "\u95e8\uff1a1x3 \u7684\u623f\u95f4\u5165\u53e3\uff0c\u9700\u5d4c\u5165\u5899\u4f53\uff0c\u4e0a\u4e0b\u6709\u652f\u6491\u4e14\u4e24\u4fa7\u53ef\u7ad9\u7acb\u3002";
        string kind = FurnitureKind(item.Id);
        if (kind == "Bed") return "\u5e8a\uff1a\u5ba0\u7269\u5728\u8fd9\u91cc\u7761\u89c9\uff0c\u6d88\u8017\u7535\u529b\u6062\u590d\u7cbe\u529b\u3002";
        if (kind == "Bowl") return "\u996d\u7897\uff1a\u5ba0\u7269\u5728\u8fd9\u91cc\u5403\u996d\uff0c\u6d88\u8017\u5ba0\u7269\u7cae\u6062\u590d\u9971\u8179\u5ea6\u3002";
        if (kind == "WashTub") return "\u6d74\u76c6\uff1a\u5ba0\u7269\u5728\u8fd9\u91cc\u6d17\u6fa1\uff0c\u6d88\u8017\u6c34\u6062\u590d\u6e05\u6d01\u5ea6\u3002";
        if (kind == "Torch" || kind == "Lamp") return "\u7167\u660e\u5bb6\u5177\uff1a\u63d0\u9ad8\u623f\u95f4\u8212\u9002\u5ea6\u3002";
        if (kind == "Table" || kind == "Chair" || kind == "Sofa") return "\u8212\u9002\u5bb6\u5177\uff1a\u63d0\u9ad8\u623f\u95f4\u8212\u9002\u5ea6\u548c\u5ba0\u7269\u5fc3\u60c5\u3002";
        return "\u53ef\u653e\u7f6e\u6216\u5151\u6362\u7684\u7269\u54c1\u3002";
    }
    private string SizeText(Vector2Int size)
    {
        return size.x <= 0 || size.y <= 0 ? "-" : size.x + "x" + size.y;
    }

    private string ItemRoleText(ItemDef item)
    {
        if (item.Category == Category.Block && item.Collision == 1) return "\u5b9e\u5fc3\u7ed3\u6784\uff0c\u53ef\u4f5c\u5730\u677f\u3001\u5899\u6216\u5c4b\u9876\u3002";
        if (item.Category == Category.Block && item.Collision == 2) return "\u53ef\u7ad9\u7acb\u7684\u5e73\u53f0\uff0c\u4e0d\u7b97\u5b8c\u6574\u4fa7\u5899\u3002";
        if (item.Category == Category.Wall) return "\u5408\u683c\u623f\u95f4\u5185\u90e8\u5fc5\u9700\u7684\u80cc\u666f\u5899\u3002";
        if (item.Category == Category.Background) return "\u4ec5\u6539\u53d8\u573a\u666f\u4e3b\u9898\uff0c\u4e0d\u8ba1\u5165\u623f\u95f4\u80cc\u666f\u5899\u3002";
        if (item.Category == Category.Consumable) return "\u5ba0\u7269\u6062\u590d\u72b6\u6001\u65f6\u6d88\u8017\u7684\u751f\u6d3b\u8d44\u6e90\u3002";
        if (item.IsDoor) return "\u623f\u95f4\u5165\u53e3\uff0c\u5ba0\u7269\u53ea\u4f1a\u4ece\u53ef\u901a\u884c\u7684\u95e8\u8fdb\u5165\u3002";
        string kind = FurnitureKind(item.Id);
        if (kind == "Bed") return "\u7cbe\u529b\u4e0d\u8db3\u65f6\u4f7f\u7528\u7684\u5e8a\u3002";
        if (kind == "Bowl") return "\u9971\u8179\u5ea6\u4e0d\u8db3\u65f6\u4f7f\u7528\u7684\u996d\u7897\u3002";
        if (kind == "WashTub") return "\u6e05\u6d01\u5ea6\u4e0d\u8db3\u65f6\u4f7f\u7528\u7684\u6d74\u76c6\u3002";
        if (kind == "Table" || kind == "Chair" || kind == "Sofa") return "\u63d0\u9ad8\u623f\u95f4\u8212\u9002\u5ea6\u548c\u5fc3\u60c5\u7684\u5bb6\u5177\u3002";
        if (kind == "Torch" || kind == "Lamp") return "\u63d0\u9ad8\u623f\u95f4\u8212\u9002\u5ea6\u7684\u7167\u660e\u3002";
        return "\u53ef\u653e\u7f6e\u7269\u54c1\u3002";
    }

    private string RoomRoleText(ItemDef item)
    {
        if (item.Category == Category.Wall) return "\u80cc\u666f\u5899";
        if (item.IsDoor) return "\u5165\u53e3";
        if (item.SolidForRoom) return "\u623f\u95f4\u8f6e\u5ed3";
        if (item.Category == Category.Furniture) return "\u8212\u9002\u5bb6\u5177/\u751f\u6d3b\u8bbe\u65bd";
        return "-";
    }

    private string MaterialPrefix(ItemDef item)
    {
        if (item.ComfortTag == Tag.Forest) return "Wood ";
        if (item.ComfortTag == Tag.Cave) return "Ceramic ";
        if (item.ComfortTag == Tag.Cliff) return "Stone ";
        return "";
    }
    private string CostText(CostDef cost)
    {
        List<string> parts = new List<string>();
        foreach (var part in cost.Parts)
        {
            parts.Add((itemById.TryGetValue(part.Id, out ItemDef item) ? ItemDisplayName(item) : part.Id) + " x" + part.Count);
        }
        return string.Join(", ", parts);
    }

    private void HandleInput(Event e)
    {
        if (e.type != EventType.MouseDown && e.type != EventType.MouseDrag && e.type != EventType.MouseUp) return;
        if (!storyIntroDone)
        {
            if (e.type == EventType.MouseDown)
            {
                CompleteStoryIntro();
                e.Use();
            }
            return;
        }

        if (e.type == EventType.MouseDown && e.button == 0)
        {
            playerIdleTimer = 0f;

            if (buildMode && HandleDailyTasksClick())
            {
                e.Use();
                return;
            }

            if (buildMode && HandleAuxiliaryPanelClick())
            {
                e.Use();
                return;
            }

            if (HandlePetSelectorClick())
            {
                e.Use();
                return;
            }

            if (HandleDesktopPetPanelClick())
            {
                e.Use();
                return;
            }

            if (ToyButtonRect().Contains(virtualMouse))
            {
                toyAimMode = !toyAimMode;
                Toast(toyAimMode ? "\u70b9\u5730\u9762\u628a\u7403\u4e22\u8fc7\u53bb" : "\u5df2\u53d6\u6d88\u73a9\u7403");
                e.Use();
                return;
            }

            if (HelpButtonRect().Contains(virtualMouse))
            {
                helpPanelOpen = !helpPanelOpen;
                e.Use();
                return;
            }

            if (helpPanelOpen)
            {
                if (HelpCollapseRect().Contains(virtualMouse))
                {
                    helpPanelCollapsed = !helpPanelCollapsed;
                    e.Use();
                    return;
                }

                if (HelpCloseRect().Contains(virtualMouse))
                {
                    CloseHelpPanel(false);
                    e.Use();
                    return;
                }

                if (HelpStartRect().Contains(virtualMouse))
                {
                    CloseHelpPanel(true);
                    e.Use();
                    return;
                }

                if (helpPanelCollapsed)
                {
                    if (HelpCollapsedRect().Contains(virtualMouse))
                    {
                        e.Use();
                        return;
                    }
                }

                if (HandleHelpPageClick())
                {
                    e.Use();
                    return;
                }

                if ((helpPanelCollapsed ? HelpCollapsedRect() : HelpPanelRect()).Contains(virtualMouse))
                {
                    e.Use();
                    return;
                }
            }

            if (recallPanel && RecallHitRect().Contains(virtualMouse))
            {
                if (RecallCollapseRect().Contains(virtualMouse))
                {
                    recallPanelCollapsed = !recallPanelCollapsed;
                    e.Use();
                    return;
                }
                if (RecallCloseRect().Contains(virtualMouse))
                {
                    recallPanel = false;
                    e.Use();
                    return;
                }
                if (recallPanelCollapsed)
                {
                    e.Use();
                    return;
                }
                if (new Rect(recallRect.x + 72, recallRect.y + 112, 110, 42).Contains(virtualMouse)) recallPanel = false;
                if (new Rect(recallRect.x + 218, recallRect.y + 112, 110, 42).Contains(virtualMouse))
                {
                    recallPanel = false;
                    ChangePetState(PetStateType.Back, "Back 5S");
                }
                e.Use();
                return;
            }

            if (HandleTopLevelClick())
            {
                e.Use();
                return;
            }

            if (toyAimMode)
            {
                ThrowToyAt(virtualMouse.x);
                e.Use();
                return;
            }

            if (destinationPanel && DestinationHitRect().Contains(virtualMouse))
            {
                HandleDestinationClick();
                e.Use();
                return;
            }

            if (buildMode && ShouldStartMenuDrag(virtualMouse))
            {
                draggingMenu = true;
                menuDragOffset = virtualMouse - menuRect.position;
                e.Use();
                return;
            }

            if (buildMode && !buildMenuCollapsed && menuRect.Contains(virtualMouse))
            {
                HandleMenuClick();
                e.Use();
                return;
            }

            if (!exploring && RectAround(petPos, 56, 70).Contains(virtualMouse))
            {
                if (Time.time - lastPetClickTime <= 0.35f)
                {
                    lastPetClickTime = -10f;
                    petMood = Mathf.Min(100f, petMood + 10f);
                    ChangePetState(PetStateType.Dance, "Dance");
                    e.Use();
                    return;
                }
                lastPetClickTime = Time.time;
                draggingPet = true;
                petDragOffset = virtualMouse - petPos;
                petDragStart = virtualMouse;
                petDragMoved = false;
                ChangePetState(PetStateType.Caught, "Caught");
                e.Use();
                return;
            }

            if (buildMode)
            {
                gridPaintStroke = menuMode == MainMenuMode.Build && selectedItem != null &&
                    (selectedItem.Category == Category.Block || selectedItem.Category == Category.Wall);
                gridPaintSnapshotTaken = false;
                lastPaintCell = MouseCell();
                HandleGridClick();
                e.Use();
            }
        }

        if (e.type == EventType.MouseDrag)
        {
            if (draggingMenu)
            {
                menuRect.position = ClampMenuPosition(virtualMouse - menuDragOffset);
                e.Use();
            }

            if (draggingDestinationPanel)
            {
                Vector2 size = destinationPanelCollapsed ? DestinationCompactRect().size : destinationRect.size;
                destinationRect.position = ClampRectPosition(virtualMouse - destinationDragOffset, size);
                e.Use();
            }

            if (draggingPet)
            {
                MoveDraggedPet(virtualMouse - petDragOffset);
                if (Vector2.Distance(virtualMouse, petDragStart) > 8f) petDragMoved = true;
                e.Use();
            }

            if (gridPaintStroke && !draggingPet && !draggingMenu && !draggingDestinationPanel &&
                !IsPointerOverBuildMenu(virtualMouse))
            {
                Vector2Int cell = MouseCell();
                if (cell != lastPaintCell)
                {
                    lastPaintCell = cell;
                    HandleGridClick();
                }
                e.Use();
            }
        }

        if (e.type == EventType.MouseUp)
        {
            if (draggingPet)
            {
                if (!petDragMoved)
                {
                    TriggerPetting();
                }
                else
                {
                    int side = 0;
                    if (petPos.x <= ExploreEdgeCells * Cell) side = -1;
                    if (petPos.x >= BaseWidth - ExploreEdgeCells * Cell) side = 1;
                    if (side != 0)
                    {
                        OpenDestinationPanel(side);
                    }
                    else if (TryStartManualFurnitureUse())
                    {
                    }
                    else if (petPos.y < SurfaceCenterYAt(petPos.x, petPos.y) - 2f)
                    {
                        ChangePetState(PetStateType.Fall, "Fall");
                    }
                    else
                    {
                        petPos.y = SurfaceCenterYAt(petPos.x, petPos.y);
                        ChangePetState(PetStateType.Happy, "Happy");
                    }
                }
            }

            draggingMenu = false;
            draggingDestinationPanel = false;
            draggingPet = false;
            gridPaintStroke = false;
            gridPaintSnapshotTaken = false;
        }
    }

    private bool HandleTopLevelClick()
    {
        if (buildMode)
        {
            if (BuildMenuCollapseRect().Contains(virtualMouse))
            {
                buildMenuCollapsed = !buildMenuCollapsed;
                return true;
            }

            if (BuildMenuCloseRect().Contains(virtualMouse))
            {
                SetBuildMode(false);
                return true;
            }

            if (buildMenuCollapsed)
            {
                return false;
            }

            if (UndoBuildButtonRect().Contains(virtualMouse))
            {
                UndoBuildAction();
                return true;
            }
            if (RedoBuildButtonRect().Contains(virtualMouse))
            {
                RedoBuildAction();
                return true;
            }

            if (ClearBuildButtonRect().Contains(virtualMouse))
            {
                ClearPlayerPlacedItems();
                return true;
            }

            Rect build = BuildModeButtonRect(0);
            Rect remove = BuildModeButtonRect(1);
            Rect exchange = BuildModeButtonRect(2);
            if (build.Contains(virtualMouse)) { menuMode = MainMenuMode.Build; return true; }
            if (remove.Contains(virtualMouse)) { menuMode = MainMenuMode.Remove; return true; }
            if (exchange.Contains(virtualMouse)) { menuMode = MainMenuMode.Exchange; return true; }

            for (int i = 0; i < 6; i++)
            {
                Rect r = new Rect(menuRect.x - 47, menuRect.y + 30 + i * 42, 49, 36);
                if (r.Contains(virtualMouse))
                {
                    category = (Category)i;
                    if (category == Category.House) menuMode = MainMenuMode.Build;
                    selectedItem = null;
                    roomProbeMode = false;
                    return true;
                }
            }
        }

        if (petState == PetStateType.Award && RectAround(petPos, 64, 78).Contains(virtualMouse))
        {
            CompleteExploration(false);
            return true;
        }

        if (exploring)
        {
            float x = explorationSide < 0 ? 30 : BaseWidth - 70;
            float y = BaseHeight - BlockedBottomCells * Cell - 160;
            if (new Rect(x, y, 42, 42).Contains(virtualMouse))
            {
                recallPanel = true;
                return true;
            }
        }

        return false;
    }

    private bool HandleDailyTasksClick()
    {
        if (helpPanelOpen && !helpPanelCollapsed) return false;
        if (dailyTasksCollapsed)
        {
            if (!DailyTasksToggleRect().Contains(virtualMouse)) return false;
            dailyTasksCollapsed = false;
        }
        else
        {
            if (!DailyTasksCollapseRect().Contains(virtualMouse)) return false;
            dailyTasksCollapsed = true;
        }

        PlayerPrefs.SetInt("DPSD.TodayCollapsed", dailyTasksCollapsed ? 1 : 0);
        PlayerPrefs.Save();
        return true;
    }

    private bool HandlePetSelectorClick()
    {
        for (int i = 0; i < pets.Count; i++)
        {
            Rect r = new Rect(32 + i * 112, 18, 104, 42);
            if (!r.Contains(virtualMouse)) continue;
            if (exploring || petState == PetStateType.Award)
            {
                Toast("\u63a2\u7d22\u5956\u52b1\u7ed3\u7b97\u524d\u6682\u65f6\u4e0d\u80fd\u5207\u6362\u5ba0\u7269");
                return true;
            }
            SelectPet(i);
            return true;
        }
        return false;
    }

    private void SelectPet(int index)
    {
        if (index < 0 || index >= pets.Count || index == activePetIndex) return;
        if (!IsPetUnlocked(index))
        {
            Toast(PetUnlockRequirementText(pets[index]));
            storyNoticeTitle = pets[index].Name + "\u8fd8\u6ca1\u6709\u5165\u4f4f";
            storyNoticeBody = PetUnlockRequirementText(pets[index]);
            storyNoticeTimer = 4.5f;
            return;
        }
        SaveActivePetStats();
        activePetIndex = index;
        activePet = pets[activePetIndex];
        LoadActivePetStats();
        PlayerPrefs.SetInt("DPSD.ActivePetIndex", activePetIndex);
        PlayerPrefs.Save();
        petMood = Mathf.Min(100f, petMood + 6f);
        heartTimer = 1f;
        ChangePetState(PetStateType.Wave, activePet.Name);
        Toast("\u5df2\u5207\u6362\u4e3a\uff1a" + activePet.Name);
    }

    private void SaveActivePetStats()
    {
        EnsurePetRuntimeArrays();
        if (activePetIndex < 0 || activePetIndex >= pets.Count) return;
        petEnergies[activePetIndex] = petEnergy;
        petCleans[activePetIndex] = petClean;
        petHungers[activePetIndex] = petHunger;
        petMoods[activePetIndex] = petMood;
    }

    private void LoadActivePetStats()
    {
        EnsurePetRuntimeArrays();
        if (activePetIndex < 0 || activePetIndex >= pets.Count) return;
        petEnergy = petEnergies[activePetIndex];
        petClean = petCleans[activePetIndex];
        petHunger = petHungers[activePetIndex];
        petMood = petMoods[activePetIndex];
    }

    private void LoadPetUnlocks()
    {
        petUnlocked = new bool[pets.Count];
        for (int i = 0; i < pets.Count; i++)
        {
            petUnlocked[i] = i == 0 || PlayerPrefs.GetInt("DPSD.PetUnlocked." + pets[i].Id, i == 0 ? 1 : 0) == 1;
        }
    }

    private bool IsPetUnlocked(int index)
    {
        if (index < 0 || index >= pets.Count) return false;
        return petUnlocked != null && index < petUnlocked.Length && petUnlocked[index];
    }

    private void EvaluatePetUnlocks(bool announce)
    {
        if (petUnlocked == null || petUnlocked.Length != pets.Count) LoadPetUnlocks();
        for (int i = 0; i < pets.Count; i++)
        {
            if (petUnlocked[i] || !MeetsPetUnlockRequirement(pets[i])) continue;
            petUnlocked[i] = true;
            PlayerPrefs.SetInt("DPSD.PetUnlocked." + pets[i].Id, 1);
            if (announce)
            {
                storyNoticeTitle = "\u65b0\u5ba0\u7269\u88ab\u5438\u5f15\u6765\u4e86";
                storyNoticeBody = pets[i].Name + " \u770b\u5230\u4e86\u5408\u9002\u7684\u623f\u95f4\uff0c\u51b3\u5b9a\u642c\u8fdb\u8fd9\u7247\u684c\u9762\u7a7a\u95f4\u3002";
                storyNoticeTimer = 7f;
                Toast("\u5df2\u89e3\u9501\uff1a" + pets[i].Name);
            }
        }
        PlayerPrefs.Save();
    }

    private bool MeetsPetUnlockRequirement(PetProfile pet)
    {
        if (pet.RequiredTag == Tag.None) return true;
        return lastRoom.Valid && lastRoom.Label == pet.RequiredTag;
    }

    private string PetUnlockRequirementText(PetProfile pet)
    {
        if (pet.RequiredTag == Tag.None) return "This pet is available from the beginning.";
        return "Build and check a valid " + AreaName(pet.RequiredTag) + " room to attract this pet.";
    }

    private void HandleMenuClick()
    {
        if (category == Category.House)
        {
            Rect button = new Rect(menuRect.x + 32 + 98, menuRect.y + 32 + 70, 110, 50);
            if (button.Contains(virtualMouse))
            {
                roomProbeMode = true;
                Toast("\u623f\u95f4\u68c0\u6d4b\uff1a\u8bf7\u70b9\u51fb\u623f\u95f4\u5185\u90e8");
            }
            return;
        }

        List<ItemDef> visible = VisibleItems();
        int rows = 4;
        int slotW = 106;
        int slotH = 106;
        int startX = Mathf.RoundToInt(menuRect.x + 31);
        int startY = Mathf.RoundToInt(menuRect.y + 27);
        for (int i = 0; i < visible.Count && i < rows * 3; i++)
        {
            int col = i / rows;
            int row = i % rows;
            Rect slot = new Rect(startX + col * slotW, startY + row * slotH, slotW, slotH);
            if (!slot.Contains(virtualMouse)) continue;
            selectedItem = visible[i];
            if (menuMode == MainMenuMode.Exchange) Exchange(selectedItem);
            else Toast((menuMode == MainMenuMode.Remove ? "\u62c6\u9664\u7c7b\u578b\uff1a" : "\u5df2\u9009\u62e9\uff1a") + ItemDisplayName(selectedItem));
            return;
        }
    }

    private void HandleDestinationClick()
    {
        if (DestinationCollapseRect().Contains(virtualMouse))
        {
            destinationPanelCollapsed = !destinationPanelCollapsed;
            return;
        }

        if (DestinationCloseRect().Contains(virtualMouse))
        {
            destinationPanel = false;
            return;
        }

        if (destinationPanelCollapsed)
        {
            if (DestinationCompactRect().Contains(virtualMouse))
            {
                draggingDestinationPanel = true;
                destinationDragOffset = virtualMouse - destinationRect.position;
            }
            return;
        }

        if (IsInsideDestinationFrameForDrag(virtualMouse))
        {
            draggingDestinationPanel = true;
            destinationDragOffset = virtualMouse - destinationRect.position;
            return;
        }

        string[] destinations = { "Forest", "Cave", "Cliff" };
        for (int i = 0; i < destinations.Length; i++)
        {
            Rect r = new Rect(destinationRect.x + 54, destinationRect.y + 76 + i * 62, 220, 44);
            if (!r.Contains(virtualMouse)) continue;
            if (selectedDestination == destinations[i])
            {
                DispatchPet(destinations[i]);
            }
            else
            {
                selectedDestination = destinations[i];
                Toast("\u518d\u70b9\u4e00\u6b21\u786e\u8ba4\u6d3e\u5f80\uff1a" + AreaName(AreaTag(destinations[i])));
            }
        }
    }

    private void HandleGridClick()
    {
        Vector2Int cell = MouseCell();
        if (roomProbeMode)
        {
            ProbeRoom(cell);
            return;
        }

        if (selectedItem == null)
        {
            Toast("\u8bf7\u5148\u5728\u5efa\u9020\u83dc\u5355\u4e2d\u9009\u62e9\u7269\u54c1");
            return;
        }

        if (menuMode == MainMenuMode.Remove)
        {
            RemoveAt(cell);
            return;
        }

        if (menuMode == MainMenuMode.Exchange)
        {
            Exchange(selectedItem);
            return;
        }

        PlacementState state = ValidatePlacement(cell, selectedItem);
        if (state == PlacementState.Outside) { Toast("\u8d85\u51fa\u53ef\u5efa\u9020\u8303\u56f4"); return; }
        if (state == PlacementState.NoInventory) { Toast("\u7269\u54c1\u6570\u91cf\u4e0d\u8db3"); return; }
        if (state == PlacementState.Blocked)
        {
            Toast(selectedItem.IsDoor ? "\u95e8\u8981\u653e\u5728\u5730\u677f\u6216\u8349\u5730\u4e0a\uff0c\u4e14\u4e0d\u80fd\u548c\u65b9\u5757\u91cd\u53e0" : "\u4f4d\u7f6e\u91cd\u53e0\u6216\u7f3a\u5c11\u652f\u6491");
            return;
        }

        if (selectedItem.Category == Category.Background)
        {
            RecordBuildMutation();
            currentBackdropId = selectedItem.Id;
            Toast("\u5df2\u5207\u6362\u80cc\u666f\uff1a" + ItemDisplayName(selectedItem));
            Spend(selectedItem.Id, 1);
            MarkWorldDirty();
            return;
        }

        if (selectedItem.Category == Category.Wall)
        {
            RecordBuildMutation();
            foreach (Vector2Int p in CellsInRect(cell, selectedItem.Size))
            {
                walls[p] = new PlacedItem(selectedItem);
            }
        }
        else
        {
            RecordBuildMutation();
            solids[cell] = new PlacedItem(selectedItem);
        }

        Spend(selectedItem.Id, 1);
        MarkWorldDirty();
    }

    private PlacementState ValidatePlacement(Vector2Int cell, ItemDef item)
    {
        if (item.Category == Category.Background)
        {
            return Count(item.Id) > 0 ? PlacementState.Valid : PlacementState.NoInventory;
        }

        if (!IsBuildableRect(cell, item.Size)) return PlacementState.Outside;
        if (Count(item.Id) <= 0) return PlacementState.NoInventory;

        if (item.Category == Category.Wall)
        {
            return PlacementState.Valid;
        }

        foreach (Vector2Int p in CellsInRect(cell, item.Size))
        {
            if (TryFindSolidAt(p, out _, out _)) return PlacementState.Blocked;
        }

        return CheckSupport(cell, item) ? PlacementState.Valid : PlacementState.Blocked;
    }

    private bool CheckSupport(Vector2Int cell, ItemDef item)
    {
        if (string.IsNullOrEmpty(item.SupportCondition) || item.SupportCondition == "0") return true;
        string[] any = item.SupportCondition.Split(';');
        foreach (string option in any)
        {
            bool all = true;
            foreach (string part in option.Split('&'))
            {
                all &= CheckSupportPart(cell, item, part.Trim());
            }
            if (all) return true;
        }
        return false;
    }

    private bool CheckSupportPart(Vector2Int cell, ItemDef item, string part)
    {
        if (part == "0" || part == "") return true;
        if (part == "1") return HasWallNear(cell, item);
        if (part == "2") return HasSupportBelow(cell, item);
        if (part == "3") return HasSupportAbove(cell, item);
        if (part == "4") return HasSupportSide(cell, item);
        return true;
    }

    private bool HasSupportBelow(Vector2Int cell, ItemDef item)
    {
        for (int x = 0; x < item.Size.x; x++)
        {
            if (IsSupportCell(new Vector2Int(cell.x + x, cell.y - 1))) return true;
        }
        return false;
    }

    private bool HasSupportAbove(Vector2Int cell, ItemDef item)
    {
        for (int x = 0; x < item.Size.x; x++)
        {
            if (IsSupportCell(new Vector2Int(cell.x + x, cell.y + item.Size.y))) return true;
        }
        return false;
    }

    private bool HasSupportSide(Vector2Int cell, ItemDef item)
    {
        for (int y = 0; y < item.Size.y; y++)
        {
            if (IsSupportCell(new Vector2Int(cell.x - 1, cell.y + y))) return true;
            if (IsSupportCell(new Vector2Int(cell.x + item.Size.x, cell.y + y))) return true;
        }
        return false;
    }

    private bool HasWallNear(Vector2Int cell, ItemDef item)
    {
        foreach (Vector2Int p in CellsInRect(cell, item.Size))
        {
            if (walls.ContainsKey(p)) return true;
        }
        return false;
    }

    private bool IsSupportCell(Vector2Int cell)
    {
        if (cell.y >= 0 && cell.y <= BlockedBottomCells + SoilCells) return true;
        return TryFindSolidAt(cell, out _, out PlacedItem item) && item.Def.Supports;
    }

    private void RemoveAt(Vector2Int cell)
    {
        if ((selectedItem == null || selectedItem.Category == Category.Wall) && walls.TryGetValue(cell, out PlacedItem wall))
        {
            PushBuildUndo();
            walls.Remove(cell);
            AddInventory(wall.Def.Id, 1);
            MarkWorldDirty();
            Toast("\u5df2\u62c6\u9664\uff1a" + ItemDisplayName(wall.Def));
            return;
        }

        if (!TryFindSolidAt(cell, out Vector2Int origin, out PlacedItem placed))
        {
            Toast("No item to remove");
            return;
        }

        if (placed.SystemGenerated)
        {
            Toast("Ground cannot be removed");
            return;
        }

        if (selectedItem != null && selectedItem.Category != placed.Def.Category)
        {
            Toast("Remove category mismatch");
            return;
        }

        PushBuildUndo();
        solids.Remove(origin);
        AddInventory(placed.Def.Id, 1);
        RemoveUnsupportedFurniture();
        MarkWorldDirty();
        Toast("\u5df2\u62c6\u9664\uff1a" + ItemDisplayName(placed.Def));
    }

    private void RemoveUnsupportedFurniture()
    {
        List<Vector2Int> remove = new List<Vector2Int>();
        foreach (var pair in solids)
        {
            if (pair.Value.SystemGenerated) continue;
            if (pair.Value.Def.Category == Category.Furniture && !CheckSupport(pair.Key, pair.Value.Def))
            {
                remove.Add(pair.Key);
            }
        }

        foreach (Vector2Int key in remove)
        {
            AddInventory(solids[key].Def.Id, 1);
            solids.Remove(key);
        }
    }

    private void ClearPlayerPlacedItems()
    {
        bool hasPlaced = walls.Count > 0;
        if (!hasPlaced)
        {
            foreach (var pair in solids)
            {
                if (!pair.Value.SystemGenerated) { hasPlaced = true; break; }
            }
        }
        if (!hasPlaced)
        {
            Toast("\u6ca1\u6709\u53ef\u6e05\u7a7a\u7684\u5efa\u9020\u7269");
            return;
        }
        PushBuildUndo();
        List<Vector2Int> solidKeys = new List<Vector2Int>();
        foreach (var pair in solids)
        {
            if (!pair.Value.SystemGenerated) solidKeys.Add(pair.Key);
        }

        foreach (Vector2Int key in solidKeys)
        {
            if (!solids.TryGetValue(key, out PlacedItem placed)) continue;
            AddInventory(placed.Def.Id, 1);
            solids.Remove(key);
        }

        List<Vector2Int> wallKeys = new List<Vector2Int>();
        foreach (var pair in walls)
        {
            if (!pair.Value.SystemGenerated) wallKeys.Add(pair.Key);
        }

        foreach (Vector2Int key in wallKeys)
        {
            if (!walls.TryGetValue(key, out PlacedItem placed)) continue;
            AddInventory(placed.Def.Id, 1);
            walls.Remove(key);
        }

        selectedItem = null;
        roomProbeMode = false;
        roomRed.Clear();
        roomYellow.Clear();
        roomProblemCells.Clear();
        lastRoom = RoomInfo.None;
        SetRoomReport(false, false, false, false, 0, "\u672a\u68c0\u6d4b");
        MarkWorldDirty();
        Toast("\u5df2\u6e05\u7a7a\u73a9\u5bb6\u653e\u7f6e\u7684\u7269\u54c1");
    }

    private bool TryFindSolidAt(Vector2Int cell, out Vector2Int origin, out PlacedItem item)
    {
        foreach (var pair in solids)
        {
            foreach (Vector2Int p in CellsInRect(pair.Key, pair.Value.Def.Size))
            {
                if (p == cell)
                {
                    origin = pair.Key;
                    item = pair.Value;
                    return true;
                }
            }
        }

        origin = default;
        item = null;
        return false;
    }

    private void Exchange(ItemDef item)
    {
        if (item.Cost == null)
        {
            Toast("Cannot exchange");
            return;
        }

        if (!CanExchange(item))
        {
            Toast("Not enough materials");
            return;
        }

        PushBuildUndo();
        foreach (var cost in item.Cost.Parts)
        {
            Spend(cost.Id, cost.Count);
        }
        AddInventory(item.Id, 1);
        MarkWorldDirty();
        Toast("\u5151\u6362\u6210\u529f\uff1a" + ItemDisplayName(item));
    }

    private bool CanExchange(ItemDef item)
    {
        if (item.Cost == null) return false;
        foreach (var cost in item.Cost.Parts)
        {
            if (Count(cost.Id) < cost.Count) return false;
        }
        return true;
    }

    private void ProbeRoom(Vector2Int start)
    {
        roomProbeMode = false;
        roomRed.Clear();
        roomYellow.Clear();
        roomProblemCells.Clear();
        roomReportVisible = true;

        if (!IsBuildableCell(start))
        {
            lastRoom = RoomInfo.None;
            SetRoomReport(false, false, false, false, 0, "\u672a\u627e\u5230\u6709\u6548\u623f\u95f4");
            Toast("\u672a\u627e\u5230\u6709\u6548\u623f\u95f4");
            return;
        }

        if (TryFindSolidAt(start, out _, out PlacedItem solid) && solid.Def.SolidForRoom)
        {
            lastRoom = RoomInfo.None;
            roomProblemCells.Add(start);
            SetRoomReport(false, false, false, false, 0, "\u8fd9\u662f\u4e2a\u5b9e\u5fc3\u5757\uff01");
            Toast("\u8fd9\u662f\u4e2a\u5b9e\u5fc3\u5757\uff01");
            return;
        }

        HashSet<Vector2Int> visited = new HashSet<Vector2Int>();
        bool leaked;
        FloodRoomInterior(start, visited, out leaked);
        bool hasDoor = false;
        foreach (var pair in solids)
        {
            if (!pair.Value.Def.IsDoor) continue;
            for (int y = 0; y < pair.Value.Def.Size.y; y++)
            {
                if (visited.Contains(new Vector2Int(pair.Key.x - 1, pair.Key.y + y)) ||
                    visited.Contains(new Vector2Int(pair.Key.x + 1, pair.Key.y + y)))
                {
                    hasDoor = true;
                    break;
                }
            }
            if (hasDoor) break;
        }

        bool usableDoor = TryFindUsableRoomDoor(visited, out Vector2Int usableDoorOrigin, out _, out _);
        int forest = 0;
        int cave = 0;
        int cliff = 0;
        bool hasLight = false;
        bool hasComfortFurniture = false;
        bool hasStandingPoint = false;
        Vector2Int standingPoint = default;

        foreach (Vector2Int c in visited)
        {
            if (!walls.ContainsKey(c))
            {
                if (roomProblemCells.Count < 80) roomProblemCells.Add(c);
            }
            if (walls.TryGetValue(c, out PlacedItem wall)) AddComfort(wall.Def, ref forest, ref cave, ref cliff);
            if (TryFindSolidAt(c, out _, out PlacedItem furniture))
            {
                AddComfort(furniture.Def, ref forest, ref cave, ref cliff);
                string kind = FurnitureKind(furniture.Def.Id);
                hasLight |= kind == "Torch" || kind == "Lamp";
                hasComfortFurniture |= kind == "Bed" || kind == "Chair" || kind == "Sofa";
            }
            if (!hasStandingPoint && CanStandAt(c, null))
            {
                hasStandingPoint = true;
                standingPoint = c;
            }
        }

        roomRed.AddRange(visited);
        roomYellow.Add(start);
        if (usableDoor)
        {
            roomYellow.Add(usableDoorOrigin);
            roomYellow.Add(usableDoorOrigin + Vector2Int.up);
            roomYellow.Add(usableDoorOrigin + Vector2Int.up * 2);
        }
        if (hasStandingPoint) roomYellow.Add(standingPoint);
        int totalComfort = forest + cave + cliff;
        Tag label = ComputeRoomLabel(forest, cave, cliff);
        bool wallOk = !HasLargeWallHole(visited);
        bool sizeOk = visited.Count >= 60 && visited.Count <= 300;
        bool structuralRoom = !leaked && usableDoor && sizeOk && wallOk;
        bool validRoom = structuralRoom && hasLight && hasComfortFurniture && hasStandingPoint;
        lastRoom = new RoomInfo(label, totalComfort, visited.Count, validRoom);
        if (!wallOk) AddWallHoleProblemCells(visited);

        string message = validRoom ? "\u6b64\u623f\u5c4b\u5f88\u5408\u9002\uff0c\u53ef\u7528\u4e8e\u5ba0\u7269\u5165\u4f4f\u548c\u884c\u4e3a\u52a0\u6210\u3002" :
            leaked ? "\u672a\u627e\u5230\u6709\u6548\u623f\u95f4\uff1a\u5916\u8f6e\u5ed3\u8fd8\u6ca1\u5c01\u95ed\u3002" :
            !hasDoor ? "\u8fd9\u4e2a\u623f\u95f4\u65e0\u6cd5\u8fdb\u51fa\uff1a\u9700\u8981\u81f3\u5c11\u4e00\u6247\u95e8\u3002" :
            !usableDoor ? "\u95e8\u65e0\u6548\uff1a\u9700\u5d4c\u5899\uff0c\u4e14\u4e24\u4fa7\u53ef\u7ad9\u7acb\u3002" :
            !sizeOk ? (visited.Count < 60 ? "\u8fd9\u4e2a\u623f\u95f4\u592a\u5c0f\u4e86\u3002" : "\u8fd9\u4e2a\u623f\u95f4\u592a\u5927\u4e86\u3002") :
            !wallOk ? "\u8fd9\u4e2a\u623f\u95f4\u5c11\u4e86\u80cc\u666f\u5899\u3002" :
            !hasLight ? "\u7ed3\u6784\u5408\u683c\uff0c\u4f46\u7f3a\u5c11\u706b\u628a\u6216\u706f\u3002" :
            !hasComfortFurniture ? "\u7ed3\u6784\u5408\u683c\uff0c\u4f46\u7f3a\u5c11\u5e8a\u3001\u6905\u5b50\u6216\u6c99\u53d1\u3002" :
            "\u7ed3\u6784\u5408\u683c\uff0c\u4f46\u6ca1\u6709\u8db3\u591f\u7684\u7ad9\u7acb\u7a7a\u95f4\u3002";
        SetRoomReport(!leaked, usableDoor, sizeOk, wallOk, visited.Count, message, hasLight, hasComfortFurniture, hasStandingPoint);

        if (leaked) Toast("\u672a\u627e\u5230\u6709\u6548\u623f\u95f4");
        else if (!hasDoor) Toast("\u8fd9\u4e2a\u623f\u95f4\u65e0\u6cd5\u8fdb\u51fa");
        else if (!usableDoor) Toast("\u95e8\u6ca1\u6709\u6b63\u786e\u5d4c\u5165\u623f\u95f4\u8fb9\u754c");
        else if (visited.Count < 60) Toast("\u8fd9\u4e2a\u623f\u95f4\u592a\u5c0f\u4e86");
        else if (visited.Count > 300) Toast("\u8fd9\u4e2a\u623f\u95f4\u592a\u5927\u4e86");
        else if (!wallOk) Toast("\u8fd9\u4e2a\u623f\u95f4\u5c11\u4e86\u80cc\u666f\u5899");
        else if (!hasLight) Toast("\u623f\u95f4\u7ed3\u6784\u5408\u683c\uff0c\u8bf7\u653e\u7f6e\u706b\u628a\u6216\u706f");
        else if (!hasComfortFurniture) Toast("\u623f\u95f4\u7ed3\u6784\u5408\u683c\uff0c\u8bf7\u653e\u7f6e\u5e8a\u3001\u6905\u5b50\u6216\u6c99\u53d1");
        else if (!hasStandingPoint) Toast("\u623f\u95f4\u5185\u6ca1\u6709\u5ba0\u7269\u53ef\u7ad9\u7acb\u7684\u4f4d\u7f6e");
        else Toast("\u6b64\u623f\u5c4b\u5f88\u5408\u9002\uff1a" + AreaName(label) + " " + totalComfort);
        if (validRoom) EvaluatePetUnlocks(true);
        if (validRoom) AssignActivePetRoom(lastRoom, start);
    }

    private void FloodRoomInterior(Vector2Int start, HashSet<Vector2Int> visited, out bool leaked)
    {
        leaked = false;
        Queue<Vector2Int> queue = new Queue<Vector2Int>();
        queue.Enqueue(start);
        visited.Add(start);
        while (queue.Count > 0 && visited.Count <= 340)
        {
            Vector2Int c = queue.Dequeue();
            foreach (Vector2Int n in Neighbors(c))
            {
                if (!IsBuildableCell(n))
                {
                    leaked = true;
                    if (roomProblemCells.Count < 80) roomProblemCells.Add(c);
                    continue;
                }
                if (IsRoomBoundaryCell(n)) continue;
                if (visited.Add(n)) queue.Enqueue(n);
            }
        }
        if (visited.Count > 340) leaked = true;
    }

    private bool IsRoomBoundaryCell(Vector2Int cell)
    {
        return TryFindSolidAt(cell, out _, out PlacedItem item) && item.Def.SolidForRoom;
    }

    private void SetRoomReport(bool closed, bool hasDoor, bool sizeOk, bool wallOk, int size, string message,
        bool hasLight = false, bool hasComfort = false, bool hasStanding = false)
    {
        roomReportClosed = closed;
        roomReportDoor = hasDoor;
        roomReportSize = sizeOk;
        roomReportWalls = wallOk;
        roomReportLight = hasLight;
        roomReportComfort = hasComfort;
        roomReportStanding = hasStanding;
        roomReportSizeValue = size;
        roomReportMessage = message;
    }

    private void AddWallHoleProblemCells(HashSet<Vector2Int> room)
    {
        foreach (Vector2Int c in room)
        {
            if (walls.ContainsKey(c)) continue;
            int horizontal = 1;
            for (int dx = 1; dx < 5 && room.Contains(new Vector2Int(c.x + dx, c.y)) && !walls.ContainsKey(new Vector2Int(c.x + dx, c.y)); dx++) horizontal++;
            int vertical = 1;
            for (int dy = 1; dy < 5 && room.Contains(new Vector2Int(c.x, c.y + dy)) && !walls.ContainsKey(new Vector2Int(c.x, c.y + dy)); dy++) vertical++;
            if (horizontal >= 5 || vertical >= 5)
            {
                roomProblemCells.Add(c);
                if (roomProblemCells.Count >= 90) return;
            }
        }
    }

    private bool HasLargeWallHole(HashSet<Vector2Int> room)
    {
        foreach (Vector2Int c in room)
        {
            if (walls.ContainsKey(c)) continue;

            int horizontal = 1;
            for (int dx = 1; dx < 5 && room.Contains(new Vector2Int(c.x + dx, c.y)) && !walls.ContainsKey(new Vector2Int(c.x + dx, c.y)); dx++) horizontal++;
            int vertical = 1;
            for (int dy = 1; dy < 5 && room.Contains(new Vector2Int(c.x, c.y + dy)) && !walls.ContainsKey(new Vector2Int(c.x, c.y + dy)); dy++) vertical++;
            if (horizontal >= 5 || vertical >= 5) return true;
        }
        return false;
    }

    private void AddComfort(ItemDef item, ref int forest, ref int cave, ref int cliff)
    {
        if (item.ComfortTag == Tag.Forest) forest += item.Comfort;
        if (item.ComfortTag == Tag.Cave) cave += item.Comfort;
        if (item.ComfortTag == Tag.Cliff) cliff += item.Comfort;
    }

    private Tag ComputeRoomLabel(int forest, int cave, int cliff)
    {
        int total = forest + cave + cliff;
        if (total <= 0) return Tag.None;
        float f = forest / (float)total;
        float c = cave / (float)total;
        float cl = cliff / (float)total;
        if (f >= 0.6f && f >= c && f >= cl) return Tag.Forest;
        if (c >= 0.6f && c >= f && c >= cl) return Tag.Cave;
        if (cl >= 0.6f && cl >= f && cl >= c) return Tag.Cliff;
        return Tag.None;
    }

    private void OpenDestinationPanel(int side)
    {
        if (exploring)
        {
            Toast("\u6bcf\u6b21\u53ea\u80fd\u6709\u4e00\u53ea\u5ba0\u7269\u5916\u51fa\u63a2\u7d22");
            return;
        }
        float cooldown = ActiveExploreCooldown();
        if (cooldown > 0f)
        {
            Toast(activePet.Name + "\u770b\u8d77\u6765\u8fd8\u60f3\u518d\u4f11\u606f\u4e00\u4f1a\u513f " + Mathf.CeilToInt(cooldown) + "s");
            return;
        }

        explorationSide = side;
        destinationPanel = true;
        selectedDestination = "";
        destinationRect.position = side < 0 ? new Vector2(96, 250) : new Vector2(BaseWidth - 96 - destinationRect.width, 250);
    }

    private void DispatchPet(string destination)
    {
        exploring = true;
        exploringPetIndex = activePetIndex;
        exploredOnce = true;
        exploreDestination = destination;
        exploreDuration = 30f;
        lastExploreDuration = exploreDuration;
        exploreTimer = 0f;
        specialRolled = false;
        pendingSpecialEvent = null;
        destinationPanel = false;
        ChangePetState(PetStateType.HangOut, "Hang Out");
        Toast(activePet.Name + "\u51fa\u53d1\u63a2\u7d22 " + AreaName(AreaTag(destination)));
    }

    private void CompleteExploration(bool recalled)
    {
        exploring = false;
        petPos = explorationSide < 0 ? new Vector2(ExploreEdgeCells * Cell + 64, BaseHeight - 250) : new Vector2(BaseWidth - ExploreEdgeCells * Cell - 64, BaseHeight - 250);

        Tag area = AreaTag(exploreDestination);
        float minutes = Mathf.Max(1f, exploreTimer / DemoMinuteSeconds);
        float multiplier = activePet.ExploreMultiplier(area) * RoomExploreMultiplier();
        int wood = Mathf.RoundToInt(BaseReward(area, "0101") * minutes * multiplier * activePet.ResourceMultiplier("0101", area));
        int dirt = Mathf.RoundToInt(BaseReward(area, "0103") * minutes * multiplier * activePet.ResourceMultiplier("0103", area));
        int stone = Mathf.RoundToInt(BaseReward(area, "0105") * minutes * multiplier * activePet.ResourceMultiplier("0105", area));
        AddInventory("0101", wood);
        AddInventory("0103", dirt);
        AddInventory("0105", stone);

        string msg = "Reward W" + wood + " D" + dirt + " S" + stone;
        if (pendingSpecialEvent != null)
        {
            ApplySpecialEvent(pendingSpecialEvent);
            msg += " / Event: " + pendingSpecialEvent.EffectText;
        }

        EnsurePetRuntimeArrays();
        int cooldownOwner = exploringPetIndex >= 0 && exploringPetIndex < petExploreCooldowns.Length ? exploringPetIndex : activePetIndex;
        petExploreCooldowns[cooldownOwner] = Mathf.Max(4f, lastExploreDuration / 5f);
        exploreCooldown = ActiveExploreCooldown();
        exploringPetIndex = -1;
        rewardClaimedOnce = true;
        lastRewardTitle = activePet.Name + "\u4ece" + AreaName(AreaTag(exploreDestination)) + "\u56de\u6765\u4e86";
        lastRewardEvent = pendingSpecialEvent;
        lastRewardBody = "Wood +" + wood + "   Dirt +" + dirt + "   Stone +" + stone +
            (pendingSpecialEvent != null ? "   Event: " + pendingSpecialEvent.EffectText : "\nNo special event this time.");
        rewardCardTimer = pendingSpecialEvent != null ? 9.0f : 6.5f;
        ChangePetState(PetStateType.Happy, "Award");
        MarkWorldDirty();
        Toast(msg);
    }

    private float RoomExploreMultiplier()
    {
        RoomInfo room = ActivePetRoom();
        if (!room.Valid) return 1f;
        if (room.Label == activePet.LikeTag) return 1.5f;
        if (room.Label == activePet.DislikeTag) return 0.5f;
        return 1f;
    }

    private int BaseReward(Tag area, string itemId)
    {
        if (area == Tag.Forest) return itemId == "0101" ? 5 : itemId == "0105" ? 1 : 2;
        if (area == Tag.Cave) return itemId == "0101" ? 1 : itemId == "0105" ? 2 : 5;
        if (area == Tag.Cliff) return itemId == "0101" ? 2 : itemId == "0105" ? 5 : 1;
        return 0;
    }

    private void ApplySpecialEvent(SpecialEventDef evt)
    {
        if (evt.Stat == StatType.Energy) petEnergy = evt.Value >= 100 ? 100 : Mathf.Clamp(petEnergy + evt.Value, 0, 100);
        if (evt.Stat == StatType.Clean) petClean = evt.Value >= 100 ? 100 : Mathf.Clamp(petClean + evt.Value, 0, 100);
        if (evt.Stat == StatType.Hunger) petHunger = evt.Value >= 100 ? 100 : Mathf.Clamp(petHunger + evt.Value, 0, 100);
    }

    private void BuildPetStateMachine()
    {
        petStateBehaviours.Clear();
        AddPetState(PetStateType.Idle, ExecuteIdleState, () => petIdleDuration = UnityEngine.Random.Range(1.6f, 4.0f));
        AddPetState(PetStateType.Walk, ExecuteWalkState, PrepareRandomRoamRoute);
        AddPetState(PetStateType.Move, ExecuteMoveState, PrepareRandomRoamRoute);
        AddPetState(PetStateType.ToyChase, ExecuteToyChaseState);
        AddPetState(PetStateType.Scared, ExecuteScaredState);
        AddPetState(PetStateType.LookUp, dt => ExecuteTimedGroundedState(dt, 0.85f, PetStateType.Idle, "Idle"));
        AddPetState(PetStateType.Annoyed, ExecuteAnnoyedState);
        AddPetState(PetStateType.Petted, dt => ExecuteTimedGroundedState(dt, 1.1f, PetStateType.Happy, "Happy"));
        AddPetState(PetStateType.Wave, dt => ExecuteTimedGroundedState(dt, 1.0f, PetStateType.Idle, "Idle"));
        AddPetState(PetStateType.Dance, ExecuteDanceState);
        AddPetState(PetStateType.Fall, ExecuteFallState, () => petVerticalVelocity = 0f);
        AddPetState(PetStateType.LandingBounce, ExecuteLandingBounceState);
        AddPetState(PetStateType.Dizzy, dt => ExecuteTimedGroundedState(dt, 1.4f, PetStateType.Idle, "Idle"));
        AddPetState(PetStateType.Close, ExecuteCloseState);
        AddPetState(PetStateType.MouseApproach, ExecuteMouseApproachState);
        AddPetState(PetStateType.MouseInteract, ExecuteMouseInteractState);
        AddPetState(PetStateType.FurnitureApproach, ExecuteFurnitureApproachState);
        AddPetState(PetStateType.UseFurniture, ExecuteUseFurnitureState);
        AddPetState(PetStateType.Caught, ExecuteCaughtState);
        AddPetState(PetStateType.Tired, dt => ExecuteNeedRecoveryState(dt, PetStateType.Rest, "\u7f3a\u5c11\u5e8a\u6216\u7535\u529b", "0502", 40, 0.45f));
        AddPetState(PetStateType.Hungry, dt => ExecuteNeedRecoveryState(dt, PetStateType.Eat, "\u7f3a\u5c11\u5ba0\u7269\u7cae", "0503", 50, 1.2f));
        AddPetState(PetStateType.Dirty, dt => ExecuteNeedRecoveryState(dt, PetStateType.Shower, "\u7f3a\u5c11\u6d74\u76c6\u6216\u6c34", "0501", 60, 1.2f));
        AddPetState(PetStateType.Rest, dt => ExecuteRecoveryState(dt, StatType.Energy, "0502", 36f, 75f, "\u4f11\u606f\u597d\u4e86", "\u7535\u529b\u4e0d\u8db3"));
        AddPetState(PetStateType.Eat, dt => ExecuteRecoveryState(dt, StatType.Hunger, "0503", 40f, 75f, "\u5403\u9971\u4e86", "\u5ba0\u7269\u7cae\u4e0d\u8db3"));
        AddPetState(PetStateType.Shower, dt => ExecuteRecoveryState(dt, StatType.Clean, "0501", 40f, 75f, "\u6d17\u5e72\u51c0\u4e86", "\u6c34\u4e0d\u8db3"));
        AddPetState(PetStateType.Happy, ExecuteHappyState);
        AddPetState(PetStateType.HangOut, ExecuteHangOutState);
        AddPetState(PetStateType.Back, ExecuteBackState);
        AddPetState(PetStateType.Award, _ => { });
        AddPetState(PetStateType.Idea, dt => ExecuteTimedGroundedState(dt, 2.0f, PetStateType.Idle, "Idle"));
    }

    private void AddPetState(PetStateType type, System.Action<float> execute, System.Action enter = null, System.Action exit = null)
    {
        petStateBehaviours[type] = new DelegatePetState(this, type, enter, execute, exit);
    }

    private void ExecuteIdleState(float dt)
    {
        petPos.y = SurfaceCenterYAt(petPos.x, petPos.y);
        if (petStateTimer < petIdleDuration) return;

        if (TryPickNeedFurnitureTarget(out petTarget, out activeFurnitureId))
        {
            ChangePetState(PetStateType.FurnitureApproach, FurnitureApproachLabel(activeFurnitureId));
        }
        else if (autonomousCareCooldown <= 0f && TryPickScheduledActivity(out petTarget, out activeFurnitureId))
        {
            autonomousCareCooldown = UnityEngine.Random.Range(18f, 28f);
            ChangePetState(PetStateType.FurnitureApproach, FurnitureApproachLabel(activeFurnitureId));
        }
        else if (autonomousCareCooldown <= 0f && UnityEngine.Random.value < 0.24f &&
                 TryPickRoutineCareTarget(out petTarget, out activeFurnitureId))
        {
            autonomousCareCooldown = UnityEngine.Random.Range(12f, 20f);
            ChangePetState(PetStateType.FurnitureApproach, FurnitureApproachLabel(activeFurnitureId));
        }
        else if (TryPickHomeTarget(out petTarget))
        {
            activeFurnitureId = "";
            ChangePetState(PetStateType.FurnitureApproach, "Go Home");
        }
        else if (UnityEngine.Random.value < activePet.FurnitureChance && TryPickFurnitureTarget(out petTarget, out activeFurnitureId))
        {
            ChangePetState(PetStateType.FurnitureApproach, "Use Furniture");
        }
        else
        {
            ChangePetState(CanUseBehavior(30) && UnityEngine.Random.value < 0.25f ? PetStateType.Move : PetStateType.Walk, "Roam");
        }
    }

    private void ExecuteWalkState(float dt)
    {
        bool arrived = MovePetAlongRoute(70f * activePet.MoveSpeedMultiplier * dt);
        if (arrived || petRouteBlocked || petStateTimer > 7f) ChangePetState(PetStateType.Idle, "Idle");
    }

    private void ExecuteMoveState(float dt)
    {
        bool arrived = MovePetAlongRoute(135f * activePet.MoveSpeedMultiplier * dt);
        if (arrived || petRouteBlocked || petStateTimer > 5f) ChangePetState(PetStateType.Idle, "Idle");
    }

    private void ExecuteToyChaseState(float dt)
    {
        MovePetToward(petTarget, 155f * activePet.MoveSpeedMultiplier * dt);
        petPos.y = SurfaceCenterYAt(petPos.x, petPos.y);
        if (toyActive) toyPos.x = Mathf.Lerp(toyPos.x, petPos.x, 0.035f);
        if (Mathf.Abs(petPos.x - petTarget.x) >= 10f && petStateTimer <= 5f) return;

        toyActive = false;
        petMood = Mathf.Min(100f, petMood + 12f);
        ChangePetState(PetStateType.Happy, "Caught ball");
    }

    private void ExecuteScaredState(float dt)
    {
        MovePetToward(petTarget, 180f * activePet.MoveSpeedMultiplier * dt);
        petPos.y = SurfaceCenterYAt(petPos.x, petPos.y);
        if (petStateTimer > 0.65f) ChangePetState(PetStateType.Idle, "Idle");
    }

    private void ExecuteTimedGroundedState(float dt, float duration, PetStateType next, string bubble)
    {
        petPos.y = SurfaceCenterYAt(petPos.x, petPos.y);
        if (petStateTimer > duration) ChangePetState(next, bubble);
    }

    private void ExecuteAnnoyedState(float dt)
    {
        petMood = Mathf.Max(0f, petMood - 5f * dt);
        petPos.y = SurfaceCenterYAt(petPos.x, petPos.y);
        if (petStateTimer > 1.25f) ChangePetState(PetStateType.Idle, "Idle");
    }

    private void ExecuteDanceState(float dt)
    {
        petMood = Mathf.Min(100f, petMood + 10f * dt);
        petPos.y = SurfaceCenterYAt(petPos.x, petPos.y);
        if (petStateTimer > 1.6f) ChangePetState(PetStateType.Happy, "Happy");
    }

    private void ExecuteFallState(float dt)
    {
        petVerticalVelocity += 980f * dt;
        petPos.y += petVerticalVelocity * dt;
        float ground = SurfaceCenterYAt(petPos.x, petPos.y);
        if (petPos.y < ground) return;

        petPos.y = ground;
        petLandingImpact = Mathf.Abs(petVerticalVelocity);
        petVerticalVelocity = 0f;
        ChangePetState(PetStateType.LandingBounce, "Boing");
    }

    private void ExecuteLandingBounceState(float dt)
    {
        petPos.y = SurfaceCenterYAt(petPos.x, petPos.y);
        if (petStateTimer > 0.52f) ChangePetState(petLandingImpact > 900f ? PetStateType.Dizzy : PetStateType.Happy, petLandingImpact > 900f ? "Dizzy" : "Landed");
    }

    private void ExecuteCloseState(float dt)
    {
        MovePetToward(new Vector2(Mathf.Clamp(virtualMouse.x, 120, BaseWidth - 120), SurfaceCenterYAt(virtualMouse.x, petPos.y)), 90f * activePet.MoveSpeedMultiplier * dt);
        petPos.y = SurfaceCenterYAt(petPos.x, petPos.y);
        if (Vector2.Distance(petPos, virtualMouse) > Cell * 4.2f) ChangePetState(PetStateType.Idle, "Idle");
    }

    private void ExecuteMouseApproachState(float dt)
    {
        MovePetToward(petTarget, 110f * activePet.MoveSpeedMultiplier * dt);
        petPos.y = SurfaceCenterYAt(petPos.x, petPos.y);
        if (Mathf.Abs(petPos.x - petTarget.x) < 8f || petStateTimer > 5f) ChangePetState(PetStateType.MouseInteract, "Hello");
    }

    private void ExecuteMouseInteractState(float dt)
    {
        petMood = Mathf.Min(100f, petMood + 18f * dt);
        if (petStateTimer > 2.2f) ChangePetState(PetStateType.Happy, "Happy");
    }

    private void ExecuteFurnitureApproachState(float dt)
    {
        if (petRouteBlocked)
        {
            petRouteBlocked = false;
            ChangePetState(PetStateType.Idle, "\u65e0\u6cd5\u5230\u8fbe");
            return;
        }

        bool arrived = MovePetAlongRoute(90f * activePet.MoveSpeedMultiplier * dt);
        if (!arrived)
        {
            if (petStateTimer > 12f) ChangePetState(PetStateType.Idle, "\u8def\u7ebf\u88ab\u6321\u4f4f\u4e86");
            return;
        }

        string kind = FurnitureKind(activeFurnitureId);
        if (kind == "Bed" && Count("0502") > 0) ChangePetState(PetStateType.Rest, "\u7761\u89c9  +\u7cbe\u529b");
        else if (kind == "Bowl" && Count("0503") > 0) ChangePetState(PetStateType.Eat, "\u5403\u996d  +\u9971\u8179");
        else if (kind == "WashTub" && Count("0501") > 0) ChangePetState(PetStateType.Shower, "\u6d17\u6fa1  +\u6e05\u6d01");
        else if (kind == "Bed")
        {
            Toast("\u7535\u529b\u4e0d\u8db3\uff1a\u5230\u5151\u6362 > \u9053\u5177\u4e2d\u8865\u5145\u7535\u529b");
            ChangePetState(PetStateType.Idle, "\u7f3a\u5c11\u7535\u529b");
        }
        else if (kind == "Bowl")
        {
            Toast("\u5ba0\u7269\u7cae\u4e0d\u8db3\uff1a\u5230\u5151\u6362 > \u9053\u5177\u4e2d\u8865\u5145");
            ChangePetState(PetStateType.Idle, "\u7f3a\u5c11\u5ba0\u7269\u7cae");
        }
        else if (kind == "WashTub")
        {
            Toast("\u6c34\u4e0d\u8db3\uff1a\u5230\u5151\u6362 > \u9053\u5177\u4e2d\u8865\u5145\u6c34");
            ChangePetState(PetStateType.Idle, "\u7f3a\u5c11\u6c34");
        }
        else ChangePetState(PetStateType.UseFurniture, FurnitureUseLabel(activeFurnitureId));
    }

    private void ExecuteUseFurnitureState(float dt)
    {
        UseCurrentFurniture(dt);
        if (petStateTimer > 3f) ChangePetState(PetStateType.Happy, "Done");
    }

    private void ExecuteCaughtState(float dt)
    {
        if (!draggingPet) ChangePetState(PetStateType.Happy, "Happy");
    }

    private void ExecuteNeedRecoveryState(float dt, PetStateType recovery, string noResource, string resourceId, int comfortRequired, float delay)
    {
        if (petStateTimer > delay) TryStartRecovery(recovery, noResource, resourceId, comfortRequired);
    }

    private void ExecuteRecoveryState(float dt, StatType statType, string resourceId, float perMinuteRate, float target, string success, string fail)
    {
        bool canFinish = petStateTimer > 2.2f;
        bool hasFuel = HasRecoveryFuel(resourceId);
        if (statType == StatType.Energy)
        {
            RecoverStat(ref petEnergy, resourceId, perMinuteRate, dt);
            if (canFinish && (petEnergy >= target || !hasFuel)) ChangePetState(PetStateType.Happy, petEnergy >= target ? success : fail);
        }
        else if (statType == StatType.Hunger)
        {
            RecoverStat(ref petHunger, resourceId, perMinuteRate, dt);
            if (canFinish && (petHunger >= target || !hasFuel)) ChangePetState(PetStateType.Happy, petHunger >= target ? success : fail);
        }
        else if (statType == StatType.Clean)
        {
            RecoverStat(ref petClean, resourceId, perMinuteRate, dt);
            if (canFinish && (petClean >= target || !hasFuel)) ChangePetState(PetStateType.Happy, petClean >= target ? success : fail);
        }
    }

    private void ExecuteHappyState(float dt)
    {
        petMood = Mathf.Min(100f, petMood + 16f * dt);
        if (petStateTimer > 1.6f) ChangePetState(PetStateType.Idle, "Idle");
    }

    private void ExecuteHangOutState(float dt)
    {
        exploreTimer += dt;
        RollSpecialEvent();
        if (exploreTimer >= exploreDuration) ChangePetState(PetStateType.Back, "Back 5S");
    }

    private void ExecuteBackState(float dt)
    {
        if (petStateTimer < 5f) return;
        exploring = false;
        petPos = explorationSide < 0 ? new Vector2(ExploreEdgeCells * Cell + 64, BaseHeight - 250) : new Vector2(BaseWidth - ExploreEdgeCells * Cell - 64, BaseHeight - 250);
        ChangePetState(PetStateType.Award, "Award");
    }

    private void UpdatePetStateMachine(float dt)
    {
        petStateTimer += dt;
        petBubbleTimer = Mathf.Max(0f, petBubbleTimer - dt);
        manualRecoveryGraceTimer = Mathf.Max(0f, manualRecoveryGraceTimer - dt);

        ApplyStateRates(dt);
        petBasicTimer += dt;
        while (petBasicTimer >= 0.1f)
        {
            petBasicTimer -= 0.1f;
            BasicPetCheck();
        }

        if (petStateBehaviours.TryGetValue(petState, out PetStateBehaviour behaviour))
        {
            behaviour.Execute(dt);
        }
    }


    private void ApplyStateRates(float dt)
    {
        float min = dt / DemoMinuteSeconds;
        Vector3 rates = RatesForState(petState);
        petEnergy = Mathf.Clamp(petEnergy + rates.x * min, 0, 100);
        petClean = Mathf.Clamp(petClean + rates.y * min, 0, 100);
        petHunger = Mathf.Clamp(petHunger + rates.z * min, 0, 100);
    }

    private Vector3 RatesForState(PetStateType state)
    {
        switch (state)
        {
            case PetStateType.Walk: return new Vector3(-2, -1, -1.5f);
            case PetStateType.Move: return new Vector3(-4, -2, -3);
            case PetStateType.Close: return new Vector3(-1.5f, -0.8f, -1);
            case PetStateType.Caught: return new Vector3(-0.5f, -0.2f, -0.3f);
            case PetStateType.Happy: return new Vector3(-1, -0.3f, -0.5f);
            case PetStateType.HangOut: return new Vector3(-6, -4, -5);
            case PetStateType.Rest: return new Vector3(0, -0.2f, -0.5f);
            case PetStateType.Eat: return new Vector3(-0.5f, -0.2f, 0);
            case PetStateType.Shower: return new Vector3(-0.5f, 0, -0.3f);
            default: return new Vector3(-1, -0.5f, -0.8f);
        }
    }

    private void BasicPetCheck()
    {
        if (petState == PetStateType.HangOut || petState == PetStateType.Back || petState == PetStateType.Award ||
            petState == PetStateType.Eat || petState == PetStateType.Shower || petState == PetStateType.Rest ||
            petState == PetStateType.Happy || petState == PetStateType.Fall || petState == PetStateType.LandingBounce || petState == PetStateType.MouseApproach ||
            petState == PetStateType.MouseInteract || petState == PetStateType.FurnitureApproach || petState == PetStateType.UseFurniture ||
            petState == PetStateType.ToyChase || petState == PetStateType.Scared || petState == PetStateType.Petted ||
            petState == PetStateType.Wave || petState == PetStateType.Dance || petState == PetStateType.LookUp ||
            petState == PetStateType.Annoyed || petState == PetStateType.Dizzy || petState == PetStateType.Idea)
        {
            return;
        }

        if (draggingPet)
        {
            if (CanUseBehavior(10) && petState != PetStateType.Caught) ChangePetState(PetStateType.Caught, "Caught");
            return;
        }

        if (petEnergy <= 10f) { ChangePetState(PetStateType.Tired, HasPlacedFurnitureKind("Bed") ? "Go to Bed" : "Tired"); return; }
        if (petHunger <= 10f) { ChangePetState(PetStateType.Hungry, HasPlacedFurnitureKind("Bowl") ? "Go Eat" : "Hungry"); return; }
        if (petClean <= 10f) { ChangePetState(PetStateType.Dirty, HasPlacedFurnitureKind("WashTub") ? "Go Wash" : "Dirty"); return; }

        if (TryTriggerComfortBehavior()) return;

        if (CanUseBehavior(10) && !IsPointerOverBuildMenu(virtualMouse) && (!destinationPanel || !DestinationHitRect().Contains(virtualMouse)) &&
            Vector2.Distance(petPos, virtualMouse) <= Cell * 4f)
        {
            if (petState != PetStateType.Close) ChangePetState(PetStateType.Close, "Close 128px");
        }

        if (mouseResponseCooldown <= 0f &&
            (mouseStillTimer >= activePet.MouseStillSeconds || playerIdleTimer >= 14f) &&
            CanPetRespondToIdleMouse())
        {
            petTarget = new Vector2(Mathf.Clamp(virtualMouse.x, 120f, BaseWidth - 120f), SurfaceCenterYAt(virtualMouse.x, petPos.y));
            ChangePetState(PetStateType.MouseApproach, playerIdleTimer >= 14f ? "Play?" : "Mouse");
            mouseStillTimer = -16f;
            mouseResponseCooldown = UnityEngine.Random.Range(15f, 22f);
            playerIdleTimer = 0f;
        }
    }

    private bool CanUseBehavior(int comfortRequired)
    {
        return EffectiveRoomComfort() >= comfortRequired || comfortRequired <= 10;
    }

    private bool TryTriggerComfortBehavior()
    {
        if (comfortBehaviorCooldown > 0f) return false;
        int comfort = EffectiveRoomComfort();
        if (comfort < 70) return false;
        if (UnityEngine.Random.value > 0.018f) return false;

        comfortBehaviorCooldown = 9f;
        if (comfort >= 100)
        {
            ChangePetState(PetStateType.Dance, "\u7ec8\u6781\u6f14\u51fa");
        }
        else if (comfort >= 85)
        {
            ChangePetState(PetStateType.Wave, "\u6492\u5a07");
        }
        else
        {
            ChangePetState(PetStateType.Idea, "\u60f3\u8981\u66f4\u591a\u5bb6\u5177");
        }
        return true;
    }

    private bool HandleAuxiliaryPanelClick()
    {
        if (helpPanelOpen && !helpPanelCollapsed) return false;
        if (roomReportVisible && RoomReportCollapseRect().Contains(virtualMouse))
        {
            roomReportCollapsed = !roomReportCollapsed;
            return true;
        }

        int step = TutorialStepIndex();
        if (TutorialCollapseRect(step >= 7).Contains(virtualMouse))
        {
            tutorialPanelCollapsed = !tutorialPanelCollapsed;
            return true;
        }
        return false;
    }

    private RoomInfo ActivePetRoom()
    {
        EnsurePetRuntimeArrays();
        if (activePetIndex >= 0 && activePetIndex < petRooms.Length && petRooms[activePetIndex].Valid) return petRooms[activePetIndex];
        return lastRoom;
    }

    private int EffectiveRoomComfort()
    {
        RoomInfo room = ActivePetRoom();
        if (!room.Valid) return 0;
        float comfort = room.Comfort;
        if (room.Label == activePet.LikeTag) comfort *= 1.5f;
        else if (room.Label == activePet.DislikeTag) comfort *= 0.5f;
        return Mathf.RoundToInt(comfort);
    }

    private bool CanActivePetLiveIn(RoomInfo room)
    {
        return room.Valid && (activePet.RequiredTag == Tag.None || room.Label == activePet.RequiredTag);
    }

    private void AssignActivePetRoom(RoomInfo room, Vector2Int probeCell)
    {
        if (!room.Valid) return;
        EnsurePetRuntimeArrays();
        if (!CanActivePetLiveIn(room))
        {
            Toast(activePet.Name + "\u597d\u50cf\u4e0d\u60f3\u4f4f\u5728\u8fd9\u91cc");
            return;
        }

        petRooms[activePetIndex] = room;
        Vector2 roomCenter = CellCenter(probeCell);
        petRoomCenters[activePetIndex] = new Vector2(roomCenter.x, SurfaceCenterYAt(roomCenter.x, roomCenter.y));
        storyNoticeTitle = "\u5df2\u5206\u914d\u623f\u95f4";
        storyNoticeBody = activePet.Name + "\u5165\u4f4f\u4e86 " + AreaName(room.Label) + "\u623f\u95f4\uff0c\u6709\u6548\u8212\u9002\u5ea6 " + EffectiveRoomComfort() + "\u3002";
        storyNoticeTimer = 4.5f;
        MarkWorldDirty();
    }

    private void TryStartRecovery(PetStateType recovery, string noResource, string resourceId, int comfortRequired)
    {
        string kind = recovery == PetStateType.Rest ? "Bed" : recovery == PetStateType.Eat ? "Bowl" : recovery == PetStateType.Shower ? "WashTub" : "";
        if (!CanUseBehavior(comfortRequired))
        {
            ChangePetState(PetStateType.Idle, "Need comfort " + comfortRequired);
            return;
        }
        if (Count(resourceId) <= 0)
        {
            ChangePetState(PetStateType.Idle, noResource);
            return;
        }
        if (!string.IsNullOrEmpty(kind) && TryPickFurnitureTargetByKind(kind, out petTarget, out activeFurnitureId))
        {
            ChangePetState(PetStateType.FurnitureApproach, FurnitureApproachLabel(activeFurnitureId));
            return;
        }
        ChangePetState(recovery, recovery.ToString());
    }

    private bool TryStartManualFurnitureUse()
    {
        if (!TryFindNearbyRecoveryFurniture(out Vector2Int origin, out PlacedItem placed)) return false;

        string kind = FurnitureKind(placed.Def.Id);
        string resourceId;
        if (kind == "Bed")
        {
            resourceId = "0502";
        }
        else if (kind == "Bowl")
        {
            resourceId = "0503";
        }
        else if (kind == "WashTub")
        {
            resourceId = "0501";
        }
        else
        {
            return false;
        }

        if (Count(resourceId) <= 0)
        {
            manualRecoveryGraceTimer = 15f;
            string resourceName = resourceId == "0501" ? "\u6c34" : resourceId == "0502" ? "\u7535\u529b" : "\u5ba0\u7269\u7cae";
            Toast(resourceName + "\u4e0d\u8db3\uff0c\u672c\u6b21\u5148\u6f14\u793a\u6062\u590d\u52a8\u4f5c");
        }

        activeFurnitureId = placed.Def.Id;
        petTarget = IndoorRouteTarget(FurnitureAnchor(CellRect(origin, placed.Def.Size)), activeFurnitureId);
        if (petRouteBlocked)
        {
            Toast("\u5bb6\u5177\u88ab\u5899\u6321\u4f4f\u4e86\uff0c\u8bf7\u8ba9\u5ba0\u7269\u4ece\u95e8\u8fdb\u5165");
            return false;
        }
        ChangePetState(PetStateType.FurnitureApproach, FurnitureApproachLabel(activeFurnitureId));
        return true;
    }

    private bool TryFindNearbyRecoveryFurniture(out Vector2Int origin, out PlacedItem placed)
    {
        float best = float.MaxValue;
        origin = default;
        placed = null;
        foreach (var pair in solids)
        {
            if (pair.Value.SystemGenerated || pair.Value.Def.Category != Category.Furniture) continue;
            string kind = FurnitureKind(pair.Value.Def.Id);
            if (kind != "Bed" && kind != "Bowl" && kind != "WashTub") continue;
            Rect r = CellRect(pair.Key, pair.Value.Def.Size);
            Rect touch = new Rect(r.x - 36, r.y - 54, r.width + 72, r.height + 92);
            if (!touch.Contains(petPos) && Vector2.Distance(petPos, r.center) > 96f) continue;
            float d = Vector2.Distance(petPos, r.center);
            if (d >= best) continue;
            best = d;
            origin = pair.Key;
            placed = pair.Value;
        }
        return placed != null;
    }

    private void RecoverStat(ref float stat, string resourceId, float perMinuteRate, float dt)
    {
        bool hasFuel = Count(resourceId) > 0;
        if (!hasFuel && manualRecoveryGraceTimer <= 0f) return;
        float delta = perMinuteRate * dt / DemoMinuteSeconds;
        float old = stat;
        stat = Mathf.Min(100f, stat + delta);
        if (hasFuel && Mathf.FloorToInt(old) != Mathf.FloorToInt(stat))
        {
            Spend(resourceId, 1);
            MarkWorldDirty();
        }
    }

    private bool HasRecoveryFuel(string resourceId)
    {
        return Count(resourceId) > 0 || manualRecoveryGraceTimer > 0f;
    }

    private void RollSpecialEvent()
    {
        if (specialRolled) return;
        int prevMinute = Mathf.FloorToInt((exploreTimer - Time.deltaTime) / DemoMinuteSeconds);
        int currentMinute = Mathf.FloorToInt(exploreTimer / DemoMinuteSeconds);
        if (currentMinute <= prevMinute) return;
        if (UnityEngine.Random.value > 0.10f) return;

        Tag area = AreaTag(exploreDestination);
        foreach (SpecialEventDef evt in specialEvents)
        {
            if (evt.PetId == activePet.Id && evt.Area == area)
            {
                pendingSpecialEvent = evt;
                specialRolled = true;
                return;
            }
        }
    }

    private void ChangePetState(PetStateType next, string bubbleText)
    {
        if (petStateBehaviours.TryGetValue(petState, out PetStateBehaviour previous))
        {
            previous.Exit();
        }

        petState = next;
        petStateTimer = 0f;
        petBubble = bubbleText;
        petBubbleTimer = 2.4f;

        if (petStateBehaviours.TryGetValue(next, out PetStateBehaviour current))
        {
            current.Enter();
        }
    }

    private bool TryPickNeedFurnitureTarget(out Vector2 target, out string furnitureId)
    {
        if (petEnergy < 72f && TryPickFurnitureTargetByKind("Bed", out target, out furnitureId)) return true;
        if (petHunger < 72f && TryPickFurnitureTargetByKind("Bowl", out target, out furnitureId)) return true;
        if (petClean < 72f && TryPickFurnitureTargetByKind("WashTub", out target, out furnitureId)) return true;
        target = Vector2.zero;
        furnitureId = "";
        return false;
    }

    private bool TryPickRoutineCareTarget(out Vector2 target, out string furnitureId)
    {
        string preferred;
        if (petEnergy <= petHunger && petEnergy <= petClean) preferred = "Bed";
        else if (petHunger <= petClean) preferred = "Bowl";
        else preferred = "WashTub";

        string[] order = preferred == "Bed" ? new[] { "Bed", "Bowl", "WashTub" } :
            preferred == "Bowl" ? new[] { "Bowl", "Bed", "WashTub" } :
            new[] { "WashTub", "Bed", "Bowl" };
        foreach (string kind in order)
        {
            if (TryPickFurnitureTargetByKind(kind, out target, out furnitureId)) return true;
        }
        target = Vector2.zero;
        furnitureId = "";
        return false;
    }

    private bool TryPickScheduledActivity(out Vector2 target, out string furnitureId)
    {
        int hour = Mathf.FloorToInt(worldClockMinutes / 60f) % 24;
        if ((hour >= 22 || hour < 6) && petEnergy < 96f)
        {
            return TryPickFurnitureTargetByKind("Bed", out target, out furnitureId);
        }
        if ((hour >= 7 && hour < 9 || hour >= 18 && hour < 20) && petHunger < 96f)
        {
            return TryPickFurnitureTargetByKind("Bowl", out target, out furnitureId);
        }
        if (hour >= 12 && hour < 17 && petClean < 88f)
        {
            return TryPickFurnitureTargetByKind("WashTub", out target, out furnitureId);
        }
        target = Vector2.zero;
        furnitureId = "";
        return false;
    }

    private void PrepareRandomRoamRoute()
    {
        petRoute.Clear();
        petRouteIndex = 0;
        petRouteBlocked = false;
        for (int attempt = 0; attempt < 10; attempt++)
        {
            Vector2 candidate = RandomPetTarget();
            List<Vector2> route = new List<Vector2>();
            if (!BuildRouteBetweenWorldPoints(petPos, candidate, null, route) || route.Count == 0) continue;
            petTarget = route[route.Count - 1];
            petRoute.AddRange(route);
            return;
        }

        petTarget = petPos;
        petRoute.Add(petPos);
    }

    private bool TryPickHomeTarget(out Vector2 target)
    {
        EnsurePetRuntimeArrays();
        if (activePetIndex < 0 || activePetIndex >= petRooms.Length || !petRooms[activePetIndex].Valid)
        {
            target = Vector2.zero;
            return false;
        }
        if (UnityEngine.Random.value > 0.35f)
        {
            target = Vector2.zero;
            return false;
        }
        target = IndoorRouteTarget(petRoomCenters[activePetIndex], "");
        return true;
    }

    private bool TryPickFurnitureTargetByKind(string kind, out Vector2 target, out string furnitureId)
    {
        List<KeyValuePair<Vector2Int, PlacedItem>> matches = new List<KeyValuePair<Vector2Int, PlacedItem>>();
        foreach (var pair in solids)
        {
            if (pair.Value.SystemGenerated) continue;
            if (pair.Value.Def.Category != Category.Furniture) continue;
            if (FurnitureKind(pair.Value.Def.Id) != kind) continue;
            matches.Add(pair);
        }

        if (matches.Count == 0)
        {
            target = Vector2.zero;
            furnitureId = "";
            return false;
        }

        var selected = matches[UnityEngine.Random.Range(0, matches.Count)];
        Rect r = CellRect(selected.Key, selected.Value.Def.Size);
        furnitureId = selected.Value.Def.Id;
        target = IndoorRouteTarget(FurnitureAnchor(r), furnitureId);
        return true;
    }

    private bool TryPickFurnitureTarget(out Vector2 target, out string furnitureId)
    {
        List<KeyValuePair<Vector2Int, PlacedItem>> furniture = new List<KeyValuePair<Vector2Int, PlacedItem>>();
        foreach (var pair in solids)
        {
            if (pair.Value.Def.Category == Category.Furniture && !pair.Value.SystemGenerated)
            {
                furniture.Add(pair);
            }
        }
        if (furniture.Count == 0)
        {
            target = Vector2.zero;
            furnitureId = "";
            return false;
        }
        var selected = furniture[UnityEngine.Random.Range(0, furniture.Count)];
        Rect r = CellRect(selected.Key, selected.Value.Def.Size);
        furnitureId = selected.Value.Def.Id;
        target = IndoorRouteTarget(FurnitureAnchor(r), furnitureId);
        return true;
    }

    private Vector2 FurnitureAnchor(Rect r)
    {
        return new Vector2(r.center.x, r.yMax - 8f);
    }

    private Vector2 IndoorRouteTarget(Vector2 finalTarget, string furnitureId)
    {
        petRoute.Clear();
        petRouteIndex = 0;
        petRouteBlocked = false;

        Vector2Int targetCell = WorldCell(finalTarget);
        HashSet<Vector2Int> interior = new HashSet<Vector2Int>();
        bool leaked;
        if (!IsBuildableCell(targetCell) || IsRoomBoundaryCell(targetCell))
        {
            targetCell = FindNearestOpenCell(targetCell);
        }
        FloodRoomInteriorQuiet(targetCell, interior, out leaked);

        Vector2Int petCell = WorldCell(petPos);
        if (leaked || interior.Contains(petCell))
        {
            if (!BuildRouteBetweenWorldPoints(petPos, finalTarget, null, petRoute))
            {
                petRouteBlocked = true;
            }
            return finalTarget;
        }

        if (!TryFindUsableRoomDoor(interior, out Vector2Int doorOrigin, out Vector2Int insideNode, out Vector2Int outsideNode))
        {
            petRouteBlocked = true;
            return finalTarget;
        }

        List<Vector2> outsideRoute = new List<Vector2>();
        List<Vector2> insideRoute = new List<Vector2>();
        if (!BuildRouteBetweenWorldAndNode(petPos, outsideNode, null, outsideRoute) ||
            !BuildRouteBetweenNodes(insideNode, FindNearestStandingNode(finalTarget, doorOrigin), doorOrigin, insideRoute))
        {
            petRouteBlocked = true;
            return finalTarget;
        }

        petRoute.AddRange(outsideRoute);
        AddRoutePoint(StandingNodeCenter(new Vector2Int(doorOrigin.x, doorOrigin.y)));
        AddRoutePoint(StandingNodeCenter(insideNode));
        foreach (Vector2 point in insideRoute) AddRoutePoint(point);
        activeDoorAssigned = true;
        activeDoorOrigin = doorOrigin;
        return finalTarget;
    }

    private void UseCurrentFurniture(float dt)
    {
        string kind = FurnitureKind(activeFurnitureId);
        if (kind == "Bed")
        {
            petEnergy = Mathf.Min(100f, petEnergy + 20f * dt / DemoMinuteSeconds);
            petBubble = "Resting +Energy";
        }
        else if (kind == "Bowl")
        {
            petHunger = Mathf.Min(100f, petHunger + 18f * dt / DemoMinuteSeconds);
            petBubble = "Eating +Hunger";
        }
        else if (kind == "WashTub")
        {
            petClean = Mathf.Min(100f, petClean + 20f * dt / DemoMinuteSeconds);
            petBubble = "Washing +Clean";
        }
        else
        {
            petMood = Mathf.Min(100f, petMood + 18f * dt / DemoMinuteSeconds);
            petBubble = FurnitureLabel(activeFurnitureId);
        }
        petBubbleTimer = 0.3f;
    }

    private string FurnitureLabel(string furnitureId)
    {
        if (string.IsNullOrEmpty(furnitureId)) return "Home";
        string kind = FurnitureKind(furnitureId);
        if (kind == "Bed") return "Bed";
        if (kind == "Bowl") return "Bowl";
        if (kind == "WashTub") return "Wash Tub";
        if (kind == "Table") return "Table";
        if (kind == "Chair") return "Chair";
        if (kind == "Sofa") return "Sofa";
        return "Furniture";
    }

    private string FurnitureApproachLabel(string furnitureId)
    {
        if (string.IsNullOrEmpty(furnitureId)) return "Go Home";
        string kind = FurnitureKind(furnitureId);
        if (kind == "Bed") return "Go to Bed";
        if (kind == "Bowl") return "Go Eat";
        if (kind == "WashTub") return "Go Wash";
        return "Use " + FurnitureLabel(furnitureId);
    }

    private string FurnitureUseLabel(string furnitureId)
    {
        if (string.IsNullOrEmpty(furnitureId)) return "At Home";
        string kind = FurnitureKind(furnitureId);
        if (kind == "Bed") return "Resting +Energy";
        if (kind == "Bowl") return "Eating +Hunger";
        if (kind == "WashTub") return "Washing +Clean";
        return FurnitureLabel(furnitureId);
    }

    private string FurnitureKind(string furnitureId)
    {
        if (string.IsNullOrEmpty(furnitureId) || furnitureId.Length < 4) return "";
        if (!int.TryParse(furnitureId.Substring(2), out int code)) return "";
        int type = code % 10;
        if (type == 1 || type == 2) return "Door";
        if (type == 3) return "Torch";
        if (type == 4) return "Table";
        if (type == 5) return "Chair";
        if (type == 6) return "Lamp";
        if (type == 7) return "Bed";
        if (type == 8) return "Bowl";
        if (type == 9) return "Sofa";
        if (type == 0 && code >= 10) return "WashTub";
        return "";
    }

    private void MovePetToward(Vector2 target, float maxDistance)
    {
        TryActivateNearbyDoor(target);
        Vector2 desired = Vector2.MoveTowards(petPos, target, maxDistance);
        MovePetWithCollision(desired);
    }

    private bool MovePetAlongRoute(float maxDistance)
    {
        if (petRoute.Count == 0)
        {
            MovePetToward(petTarget, maxDistance);
            return Vector2.Distance(petPos, petTarget) < 8f;
        }

        while (petRouteIndex < petRoute.Count && Vector2.Distance(petPos, petRoute[petRouteIndex]) < 6f)
        {
            petRouteIndex++;
        }
        if (petRouteIndex >= petRoute.Count)
        {
            petRoute.Clear();
            return true;
        }

        MovePetToward(petRoute[petRouteIndex], maxDistance);
        return false;
    }

    private void MoveDraggedPet(Vector2 desired)
    {
        desired.x = Mathf.Clamp(desired.x, 18f, BaseWidth - 18f);
        desired.y = Mathf.Clamp(desired.y, BlockedTopCells * Cell + 28f, BaseHeight - (BlockedBottomCells + 1) * Cell - 28f);
        TryActivateNearbyDoor(desired);
        MovePetWithCollision(desired);
    }

    private void MovePetWithCollision(Vector2 desired)
    {
        Vector2 start = petPos;
        float distance = Vector2.Distance(start, desired);
        int steps = Mathf.Max(1, Mathf.CeilToInt(distance / 7f));
        Vector2 accepted = start;
        for (int i = 1; i <= steps; i++)
        {
            Vector2 candidate = Vector2.Lerp(start, desired, i / (float)steps);
            Vector2 horizontal = new Vector2(candidate.x, accepted.y);
            if (!IsPetPositionBlocked(horizontal)) accepted.x = horizontal.x;
            Vector2 vertical = new Vector2(accepted.x, candidate.y);
            if (!IsPetPositionBlocked(vertical)) accepted.y = vertical.y;
        }
        petPos = accepted;
    }

    private bool IsPetPositionBlocked(Vector2 center)
    {
        Rect body = new Rect(center.x - 13f, center.y - 26f, 26f, 51f);
        foreach (var pair in solids)
        {
            if (pair.Value.Def.Collision != 1) continue;
            if (pair.Value.Def.IsDoor && IsDoorOpen(pair.Key)) continue;
            Rect obstacle = CellRect(pair.Key, pair.Value.Def.Size);
            if (body.Overlaps(obstacle)) return true;
        }
        return false;
    }

    private void TryActivateNearbyDoor(Vector2 desired)
    {
        float best = float.MaxValue;
        Vector2Int bestOrigin = default;
        foreach (var pair in solids)
        {
            if (!pair.Value.Def.IsDoor) continue;
            Rect r = CellRect(pair.Key, pair.Value.Def.Size);
            float distance = Mathf.Min(Vector2.Distance(petPos, r.center), Vector2.Distance(desired, r.center));
            if (distance > 76f || distance >= best) continue;
            best = distance;
            bestOrigin = pair.Key;
        }
        if (best == float.MaxValue) return;
        activeDoorAssigned = true;
        activeDoorOrigin = bestOrigin;
        Rect doorRect = CellRect(bestOrigin, new Vector2Int(1, 3));
        bool preferLeft = petPos.x > doorRect.center.x;
        if (!CanDoorSwing(bestOrigin, preferLeft) && CanDoorSwing(bestOrigin, !preferLeft)) preferLeft = !preferLeft;
        activeDoorOpenLeft = preferLeft;
        activeDoorOpen = true;
        activeDoorCloseTimer = 0.8f;
    }

    private bool CanDoorSwing(Vector2Int origin, bool left)
    {
        int extraX = origin.x + (left ? -1 : 1);
        for (int y = 0; y < 3; y++)
        {
            Vector2Int cell = new Vector2Int(extraX, origin.y + y);
            if (!TryFindSolidAt(cell, out Vector2Int foundOrigin, out _)) continue;
            if (foundOrigin != origin) return false;
        }
        return true;
    }

    private void UpdateDoorState(float dt)
    {
        if (!activeDoorAssigned) return;
        if (!solids.TryGetValue(activeDoorOrigin, out PlacedItem door) || !door.Def.IsDoor)
        {
            activeDoorAssigned = false;
            activeDoorOpen = false;
            return;
        }

        Rect r = CellRect(activeDoorOrigin, door.Def.Size);
        if (Mathf.Abs(petPos.x - r.center.x) < 70f && Mathf.Abs(petPos.y - r.center.y) < 92f)
        {
            activeDoorOpen = true;
            activeDoorCloseTimer = 0.8f;
            return;
        }

        activeDoorCloseTimer -= dt;
        if (activeDoorCloseTimer <= 0f) activeDoorOpen = false;
    }

    private bool IsDoorOpen(Vector2Int origin)
    {
        return activeDoorAssigned && activeDoorOpen && activeDoorOrigin == origin;
    }

    private bool TryFindUsableRoomDoor(HashSet<Vector2Int> interior, out Vector2Int doorOrigin, out Vector2Int insideNode, out Vector2Int outsideNode)
    {
        float best = float.MaxValue;
        doorOrigin = default;
        insideNode = default;
        outsideNode = default;
        foreach (var pair in solids)
        {
            if (pair.Value.SystemGenerated || !pair.Value.Def.IsDoor) continue;
            if (!TryGetUsableDoorSides(interior, pair.Key, pair.Value.Def, out Vector2Int inside, out Vector2Int outside)) continue;
            float score = Vector2.Distance(StandingNodeCenter(outside), petPos);
            if (score >= best) continue;
            best = score;
            doorOrigin = pair.Key;
            insideNode = inside;
            outsideNode = outside;
        }
        return best < float.MaxValue;
    }

    private bool TryGetUsableDoorSides(HashSet<Vector2Int> interior, Vector2Int origin, ItemDef door, out Vector2Int insideNode, out Vector2Int outsideNode)
    {
        insideNode = default;
        outsideNode = default;
        if (!IsRoomBoundaryCell(new Vector2Int(origin.x, origin.y - 1)) ||
            !IsRoomBoundaryCell(new Vector2Int(origin.x, origin.y + door.Size.y)))
        {
            return false;
        }

        Vector2Int left = new Vector2Int(origin.x - 1, origin.y);
        Vector2Int right = new Vector2Int(origin.x + door.Size.x, origin.y);
        bool leftInside = interior.Contains(left) && interior.Contains(left + Vector2Int.up);
        bool rightInside = interior.Contains(right) && interior.Contains(right + Vector2Int.up);
        if (leftInside == rightInside) return false;

        insideNode = leftInside ? left : right;
        outsideNode = leftInside ? right : left;
        if (!CanStandAt(insideNode, null) || !CanStandAt(outsideNode, null)) return false;
        return RegionReachesExterior(outsideNode);
    }

    private bool RegionReachesExterior(Vector2Int start)
    {
        Queue<Vector2Int> queue = new Queue<Vector2Int>();
        HashSet<Vector2Int> visited = new HashSet<Vector2Int>();
        queue.Enqueue(start);
        visited.Add(start);
        while (queue.Count > 0 && visited.Count <= 360)
        {
            Vector2Int current = queue.Dequeue();
            foreach (Vector2Int next in Neighbors(current))
            {
                if (!IsBuildableCell(next)) return true;
                if (IsRoomBoundaryCell(next)) continue;
                if (visited.Add(next)) queue.Enqueue(next);
            }
        }
        return visited.Count > 360;
    }

    private void FloodRoomInteriorQuiet(Vector2Int start, HashSet<Vector2Int> visited, out bool leaked)
    {
        leaked = false;
        if (!IsBuildableCell(start) || IsRoomBoundaryCell(start))
        {
            leaked = true;
            return;
        }

        Queue<Vector2Int> queue = new Queue<Vector2Int>();
        queue.Enqueue(start);
        visited.Add(start);
        while (queue.Count > 0 && visited.Count <= 340)
        {
            Vector2Int current = queue.Dequeue();
            foreach (Vector2Int next in Neighbors(current))
            {
                if (!IsBuildableCell(next))
                {
                    leaked = true;
                    continue;
                }
                if (IsRoomBoundaryCell(next)) continue;
                if (visited.Add(next)) queue.Enqueue(next);
            }
        }
        if (visited.Count > 340) leaked = true;
    }

    private Vector2Int FindNearestOpenCell(Vector2Int around)
    {
        for (int radius = 0; radius <= 4; radius++)
        {
            for (int x = -radius; x <= radius; x++)
            {
                for (int y = -radius; y <= radius; y++)
                {
                    Vector2Int candidate = around + new Vector2Int(x, y);
                    if (IsBuildableCell(candidate) && !IsRoomBoundaryCell(candidate)) return candidate;
                }
            }
        }
        return around;
    }

    private Vector2Int WorldCell(Vector2 world)
    {
        return new Vector2Int(
            Mathf.Clamp(Mathf.FloorToInt(world.x / Cell), 0, GridColumns - 1),
            Mathf.FloorToInt((BaseHeight - world.y) / Cell));
    }

    private Vector2 StandingNodeCenter(Vector2Int node)
    {
        return new Vector2(node.x * Cell + Cell * 0.5f, BaseHeight - node.y * Cell - 28f);
    }

    private Vector2Int FindNearestStandingNode(Vector2 world, Vector2Int? allowedDoor)
    {
        Vector2Int center = WorldCell(world);
        Vector2Int best = center;
        float bestDistance = float.MaxValue;
        for (int radius = 0; radius <= 5; radius++)
        {
            for (int x = -radius; x <= radius; x++)
            {
                for (int y = -radius; y <= radius; y++)
                {
                    Vector2Int candidate = center + new Vector2Int(x, y);
                    if (!CanStandAt(candidate, allowedDoor)) continue;
                    float distance = Vector2.Distance(StandingNodeCenter(candidate), world);
                    if (distance >= bestDistance) continue;
                    bestDistance = distance;
                    best = candidate;
                }
            }
            if (bestDistance < float.MaxValue && radius >= 2) break;
        }
        return best;
    }

    private bool BuildRouteBetweenWorldPoints(Vector2 from, Vector2 to, Vector2Int? allowedDoor, List<Vector2> output)
    {
        return BuildRouteBetweenNodes(FindNearestStandingNode(from, allowedDoor), FindNearestStandingNode(to, allowedDoor), allowedDoor, output);
    }

    private bool BuildRouteBetweenWorldAndNode(Vector2 from, Vector2Int to, Vector2Int? allowedDoor, List<Vector2> output)
    {
        return BuildRouteBetweenNodes(FindNearestStandingNode(from, allowedDoor), to, allowedDoor, output);
    }

    private bool BuildRouteBetweenNodes(Vector2Int start, Vector2Int goal, Vector2Int? allowedDoor, List<Vector2> output)
    {
        output.Clear();
        if (!CanStandAt(start, allowedDoor) || !CanStandAt(goal, allowedDoor)) return false;
        if (start == goal)
        {
            output.Add(StandingNodeCenter(goal));
            return true;
        }

        Queue<Vector2Int> queue = new Queue<Vector2Int>();
        Dictionary<Vector2Int, Vector2Int> previous = new Dictionary<Vector2Int, Vector2Int>();
        HashSet<Vector2Int> visited = new HashSet<Vector2Int>();
        queue.Enqueue(start);
        visited.Add(start);

        while (queue.Count > 0 && visited.Count <= 1800)
        {
            Vector2Int current = queue.Dequeue();
            if (current == goal) break;
            for (int direction = -1; direction <= 1; direction += 2)
            {
                for (int height = -6; height <= 1; height++)
                {
                    Vector2Int next = current + new Vector2Int(direction, height);
                    if (!CanStandAt(next, allowedDoor) || !visited.Add(next)) continue;
                    previous[next] = current;
                    queue.Enqueue(next);
                }
            }
        }

        if (!visited.Contains(goal)) return false;
        List<Vector2Int> reverse = new List<Vector2Int>();
        Vector2Int step = goal;
        while (step != start)
        {
            reverse.Add(step);
            step = previous[step];
        }
        reverse.Reverse();
        foreach (Vector2Int node in reverse) output.Add(StandingNodeCenter(node));
        return true;
    }

    private bool CanStandAt(Vector2Int node, Vector2Int? allowedDoor)
    {
        if (!IsBuildableCell(node) || !IsBuildableCell(node + Vector2Int.up)) return false;
        if (IsMovementBlockingCell(node, allowedDoor) || IsMovementBlockingCell(node + Vector2Int.up, allowedDoor)) return false;
        return IsStandingSupportCell(node + Vector2Int.down);
    }

    private bool IsMovementBlockingCell(Vector2Int cell, Vector2Int? allowedDoor)
    {
        if (!TryFindSolidAt(cell, out Vector2Int origin, out PlacedItem placed)) return false;
        if (placed.Def.IsDoor && allowedDoor.HasValue && origin == allowedDoor.Value) return false;
        return placed.Def.Collision == 1;
    }

    private bool IsStandingSupportCell(Vector2Int cell)
    {
        if (cell.y >= 0 && cell.y <= BlockedBottomCells + SoilCells) return true;
        return TryFindSolidAt(cell, out _, out PlacedItem placed) && placed.Def.Supports;
    }

    private void AddRoutePoint(Vector2 point)
    {
        if (petRoute.Count == 0 || Vector2.Distance(petRoute[petRoute.Count - 1], point) > 3f)
        {
            petRoute.Add(point);
        }
    }

    private Vector2 RandomPetTarget()
    {
        float x = UnityEngine.Random.Range(150f, BaseWidth - 150f);
        return new Vector2(x, SurfaceCenterYAt(x, petPos.y));
    }

    private float SurfaceCenterYAt(float worldX)
    {
        int column = Mathf.Clamp(Mathf.FloorToInt(worldX / Cell), 0, GridColumns - 1);
        int highestY = -1;
        foreach (var pair in solids)
        {
            if (!pair.Value.Def.Supports && !pair.Value.Def.SolidForRoom) continue;
            if (pair.Value.Def.IsDoor && IsDoorOpen(pair.Key)) continue;
            for (int x = 0; x < pair.Value.Def.Size.x; x++)
            {
                if (pair.Key.x + x == column) highestY = Mathf.Max(highestY, pair.Key.y + pair.Value.Def.Size.y - 1);
            }
        }
        if (highestY < 0) highestY = BlockedBottomCells + SoilCells;
        float surfaceY = BaseHeight - (highestY + 1) * Cell;
        return surfaceY - 28f;
    }

    private float SurfaceCenterYAt(float worldX, float preferredCenterY)
    {
        int column = Mathf.Clamp(Mathf.FloorToInt(worldX / Cell), 0, GridColumns - 1);
        float preferredSurfaceY = preferredCenterY + 28f;
        float bestSurfaceY = float.MaxValue;
        float lowestSurfaceY = -1f;

        foreach (var pair in solids)
        {
            if (!pair.Value.Def.Supports && !pair.Value.Def.SolidForRoom) continue;
            if (pair.Value.Def.IsDoor && IsDoorOpen(pair.Key)) continue;
            for (int x = 0; x < pair.Value.Def.Size.x; x++)
            {
                if (pair.Key.x + x != column) continue;
                float surfaceY = BaseHeight - (pair.Key.y + pair.Value.Def.Size.y) * Cell;
                if (surfaceY >= preferredSurfaceY - 10f && surfaceY < bestSurfaceY) bestSurfaceY = surfaceY;
                if (surfaceY > lowestSurfaceY) lowestSurfaceY = surfaceY;
            }
        }

        if (bestSurfaceY < float.MaxValue) return bestSurfaceY - 28f;
        if (lowestSurfaceY >= 0f) return lowestSurfaceY - 28f;
        return SurfaceCenterYAt(worldX);
    }

    private void UpdateMouseIdle(float dt)
    {
        if (Vector2.Distance(virtualMouse, lastVirtualMouse) <= 2f) mouseStillTimer += dt;
        else
        {
            mouseStillTimer = 0f;
            lastVirtualMouse = virtualMouse;
        }
    }

    private void UpdatePointerInteractions(float dt)
    {
        if (dt <= 0f) return;
        if (!pointerInitialized)
        {
            previousVirtualMouse = virtualMouse;
            pointerInitialized = true;
            return;
        }
        Vector2 delta = virtualMouse - previousVirtualMouse;
        mouseSpeed = delta.magnitude / dt;
        previousVirtualMouse = virtualMouse;

        if (scareCooldown <= 0f && !draggingPet && !exploring && (!helpPanelOpen || helpPanelCollapsed) && RectAround(petPos, 92, 100).Contains(virtualMouse) && mouseSpeed > 1700f)
        {
            scareCooldown = 2.2f;
            petTarget = new Vector2(Mathf.Clamp(petPos.x - Mathf.Sign(delta.x == 0 ? 1f : delta.x) * 90f, 120f, BaseWidth - 120f), SurfaceCenterYAt(petPos.x, petPos.y));
            ChangePetState(PetStateType.Scared, "!");
        }

        if (!draggingPet && !exploring && (!helpPanelOpen || helpPanelCollapsed) && RectAround(petPos, 70, 84).Contains(virtualMouse))
        {
            petHoverTimer += dt;
            if (petHoverTimer > 0.45f && (petState == PetStateType.Idle || petState == PetStateType.Walk || petState == PetStateType.Move))
            {
                ChangePetState(PetStateType.LookUp, "You?");
            }
            if (petHoverTimer > 1.15f && (petState == PetStateType.Idle || petState == PetStateType.Walk || petState == PetStateType.Move))
            {
                petHoverTimer = -2f;
                ChangePetState(PetStateType.Wave, "Hi");
            }
        }
        else
        {
            petHoverTimer = 0f;
        }
    }

    private void TriggerPetting()
    {
        if (Time.time - petTapTimer <= 0.75f) petTapCount++;
        else petTapCount = 1;
        petTapTimer = Time.time;

        if (petTapCount >= 3)
        {
            petTapCount = 0;
            petMood = Mathf.Max(0f, petMood - 8f);
            heartTimer = 0f;
            ChangePetState(PetStateType.Annoyed, "Too much");
            return;
        }

        petPos.y = SurfaceCenterYAt(petPos.x, petPos.y);
        petMood = Mathf.Min(100f, petMood + 8f);
        heartTimer = 1.3f;
        ChangePetState(PetStateType.Petted, "Pet");
    }

    private void ThrowToyAt(float worldX)
    {
        toyAimMode = false;
        toyActive = true;
        float x = Mathf.Clamp(worldX, 120f, BaseWidth - 120f);
        toyPos = new Vector2(x, SurfaceCenterYAt(x, petPos.y) + 24f);
        petTarget = new Vector2(x, SurfaceCenterYAt(x, petPos.y));
        ChangePetState(PetStateType.ToyChase, "Ball!");
    }

    private bool CanPetRespondToIdleMouse()
    {
        if (draggingPet || exploring || (helpPanelOpen && !helpPanelCollapsed) || destinationPanel || IsPointerOverBuildMenu(virtualMouse)) return false;
        if (!buildMode && DesktopPetPanelRect().Contains(virtualMouse)) return false;
        if (virtualMouse.y < BlockedTopCells * Cell || virtualMouse.y > BaseHeight - (BlockedBottomCells + SoilCells + GrassCells) * Cell) return false;
        return petState == PetStateType.Idle || petState == PetStateType.Walk || petState == PetStateType.Move || petState == PetStateType.Close;
    }

    private Color PetStateColor()
    {
        Color baseColor = BasePetColor();
        switch (petState)
        {
            case PetStateType.Tired: return PetTint(baseColor, Rgb(150, 146, 126), 0.22f);
            case PetStateType.Hungry: return PetTint(baseColor, Rgb(232, 154, 118), 0.24f);
            case PetStateType.Dirty: return PetTint(baseColor, Rgb(108, 103, 88), 0.20f);
            case PetStateType.Scared: return PetTint(baseColor, Rgb(238, 128, 124), 0.18f);
            case PetStateType.Petted: return PetTint(baseColor, Rgb(245, 168, 178), 0.18f);
            case PetStateType.ToyChase: return PetTint(baseColor, Rgb(96, 176, 224), 0.20f);
            case PetStateType.Wave: return PetTint(baseColor, Rgb(118, 204, 172), 0.16f);
            case PetStateType.Dance: return PetTint(baseColor, Rgb(174, 138, 224), 0.20f);
            case PetStateType.Close:
            case PetStateType.MouseApproach:
            case PetStateType.MouseInteract: return PetTint(baseColor, Rgb(124, 202, 214), 0.15f);
            case PetStateType.Caught:
            case PetStateType.Fall:
            case PetStateType.LandingBounce: return PetTint(baseColor, Rgb(236, 152, 88), 0.18f);
            case PetStateType.Happy:
            case PetStateType.Award: return PetTint(baseColor, Rgb(246, 206, 92), 0.16f);
            case PetStateType.Rest: return PetTint(baseColor, Rgb(136, 168, 218), 0.16f);
            case PetStateType.Eat: return PetTint(baseColor, Rgb(238, 178, 94), 0.16f);
            case PetStateType.Shower: return PetTint(baseColor, Rgb(108, 196, 202), 0.18f);
            case PetStateType.LookUp: return PetTint(baseColor, Rgb(150, 206, 220), 0.13f);
            case PetStateType.Annoyed: return PetTint(baseColor, Rgb(176, 118, 116), 0.20f);
            case PetStateType.Dizzy: return PetTint(baseColor, Rgb(160, 150, 130), 0.18f);
            default: return baseColor;
        }
    }

    private Color BasePetColor()
    {
        if (activePet.Id == "002") return Rgb(128, 92, 58);
        if (activePet.Id == "003") return Rgb(236, 246, 250);
        return Rgb(230, 178, 82);
    }

    private Color PetTint(Color baseColor, Color tint, float amount)
    {
        if (activePet.Id == "003") amount *= 0.46f;
        if (activePet.Id == "002") amount *= 0.78f;
        return Color.Lerp(baseColor, tint, Mathf.Clamp01(amount));
    }

    private void SetBuildMode(bool value)
    {
        buildMode = value;
        destinationPanel = false;
        recallPanel = false;
        if (buildMode)
        {
            menuMode = MainMenuMode.Build;
            category = Category.Block;
            selectedItem = null;
            Toast("\u5df2\u8fdb\u5165\u5efa\u9020\uff1a\u5e03\u7f6e\u5ba0\u7269\u7684\u751f\u6d3b\u7a7a\u95f4");
        }
        else
        {
            Toast("\u5df2\u56de\u5230\u684c\u5ba0\u65e5\u5e38");
        }
    }

    private void UpdateStoryIntro(float dt)
    {
        storyIntroTimer += dt;
        float groundY = SurfaceCenterYAt(BaseWidth * 0.5f);
        float t = Mathf.Clamp01(storyIntroTimer / 4.2f);
        float jump = Mathf.Sin(t * Mathf.PI) * 110f;
        petPos = new Vector2(BaseWidth * 0.5f, Mathf.Lerp(160f, groundY, t) - jump);
        petBubble = storyIntroTimer < 2.2f ? "???" : "Hello";
        petBubbleTimer = 2f;
        if (storyIntroTimer > 6.2f) CompleteStoryIntro();
    }

    private void CompleteStoryIntro()
    {
        if (storyIntroDone) return;
        storyIntroDone = true;
        storyIntroTimer = 0f;
        petPos = new Vector2(BaseWidth * 0.5f, SurfaceCenterYAt(BaseWidth * 0.5f));
        PlayerPrefs.SetInt("DPSD.StoryIntroDone", 1);
        PlayerPrefs.Save();
        SetBuildMode(false);
        storyNoticeTitle = "\u4f60\u7684\u684c\u5ba0\u5230\u4e86";
        storyNoticeBody = "\u5148\u6478\u6478\u5b83\u3001\u548c\u5b83\u73a9\u7403\uff0c\u6216\u7528\u5de6\u4e0a\u89d2\u7684\u7167\u6599\u6309\u94ae\u966a\u5b83\u751f\u6d3b\u3002\u9700\u8981\u5e03\u7f6e\u65b0\u5bb6\u65f6\uff0c\u518d\u6309 F8 \u8fdb\u5165\u5efa\u9020\u3002";
        storyNoticeTimer = 6.5f;
        ChangePetState(PetStateType.Happy, "Hello");
    }

    private void AddInventory(string id, int amount)
    {
        inventory[id] = Count(id) + amount;
    }

    private bool Spend(string id, int amount)
    {
        if (Count(id) < amount) return false;
        inventory[id] -= amount;
        return true;
    }

    private int Count(string id)
    {
        return inventory.TryGetValue(id, out int count) ? count : 0;
    }

    private int CountUserPlaced(Category targetCategory)
    {
        int total = 0;
        foreach (var pair in solids)
        {
            if (!pair.Value.SystemGenerated && pair.Value.Def.Category == targetCategory) total++;
        }
        if (targetCategory == Category.Wall)
        {
            total += walls.Count;
        }
        return total;
    }

    private bool HasPlacedFurnitureKind(string kind)
    {
        foreach (var pair in solids)
        {
            if (pair.Value.SystemGenerated) continue;
            if (pair.Value.Def.Category == Category.Furniture && FurnitureKind(pair.Value.Def.Id) == kind) return true;
        }
        return false;
    }

    private Tag AreaTag(string destination)
    {
        if (destination == "Forest") return Tag.Forest;
        if (destination == "Cave") return Tag.Cave;
        if (destination == "Cliff") return Tag.Cliff;
        return Tag.None;
    }

    private string AreaName(Tag area)
    {
        if (area == Tag.Forest) return "\u68ee\u6797";
        if (area == Tag.Cave) return "\u6d1e\u7a74";
        if (area == Tag.Cliff) return "\u5ced\u58c1";
        return "\u672a\u77e5\u5730\u70b9";
    }

    private string PetStateLabel(PetStateType state)
    {
        switch (state)
        {
            case PetStateType.Idle: return "\u53d1\u5446";
            case PetStateType.Walk:
            case PetStateType.Move: return "\u6563\u6b65";
            case PetStateType.FurnitureApproach: return "\u53bb\u7528\u5bb6\u5177";
            case PetStateType.Rest: return "\u7761\u89c9";
            case PetStateType.Eat: return "\u5403\u996d";
            case PetStateType.Shower: return "\u6d17\u6fa1";
            case PetStateType.Hungry: return "\u997f\u4e86";
            case PetStateType.Tired: return "\u56f0\u4e86";
            case PetStateType.Dirty: return "\u9700\u8981\u6e05\u6d01";
            case PetStateType.MouseApproach:
            case PetStateType.MouseInteract: return "\u627e\u4f60\u73a9";
            case PetStateType.HangOut:
            case PetStateType.Back: return "\u5916\u51fa\u63a2\u7d22";
            case PetStateType.Happy: return "\u5f00\u5fc3";
            case PetStateType.Caught:
            case PetStateType.Fall: return "\u88ab\u62b1\u8d77";
            default: return "\u6d3b\u52a8\u4e2d";
        }
    }

    private string PetEventName(string petId)
    {
        if (petId == "001") return "\u62a4\u4e3b\u72ac";
        if (petId == "002") return "\u5c0f\u5730\u9f20";
        if (petId == "003") return "\u96ea\u7ed2\u9e1f";
        return activePet != null ? activePet.Name : "\u5ba0\u7269";
    }

    private string FormatSpecialEventText(SpecialEventDef evt)
    {
        return string.Format(evt.Text, PetEventName(evt.PetId));
    }

    private void MarkWorldDirty()
    {
        saveCooldown = 0.5f;
    }

    private void PushBuildUndo()
    {
        undoBuild.Push(CaptureWorldSnapshot());
        redoBuild.Clear();
    }

    private void RecordBuildMutation()
    {
        if (gridPaintStroke)
        {
            if (gridPaintSnapshotTaken) return;
            gridPaintSnapshotTaken = true;
        }
        PushBuildUndo();
    }

    private WorldSnapshot CaptureWorldSnapshot()
    {
        WorldSnapshot snapshot = new WorldSnapshot();
        foreach (var pair in solids)
        {
            if (!pair.Value.SystemGenerated) snapshot.Solids[pair.Key] = pair.Value;
        }
        foreach (var pair in walls) snapshot.Walls[pair.Key] = pair.Value;
        foreach (var pair in inventory) snapshot.Inventory[pair.Key] = pair.Value;
        snapshot.BackdropId = currentBackdropId;
        return snapshot;
    }

    private void RestoreWorldSnapshot(WorldSnapshot snapshot)
    {
        List<Vector2Int> remove = new List<Vector2Int>();
        foreach (var pair in solids)
        {
            if (!pair.Value.SystemGenerated) remove.Add(pair.Key);
        }
        foreach (Vector2Int key in remove) solids.Remove(key);
        foreach (var pair in snapshot.Solids) solids[pair.Key] = pair.Value;
        walls.Clear();
        foreach (var pair in snapshot.Walls) walls[pair.Key] = pair.Value;
        inventory.Clear();
        foreach (var pair in snapshot.Inventory) inventory[pair.Key] = pair.Value;
        currentBackdropId = snapshot.BackdropId;
        lastRoom = RoomInfo.None;
        roomRed.Clear();
        roomYellow.Clear();
        roomProblemCells.Clear();
        SetRoomReport(false, false, false, false, 0, "\u672a\u68c0\u6d4b");
        MarkWorldDirty();
    }

    private void UndoBuildAction()
    {
        if (undoBuild.Count == 0)
        {
            Toast("\u6ca1\u6709\u53ef\u64a4\u9500\u7684\u64cd\u4f5c");
            return;
        }
        redoBuild.Push(CaptureWorldSnapshot());
        RestoreWorldSnapshot(undoBuild.Pop());
        Toast("\u5df2\u64a4\u9500");
    }

    private void RedoBuildAction()
    {
        if (redoBuild.Count == 0)
        {
            Toast("\u6ca1\u6709\u53ef\u91cd\u505a\u7684\u64cd\u4f5c");
            return;
        }
        undoBuild.Push(CaptureWorldSnapshot());
        RestoreWorldSnapshot(redoBuild.Pop());
        Toast("\u5df2\u91cd\u505a");
    }

    private void OnApplicationQuit()
    {
        SaveWorld();
    }

    private void SaveWorld()
    {
        SaveActivePetStats();
        List<string> blockData = new List<string>();
        foreach (var pair in solids)
        {
            if (pair.Value.SystemGenerated) continue;
            blockData.Add(pair.Key.x + "," + pair.Key.y + "," + pair.Value.Def.Id);
        }
        List<string> wallData = new List<string>();
        foreach (var pair in walls)
        {
            wallData.Add(pair.Key.x + "," + pair.Key.y + "," + pair.Value.Def.Id);
        }
        List<string> invData = new List<string>();
        foreach (var pair in inventory) invData.Add(pair.Key + "," + pair.Value);
        EnsurePetRuntimeArrays();
        List<string> cooldownData = new List<string>();
        for (int i = 0; i < petExploreCooldowns.Length; i++) cooldownData.Add(i + "," + Mathf.CeilToInt(petExploreCooldowns[i]));
        List<string> roomData = new List<string>();
        for (int i = 0; i < petRooms.Length; i++)
        {
            if (!petRooms[i].Valid) continue;
            roomData.Add(i + "," + petRooms[i].Label + "," + petRooms[i].Comfort + "," + petRooms[i].Size + "," + Mathf.RoundToInt(petRoomCenters[i].x) + "," + Mathf.RoundToInt(petRoomCenters[i].y));
        }
        List<string> statData = new List<string>();
        for (int i = 0; i < pets.Count; i++)
        {
            statData.Add(i + "," + petEnergies[i] + "," + petCleans[i] + "," + petHungers[i] + "," + petMoods[i]);
        }
        PlayerPrefs.SetString("DPSD.Blocks", string.Join(";", blockData));
        PlayerPrefs.SetString("DPSD.Walls", string.Join(";", wallData));
        PlayerPrefs.SetString("DPSD.Inventory", string.Join(";", invData));
        PlayerPrefs.SetString("DPSD.PetCooldowns", string.Join(";", cooldownData));
        PlayerPrefs.SetString("DPSD.PetRooms", string.Join(";", roomData));
        PlayerPrefs.SetString("DPSD.PetStats", string.Join(";", statData));
        PlayerPrefs.SetString("DPSD.Backdrop", currentBackdropId);
        PlayerPrefs.SetFloat("DPSD.WorldClock", worldClockMinutes);
        PlayerPrefs.SetFloat("DPSD.PetX", petPos.x);
        PlayerPrefs.SetFloat("DPSD.Energy", petEnergy);
        PlayerPrefs.SetFloat("DPSD.Clean", petClean);
        PlayerPrefs.SetFloat("DPSD.Hunger", petHunger);
        PlayerPrefs.SetFloat("DPSD.Mood", petMood);
        PlayerPrefs.SetInt("DPSD.ActivePetIndex", activePetIndex);
        PlayerPrefs.Save();
    }

    private void LoadWorld()
    {
        string inv = PlayerPrefs.GetString("DPSD.Inventory", "");
        if (!string.IsNullOrEmpty(inv))
        {
            foreach (string e in inv.Split(';'))
            {
                string[] p = e.Split(',');
                if (p.Length == 2 && int.TryParse(p[1], out int count)) inventory[p[0]] = count;
            }
        }

        string blocks = PlayerPrefs.GetString("DPSD.Blocks", "");
        if (!string.IsNullOrEmpty(blocks))
        {
            foreach (string e in blocks.Split(';'))
            {
                string[] p = e.Split(',');
                if (p.Length == 3 && int.TryParse(p[0], out int x) && int.TryParse(p[1], out int y) && itemById.TryGetValue(p[2], out ItemDef item))
                {
                    solids[new Vector2Int(x, y)] = new PlacedItem(item);
                }
            }
        }

        string wallData = PlayerPrefs.GetString("DPSD.Walls", "");
        if (!string.IsNullOrEmpty(wallData))
        {
            foreach (string e in wallData.Split(';'))
            {
                string[] p = e.Split(',');
                if (p.Length == 3 && int.TryParse(p[0], out int x) && int.TryParse(p[1], out int y) && itemById.TryGetValue(p[2], out ItemDef item))
                {
                    walls[new Vector2Int(x, y)] = new PlacedItem(item);
                }
            }
        }

        currentBackdropId = PlayerPrefs.GetString("DPSD.Backdrop", currentBackdropId);
        LoadPetRuntimeData();
        petPos.x = PlayerPrefs.GetFloat("DPSD.PetX", petPos.x);
        petEnergy = PlayerPrefs.GetFloat("DPSD.Energy", petEnergy);
        petClean = PlayerPrefs.GetFloat("DPSD.Clean", petClean);
        petHunger = PlayerPrefs.GetFloat("DPSD.Hunger", petHunger);
        petMood = PlayerPrefs.GetFloat("DPSD.Mood", petMood);
        worldClockMinutes = PlayerPrefs.GetFloat("DPSD.WorldClock", worldClockMinutes);
        if (string.IsNullOrEmpty(PlayerPrefs.GetString("DPSD.PetStats", "")) && petEnergies.Length > 0)
        {
            petEnergies[0] = petEnergy;
            petCleans[0] = petClean;
            petHungers[0] = petHunger;
            petMoods[0] = petMood;
        }
    }

    private void LoadPetRuntimeData()
    {
        EnsurePetRuntimeArrays();
        string cooldownData = PlayerPrefs.GetString("DPSD.PetCooldowns", "");
        if (!string.IsNullOrEmpty(cooldownData))
        {
            foreach (string e in cooldownData.Split(';'))
            {
                string[] p = e.Split(',');
                if (p.Length == 2 && int.TryParse(p[0], out int index) && int.TryParse(p[1], out int seconds) && index >= 0 && index < petExploreCooldowns.Length)
                {
                    petExploreCooldowns[index] = Mathf.Max(0, seconds);
                }
            }
        }

        string roomData = PlayerPrefs.GetString("DPSD.PetRooms", "");
        if (!string.IsNullOrEmpty(roomData))
        {
            foreach (string e in roomData.Split(';'))
            {
                string[] p = e.Split(',');
                if (p.Length == 6 && int.TryParse(p[0], out int index) && int.TryParse(p[2], out int comfort) && int.TryParse(p[3], out int size) && int.TryParse(p[4], out int x) && int.TryParse(p[5], out int y) && index >= 0 && index < petRooms.Length)
                {
                    petRooms[index] = new RoomInfo(ParseTag(p[1]), comfort, size, true);
                    petRoomCenters[index] = new Vector2(x, y);
                }
            }
        }

        string statData = PlayerPrefs.GetString("DPSD.PetStats", "");
        if (!string.IsNullOrEmpty(statData))
        {
            foreach (string entry in statData.Split(';'))
            {
                string[] p = entry.Split(',');
                if (p.Length != 5 || !int.TryParse(p[0], out int index) || index < 0 || index >= pets.Count) continue;
                if (float.TryParse(p[1], out float energy)) petEnergies[index] = Mathf.Clamp(energy, 0f, 100f);
                if (float.TryParse(p[2], out float clean)) petCleans[index] = Mathf.Clamp(clean, 0f, 100f);
                if (float.TryParse(p[3], out float hunger)) petHungers[index] = Mathf.Clamp(hunger, 0f, 100f);
                if (float.TryParse(p[4], out float mood)) petMoods[index] = Mathf.Clamp(mood, 0f, 100f);
            }
        }
    }

    private Tag ParseTag(string text)
    {
        if (text == "Forest") return Tag.Forest;
        if (text == "Cave") return Tag.Cave;
        if (text == "Cliff") return Tag.Cliff;
        return Tag.None;
    }

    private void DrawItemShape(Rect rect, ItemDef item, bool ghost, float alpha)
    {
        Color color = ColorForItem(item);
        color.a = alpha;
        if (item.Category == Category.Wall)
        {
            GUI.DrawTexture(rect, checker);
            DrawBorder(rect, color, 3);
            return;
        }
        if (item.Category == Category.Background)
        {
            DrawRect(rect, Rgba(120, 170, 190, Mathf.RoundToInt(180 * alpha)));
            DrawBorder(rect, color, 2);
            return;
        }
        if (item.Category == Category.Furniture)
        {
            DrawFurnitureShape(rect, item, ghost, alpha);
            return;
        }
        if (item.Category == Category.Consumable)
        {
            DrawConsumableShape(rect, item, alpha);
            DrawBorder(rect, ghost ? Rgba(255, 255, 255, 90) : Rgba(44, 92, 130, 180), 2);
            return;
        }

        DrawBlockShape(rect, item, ghost, alpha);
    }

    private void DrawBlockShape(Rect rect, ItemDef item, bool ghost, float alpha)
    {
        Color color = WithAlpha(ColorForItem(item), alpha);
        Color dark = WithAlpha(Darken(color, 0.62f), alpha);
        Color light = WithAlpha(Lighten(color, 1.22f), alpha);
        DrawRect(rect, color);
        DrawRect(new Rect(rect.x, rect.y, rect.width, Mathf.Max(3, rect.height * 0.16f)), light);
        DrawRect(new Rect(rect.x, rect.yMax - Mathf.Max(3, rect.height * 0.14f), rect.width, Mathf.Max(3, rect.height * 0.14f)), dark);
        if (item.Collision == 2)
        {
            DrawRect(new Rect(rect.x, rect.y + rect.height * 0.34f, rect.width, rect.height * 0.32f), Rgba(255, 238, 180, Mathf.RoundToInt(110 * alpha)));
            DrawRect(new Rect(rect.x, rect.y + rect.height * 0.58f, rect.width, Mathf.Max(3, rect.height * 0.14f)), dark);
        }
        else
        {
            DrawRect(new Rect(rect.x + rect.width * 0.18f, rect.y + rect.height * 0.34f, rect.width * 0.56f, Mathf.Max(2, rect.height * 0.08f)), Rgba(80, 50, 24, Mathf.RoundToInt(80 * alpha)));
            DrawRect(new Rect(rect.x + rect.width * 0.38f, rect.y + rect.height * 0.58f, rect.width * 0.44f, Mathf.Max(2, rect.height * 0.08f)), Rgba(80, 50, 24, Mathf.RoundToInt(65 * alpha)));
        }
        DrawBorder(rect, ghost ? Rgba(255, 255, 255, 90) : Rgba(90, 54, 24, 185), 2);
    }

    private void DrawFurnitureShape(Rect rect, ItemDef item, bool ghost, float alpha)
    {
        Color material = WithAlpha(ColorForItem(item), alpha);
        Color dark = WithAlpha(Darken(material, 0.58f), alpha);
        Color light = WithAlpha(Lighten(material, 1.22f), alpha);
        Color cloth = WithAlpha(item.ComfortTag == Tag.Cliff ? Rgb(143, 158, 184) : item.ComfortTag == Tag.Cave ? Rgb(188, 150, 116) : Rgb(114, 174, 116), alpha);
        Color cream = WithAlpha(Rgb(255, 229, 166), alpha);
        string kind = FurnitureKind(item.Id);

        if (!ghost) DrawRect(new Rect(rect.x + rect.width * 0.08f, rect.yMax - 4, rect.width * 0.84f, 4), Rgba(80, 45, 18, Mathf.RoundToInt(80 * alpha)));

        if (kind == "Door")
        {
            DrawRect(rect, dark);
            Rect inner = Shrink(rect, Mathf.Max(3, rect.width * 0.12f));
            DrawRect(inner, material);
            DrawRect(new Rect(inner.x + inner.width * 0.18f, inner.y + inner.height * 0.16f, inner.width * 0.64f, inner.height * 0.28f), light);
            DrawRect(new Rect(inner.x + inner.width * 0.18f, inner.y + inner.height * 0.55f, inner.width * 0.64f, inner.height * 0.28f), Darken(material, 0.8f));
            DrawRect(new Rect(inner.xMax - inner.width * 0.23f, inner.y + inner.height * 0.48f, Mathf.Max(4, inner.width * 0.08f), Mathf.Max(4, inner.width * 0.08f)), Rgb(245, 196, 68));
        }
        else if (kind == "Bed")
        {
            DrawRect(new Rect(rect.x, rect.y + rect.height * 0.52f, rect.width, rect.height * 0.34f), dark);
            DrawRect(new Rect(rect.x + rect.width * 0.06f, rect.y + rect.height * 0.28f, rect.width * 0.88f, rect.height * 0.42f), cloth);
            DrawRect(new Rect(rect.x + rect.width * 0.1f, rect.y + rect.height * 0.18f, rect.width * 0.28f, rect.height * 0.24f), cream);
            DrawRect(new Rect(rect.x + rect.width * 0.06f, rect.y + rect.height * 0.72f, rect.width * 0.88f, rect.height * 0.12f), material);
        }
        else if (kind == "Bowl")
        {
            DrawRect(new Rect(rect.x + rect.width * 0.16f, rect.y + rect.height * 0.56f, rect.width * 0.68f, rect.height * 0.22f), dark);
            DrawRect(new Rect(rect.x + rect.width * 0.24f, rect.y + rect.height * 0.42f, rect.width * 0.52f, rect.height * 0.24f), material);
            DrawRect(new Rect(rect.x + rect.width * 0.31f, rect.y + rect.height * 0.36f, rect.width * 0.38f, rect.height * 0.12f), Rgb(238, 176, 86));
            DrawRect(new Rect(rect.x + rect.width * 0.37f, rect.y + rect.height * 0.28f, rect.width * 0.1f, rect.height * 0.1f), Rgb(238, 176, 86));
            DrawRect(new Rect(rect.x + rect.width * 0.53f, rect.y + rect.height * 0.29f, rect.width * 0.1f, rect.height * 0.1f), Rgb(238, 176, 86));
        }
        else if (kind == "WashTub")
        {
            DrawRect(new Rect(rect.x + rect.width * 0.08f, rect.y + rect.height * 0.42f, rect.width * 0.84f, rect.height * 0.34f), material);
            DrawRect(new Rect(rect.x + rect.width * 0.14f, rect.y + rect.height * 0.35f, rect.width * 0.72f, rect.height * 0.18f), Rgb(98, 184, 204));
            DrawRect(new Rect(rect.x + rect.width * 0.2f, rect.y + rect.height * 0.23f, rect.width * 0.12f, rect.height * 0.12f), Rgba(226, 248, 255, Mathf.RoundToInt(220 * alpha)));
            DrawRect(new Rect(rect.x + rect.width * 0.56f, rect.y + rect.height * 0.18f, rect.width * 0.1f, rect.height * 0.1f), Rgba(226, 248, 255, Mathf.RoundToInt(210 * alpha)));
            DrawRect(new Rect(rect.x + rect.width * 0.72f, rect.y + rect.height * 0.28f, rect.width * 0.09f, rect.height * 0.09f), Rgba(226, 248, 255, Mathf.RoundToInt(190 * alpha)));
        }
        else if (kind == "Table")
        {
            DrawRect(new Rect(rect.x + rect.width * 0.08f, rect.y + rect.height * 0.28f, rect.width * 0.84f, rect.height * 0.18f), light);
            DrawRect(new Rect(rect.x + rect.width * 0.16f, rect.y + rect.height * 0.44f, rect.width * 0.14f, rect.height * 0.42f), dark);
            DrawRect(new Rect(rect.x + rect.width * 0.7f, rect.y + rect.height * 0.44f, rect.width * 0.14f, rect.height * 0.42f), dark);
        }
        else if (kind == "Chair")
        {
            DrawRect(new Rect(rect.x + rect.width * 0.28f, rect.y + rect.height * 0.16f, rect.width * 0.42f, rect.height * 0.42f), material);
            DrawRect(new Rect(rect.x + rect.width * 0.22f, rect.y + rect.height * 0.52f, rect.width * 0.58f, rect.height * 0.18f), light);
            DrawRect(new Rect(rect.x + rect.width * 0.28f, rect.y + rect.height * 0.68f, rect.width * 0.1f, rect.height * 0.26f), dark);
            DrawRect(new Rect(rect.x + rect.width * 0.64f, rect.y + rect.height * 0.68f, rect.width * 0.1f, rect.height * 0.26f), dark);
        }
        else if (kind == "Torch")
        {
            DrawRect(new Rect(rect.x + rect.width * 0.44f, rect.y + rect.height * 0.36f, rect.width * 0.12f, rect.height * 0.52f), dark);
            DrawRect(new Rect(rect.x + rect.width * 0.34f, rect.y + rect.height * 0.16f, rect.width * 0.32f, rect.height * 0.26f), Rgb(255, 202, 66));
            DrawRect(new Rect(rect.x + rect.width * 0.43f, rect.y + rect.height * 0.05f, rect.width * 0.14f, rect.height * 0.22f), Rgb(255, 105, 38));
        }
        else if (kind == "Lamp")
        {
            DrawRect(new Rect(rect.x + rect.width * 0.48f, rect.y, rect.width * 0.04f, rect.height * 0.25f), dark);
            DrawRect(new Rect(rect.x + rect.width * 0.22f, rect.y + rect.height * 0.25f, rect.width * 0.56f, rect.height * 0.26f), Rgb(255, 213, 92));
            DrawRect(new Rect(rect.x + rect.width * 0.32f, rect.y + rect.height * 0.48f, rect.width * 0.36f, rect.height * 0.16f), Rgba(255, 245, 150, Mathf.RoundToInt(190 * alpha)));
        }
        else if (kind == "Sofa")
        {
            DrawRect(new Rect(rect.x + rect.width * 0.08f, rect.y + rect.height * 0.24f, rect.width * 0.84f, rect.height * 0.34f), cloth);
            DrawRect(new Rect(rect.x + rect.width * 0.04f, rect.y + rect.height * 0.46f, rect.width * 0.92f, rect.height * 0.34f), Darken(cloth, 0.82f));
            DrawRect(new Rect(rect.x + rect.width * 0.08f, rect.y + rect.height * 0.36f, rect.width * 0.18f, rect.height * 0.32f), dark);
            DrawRect(new Rect(rect.x + rect.width * 0.74f, rect.y + rect.height * 0.36f, rect.width * 0.18f, rect.height * 0.32f), dark);
            DrawRect(new Rect(rect.x + rect.width * 0.45f, rect.y + rect.height * 0.48f, rect.width * 0.04f, rect.height * 0.24f), Rgba(80, 60, 40, Mathf.RoundToInt(80 * alpha)));
        }
        else
        {
            DrawRect(rect, material);
        }

        DrawBorder(rect, ghost ? Rgba(255, 255, 255, 90) : Rgba(106, 58, 18, 190), 2);
    }

    private void DrawConsumableShape(Rect rect, ItemDef item, float alpha)
    {
        DrawRect(rect, WithAlpha(Rgb(222, 240, 238), alpha));
        if (item.Id == "0501")
        {
            DrawRect(new Rect(rect.x + rect.width * 0.35f, rect.y + rect.height * 0.18f, rect.width * 0.3f, rect.height * 0.58f), WithAlpha(Rgb(74, 166, 218), alpha));
            DrawRect(new Rect(rect.x + rect.width * 0.42f, rect.y + rect.height * 0.08f, rect.width * 0.16f, rect.height * 0.14f), WithAlpha(Rgb(74, 166, 218), alpha));
        }
        else if (item.Id == "0502")
        {
            DrawRect(new Rect(rect.x + rect.width * 0.42f, rect.y + rect.height * 0.12f, rect.width * 0.22f, rect.height * 0.34f), WithAlpha(Rgb(255, 216, 82), alpha));
            DrawRect(new Rect(rect.x + rect.width * 0.32f, rect.y + rect.height * 0.42f, rect.width * 0.24f, rect.height * 0.22f), WithAlpha(Rgb(255, 170, 50), alpha));
            DrawRect(new Rect(rect.x + rect.width * 0.46f, rect.y + rect.height * 0.58f, rect.width * 0.2f, rect.height * 0.28f), WithAlpha(Rgb(255, 216, 82), alpha));
        }
        else
        {
            DrawRect(new Rect(rect.x + rect.width * 0.2f, rect.y + rect.height * 0.32f, rect.width * 0.6f, rect.height * 0.36f), WithAlpha(Rgb(238, 170, 86), alpha));
            DrawRect(new Rect(rect.x + rect.width * 0.28f, rect.y + rect.height * 0.22f, rect.width * 0.44f, rect.height * 0.16f), WithAlpha(Rgb(110, 176, 86), alpha));
            DrawRect(new Rect(rect.x + rect.width * 0.36f, rect.y + rect.height * 0.46f, rect.width * 0.08f, rect.height * 0.08f), WithAlpha(Rgb(130, 72, 28), alpha));
            DrawRect(new Rect(rect.x + rect.width * 0.56f, rect.y + rect.height * 0.5f, rect.width * 0.08f, rect.height * 0.08f), WithAlpha(Rgb(130, 72, 28), alpha));
        }
    }

    private Color ColorForItem(ItemDef item)
    {
        if (item.Id == "0101") return Rgb(139, 101, 62);
        if (item.Id == "0103") return Rgb(128, 96, 64);
        if (item.Id == "0105") return Rgb(98, 98, 105);
        if (item.Category == Category.Wall) return item.ComfortTag == Tag.Forest ? Rgb(213, 144, 68) : item.ComfortTag == Tag.Cave ? Rgb(190, 128, 92) : Rgb(128, 128, 138);
        if (item.Category == Category.Furniture) return item.ComfortTag == Tag.Forest ? Rgb(164, 86, 18) : item.ComfortTag == Tag.Cave ? Rgb(174, 122, 72) : Rgb(110, 110, 122);
        if (item.Category == Category.Consumable) return Rgb(92, 160, 204);
        if (item.Category == Category.Background) return Rgb(80, 164, 120);
        return Rgb(190, 128, 54);
    }

    private void DrawButtonFrame(Rect r, string text, bool active)
    {
        DrawRect(r, active ? Orange : PanelOrange);
        DrawBorder(r, Orange, 2);
        GUI.Label(r, text, smallCenter);
    }

    private void DrawRect(Rect rect, Color color)
    {
        Color old = GUI.color;
        GUI.color = color;
        GUI.DrawTexture(rect, pixel);
        GUI.color = old;
    }

    private void DrawBorder(Rect r, Color color, int thickness)
    {
        DrawRect(new Rect(r.x, r.y, r.width, thickness), color);
        DrawRect(new Rect(r.x, r.yMax - thickness, r.width, thickness), color);
        DrawRect(new Rect(r.x, r.y, thickness, r.height), color);
        DrawRect(new Rect(r.xMax - thickness, r.y, thickness, r.height), color);
    }

    private static Rect Shrink(Rect r, float amount)
    {
        return new Rect(r.x + amount, r.y + amount, r.width - amount * 2, r.height - amount * 2);
    }

    private static Rect RectAround(Vector2 center, float width, float height)
    {
        return new Rect(center.x - width / 2f, center.y - height / 2f, width, height);
    }

    private bool IsInsideMenuFrameForDrag(Vector2 p)
    {
        Rect top = new Rect(menuRect.x - 52, menuRect.y - 52, menuRect.width + 104, 68);
        Rect left = new Rect(menuRect.x - 52, menuRect.y - 4, 68, menuRect.height + 12);
        Rect right = new Rect(menuRect.x + menuRect.width - 16, menuRect.y - 4, 68, menuRect.height + 12);
        Rect bottom = new Rect(menuRect.x - 10, menuRect.y + menuRect.height - 30, menuRect.width + 20, 48);
        return top.Contains(p) || left.Contains(p) || right.Contains(p) || bottom.Contains(p);
    }

    private bool ShouldStartMenuDrag(Vector2 p)
    {
        if (buildMenuCollapsed) return BuildMenuCompactRect().Contains(p);
        if (IsInsideMenuFrameForDrag(p)) return true;
        if (!menuRect.Contains(p)) return false;

        if (category == Category.House)
        {
            Rect probeButton = new Rect(menuRect.x + 32 + 98, menuRect.y + 32 + 70, 110, 50);
            return !probeButton.Contains(p);
        }

        List<ItemDef> visible = VisibleItems();
        int rows = 4;
        int slotW = 106;
        int slotH = 106;
        int startX = Mathf.RoundToInt(menuRect.x + 31);
        int startY = Mathf.RoundToInt(menuRect.y + 27);
        for (int i = 0; i < visible.Count && i < rows * 3; i++)
        {
            int col = i / rows;
            int row = i % rows;
            Rect slot = new Rect(startX + col * slotW, startY + row * slotH, slotW, slotH);
            if (slot.Contains(p)) return false;
        }

        return true;
    }

    private Rect BuildMenuCompactRect()
    {
        return new Rect(menuRect.x, menuRect.y - 44, menuRect.width, 40);
    }

    private Rect BuildModeButtonRect(int index)
    {
        if (index == 0) return new Rect(menuRect.x + 8, menuRect.y - 44, 66, 40);
        if (index == 1) return new Rect(menuRect.x + 78, menuRect.y - 44, 66, 40);
        return new Rect(menuRect.x + 148, menuRect.y - 44, 78, 40);
    }

    private Rect ClearBuildButtonRect()
    {
        return new Rect(menuRect.x + 230, menuRect.y - 38, 58, 32);
    }

    private Rect BuildMenuCollapseRect()
    {
        return new Rect(menuRect.x + menuRect.width - 68, menuRect.y - 38, 28, 32);
    }

    private Rect BuildMenuCloseRect()
    {
        return new Rect(menuRect.x + menuRect.width - 34, menuRect.y - 38, 28, 32);
    }

    private Rect UndoBuildButtonRect()
    {
        return new Rect(menuRect.x + menuRect.width - 126, menuRect.y + menuRect.height + 6, 58, 34);
    }

    private Rect RedoBuildButtonRect()
    {
        return new Rect(menuRect.x + menuRect.width - 62, menuRect.y + menuRect.height + 6, 58, 34);
    }

    private Vector2 ClampMenuPosition(Vector2 position)
    {
        float minY = 44f;
        float maxY = buildMenuCollapsed ? BaseHeight : BaseHeight - menuRect.height - 46f;
        return new Vector2(
            Mathf.Clamp(position.x, 52f, BaseWidth - menuRect.width - 52f),
            Mathf.Clamp(position.y, minY, maxY));
    }

    private bool IsPointerOverBuildMenu(Vector2 point)
    {
        if (!buildMode) return false;
        return buildMenuCollapsed ? BuildMenuCompactRect().Contains(point) :
            menuRect.Contains(point) || BuildMenuCompactRect().Contains(point) ||
            UndoBuildButtonRect().Contains(point) || RedoBuildButtonRect().Contains(point);
    }

    private bool IsInsideDestinationFrameForDrag(Vector2 p)
    {
        return DestinationCompactRect().Contains(p);
    }

    private Rect DestinationCompactRect()
    {
        return new Rect(destinationRect.x, destinationRect.y, destinationRect.width, 50);
    }

    private Rect DestinationHitRect()
    {
        return destinationPanelCollapsed ? DestinationCompactRect() : destinationRect;
    }

    private Rect DestinationCollapseRect()
    {
        return new Rect(destinationRect.x + destinationRect.width - 72, destinationRect.y + 10, 28, 28);
    }

    private Rect DestinationCloseRect()
    {
        return new Rect(destinationRect.x + destinationRect.width - 38, destinationRect.y + 10, 28, 28);
    }

    private Rect RecallCompactRect()
    {
        return new Rect(recallRect.x, recallRect.y, recallRect.width, 50);
    }

    private Rect RecallHitRect()
    {
        return recallPanelCollapsed ? RecallCompactRect() : recallRect;
    }

    private Rect RecallCollapseRect()
    {
        return new Rect(recallRect.x + recallRect.width - 72, recallRect.y + 10, 28, 28);
    }

    private Rect RecallCloseRect()
    {
        return new Rect(recallRect.x + recallRect.width - 38, recallRect.y + 10, 28, 28);
    }

    private Rect RoomReportPanelRect()
    {
        float y = dailyTasksCollapsed ? 252f : 266f;
        return new Rect(32, y, 382, roomReportCollapsed ? 42 : 258);
    }

    private Rect RoomReportCollapseRect()
    {
        Rect panel = RoomReportPanelRect();
        return new Rect(panel.x + panel.width - 42, panel.y + 7, 28, 28);
    }

    private Rect TutorialPanelRect(bool freeBuild)
    {
        float y = dailyTasksCollapsed ? 252f : 266f;
        if (roomReportVisible) y = RoomReportPanelRect().yMax + 10f;
        float height = tutorialPanelCollapsed ? 42f : freeBuild ? 132f : 174f;
        return new Rect(32, y, 382, height);
    }

    private Rect TutorialCollapseRect(bool freeBuild)
    {
        Rect panel = TutorialPanelRect(freeBuild);
        return new Rect(panel.x + panel.width - 42, panel.y + 7, 28, 28);
    }

    private void DrawPanelCollapseButton(Rect rect, bool collapsed)
    {
        DrawButtonFrame(rect, collapsed ? "+" : "-", false);
        QueueTooltip(rect, collapsed ? "\u5c55\u5f00" : "\u6536\u8d77", collapsed ? "\u5c55\u5f00\u5b8c\u6574\u9762\u677f\u3002" : "\u53ea\u4fdd\u7559\u6807\u9898\u680f\u3002");
    }

    private Vector2 ClampRectPosition(Vector2 p, Vector2 size)
    {
        return new Vector2(Mathf.Clamp(p.x, 0, BaseWidth - size.x), Mathf.Clamp(p.y, 0, BaseHeight - size.y));
    }

    private void PrepareVirtualCanvas()
    {
        scale = Mathf.Min(Screen.width / (float)BaseWidth, Screen.height / (float)BaseHeight);
        float w = BaseWidth * scale;
        float h = BaseHeight * scale;
        screenRect = new Rect((Screen.width - w) * 0.5f, (Screen.height - h) * 0.5f, w, h);
        Vector2 m = Event.current.mousePosition;
        virtualMouse = new Vector2((m.x - screenRect.x) / scale, (m.y - screenRect.y) / scale);
    }

    private void UpdateVirtualMouseFromInput()
    {
        scale = Mathf.Min(Screen.width / (float)BaseWidth, Screen.height / (float)BaseHeight);
        float w = BaseWidth * scale;
        float h = BaseHeight * scale;
        screenRect = new Rect((Screen.width - w) * 0.5f, (Screen.height - h) * 0.5f, w, h);
        Vector2 m = Input.mousePosition;
        virtualMouse = new Vector2((m.x - screenRect.x) / scale, (Screen.height - m.y - screenRect.y) / scale);
    }

    private void Toast(string text)
    {
        toast = text;
        toastTimer = 3.6f;
    }

    private Rect HelpButtonRect()
    {
        return new Rect(BaseWidth - 124, 16, 104, 38);
    }

    private bool HandleHelpPageClick()
    {
        for (int i = 0; i < 6; i++)
        {
            if (!HelpTabRect(i).Contains(virtualMouse)) continue;
            helpPage = i;
            return true;
        }
        return false;
    }

    private bool HasPlacedLight()
    {
        return HasPlacedFurnitureKind("Torch") || HasPlacedFurnitureKind("Lamp");
    }

    private Rect HelpTabRect(int index)
    {
        Rect r = HelpPanelRect();
        return new Rect(r.x + 42 + index * 132, r.y + 104, 122, 34);
    }

    private Rect ToyButtonRect()
    {
        return new Rect(BaseWidth - 238, 16, 104, 38);
    }

    private Rect HelpPanelRect()
    {
        return new Rect(340, 116, 1240, 830);
    }

    private Rect HelpCollapsedRect()
    {
        return new Rect(720, 34, 480, 54);
    }

    private Rect HelpCollapseRect()
    {
        Rect r = helpPanelCollapsed ? HelpCollapsedRect() : HelpPanelRect();
        return new Rect(r.x + r.width - 102, r.y + (helpPanelCollapsed ? 10 : 24), 34, 34);
    }

    private Rect HelpCloseRect()
    {
        Rect r = helpPanelCollapsed ? HelpCollapsedRect() : HelpPanelRect();
        return new Rect(r.x + r.width - 62, r.y + (helpPanelCollapsed ? 10 : 24), 34, 34);
    }

    private Rect HelpStartRect()
    {
        Rect r = HelpPanelRect();
        return new Rect(r.x + r.width - 234, r.y + r.height - 84, 176, 40);
    }

    private void CloseHelpPanel(bool remember)
    {
        helpPanelOpen = false;
        if (!remember) return;
        PlayerPrefs.SetInt("DPSD.HelpSeen", 1);
        PlayerPrefs.Save();
    }

    private void BuildStyles()
    {
        Color mainText = Rgb(93, 58, 24);
        Color mutedText = Rgb(126, 86, 44);
        label = new GUIStyle(GUI.skin.label) { fontSize = 22, wordWrap = true, richText = false };
        labelCenter = new GUIStyle(label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
        smallCenter = new GUIStyle(labelCenter) { fontSize = 17 };
        tinyRight = new GUIStyle(labelCenter) { fontSize = 14, alignment = TextAnchor.MiddleRight };
        helpTitle = new GUIStyle(GUI.skin.label) { fontSize = 34, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft, wordWrap = false };
        helpSubtitle = new GUIStyle(GUI.skin.label) { fontSize = 18, alignment = TextAnchor.MiddleLeft, wordWrap = false };
        helpSectionTitle = new GUIStyle(GUI.skin.label) { fontSize = 22, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft, wordWrap = false };
        helpBody = new GUIStyle(GUI.skin.label) { fontSize = 15, alignment = TextAnchor.UpperLeft, wordWrap = true, richText = false };
        helpMeta = new GUIStyle(GUI.skin.label) { fontSize = 16, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, wordWrap = true, richText = false };
        helpButtonText = new GUIStyle(GUI.skin.label) { fontSize = 18, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, wordWrap = false };
        tooltipTitleStyle = new GUIStyle(GUI.skin.label) { fontSize = 18, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft, wordWrap = false };
        tooltipBodyStyle = new GUIStyle(GUI.skin.label) { fontSize = 15, alignment = TextAnchor.UpperLeft, wordWrap = true, richText = false };
        ApplyTextColor(label, mainText);
        ApplyTextColor(labelCenter, mainText);
        ApplyTextColor(smallCenter, mainText);
        ApplyTextColor(tinyRight, mainText);
        ApplyTextColor(helpTitle, mainText);
        ApplyTextColor(helpSubtitle, mutedText);
        ApplyTextColor(helpSectionTitle, mainText);
        ApplyTextColor(helpBody, mainText);
        ApplyTextColor(helpMeta, mutedText);
        ApplyTextColor(helpButtonText, mainText);
        ApplyTextColor(tooltipTitleStyle, mainText);
        ApplyTextColor(tooltipBodyStyle, mainText);
    }

    private static void ApplyTextColor(GUIStyle style, Color color)
    {
        style.normal.textColor = color;
        style.hover.textColor = color;
        style.active.textColor = color;
        style.focused.textColor = color;
        style.onNormal.textColor = color;
        style.onHover.textColor = color;
        style.onActive.textColor = color;
        style.onFocused.textColor = color;
    }

    private static Texture2D MakePixel(Color color)
    {
        Texture2D t = new Texture2D(1, 1);
        t.SetPixel(0, 0, color);
        t.Apply();
        return t;
    }

    private static Texture2D MakeChecker()
    {
        Texture2D t = new Texture2D(16, 16);
        for (int x = 0; x < 16; x++)
        {
            for (int y = 0; y < 16; y++)
            {
                t.SetPixel(x, y, (x + y) % 2 == 0 ? Rgb(242, 206, 140) : Rgb(230, 181, 107));
            }
        }
        t.Apply();
        return t;
    }

    private Vector2Int MouseCell()
    {
        int x = Mathf.FloorToInt(virtualMouse.x / Cell);
        int yFromBottom = Mathf.FloorToInt((BaseHeight - virtualMouse.y) / Cell);
        return new Vector2Int(x, yFromBottom);
    }

    private Rect CellRect(Vector2Int cell, Vector2Int size)
    {
        return new Rect(cell.x * Cell, BaseHeight - (cell.y + size.y) * Cell, size.x * Cell, size.y * Cell);
    }

    private Vector2 CellCenter(Vector2Int cell)
    {
        return new Vector2(cell.x * Cell + Cell * 0.5f, BaseHeight - cell.y * Cell - Cell * 0.5f);
    }

    private bool IsBuildableRect(Vector2Int cell, Vector2Int size)
    {
        if (size.x <= 0 || size.y <= 0) return true;
        foreach (Vector2Int p in CellsInRect(cell, size))
        {
            if (!IsBuildableCell(p)) return false;
        }
        return true;
    }

    private bool IsBuildableCell(Vector2Int cell)
    {
        int rightLimit = GridColumns - BlockedRightCells;
        float topLimit = BaseHeight / (float)Cell - BlockedTopCells;
        return cell.x >= BlockedLeftCells && cell.x < rightLimit && cell.y >= BlockedBottomCells && cell.y < topLimit;
    }

    private IEnumerable<Vector2Int> CellsInRect(Vector2Int origin, Vector2Int size)
    {
        for (int x = 0; x < Mathf.Max(1, size.x); x++)
        {
            for (int y = 0; y < Mathf.Max(1, size.y); y++)
            {
                yield return new Vector2Int(origin.x + x, origin.y + y);
            }
        }
    }

    private IEnumerable<Vector2Int> Neighbors(Vector2Int c)
    {
        yield return new Vector2Int(c.x + 1, c.y);
        yield return new Vector2Int(c.x - 1, c.y);
        yield return new Vector2Int(c.x, c.y + 1);
        yield return new Vector2Int(c.x, c.y - 1);
    }

    private Vector2Int ParseSize(string size)
    {
        if (string.IsNullOrEmpty(size) || size == "0") return Vector2Int.one;
        string[] p = size.Split(';');
        if (p.Length == 2 && int.TryParse(p[0], out int x) && int.TryParse(p[1], out int y)) return new Vector2Int(Mathf.Max(1, x), Mathf.Max(1, y));
        return Vector2Int.one;
    }

    private static Color Rgb(int r, int g, int b)
    {
        return new Color(r / 255f, g / 255f, b / 255f, 1f);
    }

    private static Color Rgba(int r, int g, int b, int a)
    {
        return new Color(r / 255f, g / 255f, b / 255f, a / 255f);
    }

    private static Color Darken(Color color, float amount)
    {
        return new Color(color.r * amount, color.g * amount, color.b * amount, color.a);
    }

    private static Color Lighten(Color color, float amount)
    {
        return new Color(Mathf.Clamp01(color.r * amount), Mathf.Clamp01(color.g * amount), Mathf.Clamp01(color.b * amount), color.a);
    }

    private static Color WithAlpha(Color color, float alpha)
    {
        return new Color(color.r, color.g, color.b, Mathf.Clamp01(alpha));
    }

    private abstract class PetStateBehaviour
    {
        protected readonly DemoGame Game;
        public readonly PetStateType Type;

        protected PetStateBehaviour(DemoGame game, PetStateType type)
        {
            Game = game;
            Type = type;
        }

        public virtual void Enter() { }
        public abstract void Execute(float dt);
        public virtual void Exit() { }
    }

    private sealed class DelegatePetState : PetStateBehaviour
    {
        private readonly System.Action enter;
        private readonly System.Action<float> execute;
        private readonly System.Action exit;

        public DelegatePetState(DemoGame game, PetStateType type, System.Action enter, System.Action<float> execute, System.Action exit) : base(game, type)
        {
            this.enter = enter;
            this.execute = execute;
            this.exit = exit;
        }

        public override void Enter()
        {
            enter?.Invoke();
        }

        public override void Execute(float dt)
        {
            execute?.Invoke(dt);
        }

        public override void Exit()
        {
            exit?.Invoke();
        }
    }

    private enum MainMenuMode { Build, Remove, Exchange }
    private enum Category { Block, Furniture, Wall, Background, Consumable, House }
    private enum Tag { None, Forest, Cave, Cliff }
    private enum StatType { Energy, Clean, Hunger }
    private enum PlacementState { Valid, Outside, Blocked, NoInventory }
    private enum PetStateType
    {
        Idle, Walk, Move, Close, Caught, Fall, LandingBounce, ToyChase, Scared, Petted, Wave, Dance, MouseApproach, MouseInteract,
        FurnitureApproach, UseFurniture, Happy, Idea, HangOut, Back, Award,
        Tired, Hungry, Dirty, Rest, Eat, Shower, LookUp, Annoyed, Dizzy
    }

    private sealed class ItemDef
    {
        public readonly string Id;
        public readonly Category Category;
        public readonly string Name;
        public readonly int StackNum;
        public readonly Vector2Int Size;
        public readonly int Collision;
        public readonly string SupportCondition;
        public readonly int Comfort;
        public readonly Tag ComfortTag;
        public readonly CostDef Cost;

        public bool Supports => Collision == 1 || Collision == 2;
        public bool SolidForRoom => Collision == 1 || IsDoor;
        public bool IsDoor => Id == "0201" || Id == "0211" || Id == "0221";

        public ItemDef(string id, Category category, string name, int stackNum, Vector2Int size, int collision, string supportCondition, int comfort, Tag comfortTag, CostDef cost)
        {
            Id = id;
            Category = category;
            Name = name;
            StackNum = stackNum;
            Size = size;
            Collision = collision;
            SupportCondition = supportCondition;
            Comfort = comfort;
            ComfortTag = comfortTag;
            Cost = cost;
        }
    }

    private sealed class PlacedItem
    {
        public readonly ItemDef Def;
        public readonly bool SystemGenerated;
        public PlacedItem(ItemDef def, bool systemGenerated = false)
        {
            Def = def;
            SystemGenerated = systemGenerated;
        }
    }

    private sealed class CostDef
    {
        public readonly List<CostPart> Parts = new List<CostPart>();
        public void Add(string id, int count)
        {
            if (!string.IsNullOrEmpty(id) && count > 0) Parts.Add(new CostPart(id, count));
        }
    }

    private readonly struct CostPart
    {
        public readonly string Id;
        public readonly int Count;
        public CostPart(string id, int count)
        {
            Id = id;
            Count = count;
        }
    }

    private sealed class PetProfile
    {
        public readonly string Id;
        public readonly string Name;
        public readonly Tag LikeTag;
        public readonly Tag DislikeTag;
        public readonly Tag RequiredTag;
        public PetProfile(string id, string name, Tag likeTag, Tag dislikeTag, Tag requiredTag)
        {
            Id = id;
            Name = name;
            LikeTag = likeTag;
            DislikeTag = dislikeTag;
            RequiredTag = requiredTag;
        }
        public float ExploreMultiplier(Tag area)
        {
            if (area == LikeTag) return 1.5f;
            if (area == DislikeTag) return 0.5f;
            return 1f;
        }

        public float MoveSpeedMultiplier
        {
            get
            {
                if (Id == "001") return 1.08f;
                if (Id == "002") return 0.92f;
                if (Id == "003") return 1.16f;
                return 1f;
            }
        }

        public float FurnitureChance
        {
            get
            {
                if (Id == "001") return 0.30f;
                if (Id == "002") return 0.42f;
                if (Id == "003") return 0.36f;
                return 0.35f;
            }
        }

        public float MouseStillSeconds
        {
            get
            {
                if (Id == "001") return 1.45f;
                if (Id == "002") return 2.35f;
                if (Id == "003") return 1.9f;
                return 2f;
            }
        }

        public string FavoriteFurnitureKind
        {
            get
            {
                if (Id == "001") return "Bowl";
                if (Id == "002") return "WashTub";
                if (Id == "003") return "Bed";
                return "Sofa";
            }
        }

        public float ResourceMultiplier(string itemId, Tag area)
        {
            if (Id == "001" && itemId == "0101") return area == Tag.Forest ? 1.35f : 1.15f;
            if (Id == "002" && itemId == "0103") return area == Tag.Cave ? 1.45f : 1.20f;
            if (Id == "003" && itemId == "0105") return area == Tag.Cliff ? 1.45f : 1.20f;
            return 1f;
        }
    }

    private sealed class SpecialEventDef
    {
        public readonly string PetId;
        public readonly Tag Area;
        public readonly StatType Stat;
        public readonly int Value;
        public readonly string Title;
        public readonly string Text;
        public readonly string EffectText;
        public SpecialEventDef(string petId, Tag area, StatType stat, int value, string title, string text, string effectText)
        {
            PetId = petId;
            Area = area;
            Stat = stat;
            Value = value;
            Title = title;
            Text = text;
            EffectText = effectText;
        }
    }

    private sealed class WorldSnapshot
    {
        public readonly Dictionary<Vector2Int, PlacedItem> Solids = new Dictionary<Vector2Int, PlacedItem>();
        public readonly Dictionary<Vector2Int, PlacedItem> Walls = new Dictionary<Vector2Int, PlacedItem>();
        public readonly Dictionary<string, int> Inventory = new Dictionary<string, int>();
        public string BackdropId = "";
    }

    private readonly struct RoomInfo
    {
        public static readonly RoomInfo None = new RoomInfo(Tag.None, 0, 0, false);
        public readonly Tag Label;
        public readonly int Comfort;
        public readonly int Size;
        public readonly bool Valid;
        public RoomInfo(Tag label, int comfort, int size, bool valid)
        {
            Label = label;
            Comfort = comfort;
            Size = size;
            Valid = valid;
        }
    }
}
