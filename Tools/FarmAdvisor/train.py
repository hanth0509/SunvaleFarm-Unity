"""Train and evaluate the offline Farm Advisor intent classifier."""

import argparse
from collections import Counter
import csv
import json
import math
from pathlib import Path
import re
import unicodedata

TOOLS = Path(__file__).resolve().parent
ROOT = TOOLS.parents[1]
LABELS = {"next", "hoe", "plant", "water", "shop", "land", "bag", "harvest", "gold", "level"}
UNSUPPORTED = "unsupported"
# Match the thresholds in FarmAdvisorAnswers.Classify.
MIN_SCORE = 0.18
MIN_MARGIN = 0.035


def tokens(text):
    text = unicodedata.normalize("NFD", text.lower()).replace("đ", "d")
    text = "".join(c for c in text if not unicodedata.combining(c))
    return set(re.findall(r"[a-z0-9]+", text))


def load_examples(path, labels):
    examples = []
    for number, line in enumerate(path.read_text(encoding="utf-8-sig").splitlines(), 1):
        if not line.strip() or line.lstrip().startswith("#"):
            continue
        label, _, question = line.partition("\t")
        if label not in labels or not tokens(question):
            raise ValueError(f"{path}:{number}: expected a supported label, a tab, and a question.")
        examples.append((label, question.strip()))
    if not examples:
        raise ValueError(f"No questions found in {path}.")
    return examples


def fit(examples):
    counts = {label: Counter() for label in LABELS}
    for label, question in examples:
        counts[label].update(tokens(question))

    if any(not counter for counter in counts.values()):
        raise ValueError("Each supported intent needs at least one example.")

    classes_per_word = Counter(word for counter in counts.values() for word in counter)
    terms = sorted(classes_per_word)
    intents = []
    for label, counter in sorted(counts.items()):
        # Keep shared words useful in short questions while favoring recurring intent vocabulary.
        weights = [math.log1p(counter[word]) ** 1.5 * (0.2 + math.log(len(counts) / classes_per_word[word]))
                   for word in terms]
        length = math.sqrt(sum(weight * weight for weight in weights))
        if not length:
            raise ValueError(f"Intent {label} needs distinctive example wording.")
        intents.append({"id": label, "weights": [round(weight / length, 6) for weight in weights]})
    return {"terms": terms, "intents": intents}


def train(path):
    return fit(load_examples(path, LABELS))


def predict(model, question):
    words = tokens(question)
    indices = [i for i, word in enumerate(model["terms"]) if word in words]
    if not indices:
        return UNSUPPORTED, 0.0, 0.0

    normalization = math.sqrt(len(indices))
    scores = [(sum(intent["weights"][i] for i in indices) / normalization, intent["id"])
              for intent in model["intents"]]
    scores.sort(key=lambda entry: entry[0], reverse=True)
    score, label = scores[0]
    margin = score - scores[1][0]
    return (label if score >= MIN_SCORE and margin >= MIN_MARGIN else UNSUPPORTED), score, margin


def ratio(numerator, denominator):
    return numerator / denominator if denominator else 0.0


def evaluate(model, evaluation, training):
    training_signatures = {frozenset(tokens(question)) for _, question in training}
    for _, question in evaluation:
        if frozenset(tokens(question)) in training_signatures:
            raise ValueError(f"Evaluation question duplicates training tokens: {question!r}")

    labels = sorted(LABELS) + [UNSUPPORTED]
    index = {label: i for i, label in enumerate(labels)}
    matrix = [[0 for _ in labels] for _ in labels]
    predictions = []
    for expected, question in evaluation:
        predicted, score, margin = predict(model, question)
        matrix[index[expected]][index[predicted]] += 1
        predictions.append((expected, predicted, f"{score:.6f}", f"{margin:.6f}", question))

    per_label = {}
    for i, label in enumerate(labels):
        true_positive = matrix[i][i]
        support = sum(matrix[i])
        precision = ratio(true_positive, sum(row[i] for row in matrix))
        recall = ratio(true_positive, support)
        per_label[label] = {
            "support": support, "precision": precision, "recall": recall,
            "f1": ratio(2 * precision * recall, precision + recall),
        }

    supported = [metrics for metrics in per_label.values() if metrics["support"]]
    correct = sum(matrix[i][i] for i in range(len(labels)))
    return {
        "training_examples": len(training), "evaluation_examples": len(evaluation),
        "vocabulary_size": len(model["terms"]), "intent_count": len(model["intents"]),
        "min_score": MIN_SCORE, "min_margin": MIN_MARGIN, "correct": correct,
        "accuracy": correct / len(evaluation),
        "macro_f1": sum(item["f1"] for item in supported) / len(supported),
        "labels": labels, "confusion_matrix": matrix, "per_label": per_label,
    }, predictions


