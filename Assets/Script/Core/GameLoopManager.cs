using System;
using System.Collections.Generic;
using UnityEngine;

public enum GameLoopPhase
{
    Morning,
    Preparation,
    Day,
    NightChoice,
    Sleep,
    Night,
    Robbery
}

// Управляет полным суточным циклом: утро -> закуп -> день -> развилка -> ночь -> ограбление -> утро.
public class GameLoopManager : MonoBehaviour
{
    public static GameLoopManager Instance { get; private set; }

    [Serializable]
    public class WholesaleOffer
    {
        public GameObject prefab;
        public string itemName;
        public float marketPrice;
        public float wholesalePrice;
        public bool sold;
    }

    [Header("Энергия")]
    public float dayStartEnergyCost = 15f;
    public float nightStartEnergyCost = 25f;
    public float dayTradeEnergyCost = 2f;
    public float nightTradeEnergyCost = 5f;
    public float sleepEnergyRestore = 30f;

    [Header("Ночной риск")]
    public float nightCoefficientMultiplier = 2f;
    [Range(0f, 1f)] public float nightScamChanceMin = 0.28f;
    [Range(0f, 1f)] public float nightScamChanceMax = 0.45f;
    [Range(0f, 1f)] public float rumorChance = 0.25f;

    [Header("Ограбление")]
    [Range(0f, 1f)] public float sleepMoneyLossMin = 0.18f;
    [Range(0f, 1f)] public float sleepMoneyLossMax = 0.35f;
    [Range(0f, 1f)] public float nightRobberyMin = 0.15f;
    [Range(0f, 1f)] public float nightRobberyMax = 0.30f;

    public GameLoopPhase Phase { get; private set; } = GameLoopPhase.Morning;
    public int DayNumber { get; private set; }
    public float DayRevenue { get; private set; }
    public float NightRevenue { get; private set; }
    public int DaySales { get; private set; }
    public int NightSales { get; private set; }

    public string LastEventTitle { get; private set; } = "";
    public string LastEventBody { get; private set; } = "";

    private readonly List<WholesaleOffer> offers = new();
    public IReadOnlyList<WholesaleOffer> Offers => offers;

    public float DayStartEnergyCost => dayStartEnergyCost;
    public float NightStartEnergyCost => nightStartEnergyCost;
    public float CurrentEnergy => energy != null ? energy.Energy : 0f;
    public float MaxEnergy => energy != null ? energy.MaxEnergy : 100f;
    public float NormalizedEnergy => energy != null ? energy.Normalized : 0f;
    public float Money => wallet != null ? wallet.Money : 0f;
    public string TimeText => clock != null ? $"{clock.Hour}{clock.Minute:D2}" : "0800";

    public string PhaseTitle
    {
        get
        {
            switch (Phase)
            {
                case GameLoopPhase.Morning: return "Утро";
                case GameLoopPhase.Preparation: return "Подготовка";
                case GameLoopPhase.Day: return "Дневная смена";
                case GameLoopPhase.NightChoice: return "Ночь Точка Выбора";
                case GameLoopPhase.Sleep: return "Сон";
                case GameLoopPhase.Night: return "Ночная смена";
                case GameLoopPhase.Robbery: return "Нападение грабителей";
                default: return Phase.ToString();
            }
        }
    }

    public string PhaseHint
    {
        get
        {
            switch (Phase)
            {
                case GameLoopPhase.Morning:
                    return "Энергия Восстановлена";
                case GameLoopPhase.Preparation:
                    return "Купить Товар";
                case GameLoopPhase.Day:
                    return "Клиенты Идут";
                case GameLoopPhase.NightChoice:
                    return "Спать Или Ночная Торговля";
                case GameLoopPhase.Sleep:
                    return "Ночью В Магазин";
                case GameLoopPhase.Night:
                    return "Ночная Торговля";
                case GameLoopPhase.Robbery:
                    return "Итоги Ночи";
                default:
                    return "";
            }
        }
    }

    public event Action<GameLoopPhase> OnPhaseChanged;
    public event Action<string> OnNotification;
    public event Action OnOffersChanged;

