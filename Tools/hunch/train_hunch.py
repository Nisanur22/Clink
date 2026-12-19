# AI-assisted: Claude (Anthropic), 2026-12-19. Reviewed by: Bünyamin.
"""Trains the Clink robot hunch model and exports it to ONNX for Unity Sentis.

Input : AgentBridge/hunch_data.csv (recorded in Unity by the HunchDataCollection PlayMode test)
        12 feature columns f0..f11 (see HunchFeatures.cs), label_x, label_z (player offset from the noise / 10 m),
        room, seed.
Output: Assets/_Project/Resources/AI/robot_hunch.onnx and Tools/hunch/training_report.md

Usage (from the project folder):
    pip install -r Tools/hunch/requirements.txt
    python Tools/hunch/train_hunch.py AgentBridge/hunch_data.csv
"""
import csv
import math
import os
import sys

import numpy as np
from sklearn.neural_network import MLPRegressor

SCALE = 10.0          # metres per model unit (HunchFeatures.Scale)
MAX_DIST = 12.0       # HunchFeatures.MaxDistance
MIN_DIST = 1.5        # HunchFeatures.MinDistance
PAIRS = [(0, 1), (3, 4), (6, 7), (10, 11)]  # x,z feature pairs that rotate with the level


def load(path):
    X, Y, seeds, rooms = [], [], [], []
    with open(path, newline="") as f:
        for row in csv.DictReader(f):
            X.append([float(row["f%d" % i]) for i in range(12)])
            Y.append([float(row["label_x"]), float(row["label_z"])])
            seeds.append(int(row["seed"]))
            rooms.append(int(row["room"]))
    return np.array(X, np.float32), np.array(Y, np.float32), np.array(seeds), np.array(rooms)


def rotate(X, Y, angle, mirror):
    """The inputs are relative to the noise, so turning/mirroring the whole situation gives another valid example."""
    X = X.copy(); Y = Y.copy()
    c, s = math.cos(angle), math.sin(angle)
    for (a, b) in PAIRS:
        x, z = X[:, a].copy(), X[:, b].copy()
        if mirror:
            x = -x
        X[:, a], X[:, b] = c * x - s * z, s * x + c * z
    x, z = Y[:, 0].copy(), Y[:, 1].copy()
    if mirror:
        x = -x
    Y[:, 0], Y[:, 1] = c * x - s * z, s * x + c * z
    return X, Y


def augment(X, Y):
    xs, ys = [], []
    for mirror in (False, True):
        for k in range(8):
            a, b = rotate(X, Y, k * math.pi / 4, mirror)
            xs.append(a); ys.append(b)
    return np.concatenate(xs), np.concatenate(ys)


def clip_labels(Y):
    n = np.linalg.norm(Y, axis=1, keepdims=True)
    lim = MAX_DIST / SCALE
    return np.where(n > lim, Y / np.maximum(n, 1e-6) * lim, Y)


def rule_baseline(X):
    """HunchFeatures.Fallback: newest player noise from the last 6 s between 1.5 and 12 m, else stay at the noise."""
    out = np.zeros((len(X), 2), np.float32)
    for i, f in enumerate(X):
        for k in range(3):
            age = f[k * 3 + 2] * 15.0
            d = math.hypot(f[k * 3], f[k * 3 + 1]) * SCALE
            if age <= 6.0 and MIN_DIST <= d <= MAX_DIST:
                out[i] = (f[k * 3], f[k * 3 + 1])
                break
    return out


def make_model():
    return MLPRegressor(hidden_layer_sizes=(32, 32), activation="tanh", alpha=1e-3, learning_rate_init=3e-3,
                        max_iter=600, early_stopping=True, validation_fraction=0.15, n_iter_no_change=40,
                        random_state=0)


def errors(P, Y):
    return np.linalg.norm(P - Y, axis=1) * SCALE


