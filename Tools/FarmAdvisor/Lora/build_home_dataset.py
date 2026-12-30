"""Build Home tutorial rewrites with replay of the four Farm planting steps."""
import json
import re
from collections import defaultdict
from pathlib import Path

from build_planting_dataset import ROOT, TRAIN, dataset, write_rows

HERE = Path(__file__).parent
HOME = HERE / "home"
HOME_STATES = ["home_hoe_arrow", "home_can_arrow", "home_hoe", "home_can", "home_exit"]
HOME_TEST = [
    ("What should I press to continue from inside the house?", False),
    ("Tell me what the Home tutorial expects at this exact moment.", False),
    ("Đang ở trong nhà, bước đang chờ mình làm là gì vậy?", True),
    ("minh moi quay lai can nha, chi viec can lam ngay bay gio", True),
]


def main():
    source = (ROOT.parents[1] / "Assets/Scripts/UI/FarmAdvisorAnswers.cs").read_text(encoding="utf-8-sig")
    method = source.split(" HomeStep(\n", 1)[1].split("internal static (string Instruction, string Rewrite) PlantingStep", 1)[0]
    pairs = re.findall(r'\("([^"]+)",\s*"([^"]+)"\)', method)
    assert len(pairs) == 2 * len(HOME_STATES)
    actions = {state: pairs[i * 2:i * 2 + 2] for i, state in enumerate(HOME_STATES)}

    def read(file):
        return [json.loads(line) for line in file.read_text(encoding="utf-8").splitlines()]

    farm_data = HERE / "planting-expanded"
    farm_groups = defaultdict(list)
    for row in read(farm_data / "train.jsonl"):
        farm_groups[row["state"]].append(row)
    # Retain examples for both languages and all four Farm actions.
    replay = [row for group in farm_groups.values() for row in group[::8]]
    training = list(dataset(TRAIN, actions)) + replay
    home_test = list(dataset(HOME_TEST, actions))
    test = home_test + read(farm_data / "tutorial_test.jsonl")
    assert len(training) == 140 and len(test) == 52
    HOME.mkdir(exist_ok=True)
    write_rows(HOME / "train.jsonl", training)
    write_rows(HOME / "tutorial_test.jsonl", test)
    print(f"Training: {len(training) - len(replay)} Home and {len(replay)} Farm. Test: {len(test)}.")


if __name__ == "__main__":
    main()