    private EnergySystem energy;
    private PlayerWallet wallet;
    private TimeOfDayManager clock;
    private NPCSpawner spawner;
    private TradeSystem trade;
    private TextAsset nightDialogue;
    private GameObject[] shopItemCache;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    private void Start()
    {
        energy = EnergySystem.Instance;
        if (energy == null) energy = gameObject.AddComponent<EnergySystem>();

        wallet = PlayerWallet.Instance;
        clock = TimeOfDayManager.Instance;
        spawner = FindAnyObjectByType<NPCSpawner>();
        trade = TradeSystem.Instance;
        nightDialogue = Resources.Load<TextAsset>("Dialogues/night_customer");

        if (spawner != null)
        {
            spawner.OnNPCSpawned += HandleNpcSpawned;
            spawner.autoSpawn = false;
            spawner.dummyChance = 0.35f;
            InstallCustomerData();
        }

        if (trade != null) trade.OnSaleCompleted += HandleSaleCompleted;

        EnterMorning();
    }

    private void OnDestroy()
    {
        if (spawner != null) spawner.OnNPCSpawned -= HandleNpcSpawned;
        if (trade != null) trade.OnSaleCompleted -= HandleSaleCompleted;
    }

    private void InstallCustomerData()
    {
        CharacterData customer = Resources.Load<CharacterData>("Characters/Customer");
        if (customer == null) return;

        var list = new List<CharacterData>();
        if (spawner.mainCharacters != null) list.AddRange(spawner.mainCharacters);
        if (!list.Contains(customer)) list.Add(customer);
        spawner.mainCharacters = list.ToArray();
    }

    private void EnterMorning()
    {
        DayNumber++;

        if (clock != null)
        {
            clock.SetTime(8, 0);
            clock.paused = true;
        }

        if (energy != null) energy.Refill();

        DayRevenue = 0f;
        NightRevenue = 0f;
        DaySales = 0;
        NightSales = 0;

        GenerateOffers();
        ClearNpcs();
        CloseTrade();

        Phase = GameLoopPhase.Morning;
        RaisePhase();
        Notify($"День {DayNumber} Вы Проснулись Энергия Восстановлена");
    }

    // Утро -> подготовка. Закупка идёт в Preparation.
    public void StartDay()
    {
        if (Phase != GameLoopPhase.Morning) return;

        if (clock != null)
        {
            clock.SetTime(9, 0);
            clock.paused = true;
        }

        if (offers.Count == 0) GenerateOffers();

        Phase = GameLoopPhase.Preparation;
        RaisePhase();
    }

    public void BuyOffer(WholesaleOffer offer)
    {
        if (Phase != GameLoopPhase.Preparation || offer == null || offer.sold) return;

        if (wallet == null || !wallet.SpendMoney(offer.wholesalePrice))
        {
            Notify("Не Хватает Денег На Закупку");
            return;
        }

        offer.sold = true;
        SpawnItem(offer.prefab);
        Notify($"Закуплено {offer.itemName} За {offer.wholesalePrice:F0} РУБ");
        OnOffersChanged?.Invoke();
    }

    // Подготовка -> день. Открытие магазина стоит энергию.
    public void OpenShop()
    {
        if (Phase != GameLoopPhase.Preparation) return;

        if (energy != null && !energy.Spend(dayStartEnergyCost))
        {
            Notify("Не Хватает Энергии Чтобы Открыть Магазин");
            return;
        }

        DayRevenue = 0f;
        DaySales = 0;

        if (clock != null)
        {
            clock.SetTime(10, 0);
            clock.paused = false;
        }

        if (spawner != null)
        {
            spawner.autoSpawn = true;
            spawner.dummyChance = 0.35f;
            SpawnInitialCustomers(2);
        }

        Phase = GameLoopPhase.Day;
        RaisePhase();
        Notify("Магазин Открыт Кликайте По Клиентам Чтобы Начать Диалог");
    }

    // День -> ночная развилка.
    public void EndDay()
    {
        if (Phase != GameLoopPhase.Day) return;

        if (spawner != null) spawner.autoSpawn = false;
        ClearNpcs();
        CloseTrade();

        if (clock != null)
        {
            clock.SetTime(20, 0);
            clock.paused = true;
        }

        Phase = GameLoopPhase.NightChoice;
        RaisePhase();
    }

