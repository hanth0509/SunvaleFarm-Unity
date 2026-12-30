"""Build supervised Qwen examples and a separate tutorial comparison set."""
import json
import re
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
sys.path.insert(0, str(ROOT))
from train import load_examples, tokens, LABELS, UNSUPPORTED

SYSTEM = ("You are Sunvale Farm Advisor. Answer in the question's language, in one or two short sentences. "
          "Use only the supplied game facts. For the tutorial, give the immediate action for the current state.")
# Each row describes one possible save/UI state, followed by its next action in EN and VI.
STATES = [
    ("home_hoe", "Home; starter active; hoe and watering can not collected", "Follow the yellow arrow and tap the hand button to pick up the hoe.", "Đi theo mũi tên vàng và bấm nút bàn tay để nhặt cuốc."),
    ("home_can", "Home; starter active; hoe collected; watering can not collected", "Follow the yellow arrow and tap the hand button to pick up the watering can.", "Đi theo mũi tên vàng và bấm nút bàn tay để nhặt bình tưới."),
    ("home_exit", "Home; hoe and watering can collected", "Go through the exit to reach the farm.", "Đi qua cổng ra khỏi nhà để tới Farm."),
    ("equip_hoe", "Farm; tutorial Hoe; holding nothing; bag closed", "Open the bag and equip the hoe.", "Mở túi và chọn cuốc để cầm."),
    ("till", "Farm; tutorial Hoe; holding hoe; bag closed", "Follow the arrow and use the tool button to till the marked plot.", "Đi theo mũi tên rồi bấm nút công cụ để cuốc ô đất đánh dấu."),
    ("seed_space", "Farm; tutorial GiveSeed; bag full", "Free one bag slot to receive the tutorial carrot seed.", "Chừa một ô trống trong túi để nhận hạt cà rốt."),
    ("open_bag", "Farm; tutorial Plant; carrot seed in bag; not equipped; bag closed", "Open the bag to find the carrot seed.", "Mở túi để tìm hạt cà rốt."),
    ("equip_seed", "Farm; tutorial Plant; carrot seed in bag; not equipped; bag open", "Tap the highlighted carrot seed to equip it.", "Bấm ô hạt cà rốt đang sáng để cầm hạt."),
    ("close_bag", "Farm; tutorial Plant; holding carrot seed; bag open", "Close the bag and return to the marked plot.", "Đóng túi rồi quay lại ô đất đánh dấu."),
    ("sow", "Farm; tutorial Plant; holding carrot seed; bag closed", "Aim at the marked plot and tap the tool button to sow the carrot seed.", "Nhắm ô đất đánh dấu và bấm nút công cụ để gieo hạt cà rốt."),
    ("equip_can", "Farm; tutorial Water; watering can in bag; not equipped", "Open the bag and equip the watering can.", "Mở túi và chọn bình tưới để cầm."),
    ("water", "Farm; tutorial Water; holding watering can", "Aim at the marked plot and tap the tool button to water it.", "Nhắm ô đất đánh dấu rồi bấm nút công cụ để tưới."),
    ("complete", "Farm; starter tutorial complete", "Open the quest list to find a new goal.", "Mở danh sách nhiệm vụ để tìm mục tiêu mới."),
]
HELP = {
    "hoe": ("The starter hoe is in Home. Follow its arrow to pick it up with the hand button. To till on Farm, equip it and tap the tool button on untilled soil.", "Cuốc đầu game ở Home. Theo mũi tên và bấm nút bàn tay để nhặt. Ở Farm, cầm cuốc rồi bấm nút công cụ trên ô đất chưa cuốc."),
    "plant": ("Till the plot first. Equip a carrot seed from the bag, close the bag, then tap the tool button on the tilled plot.", "Cuốc đất trước. Chọn hạt cà rốt trong túi, đóng túi rồi bấm nút công cụ trên ô đất đã cuốc."),
    "water": ("Pick up the starter watering can in Home using the hand button. Equip it from the bag and use the tool button on the planted plot.", "Nhặt bình tưới ở Home bằng nút bàn tay. Chọn bình tưới trong túi rồi bấm nút công cụ trên ô đất đã gieo."),
    "shop": ("On Farm, approach the shopkeeper at the produce stall and tap the hand button. Select a seed in the shop to see its price.", "Ở Farm, đến gần người bán cạnh quầy nông sản rồi bấm nút bàn tay. Chọn hạt giống trong cửa hàng để xem giá."),
    "land": ("Reach level 3 and save 1,000 gold. Approach the expansion sign on Farm and tap the hand button.", "Lên cấp 3 và có đủ 1.000 vàng. Đến gần biển mở rộng đất ở Farm và bấm nút bàn tay."),
    "bag": ("Tap the backpack icon on the left. Tap an item slot to equip it and use X to close the bag.", "Bấm biểu tượng ba lô bên trái. Chọn ô vật phẩm để cầm rồi bấm X để đóng túi."),
    "harvest": ("Wait until the crop is ripe. Aim at it and tap the hand button to harvest.", "Chờ cây chín, nhắm vào cây rồi bấm nút bàn tay để thu hoạch."),
    "gold": ("Sell harvested crops to the farm shopkeeper or complete quests and claim their rewards.", "Bán nông sản cho người bán ở Farm hoặc hoàn thành nhiệm vụ và nhận thưởng."),
    "level": ("Earn experience by completing quests and selling crops. Check My Info for your level and progress.", "Hoàn thành nhiệm vụ và bán nông sản để nhận kinh nghiệm. Xem cấp và tiến độ trong My Info."),
}
PAIRS = [
    ("At this point, which action advances the walkthrough?", False),
    ("Could you tell me the immediate action for my current progress?", False),
    ("Theo tiến độ của tôi lúc này, thao tác kế tiếp là gì?", True),
    ("Chỉ tôi đúng thao tác phải thực hiện ở trạng thái hiện tại với.", True),
]