def main():
    path = sys.argv[1] if len(sys.argv) > 1 else os.path.join("AgentBridge", "hunch_data.csv")
    root = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
    X, Y, seeds, rooms = load(path)
    Y = clip_labels(Y)
    useful = X[:, 2] < 1.0  # rows where the robot had at least one clue
    print("rows", len(X), "with a clue", int(useful.sum()), "sessions", len(set(seeds)))

    # evaluation: 4-fold cross-validation over whole sessions (a session is never in both training and test)
    uniq = sorted(set(int(x) for x in seeds))
    folds = [uniq[i::4] for i in range(4)]
    E = {"model": [], "rule": [], "stay": []}
    clue_all = []
    for fold in folds:
        te = np.array([int(x) in fold for x in seeds])
        Xa, Ya = augment(X[~te], Y[~te])
        m = make_model().fit(Xa, Ya)
        E["model"].append(errors(m.predict(X[te]).astype(np.float32), Y[te]))
        E["rule"].append(errors(rule_baseline(X[te]), Y[te]))
        E["stay"].append(errors(np.zeros_like(Y[te]), Y[te]))
        clue_all.append(X[te][:, 2] < 1.0)
    clue_te = np.concatenate(clue_all)
    e_model, e_rule, e_stay = (np.concatenate(E[k]) for k in ("model", "rule", "stay"))

    # final model: trained on every session
    Xtr, Ytr = augment(X, Y)
    model = make_model().fit(Xtr, Ytr)
    Xte = X

    def line(name, e):
        m = clue_te
        return "| %s | %.2f m | %.2f m | %.0f %% | %.2f m |" % (
            name, e.mean(), np.median(e), 100.0 * (e < 3.0).mean(), e[m].mean() if m.any() else float("nan"))

    # export to ONNX (opset 15: inside what Unity Sentis imports)
    from skl2onnx import convert_sklearn
    from skl2onnx.common.data_types import FloatTensorType
    onx = convert_sklearn(model, initial_types=[("features", FloatTensorType([None, 12]))], target_opset=15)
    # skl2onnx reshapes regressor outputs to (-1, 1), i.e. (2, 1) for one situation; the game reads (1, 2)
    from onnx import numpy_helper
    for i, init in enumerate(onx.graph.initializer):
        if init.name == "shape_tensor":
            onx.graph.initializer[i].CopyFrom(numpy_helper.from_array(np.array([-1, 2], np.int64), "shape_tensor"))
    onx.graph.output[0].type.tensor_type.shape.dim[1].dim_value = 2
    out_dir = os.path.join(root, "Assets", "_Project", "Resources", "AI")
    os.makedirs(out_dir, exist_ok=True)
    onnx_path = os.path.join(out_dir, "robot_hunch.onnx")
    with open(onnx_path, "wb") as f:
        f.write(onx.SerializeToString())

    # the exported file must give the same answers as the trained model
    import onnxruntime as ort
    sess = ort.InferenceSession(onnx_path, providers=["CPUExecutionProvider"])
    ort_out = sess.run(None, {"features": Xte[:64]})[0]
    assert ort_out.shape == (64, 2), ort_out.shape
    max_diff = float(np.abs(ort_out - model.predict(Xte[:64])).max())
    n_params = sum(w.size for w in model.coefs_) + sum(b.size for b in model.intercepts_)

    report = [
        "# Robot hunch model: training report",
        "",
        "*Generated by `Tools/hunch/train_hunch.py` on the recorded data. Re-run it after recording more data.*",
        "",
        "- Data: %d searches recorded in %d sessions (restless-player bot in Scene_Game, hunches off), %d with at least one player noise heard." % (len(X), len(uniq), int(useful.sum())),
        "- Evaluation: 4-fold cross-validation by session (the test sessions of each fold were never seen in its training).",
        "- Final model: trained on all %d searches, x16 by rotating/mirroring the situation (inputs are relative to the noise) = %d examples." % (len(X), len(Xtr)),
        "- Network: 12 inputs, 2 hidden layers of 32 (tanh), 2 outputs; %d weights; %d training epochs." % (n_params, model.n_iter_),
        "- ONNX: opset 15, %.1f KB, max difference to scikit-learn %.2g." % (os.path.getsize(onnx_path) / 1024.0, max_diff),
        "",
        "Distance between the guess and where the player really was when the robot finished searching (all %d searches, each predicted by a model that never saw its session):" % len(X),
        "",
        "| Guess | Mean error | Median error | Within 3 m | Mean error when a clue was heard |",
        "|---|---|---|---|---|",
        line("Hunch model", e_model),
        line("Simple rule (newest player noise)", e_rule),
        line("No hunch (stay at the noise)", e_stay),
        "",
    ]
    with open(os.path.join(root, "Tools", "hunch", "training_report.md"), "w", encoding="utf-8") as f:
        f.write("\n".join(report))
    print("\n".join(report))


if __name__ == "__main__":
    main()
