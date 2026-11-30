using System;
using System.Collections.Generic;
using UnityEngine;

public class TradeSystem : MonoBehaviour
{
    public static TradeSystem Instance { get; private set; }

    [Serializable]
    public class BasketItem
    {
        public object itemRef;        // ссылка на твой объект предмета
        public string displayName;
        public float marketPrice;     // рыночная цена (из твоего скрипта)
        public float playerPrice;     // запрошенная игроком
    }

    public event Action OnBasketChanged;
    public event Action<NPCController, bool, float> OnTradeResult;
    // (npc, запрошено, реально выплачено, обманул ли клиент)
    public event Action<NPCController, float, float, bool> OnSaleCompleted;

    private readonly List<BasketItem> basket = new();
    public IReadOnlyList<BasketItem> Basket => basket;
    public NPCController CurrentNPC { get; private set; }

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    public void AddItemToBasket(object itemRef, string displayName, float marketPrice)
    {
        basket.Add(new BasketItem
        {
            itemRef = itemRef,
            displayName = displayName,
            marketPrice = marketPrice,
            playerPrice = marketPrice
        });
        OnBasketChanged?.Invoke();
    }

    public void RemoveFromBasket(BasketItem item) { basket.Remove(item); OnBasketChanged?.Invoke(); }
    public void ClearBasket() { basket.Clear(); OnBasketChanged?.Invoke(); }

    public void BeginTrade(NPCController npc)
    {
        CurrentNPC = npc;
        Debug.Log($"Торговля с {npc.DisplayName} (коэф. {npc.TradeCoefficient})");
    }

    public void SetPlayerPrice(BasketItem item, float price)
    {
        if (item == null) return;
        item.playerPrice = price;
        // Не дёргаем OnBasketChanged: иначе TradeUI пересоздаст строки
        // прямо во время перетаскивания слайдера.
    }

    public bool TrySellAll()
    {
        if (CurrentNPC == null || basket.Count == 0) return false;

        float totalMarket = 0, totalOffer = 0;
        foreach (var b in basket) { totalMarket += b.marketPrice; totalOffer += b.playerPrice; }

        float maxAcceptable = totalMarket * CurrentNPC.TradeCoefficient;
        bool accepted = totalOffer <= maxAcceptable;

        CurrentNPC.ReactToTrade(accepted, totalOffer, maxAcceptable);
        OnTradeResult?.Invoke(CurrentNPC, accepted, maxAcceptable);

        if (accepted)
        {
            // Ночной клиент может обмануть и заплатить только часть суммы.
            float paid = totalOffer;
            bool scammed = false;
            if (CurrentNPC.IsNightCustomer && CurrentNPC.ScamChance > 0f &&
                UnityEngine.Random.value <= CurrentNPC.ScamChance)
            {
                scammed = true;
                paid = Mathf.Round(totalOffer * UnityEngine.Random.Range(0.35f, 0.60f));
            }

            // НАЧИСЛЯЕМ ДЕНЬГИ ИГРОКУ
            if (PlayerWallet.Instance != null) PlayerWallet.Instance.AddMoney(paid);
            else Debug.LogError("TradeSystem: PlayerWallet не найден в сцене — деньги не начислены.");

            // УНИЧТОЖАЕМ ПРЕДМЕТЫ ИЗ МИРА
            foreach (var b in basket)
            {
                if (b.itemRef is MonoBehaviour mb) Destroy(mb.gameObject);
                else if (b.itemRef is GameObject go) Destroy(go);
            }

            basket.Clear();
            OnBasketChanged?.Invoke();
            OnSaleCompleted?.Invoke(CurrentNPC, totalOffer, paid, scammed);
        }
        return accepted;
    }

    // Покупка одного предмета из ассортимента мерчанта.
    public bool TryBuyItem(BasketItem item)
    {
        if (CurrentNPC == null || item == null) return false;

        if (item.itemRef is GameObject go)
        {
            var gridItem = go.GetComponent<GridDrag2D>();
            if (gridItem == null && item.itemRef is Component component) gridItem = component.GetComponent<GridDrag2D>();

            // Не даём купить товар, если он физически не помещается в инвентарь.
            if (gridItem != null && !gridItem.CanFit(gridItem.ItemSize.x, gridItem.ItemSize.y))
            {
                OnTradeResult?.Invoke(CurrentNPC, false, Mathf.Max(0f, item.marketPrice));
                return false;
            }
        }

        if (PlayerWallet.Instance == null)
        {
            Debug.LogError("TradeSystem: PlayerWallet не найден в сцене — покупка невозможна.");
            OnTradeResult?.Invoke(CurrentNPC, false, item.marketPrice);
            return false;
        }

        float cost = Mathf.Max(0f, item.marketPrice);
        if (!PlayerWallet.Instance.SpendMoney(cost))
        {
            OnTradeResult?.Invoke(CurrentNPC, false, cost);
            return false;
        }

        SpawnPurchasedItem(item.itemRef);
        CurrentNPC.RemoveFromStock(item.itemRef);

        basket.Remove(item);
        OnTradeResult?.Invoke(CurrentNPC, true, cost);
        OnBasketChanged?.Invoke();
        return true;
    }

    // Покупает всё, на что хватает денег. Возвращает количество купленных предметов.
    public int BuyAllAffordable()
    {
        if (CurrentNPC == null) return 0;

        var snapshot = new List<BasketItem>(basket);
        int bought = 0;
        foreach (var item in snapshot)
            if (TryBuyItem(item)) bought++;

        return bought;
    }

    public bool TryBuyFromMerchant() => BuyAllAffordable() > 0;

    // Купленный предмет появляется в сетке инвентаря, а не в центре мира.
    private void SpawnPurchasedItem(object itemRef)
    {
        GameObject prefab = itemRef as GameObject;
        if (prefab == null && itemRef is Component component) prefab = component.gameObject;
        if (prefab == null) return;

        var grid = FindAnyObjectByType<Grid>();
        Vector3 position = grid != null ? grid.transform.position : Vector3.zero;
        position += (Vector3)(UnityEngine.Random.insideUnitCircle * 1.5f);

        Instantiate(prefab, position, Quaternion.identity);
    }
    
    // Удаление по имени — ищет первый предмет с таким displayName
    public bool RemoveFromBasket(string displayName)
    {
        var found = basket.Find(b => b.displayName == displayName);
        if (found == null) return false;
        basket.Remove(found);
        OnBasketChanged?.Invoke();
        return true;
    }

    // Проверка, лежит ли уже такой предмет в корзине
    public bool IsInBasket(string displayName)
    {
        return basket.Exists(b => b.displayName == displayName);
    }

    // Удобный тоггл — один вызов вместо if/else в скрипте предмета
    public void ToggleInBasket(object itemRef, string displayName, float marketPrice)
    {
        if (IsInBasket(displayName))
            RemoveFromBasket(displayName);
        else
            AddItemToBasket(itemRef, displayName, marketPrice);
    }
}