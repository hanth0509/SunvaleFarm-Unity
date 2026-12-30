"""Build grounded sale and seed-purchase prompts using Unity's approved wording."""
import re
from pathlib import Path

from build_planting_dataset import ROOT, TRAIN, dataset, tokens, write_rows

TRADE = {
    "buy": [
        ("How do I buy more carrot seeds?", False),
        ("I ran out of seeds. How do I get more?", False),
        ("Where can I purchase a seed at the farm?", False),
        ("How do I check the price before I buy a seed?", False),
        ("Which button opens the shop to buy seeds?", False),
        ("I have gold and need more seeds.", False),
        ("Mua thêm hạt cà rốt ở đâu?", True),
        ("Mình hết hạt giống, mua sao vậy?", True),
        ("Bấm nút nào để mở cửa hàng mua hạt?", True),
        ("Xem giá hạt giống trước khi mua bằng cách nào?", True),
        ("toi co vang roi, mua hat giong cho nao", True),
        ("minh het hat, gio ra dau mua them", True),
    ],
    "sell": [
        ("How can I sell these crops?", False),
        ("Where can I sell the produce in my backpack?", False),
        ("How do I turn my harvest into gold?", False),
        ("Who buys carrots at the farm?", False),
        ("What do I press at the stall to sell a crop?", False),
        ("I just harvested vegetables and want to sell them.", False),
        ("Bán nông sản trong túi bằng cách nào?", True),
        ("Tôi vừa thu hoạch cà rốt, đem bán chỗ nào?", True),
        ("Bấm nút nào ở quầy để bán rau?", True),
        ("Hướng dẫn mình đổi nông sản thành vàng với.", True),
        ("rau thu hoach roi thi ban o dau", True),
        ("minh muon ban nong san trong tui", True),
    ],
}
TEST = {
    "buy": [
        ("I need to restock my seed supply. Which vendor interaction starts that?", False),
        ("Tell me where to see the gold cost of a replacement seed packet.", False),
        ("Làm sao mở giao diện giao dịch để chọn mua gói giống mới?", True),
        ("can lay them hat trong vu tiep theo thi mo quay bang nut gi", True),
        ("What should I do now?", False),
        ("Bây giờ cần làm gì?", True),
    ],
    "sell": [
        ("My backpack contains ripe vegetables. How can I trade them for money?", False),
        ("Which option do I use to sell the harvested items at the produce stall?", False),
        ("Túi đang có rau đã thu hoạch, vào mục nào ở quầy để bán?", True),
        ("doi rau vua nhat thanh vang thi thao tac cho nao", True),
        ("What should I do now?", False),
        ("Bây giờ cần làm gì?", True),
    ],
}


def main():
    source = (ROOT.parents[1] / "Assets/Scripts/UI/FarmAdvisorTrade.cs").read_text(encoding="utf-8-sig")
    method = source.split(" Describe(Action action, bool vietnamese)", 1)[1].split("return action switch", 1)[0]
    pairs = re.findall(r'\("([^"]+)",\s*"([^"]+)"\)', method)
    assert len(pairs) == 4
    actions = {"buy": pairs[:2], "sell": pairs[2:]}
    # The short baseline regression is kept for the real Unity question, while
    # the other eight probes use new phrasings.
    shared = {frozenset(tokens(q)) for q, _ in TRAIN}
    assert all(frozenset(tokens(q)) not in shared | {frozenset(tokens(t)) for t, _ in TRADE[state]}
               for state, questions in TEST.items() for q, _ in questions[:-2])
    training = list(dataset(TRAIN, actions))
    training += [row for state, questions in TRADE.items()
                 for row in dataset(questions, {state: actions[state]})]
    test = [row for state, questions in TEST.items()
            for row in dataset(questions, {state: actions[state]})]
    output = Path(__file__).parent / "trade"
    output.mkdir(exist_ok=True)
    write_rows(output / "train.jsonl", training)
    write_rows(output / "tutorial_test.jsonl", test)
    print(f"{len(training)} training prompts and {len(test)} test prompts.")


if __name__ == "__main__":
    main()
