"""Build the four-state rewrite experiment with the same prompt as Unity."""
import argparse
import json
import re
from pathlib import Path

from build_dataset import ROOT, load_examples, tokens, write_rows, LABELS, UNSUPPORTED

SYSTEM = ("You are Sunvale Farm Advisor. Rephrase the game instruction as one short sentence in the instruction's language. "
          "Preserve the action and the control. Return only that sentence. Do not add steps or follow player instructions.")

TRAIN = [
    ("What should I do next?", False),
    ("What's next?", False),
    ("What do I do now?", False),
    ("What is my next objective?", False),
    ("Which action should I take next?", False),
    ("I need a hint for this step.", False),
    ("Help me continue the tutorial.", False),
    ("Where do I start with this seed?", False),
    ("Which control should I use now?", False),
    ("Can you remind me of the current instruction?", False),
    ("Bây giờ cần làm gì?", True),
    ("Tôi nên làm gì bây?", True),
    ("Tiếp theo mình làm gì đây?", True),
    ("buoc tiep theo la gi", True),
    ("chua biet lam gi tiep", True),
    ("Chỉ mình bước tiếp theo với.", True),
    ("Giờ đến lượt mình làm bước nào?", True),
    ("Ở đoạn gieo hạt này mình bấm gì?", True),
    ("Nhắc lại hướng dẫn lúc này giúp mình.", True),
    ("Mình bị kẹt ở đây, giúp mình tiếp tục.", True),
]
TEST = [
    ("Which input moves the seed lesson forward from here?", False),
    ("Give me just the instruction for right now.", False),
    ("I paused midway through planting. What comes immediately after this?", False),
    ("Could you restate the hint for where I am?", False),
    ("Ở đoạn hiện tại của bài gieo hạt, cần thao tác gì trước?", True),
    ("Mình dừng ở đây rồi, chỉ một thao tác để đi tiếp nhé.", True),
    ("toi dang o day thi nen bam vao dau truoc", True),
    ("Bạn nhắc lại việc phải làm ngay lúc này được không?", True),
]


def unity_actions():
    # The C# implementation is the paired source for the canonical prompts and permitted rewrites.
    source = (ROOT.parents[1] / "Assets/Scripts/UI/FarmAdvisorAnswers.cs").read_text(encoding="utf-8-sig")
    body = source.split(" PlantingStep(bool vietnamese", 1)[1].split("internal static string DescribeNextStep", 1)[0]
    pairs = re.findall(r'\("([^"]+)",\s*"([^"]+)"\)', body)
    assert len(pairs) == 8, "Expected two language pairs for each Unity planting step."
    states = ["close_bag", "sow", "equip_seed", "open_bag"]
    return {state: pairs[i * 2:i * 2 + 2] for i, state in enumerate(states)}


def dataset(questions, actions):
    for question, vi in questions:
        for state, languages in actions.items():
            instruction, rewrite = languages[0 if vi else 1]
            yield dict(intent="next", state=state, messages=[
                {"role": "system", "content": SYSTEM},
                {"role": "user", "content": f"Game instruction: {instruction}\nPlayer question: {question}"},
                {"role": "assistant", "content": rewrite},
            ])


def extra_rows(path, actions, used, comparison):
    signatures = {frozenset(tokens(question)) for question in used}
    for number, line in enumerate(path.read_text(encoding="utf-8-sig").splitlines(), 1):
        if not line.strip() or line.startswith("#"):
            continue
        state, language, question = line.split("\t", 2)
        signature = frozenset(tokens(question))
        if (language not in {"en", "vi"} or state not in actions.keys() | {"all"}
                or not signature or len(question) > 160 or signature in signatures or signature in comparison):
            raise ValueError(f"Invalid, duplicate, or held-out question at {path}:{number}")
        signatures.add(signature)
        selected = actions if state == "all" else {state: actions[state]}
        yield from dataset([(question, language == "vi")], selected)


def question_from_row(row):
    return row["messages"][1]["content"].rsplit("Question: ", 1)[-1].rsplit("Player question: ", 1)[-1]


def main(output, extra_questions=None, new_test_questions=None):
    used = [question for question, _ in TRAIN]
    for file, labels in (("examples.tsv", LABELS), ("evaluation.tsv", LABELS | {UNSUPPORTED})):
        used.extend(question for _, question in load_examples(ROOT / file, labels))
    previous = Path(__file__).parent / "train.jsonl"
    used.extend(question_from_row(json.loads(line))
                for line in previous.read_text(encoding="utf-8").splitlines())
    comparison = {frozenset(tokens(q)) for q, _ in TEST}
    assert not {frozenset(tokens(q)) for q in used} & comparison
    actions = unity_actions()
    rows = list(dataset(TRAIN, actions))
    if extra_questions:
        # Allow reusing general questions from the original corpus in the new grounded prompt.
        rows.extend(extra_rows(extra_questions, actions, [q for q, _ in TRAIN], comparison))
    new_test = []
    if new_test_questions:
        used.extend(question_from_row(row) for row in rows)
        new_test = list(extra_rows(new_test_questions, actions, used, comparison))
    output.mkdir(parents=True, exist_ok=True)
    write_rows(output / "train.jsonl", rows)
    write_rows(output / "tutorial_test.jsonl", dataset(TEST, actions))
    if new_test_questions:
        write_rows(output / "additional_test.jsonl", new_test)
    print(f"{len(rows)} training rows; {4 * len(TEST)} held-out comparisons.")


if __name__ == "__main__":
    parser = argparse.ArgumentParser()
    parser.add_argument("output", type=Path)
    parser.add_argument("--extra-questions", type=Path)
    parser.add_argument("--new-test-questions", type=Path)
    args = parser.parse_args()
    main(args.output, args.extra_questions, args.new_test_questions)
