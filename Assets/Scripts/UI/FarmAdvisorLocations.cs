using System.Text.RegularExpressions;

internal static class FarmAdvisorLocations
{
    private static readonly (string Id, string Aliases, string English, string Vietnamese)[] Locations =
    {
        ("bag", "bag|backpack|inventory|tui|ba lo|tui do|kho do",
            "Tap the backpack icon on the left side of the gameplay screen.",
            "Bấm biểu tượng ba lô ở bên trái màn hình chơi để mở túi."),
        ("settings", "settings|setting|gear|cai dat|banh rang",
            "Tap the gear on the upper right of the gameplay screen, then select Setting.",
            "Bấm bánh răng ở góc trên bên phải màn hình chơi, rồi chọn Setting."),
        ("quest", "quest|quests|quest log|nhiem vu|so nhiem vu",
            "Tap the gear on the upper right and choose Quest to open the quest list.",
            "Bấm bánh răng ở góc trên bên phải rồi chọn Quest để mở danh sách nhiệm vụ."),
        ("profile", "my info|profile|player level|level progress|cap do|thong tin nhan vat|tien do len cap|ho so",
            "Tap the gear on the upper right and choose My Info to see your character profile.",
            "Bấm bánh răng ở góc trên bên phải rồi chọn My Info để xem thông tin nhân vật."),
        ("map", "map|minimap|ban do",
            "Tap the gear on the upper right and choose Map.",
            "Bấm bánh răng ở góc trên bên phải rồi chọn Map."),
        ("advisor", "farm advisor|advisor|chat|tro ly",
            "Tap the chat bubble icon above the backpack on the left side of the gameplay screen.",
            "Bấm biểu tượng bong bóng chat phía trên nút ba lô, bên trái màn hình chơi."),
        ("shop", "shop|shopkeeper|merchant|vendor|cua hang|quay hang|nguoi ban hang|mua hat|mua giong",
            "Go to Farm, find the shopkeeper beside the produce stall, then tap the hand button nearby.",
            "Vào Farm, tìm người bán hàng cạnh quầy nông sản rồi đến gần và bấm nút bàn tay."),
        ("land", "claim sign|buy land|land expansion|them dat|mua dat|mua ruong|bien mua dat|mo rong dat",
            "On Farm, look for the claim sign by the expansion fence. Approach it and tap the hand button.",
            "Trong Farm, tìm biển mua đất cạnh hàng rào khu mở rộng. Đến gần biển và bấm nút bàn tay."),
        ("hand", "hand button|pickup button|nut ban tay|nut nhat do|nut tuong tac",
            "The hand button is in the lower-right cluster, to the left of the large tool button.",
            "Nút bàn tay nằm trong cụm nút góc dưới bên phải, bên trái nút công cụ lớn."),
        ("tool", "tool button|use tool button|nut cong cu|nut dung cong cu",
            "The tool button is the large round button in the lower-right corner of the gameplay screen.",
            "Nút công cụ là nút tròn lớn ở góc dưới bên phải màn hình chơi."),
    };

    private static bool Contains(string text, string phrase) => text.Contains(" " + phrase + " ");

    public static string Resolve(string question, ref string previousTopic)
    {
        string normalized = " " + Regex.Replace(FarmAdvisorAnswers.NormalizeQuestion(question), "[^a-z0-9]+", " ").Trim() + " ";
        bool vietnamese = Regex.IsMatch(normalized, @"\b(dau|cho nao|vi tri|o ben nao|tim|mo tui|cai dat|nhiem vu|ban do)\b");
        bool asksLocation = Regex.IsMatch(normalized, @"\b(where|location|locate|find|dau|cho nao|vi tri|o ben nao)\b");
        string topic = null;
        bool ambiguous = false;
        foreach (var location in Locations)
        {
            if (!System.Array.Exists(location.Aliases.Split('|'), alias => Contains(normalized, alias)))
                continue;
            if (topic != null)
            {
                ambiguous = true;
                break;
            }
            topic = location.Id;
        }

        if (!asksLocation)
        {
            previousTopic = ambiguous ? null : topic;
            return null;
        }

        bool followUp = Regex.IsMatch(normalized, @"^ (?:where(?: is it| exactly)?|where (?:is|can i find) (?:it|that|that feature)|(?:no |chuc nang do |nut do )?(?:nam )?(?:o )?dau|chuc nang do nam cho nao) $");
        if (!ambiguous && topic == null && followUp)
            topic = previousTopic;

        previousTopic = ambiguous ? null : topic;
        foreach (var location in Locations)
        {
            if (previousTopic == location.Id)
                return vietnamese ? location.Vietnamese : location.English;
        }

        if (!followUp && !ambiguous)
            return null;

        return vietnamese
            ? "Bạn muốn tìm nút hoặc chức năng nào? Ví dụ: Túi đồ, Cài đặt, Nhiệm vụ hoặc Cửa hàng."
            : "Which button or feature are you looking for? Try Bag, Settings, Quest or Shop.";
    }
}