    // Безопасный вариант: сон, восстановление энергии и ограбление.
    public void ChooseSleep()
    {
        if (Phase != GameLoopPhase.NightChoice) return;

        if (spawner != null) spawner.autoSpawn = false;
        ClearNpcs();
        CloseTrade();

        if (clock != null)
        {
            clock.SetTime(23, 0);
            clock.paused = true;
        }

        if (energy != null) energy.Restore(sleepEnergyRestore);

        float moneyLoss = wallet != null
            ? wallet.Money * UnityEngine.Random.Range(sleepMoneyLossMin, sleepMoneyLossMax)
            : 0f;
        if (moneyLoss > 0f && wallet != null) wallet.SpendMoney(moneyLoss);

        int goodsLost = StealGoods(UnityEngine.Random.Range(1, 3));

        LastEventTitle = "Сон Нападение Грабителей";
        LastEventBody = $"Вы Крепко Спали Ночью В Магазин Залезли Грабители Потеряно Денег {moneyLoss:F0} РУБ Потеряно Товар {goodsLost} Энергия Восстановлена На {sleepEnergyRestore:F0}";

        Phase = GameLoopPhase.Sleep;
        RaisePhase();
    }

    // Рискованный вариант: ночная торговля со сверхприбылью и высоким риском обмана.
    public void ChooseStayAwake()
    {
        if (Phase != GameLoopPhase.NightChoice) return;

        if (energy != null && !energy.Spend(nightStartEnergyCost))
        {
            Notify("Не Хватает Энергии Для Ночной Смены Придётся Спать");
            return;
        }

        NightRevenue = 0f;
        NightSales = 0;

        if (clock != null)
        {
            clock.SetTime(21, 0);
            clock.paused = false;
        }

        Phase = GameLoopPhase.Night;
        RaisePhase();

        if (spawner != null)
        {
            spawner.autoSpawn = true;
            spawner.dummyChance = 0.15f;
            SpawnInitialCustomers(2);
        }

        Notify("Ночная Смена Началась Клиенты Могут Обмануть Платят Больше");
    }

    // Конец ночной смены -> ограбление, но сверхприбыль остаётся.
    public void EndNight()
    {
        if (Phase != GameLoopPhase.Night) return;

        if (spawner != null) spawner.autoSpawn = false;
        ClearNpcs();
        CloseTrade();

        float stolen = NightRevenue * UnityEngine.Random.Range(nightRobberyMin, nightRobberyMax);
        if (stolen > 0f && wallet != null) wallet.SpendMoney(stolen);

        int goodsLost = UnityEngine.Random.value < 0.5f ? StealGoods(1) : 0;
        float net = Mathf.Max(0f, NightRevenue - stolen);

        LastEventTitle = "Ночь Нападение Грабителей";
        LastEventBody = $"Ночная Выручка {NightRevenue:F0} РУБ Грабители Забрали {stolen:F0} РУБ Пропало Товар {goodsLost} Чистая Сверхприбыль Ночи {net:F0} РУБ Вы Выжили Возвращаетесь К Утру";

        Phase = GameLoopPhase.Robbery;
        RaisePhase();
    }

    public void ContinueAfterEvent()
    {
        if (Phase == GameLoopPhase.Sleep || Phase == GameLoopPhase.Robbery)
            EnterMorning();
    }

    private void GenerateOffers()
    {
        offers.Clear();

        if (shopItemCache == null)
            shopItemCache = Resources.LoadAll<GameObject>("ShopItems");

        var candidates = new List<GameObject>();
        foreach (var prefab in shopItemCache)
        {
            if (prefab == null) continue;
            var item = prefab.GetComponent<GridDrag2D>();
            if (item != null) candidates.Add(prefab);
        }

        // Перемешиваем, чтобы закупка менялась каждый день.
        for (int i = candidates.Count - 1; i > 0; i--)
        {
            int j = UnityEngine.Random.Range(0, i + 1);
            (candidates[i], candidates[j]) = (candidates[j], candidates[i]);
        }

        int count = Mathf.Min(3, candidates.Count);
        for (int i = 0; i < count; i++)
        {
            var prefab = candidates[i];
            var item = prefab.GetComponent<GridDrag2D>();
            float market = Mathf.Max(1f, item.MarketPrice);
            float wholesale = Mathf.Max(1f, Mathf.Round(market * UnityEngine.Random.Range(0.45f, 0.70f)));

            offers.Add(new WholesaleOffer
            {
                prefab = prefab,
                itemName = string.IsNullOrEmpty(item.ItemName) ? prefab.name : item.ItemName,
                marketPrice = market,
                wholesalePrice = wholesale,
                sold = false
            });
        }
    }

