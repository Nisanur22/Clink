# Robot hunch model: data and training

*AI-assisted: Claude (Anthropic), 2026-12-19. Reviewed by: Bünyamin.*

The robot hunch is a small neural network (12 inputs → 32 → 32 → 2) that the game runs with Unity Sentis.
These steps rebuild it from scratch. The game itself needs none of this: the trained file is in
`Assets/_Project/Resources/AI/robot_hunch.onnx`.

## 1. Record data in Unity

1. Create `AgentBridge/collect_hunch.txt` in the project folder with three lines:
   number of sessions, first seed, game seconds per room (we used `14`, `1`, `100`).
2. Run the PlayMode test `Clink.Tests.HunchDataCollection` (Window → General → Test Runner).
   A bot that walks, sneaks, throws scrap and runs from robots plays every room at 3× speed with hunches switched off.
   Every time a robot reaches a noise, one row is added to `AgentBridge/hunch_data.csv`:
   the 12 model inputs (`HunchFeatures.Build`) and where the player really was when the robot finished searching.
3. Without `collect_hunch.txt` the test is skipped, so the normal test run is not slowed down
   (a first line of `0` also records nothing).
4. The data the shipped model was trained on (19 Dec 2026, 16 sessions, 642 searches) is kept in
   `Tools/hunch/data/hunch_data.csv`.

## 2. Train and export

```
pip install -r Tools/hunch/requirements.txt
python Tools/hunch/train_hunch.py Tools/hunch/data/hunch_data.csv
```

The script measures the model with 4-fold cross-validation by session against the simple rule and "no hunch", then
trains the final scikit-learn `MLPRegressor` on every session (each situation also rotated and mirrored, because every
input is relative to the noise), exports ONNX opset 15 and checks with onnxruntime that the file gives the same answers.
Results go to `Tools/hunch/training_report.md`.

## 3. Use it

Unity imports the `.onnx` file as a Sentis model asset. `HunchModel.cs` loads it from Resources on first use.
If the file is missing or broken the game still runs: robots use the simple rule in `HunchFeatures.Fallback`.

## Licences

The model and the data are ours (made for Clink). Training uses scikit-learn (BSD-3-Clause), skl2onnx and onnx
(Apache-2.0) and onnxruntime (MIT); none of them ship with the game. Sentis ships with the game (Unity package).
