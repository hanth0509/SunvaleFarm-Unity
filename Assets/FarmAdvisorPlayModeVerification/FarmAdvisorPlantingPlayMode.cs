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
