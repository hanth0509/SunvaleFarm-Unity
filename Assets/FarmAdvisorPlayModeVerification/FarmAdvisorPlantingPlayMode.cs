#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

public class FarmAdvisorPlantingPlayMode
{
    private static AsyncOperation pendingFixtureUnload;

    const BindingFlags Member = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
    static Type GameType(string name) => Type.GetType(name + ", Assembly-CSharp", true);
    static FieldInfo Field(Type type, string name) => type.GetField(name, Member);

    [UnityTest]
    public IEnumerator OfflineAdapterRewritesAllFourPlantingSteps() => RunTutorialChecks(false);

    [UnityTest]
    public IEnumerator OfflineAdapterRewritesAllThreeHomeSteps() => RunTutorialChecks(true);

    [UnityTest]
    public IEnumerator ChatRoutesRealQuestionsThroughTheCurrentGameState() => RunTutorialChecks(false, true);

    [UnityTest]
    public IEnumerator ChatShowsTheTrackedQuestAfterTheTutorial() => RunTutorialChecks(false, completedTutorial: true);

    [UnityTest]
    public IEnumerator ChatSuggestsTradingAndPreservesTheConversation() =>
        RunTutorialChecks(false, completedTutorial: true, checkTrading: true);

    [UnityTest]
    public IEnumerator SellQuantityAndLandPriceUseCorrectUI()
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
            "Assets/Content/Prefabs/Managers/Scene Transition Manager.prefab");
        var coin = AssetDatabase.LoadAllAssetsAtPath("Assets/Content/UI/General/Sunvale_Pale_Gold_And_Calendar.png")
            .OfType<Sprite>().Single(sprite => sprite.name == "Gold");
        var seed = AssetDatabase.LoadAssetAtPath<ScriptableObject>("Assets/Content/Items/Items/Seeds/Carrot Seed.asset");
        var crop = Field(seed.GetType(), "crop").GetValue(seed);
        var slotType = GameType("Inventory.ItemSlot");
        var root = new GameObject("Isolated selling and land popup");
        root.SetActive(false);
        try
        {
            var fixture = Object.Instantiate(prefab, root.transform);
            var popup = fixture.GetComponentInChildren(GameType("ShopItemSellPopupDetailUI"), true);
            var popupType = popup.GetType();
            var decrease = (Button)Field(popupType, "decreaseButton").GetValue(popup);
            var increase = (Button)Field(popupType, "increaseButton").GetValue(popup);
            void AssertQuantity(int quantity, bool canDecrease, bool canIncrease)
            {
                Assert.That(ReadShopText(popup, "productQuantity"), Is.EqualTo(quantity.ToString()));
                Assert.That(decrease.interactable, Is.EqualTo(canDecrease));
                Assert.That(decrease.targetGraphic.color.a, Is.EqualTo(canDecrease ? 1f : 0f));
                Assert.That(decrease.targetGraphic.raycastTarget, Is.EqualTo(canDecrease));
                Assert.That(increase.interactable, Is.EqualTo(canIncrease));
                Assert.That(increase.targetGraphic.color.a, Is.EqualTo(canIncrease ? 1f : 0f));
                Assert.That(increase.targetGraphic.raycastTarget, Is.EqualTo(canIncrease));
                var price = (int)Field(crop.GetType(), "sellPrice").GetValue(crop);
                Assert.That(ReadShopText(popup, "productPrice"), Is.EqualTo((quantity * price).ToString()));
            }
            void OpenSell(int stock) => popupType.GetMethod("ShowDetail").Invoke(popup,
                new[] { Activator.CreateInstance(slotType, new[] { crop, (object)stock }) });
            OpenSell(1);
            AssertQuantity(1, false, false);
            OpenSell(3);
            AssertQuantity(1, false, true);
            increase.onClick.Invoke();
            AssertQuantity(2, true, true);
            increase.onClick.Invoke();
            increase.onClick.Invoke();
            AssertQuantity(3, true, false);
            decrease.onClick.Invoke();
            AssertQuantity(2, true, true);
            decrease.onClick.Invoke();
            decrease.onClick.Invoke();
            AssertQuantity(1, false, true);

            var gameUI = fixture.GetComponentInChildren(GameType("GameUIManager"), true);
            foreach (var text in new[]
            {
                (Component)Field(gameUI.GetType(), "currencyShopSellText").GetValue(gameUI),
                (Component)Field(popupType, "productPrice").GetValue(popup)
            })
                Assert.That(text.transform.parent.Find("Icon_Coin").GetComponent<Image>().sprite, Is.EqualTo(coin));

            var area = fixture.GetComponentInChildren(GameType("AreaManager"), true);
            area.GetType().GetMethod("OnEnable", Member).Invoke(area, null);
            Assert.That(ReadShopText(area, "priceLabel"), Is.EqualTo("1,000"));
            var areaPrice = (Component)Field(area.GetType(), "priceLabel").GetValue(area);
            Assert.That(areaPrice.GetComponentInChildren<Image>(true).sprite, Is.EqualTo(coin));
        }
        finally
        {
            Object.Destroy(root);
        }
        yield return null;
    }

    [UnityTest]
    public IEnumerator AnimalsPopupAndPlotEdgeHarvestWork()
    {
        var scene = SceneManager.CreateScene("SunvaleFarmPreview");
        var root = new GameObject("Isolated harvest test");
        SceneManager.MoveGameObjectToScene(root, scene);
        var managersRoot = new GameObject("Inactive managers");
        managersRoot.SetActive(false);
        managersRoot.transform.SetParent(root.transform);
        var managers = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(
            "Assets/Content/Prefabs/Managers/Scene Transition Manager.prefab"), managersRoot.transform);
        var singletonState = new Dictionary<FieldInfo, object>();
        void UseSingleton(Component instance)
        {
            var singleton = Field(instance.GetType().BaseType, "instance");
            singletonState.Add(singleton, singleton.GetValue(null));
            singleton.SetValue(null, instance);
        }

        try
        {
            var shop = managers.GetComponentInChildren(GameType("ShopManager"), true);
            shop.GetType().GetMethod("SetUpLockedAnimalsTab", Member).Invoke(shop, null);
            var tab = (Image)Field(shop.GetType(), "lockedAnimalsTab").GetValue(shop);
            tab.GetComponent<Button>().onClick.Invoke();
            var notice = (GameObject)Field(shop.GetType(), "_lockedNoticeView").GetValue(shop);
            Assert.That(notice.activeSelf, Is.True);
            var close = notice.GetComponentInChildren<Button>(true);
            var closeRect = (RectTransform)close.transform;
            Assert.That(closeRect.sizeDelta, Is.EqualTo(new Vector2(68f, 68f)));
            Assert.That(-closeRect.anchoredPosition.x - closeRect.sizeDelta.x / 2f, Is.GreaterThanOrEqualTo(30f));
            Assert.That(-closeRect.anchoredPosition.y - closeRect.sizeDelta.y / 2f, Is.GreaterThanOrEqualTo(20f));
            close.onClick.Invoke();
            Assert.That(notice.activeSelf, Is.False);

            var inventory = managersRoot.AddComponent(GameType("Inventory.InventoryManager"));
            UseSingleton(inventory);
            inventory.GetType().GetMethod("AwakeSingleton", Member).Invoke(inventory, null);
            var inventoryUI = managersRoot.AddComponent(GameType("Inventory.UI.InventoryUIManager"));
            UseSingleton(inventoryUI);
            var uiSlots = Field(inventoryUI.GetType(), "_itemSlots");
            uiSlots.SetValue(inventoryUI, Array.CreateInstance(uiSlots.FieldType.GetElementType(), 0));
            UseSingleton(managers.GetComponentInChildren(GameType("GameUIManager"), true));
            var quest = managers.GetComponentInChildren(GameType("QuestManager"), true);
            UseSingleton(quest);
            Field(quest.GetType(), "currentQuestIndex").SetValue(quest, int.MaxValue);

            var plotPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Content/Prefabs/Farm/Farm Land Center.prefab");
            var seedType = GameType("Inventory.SeedData");
            var cropType = GameType("Farming.Crop");
            var landType = GameType("Farming.FarmLand");
            var collector = new GameObject("Hand button ray");
            collector.transform.SetParent(root.transform);
            var interactor = collector.AddComponent(GameType("Player.PlayerInteractor"));
            ((Behaviour)interactor).enabled = false;
            var groundedType = GameType("StateMachine.Player.PlayerGroundedState");
            var grounded = Activator.CreateInstance(groundedType, new object[] { null, null });
            float position = 50f;
            foreach (string name in new[] { "Carrot", "Cucumber", "Cabbage", "Banana", "Paddy" })
            {
                var plotObject = Object.Instantiate(plotPrefab, root.transform);
                plotObject.transform.position = Vector3.right * position;
                position += 5f;
                var plot = plotObject.GetComponent(landType);
                var soil = plotObject.GetComponent<BoxCollider>();
                var cropPoint = (Transform)Field(landType, "cropTransform").GetValue(plot);
                var seed = AssetDatabase.LoadAssetAtPath<ScriptableObject>(
                    $"Assets/Content/Items/Items/Seeds/{name} Seed.asset");
                var cropPrefab = (Component)Field(seedType, "cropPrefab").GetValue(seed);
                var crop = Object.Instantiate(cropPrefab, cropPoint);
                Field(landType, "crop").SetValue(plot, crop);
                cropType.GetMethod("Initialize").Invoke(crop, new object[] { seed, cropPoint });
                var hours = (int)seedType.GetProperty("GrowHours").GetValue(seed);
                Field(cropType, "hour").SetValue(crop, hours * 60f - 1f);
                cropType.GetMethod("Grow").Invoke(crop, null);
                var icon = (SpriteRenderer)Field(cropType, "_harvestMarker").GetValue(crop);
                Assert.That(icon, Is.Not.Null, name);
                Assert.That(icon.gameObject.activeInHierarchy, Is.True, name);
                collector.transform.position = soil.transform.TransformPoint(soil.center +
                    new Vector3(soil.size.x / 2f - 0.06f, 0.55f, soil.size.z / 2f - 0.06f));
                Physics.SyncTransforms();
                interactor.GetType().GetMethod("Update", Member).Invoke(interactor, null);
                var target = interactor.GetType().GetProperty("SelectedtInteractable").GetValue(interactor);
                Assert.That(target, Is.EqualTo(plot), name);
                var selection = (GameObject)Field(landType, "selectObject").GetValue(plot);
                Assert.That(selection.activeSelf, Is.True, name);
                groundedType.GetMethod("OnPickupPress", Member).Invoke(grounded, new[] { target });
                var picked = inventory.GetType().GetMethod("GetHoldingItem").Invoke(inventory, null);
                Assert.That(picked, Is.EqualTo(cropType.GetProperty("YieldItem").GetValue(crop)), name);
                Assert.That(icon.gameObject.activeSelf, Is.False, name);
            }
        }
        finally
        {
            foreach (var state in singletonState)
                state.Key.SetValue(null, state.Value);
            pendingFixtureUnload = SceneManager.UnloadSceneAsync(scene);
        }
        yield return null;
    }

    [UnityTest]
    public IEnumerator ShopBalancesUseRoundedBackgroundInBuyAndSell()
    {
        const string backgroundPath = "Assets/Content/UI/General/Sunvale_Shop_Gold_Background.png";
        var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(backgroundPath);
        Assert.That(sprite, Is.Not.Null);
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
            "Assets/Content/Prefabs/Managers/Scene Transition Manager.prefab");
        Assert.That(prefab, Is.Not.Null);
        var root = new GameObject("Isolated shop balances");
        root.SetActive(false);
        var fixture = Object.Instantiate(prefab, root.transform);
        var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        try
        {
            var gameUI = fixture.GetComponentInChildren(GameType("GameUIManager"), true);
            foreach (string field in new[] { "currencyShopText", "currencyShopSellText" })
            {
                var label = (Component)Field(gameUI.GetType(), field).GetValue(gameUI);
                var background = label.transform.parent.GetComponent<Image>();
                Assert.That(background.enabled, Is.True, field);
                Assert.That(background.sprite, Is.EqualTo(sprite), field);
                Assert.That(background.type, Is.EqualTo(Image.Type.Simple), field);
            }
            Assert.That(ImageConversion.LoadImage(texture, System.IO.File.ReadAllBytes(backgroundPath)), Is.True);
            foreach (int x in new[] { 0, texture.width - 1 })
            foreach (int y in new[] { 0, texture.height - 1 })
                Assert.That(texture.GetPixel(x, y).a, Is.Zero, $"Corner {x}, {y}");
            Assert.That(texture.GetPixel(texture.width / 2, texture.height / 2).a, Is.EqualTo(1f));
            LogAssert.NoUnexpectedReceived();
        }
        finally
        {
            Object.Destroy(texture);
            Object.Destroy(root);
        }
        yield return null;
    }

    [UnityTest]
    public IEnumerator SeedShopShowsFiveCropLabelsAndBuyPopupControlsWork()
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
            "Assets/Content/Prefabs/Managers/Scene Transition Manager.prefab");
        var bag = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Content/UI/Items/Sunvale_Seed_Bag.png");
        Assert.That(bag, Is.Not.Null);
        var root = new GameObject("Isolated seed shop");
        root.SetActive(false);
        var fixture = Object.Instantiate(prefab, root.transform);
        var manager = fixture.GetComponentInChildren(GameType("ShopManager"), true);
        var popup = fixture.GetComponentInChildren(GameType("ShopItemBuyPopupDetailUI"), true);
        var gameUI = fixture.GetComponentInChildren(GameType("GameUIManager"), true);
        var wallet = root.AddComponent(GameType("CurrencyManager"));
        var uiSingleton = Field(gameUI.GetType().BaseType, "instance");
        var walletSingleton = Field(wallet.GetType().BaseType, "instance");
        var oldUI = uiSingleton.GetValue(null);
        var oldWallet = walletSingleton.GetValue(null);
        GameObject hitTestCanvas = null;
        try
        {
            uiSingleton.SetValue(null, gameUI);
            walletSingleton.SetValue(null, wallet);
            manager.GetType().GetMethod("PopulateShop", Member).Invoke(manager, null);
            var rows = ((Component)Field(manager.GetType(), "contentPanel").GetValue(manager))
                .GetComponentsInChildren(GameType("ShopItemUI"), true);
            var popupButtons = popup.GetComponentsInChildren<Button>(true);
            Button QuantityButton(string method) => popupButtons.Single(button =>
                Enumerable.Range(0, button.onClick.GetPersistentEventCount()).Any(index =>
                    button.onClick.GetPersistentTarget(index) == popup &&
                    button.onClick.GetPersistentMethodName(index) == method));
            var increase = QuantityButton("IncreaseProductQuantity");
            var decrease = QuantityButton("DecreaseProductQuantity");
            var confirm = QuantityButton("OnBuyButtonPressed");
            Field(wallet.GetType(), "currentBalance").SetValue(wallet, 0);
            var close = popupButtons.Single(button => button.name == "Button_Close (1)");
            var labels = new HashSet<Sprite>();
            var expectedHours = new Dictionary<string, int>
            {
                { "Carrot Seed", 2 }, { "Cucumber Seed", 4 }, { "Cabbage Seed", 4 },
                { "Banana Seed", 8 }, { "Paddy Seed", 8 }
            };
            Assert.That(rows, Has.Length.EqualTo(expectedHours.Count));
            foreach (var row in rows)
            {
                var rowType = row.GetType();
                var seed = Field(rowType, "_productData").GetValue(row);
                string name = (string)Field(seed.GetType(), "itemName").GetValue(seed);
                Assert.That(expectedHours.ContainsKey(name), Is.True, name);
                var crop = (Sprite)seed.GetType().GetProperty("ShopPreview").GetValue(seed);
                Assert.That(crop, Is.Not.Null, name);
                Assert.That(labels.Add(crop), Is.True, name + " uses a duplicate crop icon");
                CheckSeedImage(row, bag, crop);
                Field(rowType, "popupBuyDetailUI").SetValue(row, popup);
                var buy = row.GetComponentsInChildren<Button>(true).Single(button =>
                    Enumerable.Range(0, button.onClick.GetPersistentEventCount()).Any(index =>
                        button.onClick.GetPersistentMethodName(index) == "OnBuyButtonPressed"));
                buy.onClick.Invoke();
                Assert.That(popup.gameObject.activeSelf, Is.True, name);
                CheckSeedImage(popup, bag, crop);
                Assert.That(ReadShopText(popup, "growTime"), Is.EqualTo(expectedHours[name] + " Hours"));
                Assert.That(ReadShopText(popup, "productQuantity"), Is.EqualTo("1"));
                Assert.That(decrease.interactable, Is.False);
                Assert.That(decrease.targetGraphic.color.a, Is.Zero);
                int price = int.Parse(ReadShopText(popup, "productPrice"));
                decrease.onClick.Invoke();
                Assert.That(ReadShopText(popup, "productQuantity"), Is.EqualTo("1"));
                increase.onClick.Invoke();
                Assert.That(ReadShopText(popup, "productQuantity"), Is.EqualTo("2"));
                Assert.That(decrease.interactable, Is.True);
                Assert.That(decrease.targetGraphic.color.a, Is.EqualTo(1f));
                Assert.That(ReadShopText(popup, "productPrice"), Is.EqualTo((price * 2).ToString()));
                decrease.onClick.Invoke();
                Assert.That(ReadShopText(popup, "productQuantity"), Is.EqualTo("1"));
                Assert.That(ReadShopText(popup, "productPrice"), Is.EqualTo(price.ToString()));
                confirm.onClick.Invoke();
                var notice = (Component)Field(popup.GetType(), "_purchaseNotice").GetValue(popup);
                Assert.That(notice.gameObject.activeSelf, Is.True);
                Assert.That(ReadShopText(popup, "_purchaseNotice"), Is.EqualTo("Not enough gold!"));
                Assert.That((int)Field(wallet.GetType(), "currentBalance").GetValue(wallet), Is.Zero);
                close.onClick.Invoke();
                Assert.That(popup.gameObject.activeSelf, Is.False, name);
            }

            hitTestCanvas = new GameObject("Quantity hit test canvas", typeof(Canvas));
            increase.onClick.Invoke();
            hitTestCanvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var quantityBar = (RectTransform)increase.transform.parent;
            Assert.That(decrease.transform.parent, Is.EqualTo(quantityBar));
            quantityBar.SetParent(hitTestCanvas.transform, false);
            quantityBar.anchoredPosition = Vector2.zero;
            Canvas.ForceUpdateCanvases();
            LayoutRebuilder.ForceRebuildLayoutImmediate(quantityBar);
            foreach (var button in new[] { increase, decrease })
            {
                var graphic = button.targetGraphic;
                var rect = graphic.rectTransform;
                var point = RectTransformUtility.WorldToScreenPoint(null,
                    rect.TransformPoint(new Vector3(rect.rect.center.x, rect.rect.yMax + 10f, 0f)));
                Assert.That(graphic.raycastTarget, Is.True);
                Assert.That(RectTransformUtility.RectangleContainsScreenPoint(rect, point), Is.False);
                Assert.That(RectTransformUtility.RectangleContainsScreenPoint(rect, point, null,
                    graphic.raycastPadding), Is.True, button.name);
            }
        }
        finally
        {
            uiSingleton.SetValue(null, oldUI);
            walletSingleton.SetValue(null, oldWallet);
            Object.Destroy(hitTestCanvas);
            Object.Destroy(root);
        }
        yield return null;
    }

    private static void CheckSeedImage(Component view, Sprite bag, Sprite crop)
    {
        var image = (Image)Field(view.GetType(), "productImage").GetValue(view);
        var label = (Image)Field(view.GetType(), "_cropBadge").GetValue(view);
        Assert.That(image.sprite, Is.EqualTo(bag));
        Assert.That(label.sprite, Is.EqualTo(crop));
        Assert.That(label.gameObject.activeSelf, Is.True);
        Assert.That(label.raycastTarget, Is.False);
    }

    private static string ReadShopText(Component view, string field)
    {
        var label = Field(view.GetType(), field).GetValue(view);
        return (string)label.GetType().GetProperty("text").GetValue(label);
    }

    [UnityTest]
    public IEnumerator QuestRewardWaitsForClaimAndCannotBeClaimedTwice()
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
            "Assets/Content/Prefabs/Managers/Scene Transition Manager.prefab");
        Assert.That(prefab, Is.Not.Null);
        var root = new GameObject("Isolated quest reward test");
        root.SetActive(false);
        var fixture = Object.Instantiate(prefab, root.transform);
        var managerType = GameType("QuestManager");
        var manager = fixture.GetComponentInChildren(managerType, true);
        var ui = (Component)Field(managerType, "questUIManager").GetValue(manager);
        var walletType = GameType("CurrencyManager");
        var wallet = root.AddComponent(walletType);
        var questSingleton = Field(managerType.BaseType, "instance");
        var walletSingleton = Field(walletType.BaseType, "instance");
        var previousManager = questSingleton.GetValue(null);
        var previousWallet = walletSingleton.GetValue(null);
        var questType = GameType("Quest");
        var quests = (IList)Field(managerType, "quests").GetValue(manager);
        var firstQuest = quests[0];
        var questNames = quests.Cast<object>().Select(quest => (string)Field(questType, "questName").GetValue(quest));
        var keys = questNames.SelectMany(name => new[] { name + "_progress", name + "_reward" })
            .Concat(new[] { "Sunvale.GoldBalance", "Sunvale.SaleExperience", "Sunvale.ResetQuestProgress",
                "Sunvale.ManualQuestRewards" }).ToArray();
        var savedValues = keys.ToDictionary(key => key,
            key => PlayerPrefs.HasKey(key) ? (int?)PlayerPrefs.GetInt(key) : null);
        try
        {
            foreach (string key in keys)
                PlayerPrefs.DeleteKey(key);
            questSingleton.SetValue(null, manager);
            walletSingleton.SetValue(null, wallet);
            const int initialGold = 1000;
            Field(walletType, "currentBalance").SetValue(wallet, initialGold);
            ui.GetType().GetMethod("Awake", Member).Invoke(ui, null);
            var load = managerType.GetMethod("LoadProgress", Member);
            load.Invoke(manager, null);

            int goldReward = (int)Field(questType, "goldReward").GetValue(firstQuest);
            int xpReward = (int)Field(questType, "experienceReward").GetValue(firstQuest);
            Assert.That(goldReward, Is.Positive);
            Assert.That(xpReward, Is.Positive);
            string title = (string)Field(questType, "questName").GetValue(firstQuest);
            var row = (RectTransform)ui.GetType().GetMethod("FindQuestRow", Member).Invoke(ui, new object[] { title });
            var progress = managerType.GetMethod("UpdateQuestProgress", Member);
            progress.Invoke(manager, new object[] { "Carrot", 19, true });
            Assert.That(PlayerPrefs.GetInt(title + "_progress"), Is.EqualTo(19));
            var seed = AssetDatabase.LoadAssetAtPath<ScriptableObject>(
                "Assets/Content/Items/Items/Seeds/Carrot Seed.asset");
            var cropPrefab = (Component)Field(seed.GetType(), "cropPrefab").GetValue(seed);
            var carrot = Object.Instantiate(cropPrefab, root.transform);
            var cropType = carrot.GetType();
            cropType.GetMethod("Initialize").Invoke(carrot, new object[] { seed, root.transform });
            cropType.GetMethod("Harvest", Member).Invoke(carrot, null);
            Assert.That(PlayerPrefs.GetInt(title + "_progress"), Is.EqualTo(20));
            yield return null;

            var card = (RectTransform)Field(ui.GetType(), "missionCard").GetValue(ui);
            var badge = card.Find("Unclaimed Reward Count");
            Assert.That(badge, Is.Not.Null);
            Assert.That(badge.gameObject.activeSelf, Is.True);
            var badgeLabel = badge.Find("Label").GetComponent("TextMeshProUGUI");
            Assert.That(badgeLabel.GetType().GetProperty("text").GetValue(badgeLabel), Is.EqualTo("1"));
            var claim = row.Find("Claim Reward");
            Assert.That(claim, Is.Not.Null);
            Assert.That(claim.gameObject.activeSelf, Is.True);
            var button = claim.GetComponent("Button");
            var onClick = (UnityEngine.Events.UnityEvent)button.GetType().GetProperty("onClick").GetValue(button);

            var getGold = walletType.GetMethod("GetBalance");
            var getXp = managerType.GetProperty("EarnedExperience");
            Assert.That(getGold.Invoke(wallet, null), Is.EqualTo(initialGold));
            Assert.That(getXp.GetValue(manager), Is.EqualTo(0));
            onClick.Invoke();
            Assert.That(getGold.Invoke(wallet, null), Is.EqualTo(initialGold + goldReward));
            Assert.That(getXp.GetValue(manager), Is.EqualTo(xpReward));
            Assert.That(claim.gameObject.activeSelf, Is.False);
            Assert.That(badge.gameObject.activeSelf, Is.False);

            load.Invoke(manager, null);
            onClick.Invoke();
            Assert.That(getGold.Invoke(wallet, null), Is.EqualTo(initialGold + goldReward));
            Assert.That(getXp.GetValue(manager), Is.EqualTo(xpReward));
        }
        finally
        {
            questSingleton.SetValue(null, previousManager);
            walletSingleton.SetValue(null, previousWallet);
            foreach (var entry in savedValues)
            {
                if (entry.Value.HasValue)
                    PlayerPrefs.SetInt(entry.Key, entry.Value.Value);
                else
                    PlayerPrefs.DeleteKey(entry.Key);
            }
            PlayerPrefs.Save();
            Object.Destroy(root);
        }
    }

    [UnityTearDown]
    public IEnumerator WaitForFixtureUnload()
    {
        if (pendingFixtureUnload != null)
            yield return pendingFixtureUnload;
        pendingFixtureUnload = null;
    }

    private static IEnumerator RunTutorialChecks(bool atHome, bool endToEnd = false, bool completedTutorial = false,
        bool checkTrading = false)
    {
        var previous = SceneManager.GetActiveScene();
        var scene = SceneManager.CreateScene(atHome ? "Home" : "Farm");
        Assert.That(SceneManager.SetActiveScene(scene));
        var root = new GameObject("Isolated Farm Advisor fixture");
        SceneManager.MoveGameObjectToScene(root, scene);
        var managers = new GameObject("Managers");
        managers.transform.SetParent(root.transform);
        managers.SetActive(false);
        var save = managers.AddComponent(GameType("GameSave.GameSaveManager"));
        var inventory = managers.AddComponent(GameType("Inventory.InventoryManager"));
        var ui = managers.AddComponent(GameType("GameUIManager"));
        var singletons = new[] { save, inventory, ui }
            .Select(manager => Field(manager.GetType().BaseType, "instance")).ToArray();
        Assert.That(singletons.Select(field => field.GetValue(null)), Is.All.Null);
        singletons[0].SetValue(null, save);
        singletons[1].SetValue(null, inventory);
        singletons[2].SetValue(null, ui);
        var progress = save.GetType().GetProperty("FarmTutorialProgress");
        if (atHome)
            save.GetType().GetMethod("BeginHomeStarterTutorial").Invoke(save, null);
        else
            progress.SetValue(save, Enum.Parse(progress.PropertyType, completedTutorial ? "Complete" : "Plant"));

        var bag = new GameObject("BagPanel", typeof(RectTransform));
        bag.transform.SetParent(root.transform);
        Field(ui.GetType(), "bagPanel").SetValue(ui, bag.transform);
        var seed = ScriptableObject.CreateInstance(GameType("Inventory.ItemData"));
        Field(seed.GetType(), "id").SetValue(seed, 200);
        var slotType = GameType("Inventory.ItemSlot");
        var seedSlot = Activator.CreateInstance(slotType, seed, 1);
        var held = Field(inventory.GetType(), "_holdingItemSlot");

        var canvas = new GameObject("Canvas", typeof(Canvas));
        canvas.transform.SetParent(root.transform);
        canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        var chat = canvas.AddComponent(GameType("FarmAdvisorChat"));
        var type = chat.GetType();
        var view = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Content/Prefabs/Farm Advisor Chat.prefab")
            .GetComponent(GameType("FarmAdvisorChatView"));
        Field(type, "_viewPrefab").SetValue(chat, view);
        type.GetMethod("CreateView", Member).Invoke(chat, new object[] { canvas.transform });
        Field(type, "_answers").SetValue(chat, Activator.CreateInstance(GameType("FarmAdvisorAnswers")));
        ((RectTransform)Field(type, "_overlay").GetValue(chat)).gameObject.SetActive(true);
        var transcript = (IList)Field(type, "_messages").GetValue(chat);
        var nextStep = GameType("FarmAdvisorAnswers").GetMethod("NextStep", Member, null,
            new[] { typeof(string), typeof(string).MakeByRefType() }, null);

        try
        {
            if (checkTrading)
            {
                var check = CheckTradingAndHistory(chat, inventory, transcript, scene);
                try
                {
                    while (check.MoveNext())
                        yield return check.Current;
                }
                finally
                {
                    (check as IDisposable)?.Dispose();
                }
                yield break;
            }

            if (completedTutorial)
            {
                CheckTrackedQuest(chat, managers, transcript);
                yield break;
            }

            if (endToEnd)
            {
                yield return RunChatScenarios(chat, (open, holding) =>
                {
                    bag.SetActive(open);
                    held.SetValue(inventory, holding ? seedSlot : null);
                });
                yield break;
            }

            var cases = atHome ? new (string Name, bool Open, bool Held, int Collected, string En, string Vi)[]
            {
                ("home_hoe", false, false, 0, "Follow the yellow arrow and use the hand button to pick up the hoe.", "Theo mũi tên vàng và bấm nút bàn tay để nhặt cuốc."),
                ("home_can", false, false, 1, "Follow the yellow arrow and use the hand button to pick up the watering can.", "Theo mũi tên vàng và bấm nút bàn tay để nhặt bình tưới."),
                ("home_exit", false, false, 3, "Take the exit from your house to reach the farm.", "Ra khỏi nhà qua cổng để tới Farm.")
            }
            : new (string Name, bool Open, bool Held, int Collected, string En, string Vi)[]
            {
                ("open_bag", false, false, 0, "Tap the backpack icon to open your bag.", "Bấm biểu tượng ba lô để mở túi."),
                ("equip_seed", true, false, 0, "Tap the highlighted carrot seed slot to equip it.", "Chạm ô hạt cà rốt đang sáng để cầm hạt."),
                ("close_bag", true, true, 0, "Tap X to close your bag.", "Bấm X để đóng túi."),
                ("sow", false, true, 0, "Aim at the marked plot and tap the tool button to sow the carrot seed.", "Nhắm ô đất đánh dấu rồi bấm nút công cụ để gieo hạt cà rốt.")
            };
            foreach (var c in cases)
            {
                if (c.Collected != 0)
                    save.GetType().GetMethod("MarkHomeStarterToolCollected").Invoke(save, new object[] { c.Collected });
                bag.SetActive(c.Open);
                held.SetValue(inventory, c.Held ? seedSlot : null);
                foreach (var language in new[]
                {
                    (Question: atHome ? "What should I do now?" : "What do I do next?", Expected: c.En),
                    (Question: "Bây giờ cần làm gì?", Expected: c.Vi)
                })
                {
                    string expectedFirst = (string)nextStep.Invoke(null, new object[] { language.Question, null });
                    type.GetMethod("Send", Member).Invoke(chat, new object[] { language.Question, null });
                    var pending = transcript[transcript.Count - 1];
                    string firstReply = (string)pending.GetType().GetField("Item2").GetValue(pending);
                    Assert.That(firstReply, Is.EqualTo(expectedFirst), $"{c.Name}: expected the Unity instruction before inference");
                    float timeout = Time.realtimeSinceStartup + 60;
                    while ((bool)Field(type, "_generating").GetValue(chat) && Time.realtimeSinceStartup < timeout)
                        yield return null;
                    Assert.That((bool)Field(type, "_generating").GetValue(chat), Is.False, c.Name);
                    var last = transcript[transcript.Count - 1];
                    string reply = (string)last.GetType().GetField("Item2").GetValue(last);
                    Debug.Log($"[Farm Advisor Play Mode] {c.Name} | {language.Question} | {reply}");
                    if (c.Name == "home_exit" && language.Question == "Bây giờ cần làm gì?")
                        Assert.That(reply, Is.EqualTo(language.Expected).Or.EqualTo("Ra khỏi nhà qua cổng."));
                    else
                        Assert.That(reply, Is.EqualTo(language.Expected), $"{c.Name}: expected the LoRA rewrite, not the Unity fallback");
                }
            }
        }
        finally
        {
            foreach (var field in singletons) field.SetValue(null, null);
            Object.Destroy(root);
            Object.Destroy(seed);
            SceneManager.SetActiveScene(previous);
            if (scene.isLoaded)
                pendingFixtureUnload = SceneManager.UnloadSceneAsync(scene);
        }
    }

    private static IEnumerator CheckTradingAndHistory(Component chat, Component inventory, IList transcript, Scene farm)
    {
        var chatType = chat.GetType();
        var send = chatType.GetMethod("Send", Member);
        var endScene = chatType.GetMethod("EndScene", Member);
        var overlay = (RectTransform)Field(chatType, "_overlay").GetValue(chat);
        var slots = Field(inventory.GetType(), "_itemSlots");
        var slotType = GameType("Inventory.ItemSlot");
        var produce = ScriptableObject.CreateInstance(GameType("Inventory.ItemData"));
        var seed = ScriptableObject.CreateInstance(GameType("Inventory.SeedData"));
        var wallet = inventory.gameObject.AddComponent(GameType("CurrencyManager"));
        var walletSingleton = Field(wallet.GetType().BaseType, "instance");
        var previousWallet = walletSingleton.GetValue(null);
        Field(wallet.GetType(), "currentBalance").SetValue(wallet, 1000);
        walletSingleton.SetValue(null, wallet);
        var itemType = Field(produce.GetType(), "type");
        itemType.SetValue(produce, Enum.Parse(itemType.FieldType, "HarvestItem"));
        string route = null;
        Field(chatType, "ObserveReplyForTest").SetValue(chat,
            (Action<string, string, string, string>)((_, _, observedRoute, _) => route = observedRoute));

        try
        {
            foreach (bool hasProduce in new[] { false, true })
            {
                var bag = Array.CreateInstance(slotType, 2);
                if (hasProduce)
                {
                    bag.SetValue(Activator.CreateInstance(slotType, produce, 1), 0);
                    bag.SetValue(Activator.CreateInstance(slotType, seed, 1), 1);
                }
                slots.SetValue(inventory, bag);
                if (SceneManager.GetActiveScene() != farm)
                    Assert.That(SceneManager.SetActiveScene(farm), $"Fixture scene {farm.handle} is loaded: {farm.isLoaded}");
                Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo("Farm"));
                const string question = "What should I do now?";
                route = null;
                send.Invoke(chat, new object[] { question, null });
                float timeout = Time.realtimeSinceStartup + 60;
                while ((bool)Field(chatType, "_generating").GetValue(chat) && Time.realtimeSinceStartup < timeout)
                    yield return null;
                var last = transcript[transcript.Count - 1];
                string reply = (string)last.GetType().GetField("Item2").GetValue(last);
                Debug.Log($"[Farm Advisor Trade] {(hasProduce ? "sell" : "buy")} | {reply}");
                Assert.That(route, Is.EqualTo("Trade"), reply);
                Assert.That(reply, Does.Contain(hasProduce ? "sell section" : "buy it"));
            }

            Assert.That(transcript.Count, Is.EqualTo(2));
            endScene.Invoke(chat, new object[] { true });
            Assert.That(transcript.Count, Is.EqualTo(2));
            Assert.That(overlay.gameObject.activeSelf, Is.False);
            endScene.Invoke(chat, new object[] { false });
            Assert.That(transcript.Count, Is.Zero);
        }
        finally
        {
            walletSingleton.SetValue(null, previousWallet);
            Object.Destroy(produce);
            Object.Destroy(seed);
        }
    }

    private static void CheckTrackedQuest(Component chat, GameObject managers, IList transcript)
    {
        var manager = managers.AddComponent(GameType("QuestManager"));
        var managerType = manager.GetType();
        var singleton = Field(managerType.BaseType, "instance");
        Assert.That(singleton.GetValue(null), Is.Null);
        var questType = GameType("Quest");
        var requirementType = GameType("ItemRequirement");
        var quest = Activator.CreateInstance(questType);
        var requirement = Activator.CreateInstance(requirementType);
        string title = "Harvest 20 Carrots – " + Guid.NewGuid().ToString("N");
        string key = title + "_progress";
        Field(questType, "questName").SetValue(quest, title);
        Field(requirementType, "requiredAmount").SetValue(requirement, 20);
        var field = Field(questType, "requiredItems");
        var requirements = (IList)Activator.CreateInstance(field.FieldType);
        requirements.Add(requirement);
        field.SetValue(quest, requirements);
        var quests = (IList)Field(managerType, "quests").GetValue(manager);
        quests.Add(quest);
        singleton.SetValue(null, manager);
        try
        {
            var send = chat.GetType().GetMethod("Send", Member);
            foreach (var (question, progress) in new[]
            {
                ("What should I do now?", 0),
                ("Bây giờ cần làm gì?", 7)
            })
            {
                PlayerPrefs.SetInt(key, progress);
                send.Invoke(chat, new object[] { question, null });
                var answer = transcript[transcript.Count - 1];
                string reply = (string)answer.GetType().GetField("Item2").GetValue(answer);
                Assert.That(reply, Does.Contain(title).And.Contain($"{progress}/20"));
            }
            quests.Clear();
            send.Invoke(chat, new object[] { "What should I do now?", null });
            var last = transcript[transcript.Count - 1];
            Assert.That(last.GetType().GetField("Item2").GetValue(last), Does.Contain("Check your quests"));
        }
        finally
        {
            PlayerPrefs.DeleteKey(key);
            singleton.SetValue(null, null);
        }
    }

    private static IEnumerator RunChatScenarios(Component chat, Action<bool, bool> setState)
    {
        var cases = new (string Id, string Question, bool Open, bool Held, string Expected, bool Continue)[]
        {
            ("intent-01", "Rồi sao?", false, false, "open", false),
            ("intent-02", "Nói lại được không?", false, false, "open", false),
            ("intent-03", "Tôi muốn tiếp tục.", false, false, "open", false),
            ("intent-04", "what now?", false, false, "open", false),
            ("intent-05", "Mình chưa hiểu bước này.", false, false, "open", false),
            ("intent-06", "Bây giờ cần làm gì?", false, false, "open", false),
            ("state-01", "Tôi chọn hạt rồi, bấm đâu?", true, true, "close", false),
            ("state-02", "Tôi chọn hạt rồi, bấm đâu?", false, true, "sow", false),
            ("state-03", "What should I do now?", true, true, "close", false),
            ("state-04", "What should I do now?", false, true, "sow", false),
            ("state-05", "Buoc tiep theo la gi", true, false, "equip", false),
            ("state-06", "Buoc tiep theo la gi", false, false, "open", false),
            ("state-07", "Túi đã mở, mình chọn ô hạt nào?", true, false, "equip", false),
            ("state-08", "da cam hat roi thi lam gi tiep", true, true, "close", false),
            ("context-01", "Tôi phải làm gì tiếp?", false, false, "open", false),
            ("context-02", "Rồi sao?", true, false, "equip", true),
            ("context-03", "Tôi phải làm gì tiếp?", false, false, "open", false),
            ("context-04", "Rồi sao?", false, false, "open", true),
            ("context-05", "What should I do now?", true, true, "close", false),
            ("context-06", "Can you repeat that?", false, true, "sow", true),
            ("topic-01", "Làm sao câu cá?", true, true, "fishing", false),
            ("topic-02", "I want to ask about fishing.", false, true, "fishing", false),
            ("topic-03", "Tôi không muốn làm nhiệm vụ này nữa.", false, false, "quit", false),
            ("topic-04", "Nút cài đặt nằm ở đâu?", true, true, "settings", false)
        };

        var type = chat.GetType();
        var transcript = (IList)Field(type, "_messages").GetValue(chat);
        var input = Field(type, "_input").GetValue(chat);
        var setInput = input.GetType().GetMethod("SetTextWithoutNotify");
        var view = Field(type, "_view").GetValue(chat);
        var button = view.GetType().GetProperty("SendButton").GetValue(view);
        var click = button.GetType().GetProperty("onClick").GetValue(button);
        var invokeClick = click.GetType().GetMethod("Invoke");
        var normalize = GameType("FarmAdvisorAnswers").GetMethod("NormalizeQuestion", Member);
        var failures = new List<string>();

        string category = null, instruction = null, route = null, raw = null;
        Field(type, "ObserveReplyForTest").SetValue(chat,
            (Action<string, string, string, string>)((c, i, r, text) =>
            {
                category = c;
                instruction = i;
                route = r;
                raw = text;
            }));

        foreach (var c in cases)
        {
            if (!c.Continue)
            {
                transcript.Clear();
                Field(type, "_locationTopic").SetValue(chat, null);
                Field(type, "_lastReplyWasTutorial").SetValue(chat, false);
            }
            category = instruction = route = raw = null;
            setState(c.Open, c.Held);
            setInput.Invoke(input, new object[] { c.Question });
            invokeClick.Invoke(click, null);
            float timeout = Time.realtimeSinceStartup + 60;
            while ((bool)Field(type, "_generating").GetValue(chat) && Time.realtimeSinceStartup < timeout)
                yield return null;
            Assert.That((bool)Field(type, "_generating").GetValue(chat), Is.False, c.Id);

            var last = transcript[transcript.Count - 1];
            string reply = (string)last.GetType().GetField("Item2").GetValue(last);
            string normalizedReply = (string)normalize.Invoke(null, new object[] { reply });
            string normalizedInstruction = (string)normalize.Invoke(null, new object[] { instruction ?? "" });
            bool tutorial = c.Expected == "open" || c.Expected == "equip" || c.Expected == "close" || c.Expected == "sow";
            string issue = null;
            if (route == null)
                issue = "no-observation";
            else if ((tutorial && route != "Farm") || (!tutorial && instruction != null))
                issue = "routing";
            else if (tutorial && !MatchesAction(c.Expected, normalizedInstruction))
                issue = "state";
            else if (!MatchesAction(c.Expected, normalizedReply))
                issue = tutorial ? "displayed-reply" : "topic-reply";
            if (issue != null)
                failures.Add($"{c.Id}={issue}");

            Debug.Log("[Farm Advisor E2E] " + string.Join("\t", new[]
            {
                c.Id, c.Open.ToString(), c.Held.ToString(), c.Question, c.Expected, issue ?? "pass",
                category ?? "", route ?? "", Clean(instruction), Clean(raw), Clean(reply)
            }));
        }
        Assert.That(failures, Is.Empty, "Failed scenarios: " + string.Join(", ", failures));
    }

    private static string Clean(string value) => Regex.Replace(value ?? "", @"[\t\r\n]+", " ");

    private static bool MatchesAction(string action, string reply)
    {
        string regex = action switch
        {
            "open" => @"\b(open|mo)\b.*\b(bag|backpack|tui|ba lo)\b|\bba lo\b.*\bmo tui\b",
            "equip" => @"\b(tap|select|equip|chon|cham|bam)\b.*\b(seed|hat)\b",
            "close" => @"\b(close|dong)\b.*\b(bag|tui)\b",
            "sow" => @"(tool button|nut cong cu).*(plant|sow|gieo)|(plant|sow|gieo).*(tool button|nut cong cu)",
            "settings" => @"(banh rang|gear).*(setting|cai dat)",
            "fishing" => @"(khong co thong tin|chua co thong tin|chua ho tro|khong the huong dan|not have that information|don't know|don't have .*information|what (?:would you like|do you want) to know.*fishing|ban muon hoi gi ve cau ca)",
            "quit" => @"(dung|bo qua|huy|khong the|khong ho tro|skip|stop|cannot|can't)",
            _ => throw new ArgumentOutOfRangeException(nameof(action))
        };
        return Regex.IsMatch(reply, regex, RegexOptions.IgnoreCase);
    }
}
#endif