def write_reports(directory, report, predictions):
    try:
        import matplotlib
    except ImportError as error:
        raise SystemExit("Install Matplotlib with 'python -m pip install matplotlib' to export report images.") from error

    matplotlib.use("Agg")
    import matplotlib.pyplot as plt
    from matplotlib.ticker import MaxNLocator, PercentFormatter

    directory.mkdir(parents=True, exist_ok=True)
    (directory / "metrics.json").write_text(json.dumps(report, indent=2) + "\n", encoding="utf-8")
    with (directory / "predictions.tsv").open("w", encoding="utf-8-sig", newline="") as file:
        writer = csv.writer(file, delimiter="\t")
        writer.writerow(("expected", "predicted", "score", "margin", "question"))
        writer.writerows(predictions)

    labels = report["labels"]
    matrix = report["confusion_matrix"]
    summary = (f"{report['correct']}/{report['evaluation_examples']} correct "
               f"| Accuracy {report['accuracy']:.1%} | Macro F1 {report['macro_f1']:.1%}")
    fig, ax = plt.subplots(figsize=(10, 8), layout="constrained")
    image = ax.imshow(matrix, cmap="Greens", vmin=0)
    ax.set_xticks(range(len(labels)), labels, rotation=45, ha="right")
    ax.set_yticks(range(len(labels)), labels)
    ax.set(xlabel="Predicted label", ylabel="True label")
    ax.set_title("Farm Advisor · Confusion matrix\n" + summary, pad=18)
    midpoint = image.norm.vmax / 2
    for row, counts in enumerate(matrix):
        for column, count in enumerate(counts):
            ax.text(column, row, str(count), ha="center", va="center",
                    color="white" if count > midpoint else "#23392f")
    colorbar = fig.colorbar(image, ax=ax, shrink=.84, label="Questions")
    colorbar.locator = MaxNLocator(integer=True)
    colorbar.update_ticks()
    fig.savefig(directory / "confusion_matrix.png", dpi=180)
    plt.close(fig)

    fig, ax = plt.subplots(figsize=(10, 7), layout="constrained")
    for index, (metric, color) in enumerate(
        [("precision", "#5175ad"), ("recall", "#328369"), ("f1", "#c18137")]
    ):
        ax.barh([i + (index - 1) * .24 for i in range(len(labels))],
                [report["per_label"][label][metric] for label in labels],
                height=.22, label=metric.upper() if metric == "f1" else metric.title(), color=color)
    ax.set_yticks(range(len(labels)),
                  [f"{label} (n={report['per_label'][label]['support']})" for label in labels])
    ax.invert_yaxis()
    ax.set(xlim=(0, 1.02), xlabel="Score")
    ax.xaxis.set_major_formatter(PercentFormatter(1))
    ax.set_axisbelow(True)
    ax.grid(axis="x", alpha=.25)
    ax.legend(loc="lower center", bbox_to_anchor=(.5, 1), ncol=3)
    fig.suptitle("Farm Advisor · Scores by intent\n" + summary)
    fig.savefig(directory / "intent_metrics.png", dpi=180)
    plt.close(fig)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--examples", type=Path, default=TOOLS / "examples.tsv")
    parser.add_argument("--evaluation", type=Path, default=TOOLS / "evaluation.tsv")
    parser.add_argument("--output", type=Path, default=ROOT / "Assets/Resources/FarmAdvisor/demo.json")
    parser.add_argument("--report-dir", type=Path, default=TOOLS / "reports")
    parser.add_argument("--no-report", action="store_true", help="Export the model only.")
    args = parser.parse_args()

    training = load_examples(args.examples, LABELS)
    model = fit(training)
    if not args.no_report:
        evaluation = load_examples(args.evaluation, LABELS | {UNSUPPORTED})
        report, predictions = evaluate(model, evaluation, training)
        write_reports(args.report_dir, report, predictions)
        print(f"Evaluation: {report['correct']}/{report['evaluation_examples']} correct "
              f"({report['accuracy']:.1%}). Reports: {args.report_dir}")

    args.output.parent.mkdir(parents=True, exist_ok=True)
    args.output.write_text(json.dumps(model, separators=(",", ":")) + "\n", encoding="utf-8")
    print(f"Trained {len(model['intents'])} intents with {len(model['terms'])} terms.")


if __name__ == "__main__":
    main()