    private void SpawnInitialCustomers(int count)
    {
        if (spawner == null) return;

        // Первым гарантированно ставим обычного покупателя, чтобы игрок не остался без продаж.
        spawner.ForceSpawn("customer");
        for (int i = 1; i < count; i++) spawner.SpawnRandom();
    }

    private void SpawnItem(GameObject prefab)
    {
        if (prefab == null) return;

        Grid grid = FindAnyObjectByType<Grid>();
        Vector3 position = grid != null ? grid.transform.position : Vector3.zero;
        position += (Vector3)(UnityEngine.Random.insideUnitCircle * 1.5f);
        position.z = 0f;

        Instantiate(prefab, position, Quaternion.identity);
    }

    private int StealGoods(int count)
    {
        if (count <= 0) return 0;

        var goods = FindObjectsByType<GridDrag2D>(FindObjectsSortMode.None);
        if (goods.Length == 0) return 0;

        int start = UnityEngine.Random.Range(0, goods.Length);
        int stolen = 0;

        for (int i = 0; i < goods.Length && stolen < count; i++)
        {
            var item = goods[(start + i) % goods.Length];
            if (item == null) continue;
            Destroy(item.gameObject);
            stolen++;
        }

        return stolen;
    }

    private void HandleNpcSpawned(NPCController npc)
    {
        if (npc == null || Phase != GameLoopPhase.Night) return;

        float scamChance = UnityEngine.Random.Range(nightScamChanceMin, nightScamChanceMax);
        npc.ApplyNightMode(nightCoefficientMultiplier, scamChance, nightDialogue);
    }

    private void HandleSaleCompleted(NPCController npc, float offered, float paid, bool scammed)
    {
        if (Phase != GameLoopPhase.Day && Phase != GameLoopPhase.Night) return;

        if (energy != null)
            energy.Spend(Phase == GameLoopPhase.Day ? dayTradeEnergyCost : nightTradeEnergyCost);

        if (Phase == GameLoopPhase.Day)
        {
            DayRevenue += paid;
            DaySales++;
        }
        else
        {
            NightRevenue += paid;
            NightSales++;
        }

        if (scammed)
        {
            string name = npc != null ? npc.DisplayName : "Клиент";
            Notify($"{name} Обманул Заплатил {paid:F0} РУБ Вместо {offered:F0} РУБ");
        }
        else
        {
            Notify($"Продажа {paid:F0} РУБ");
        }

        // Слух может привести дополнительную выручку.
        if (!scammed && UnityEngine.Random.value <= rumorChance)
        {
            float bonus = Mathf.Round(paid * UnityEngine.Random.Range(0.08f, 0.18f));
            if (bonus > 0f && wallet != null)
            {
                wallet.AddMoney(bonus);
                if (Phase == GameLoopPhase.Day) DayRevenue += bonus;
                else NightRevenue += bonus;
                Notify($"Слух Разнёсся По Району {bonus:F0} РУБ");
            }
        }

        if (energy != null && energy.Energy <= 0.01f)
        {
            if (Phase == GameLoopPhase.Day) EndDay();
            else if (Phase == GameLoopPhase.Night) EndNight();
        }
    }

    private void ClearNpcs()
    {
        if (spawner != null) spawner.DespawnAll();
    }

    private void CloseTrade()
    {
        var ui = FindAnyObjectByType<TradeUI>();
        if (ui != null && ui.IsOpen) ui.Close();
    }

    private void RaisePhase() => OnPhaseChanged?.Invoke(Phase);

    private void Notify(string message)
    {
        if (string.IsNullOrEmpty(message)) return;
        Debug.Log($"[GameLoop] {message}");
        OnNotification?.Invoke(message);
    }
}