def vietnamese(question):
    return bool(re.search(r"[à-ỹđ]", question.lower()) or tokens(question) & set(
        "toi minh bay gio nen lam cach nao dau cuoc tuoi hat cay tui dat vang tiep ban mua nhiem".split()))


def row(question, label, state, answer, facts):
    return dict(intent=label, state=state, messages=[
        {"role": "system", "content": SYSTEM},
        {"role": "user", "content": f"Game facts:\n{facts}\n\nQuestion: {question}"},
        {"role": "assistant", "content": answer},
    ])


def tutorial(question, vietnamese_answer, state):
    name, facts, english, vi = state
    return row(question, "next", name, vi if vietnamese_answer else english, facts)


def write_rows(path, rows):
    path.write_text("".join(json.dumps(x, ensure_ascii=False) + "\n" for x in rows), encoding="utf-8")


def main(output):
    questions = load_examples(ROOT / "examples.tsv", LABELS)
    reserved = load_examples(ROOT / "evaluation.tsv", LABELS | {UNSUPPORTED})
    existing = {frozenset(tokens(question)) for _, question in questions + reserved}
    assert all(frozenset(tokens(question)) not in existing for question, _ in PAIRS)
    by_id = {state[0]: state for state in STATES}
    rows = []
    for i, (intent, question) in enumerate(questions):
        vi = vietnamese(question)
        if intent == "next":
            words = tokens(question)
            if {"first", "start", "arrived", "begin", "starting"} & words or re.search(
                r"\b(moi vao|bat dau|dau tien)\b", " ".join(re.findall(r"[a-z]+", train_normalized(question)))
            ):
                state = by_id["home_hoe"]
            else:
                state = STATES[i % len(STATES)]
            rows.append(tutorial(question, vi, state))
        else:
            english, translation = HELP[intent]
            rows.append(row(question, intent, "normal_play", translation if vi else english,
                            "Normal gameplay. " + english))
    for question, vi in [
        ("What should I do next?", False), ("Bây giờ mình nên làm gì?", True),
        ("Which action should I take next?", False), ("Tiếp theo mình làm gì đây?", True),
    ]:
        rows.extend(tutorial(question, vi, state) for state in STATES)
    comparison = [tutorial(question, vi, state) for question, vi in PAIRS for state in STATES]
    output.mkdir(parents=True, exist_ok=True)
    write_rows(output / "train.jsonl", rows)
    write_rows(output / "tutorial_test.jsonl", comparison)
    print(f"{len(questions)} source questions, {len(rows)} training rows, {len(comparison)} evaluation rows.")


def train_normalized(text):
    import unicodedata
    return "".join(c for c in unicodedata.normalize("NFD", text.lower().replace("đ", "d"))
                   if not unicodedata.combining(c))


if __name__ == "__main__":
    main(Path(sys.argv[1]))
