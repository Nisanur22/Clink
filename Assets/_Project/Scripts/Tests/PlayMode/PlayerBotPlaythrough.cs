// AI-assisted: Claude (Anthropic), 2026-12-19. Reviewed by: Özge Ceren (level), Bünyamin (gameplay).
// Plays Scene_Game like a careful player: real walking (no teleports), robots on, sneaking when a robot is near,
// backing off when one comes close, picking scrap up with E, throwing it with a real arc, using plates, grates and
// the vault lever. If it is caught it tries the room again from the checkpoint, as a player would.
// It writes a report (time per room, captures, what the HUD said, stuck spots) and screenshots to AgentBridge/shots/.
using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Text;
using Clink.Core;
using Clink.Player;
using Clink.Puzzle;
using Clink.Robot;
using Clink.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Clink.Tests
{
    public class PlayerBotPlaythrough
    {
        PlayerController pc;
        PlayerInventory inv;
        PlayerInteractor interactor;
        ScrapThrower thrower;
        HUDController hud;
        readonly StringBuilder report = new StringBuilder();
        bool caught;
        int capturesSeen;
        string lastObjective = "";

        static string ShotDir => Path.Combine(Directory.GetCurrentDirectory(), "AgentBridge", "shots", "bot");
        static T Named<T>(string n) where T : Component => Object.FindObjectsByType<T>(FindObjectsInactive.Include).FirstOrDefault(c => c.name == n);
        static RobotBrain Robot(string n) => RobotBrain.All.FirstOrDefault(r => r.name == n);
        int Room => CheckpointManager.Instance != null ? CheckpointManager.Instance.CurrentRoom : 0;

        void Note(string s)
        {
            report.AppendLine(string.Format("[{0,6:F1}s] R{1} {2}", Time.timeSinceLevelLoad, Room, s));
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.timeScale = 1f;
            yield return FullRunThroughTest.FreshEmptyScene();
        }

        // ---------- moving like a player ----------
        static float Flat(Vector3 a, Vector3 b) { a.y = 0; b.y = 0; return Vector3.Distance(a, b); }

        RobotBrain Nearest(out float d)
        {
            RobotBrain best = null; d = 999f;
            foreach (var r in RobotBrain.All)
            {
                if (r == null || !r.isActiveAndEnabled) continue;
                float x = Flat(r.transform.position, pc.transform.position);
                if (x < d) { d = x; best = r; }
            }
            return best;
        }

        bool CheckCaught()
        {
            if (GameManager.Instance.Captures != capturesSeen)
            {
                capturesSeen = GameManager.Instance.Captures;
                caught = true;
                pc.simulatedMove = Vector2.zero;
                var r = Nearest(out float d);
                Note("CAUGHT near " + (r != null ? r.name + " (" + r.State + ")" : "?") + " at " + pc.transform.position.ToString("F1"));
            }
            return caught;
        }

        void WatchHud()
        {
            if (hud != null && hud.ObjectiveLine != lastObjective)
            {
                lastObjective = hud.ObjectiveLine;
                Note("HUD objective: \"" + lastObjective + "\"");
            }
        }

        // straight line, with "back away from a robot that comes close"
        IEnumerator Step(Vector3 target, bool sneak, float timeout = 30f)
        {
            float t = 0f, still = 0f, prevRd = 999f;
            Vector3 last = pc.transform.position;
            while (t < timeout)
            {
                if (CheckCaught()) yield break;
                WatchHud();
                Vector3 p = pc.transform.position;
                if (Flat(p, target) < 0.35f) break;
                var r = Nearest(out float rd);
                // like a player: only step back when a robot is really close and still coming closer
                bool backingOff = r != null && (rd < 1.3f || (rd < 2.0f && rd < prevRd - 0.0005f));
                prevRd = rd;
                if (backingOff)
                {
                    Vector3 away = p - r.transform.position; away.y = 0f;
                    pc.LookAt(p + away.normalized * 3f + Vector3.up * 1.5f);
                    pc.simulatedSneak = true;
                }
                else
                {
                    pc.LookAt(new Vector3(target.x, pc.cameraPivot.position.y, target.z));
                    pc.simulatedSneak = sneak || (r != null && rd < 6f) || pc.OnGrate;
                }
                pc.simulatedMove = new Vector2(0f, 1f);
                yield return null;
                t += Time.deltaTime;
                float moved = (pc.transform.position - last).magnitude;
                last = pc.transform.position;
                still = moved < 0.002f && !backingOff ? still + Time.deltaTime : 0f;
                if (still > 1.5f) { Note("STUCK going to " + target.ToString("F1") + " at " + p.ToString("F1")); break; }
            }
            pc.simulatedMove = Vector2.zero;
            if (t >= timeout) Note("gave up walking to " + target.ToString("F1") + " (still at " + pc.transform.position.ToString("F1") + ")");
        }

        // follows the NavMesh inside a room (same mesh the robots use), straight line where there is none (corridors)
        IEnumerator Go(Vector3 target, bool sneak = false)
        {
            var path = new NavMeshPath();
            bool ok = NavMesh.SamplePosition(pc.transform.position, out var a, 1.5f, NavMesh.AllAreas)
                      && NavMesh.SamplePosition(target, out var b, 1.5f, NavMesh.AllAreas)
                      && NavMesh.CalculatePath(a.position, b.position, NavMesh.AllAreas, path)
                      && path.status == NavMeshPathStatus.PathComplete;
            if (ok)
            {
                for (int i = 1; i < path.corners.Length; i++)
                {
                    yield return Step(path.corners[i], sneak);
                    if (caught) yield break;
                }
            }
            yield return Step(target, sneak);
        }

        IEnumerator Wait(Func<bool> cond, float timeout, string what)
        {
            float t = 0f;
            while (!cond() && t < timeout)
            {
                if (CheckCaught()) yield break;
                var r = Nearest(out float rd);
                if (r != null && rd < 1.6f) // a robot is walking into us: step aside
                {
                    yield return Step(pc.transform.position + (pc.transform.position - r.transform.position).normalized * 1.5f, true, 1.5f);
                }
                t += Time.deltaTime;
                yield return null;
            }
            if (!cond()) Note("waited " + timeout + " s and still not: " + what);
        }

        bool FarFrom(string robot, Vector3 p, float d) { var r = Robot(robot); return r == null || Flat(r.transform.position, p) > d; }

        IEnumerator Look(Vector3 p)
        {
            pc.LookAt(p);
            yield return null;
            yield return null;
        }

        // walk up to the item, look at it, press E
        IEnumerator Use(Vector3 item, string what, float stand = 1.3f)
        {
            Vector3 p = pc.transform.position;
            Vector3 dir = item - p; dir.y = 0f;
            Vector3 spot = item - dir.normalized * stand; spot.y = p.y;
            if (Flat(p, item) > stand + 0.3f) yield return Go(spot, true);
            if (caught) yield break;
            yield return Look(item);
            string prompt = interactor.CurrentPrompt;
            bool done = interactor.InteractNow();
            Note((done ? "used " : "COULD NOT use ") + what + " (prompt: \"" + prompt + "\")");
            yield return null; // a picked-up scrap is destroyed at the end of the frame
        }

        IEnumerator PickScrapNear(Vector3 around, float radius = 2.5f)
        {
            var s = Object.FindObjectsByType<MetalPiece>().Where(m => !m.InFlight && Flat(m.transform.position, around) < radius)
                .OrderBy(m => Flat(m.transform.position, pc.transform.position)).FirstOrDefault();
            if (s == null) { Note("no scrap left near " + around.ToString("F1")); yield break; }
            if (inv.Scraps >= inv.MaxScraps) yield break;
            yield return Use(s.transform.position, "scrap");
        }

        // low arc with the real throw speed, aimed so it lands on the target
        IEnumerator ThrowAt(Vector3 target, string what)
        {
            if (inv.Scraps == 0) { Note("wanted to throw at " + what + " but has no scrap"); yield break; }
            Vector3 c = pc.cameraPivot.position;
            Vector3 dh = target - c; float h = dh.y; dh.y = 0f;
            float x = dh.magnitude, g = Mathf.Abs(Physics.gravity.y);
            float v = ThrowMath.SpeedForRange(GameTuning.Get().throwMaxRange, Physics.gravity.y);
            float disc = v * v * v * v - g * (g * x * x + 2f * h * v * v);
            float tan = disc >= 0f ? (v * v - Mathf.Sqrt(disc)) / (g * x) : 1f;
            pc.LookAt(c + dh.normalized + Vector3.up * tan);
            yield return null;
            yield return null;
            thrower.TryThrow();
            Note("threw scrap at " + what + " (" + x.ToString("F1") + " m), scraps left " + inv.Scraps);
            yield return new WaitForSeconds(1.0f);
            var landed = Object.FindObjectsByType<MetalPiece>().OrderBy(m => Flat(m.transform.position, target)).FirstOrDefault();
            if (landed != null) Note("  it landed " + Flat(landed.transform.position, target).ToString("F1") + " m from the target");
        }

        void Shot(string name)
        {
            Directory.CreateDirectory(ShotDir);
            var tex = ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(Path.Combine(ShotDir, name + ".png"), tex.EncodeToPNG());
            Object.Destroy(tex);
        }

        IEnumerator ShotAt(string name)
        {
            yield return new WaitForEndOfFrame();
            Shot(name);
        }

        // ---------- the rooms ----------
        IEnumerator Room1()
        {
            yield return ShotAt("r1_start");
            yield return PickScrapNear(new Vector3(2.4f, 0, 2.6f));
            if (caught) yield break;
            yield return PickScrapNear(new Vector3(4.2f, 0, 1.6f));
            if (caught) yield break;
            yield return Go(new Vector3(4.0f, 0, 4.6f), true);
            if (caught) yield break;
            yield return ShotAt("r1_gap");
            // throw to the console corner when the robot is on the west half of its loop, then sneak west to the bench
            yield return Wait(() => Robot("Robot_Room1").transform.position.x < 1.5f, 20f, "Room 1 robot on the west side");
            yield return ThrowAt(new Vector3(5.6f, 0.1f, 10.9f), "the north-east corner");
            yield return Wait(() => FarFrom("Robot_Room1", new Vector3(5.6f, 0, 10.9f), 2.5f) == false, 10f, "robot reached the corner");
            if (caught) yield break;
            yield return Go(new Vector3(3.6f, 0, 7.4f), true);
            if (caught) yield break;
            yield return Go(new Vector3(-2.6f, 0, 8.0f), true);
            if (caught) yield break;
            yield return Use(new Vector3(-3.6f, 1.05f, 10.6f), "power cell 1");
            if (caught) yield break;
            yield return Wait(() => FarFrom("Robot_Room1", new Vector3(0, 0, 10.8f), 3.5f), 25f, "doorway clear");
            yield return Go(new Vector3(0f, 0, 11.0f), true);
            if (caught) yield break;
            yield return Step(new Vector3(0f, 0, 14f), false);
            yield return Step(new Vector3(0f, 0, 17.4f), false);
        }

        IEnumerator Room2()
        {
            yield return ShotAt("r2_entry");
            yield return PickScrapNear(new Vector3(5.8f, 0, 17.6f));
            if (caught) yield break;
            yield return PickScrapNear(new Vector3(-5.8f, 0, 17.4f));
            if (caught) yield break;
            var door = Named<Door>("Door_Room2");
            for (int i = 0; i < 2 && !door.IsOpen && !caught; i++)
            {
                yield return Go(new Vector3(-1.5f, 0, 18.6f), true);
                yield return ThrowAt(new Vector3(-4.5f, 0f, 24f), "the Room 2 plate");
                yield return Wait(() => door.IsOpen, 14f, "Room 2 closet door opens");
            }
            if (caught) yield break;
            yield return ShotAt("r2_closet_open");
            yield return Go(new Vector3(3.8f, 0, 24.6f), false);
            if (caught) yield break;
            yield return Step(new Vector3(4.3f, 0, 27.0f), false);
            yield return Use(new Vector3(5.5f, 1.0f, 28.6f), "power cell 2", 1.4f);
            if (caught) yield break;
            yield return Step(new Vector3(4.0f, 0, 24.8f), false);
            yield return Go(new Vector3(0f, 0, 28.6f), true);
            if (caught) yield break;
            yield return Step(new Vector3(0f, 0, 32f), false);
            yield return Step(new Vector3(0f, 0, 35.4f), false);
        }

        IEnumerator Room3()
        {
            yield return ShotAt("r3_entry");
            yield return PickScrapNear(new Vector3(6.0f, 0, 36.6f));
            if (caught) yield break;
            var door = Named<Door>("Door_Room3");
            for (int i = 0; i < 2 && !door.IsOpen && !caught; i++)
            {
                yield return Go(new Vector3(5.2f, 0, 35.6f), true);
                yield return ThrowAt(new Vector3(5.5f, 0f, 40f), "the Room 3 plate");
                yield return Wait(() => door.IsOpen, 16f, "Room 3 closet door opens");
            }
            if (caught) yield break;
            yield return Go(new Vector3(-5.2f, 0, 35.6f), false);
            if (caught) yield break;
            yield return Go(new Vector3(-5.2f, 0, 44.6f), false);
            if (caught) yield break;
            yield return Step(new Vector3(-4.1f, 0, 45.3f), false); // line up with the closet door, then straight in
            yield return Step(new Vector3(-4.2f, 0, 47.2f), false);
            if (caught) yield break;
            yield return Use(new Vector3(-5.5f, 1.0f, 48.6f), "power cell 3", 1.4f);
            if (caught) yield break;
            yield return PickScrapNear(new Vector3(-6.0f, 0, 35.4f), 12f); // any scrap on the way
            yield return Go(new Vector3(-4.6f, 0, 45.2f), true);
            if (caught) yield break;
            yield return Wait(() => FarFrom("Robot_Room3", new Vector3(0, 0, 47f), 3.5f), 20f, "north door clear");
            yield return Go(new Vector3(0f, 0, 48.4f), true);
            if (caught) yield break;
            yield return Step(new Vector3(0f, 0, 52f), false);
            yield return Step(new Vector3(0f, 0, 55.4f), false);
        }

        IEnumerator Room4()
        {
            yield return ShotAt("r4_entry");
            yield return PickScrapNear(new Vector3(-1.6f, 0, 55.6f));
            if (caught) yield break;
            yield return PickScrapNear(new Vector3(6.2f, 0, 55.8f));
            if (caught) yield break;
            // throw up the open centre lane; the east robot comes through the gap in the racks to look
            yield return Go(new Vector3(-2.2f, 0, 55.4f), true);
            if (caught) yield break;
            var east = Robot("Robot_Room4_East");
            yield return Wait(() => east.transform.position.z > 61.5f, 20f, "east robot up the lane");
            yield return ThrowAt(new Vector3(0f, 0.1f, 63.4f), "the centre lane");
            yield return Wait(() => east.State == RobotState.Investigate, 3f, "east robot hears it");
            yield return Wait(() => east.transform.position.x < 2.8f, 12f, "east robot left its lane");
            Note("east robot is at " + east.transform.position.ToString("F1") + " (" + east.State + ")");
            if (caught) yield break;
            int grateBefore = pc.GrateStepsEmitted;
            yield return Go(new Vector3(5.3f, 0, 59.0f), true);
            Note("grate steps while crossing the entrance grate: " + (pc.GrateStepsEmitted - grateBefore));
            if (caught) yield break;
            yield return Go(new Vector3(5.4f, 0, 68.4f), false);
            if (caught) yield break;
            yield return ShotAt("r4_cell");
            yield return Use(new Vector3(5.6f, 1.0f, 71.3f), "power cell 4", 1.5f);
            if (caught) yield break;
            // the doorway is past the north grate: wait until both robots are well away from it
            yield return Wait(() => FarFrom("Robot_Room4_North", new Vector3(0f, 0, 70f), 5.5f) && FarFrom("Robot_Room4_East", new Vector3(0f, 0, 70f), 5.5f), 40f, "robots away from the north door");
            grateBefore = pc.GrateStepsEmitted;
            yield return Go(new Vector3(0.0f, 0, 70.2f), true);
            if (caught) yield break;
            yield return Step(new Vector3(0f, 0, 74f), false);
            Note("grate steps on the way to the door: " + (pc.GrateStepsEmitted - grateBefore));
            yield return Step(new Vector3(0f, 0, 77.4f), false);
        }

        IEnumerator Room5()
        {
            yield return ShotAt("r5_entry");
            yield return PickScrapNear(new Vector3(3.4f, 0, 77.8f));
            if (caught) yield break;
            yield return Go(new Vector3(6.6f, 0, 78.4f), true);
            if (caught) yield break;
            yield return Wait(() => Robot("Robot_Room5_South").transform.position.x < 1f, 20f, "south robot on the west side");
            yield return Go(new Vector3(7.0f, 0, 84.5f), true);
            if (caught) yield break;
            yield return Go(new Vector3(7.3f, 0, 88f), true);
            if (caught) yield break;
            var lever = Object.FindAnyObjectByType<NoiseLever>();
            var vault = Named<Door>("Door_Vault");
            yield return Use(new Vector3(8.55f, 1.0f, 88f), "the vault lever", 1.2f);
            if (!vault.IsOpen) Note("VAULT DID NOT OPEN");
            yield return ShotAt("r5_lever");
            // away along the north wall while both robots come to the lever
            yield return Step(new Vector3(5.2f, 0, 91.6f), false);
            if (caught) yield break;
            yield return Step(new Vector3(-3.0f, 0, 91.6f), false);
            if (caught) yield break;
            // the vault doorway frame sticks out to z 88.9: go round its front and walk in straight
            yield return Step(new Vector3(-3.6f, 0, 88.3f), false);
            if (caught) yield break;
            yield return Step(new Vector3(-6.0f, 0, 88.3f), false);
            if (caught) yield break;
            Note("vault time left on arrival: " + lever.SecondsLeft.ToString("F1") + " s");
            yield return Step(new Vector3(-6.1f, 0, 91.8f), false);
            if (caught) yield break;
            yield return Use(new Vector3(-7.6f, 1.0f, 93.3f), "power cell 5", 1.3f);
            if (caught) yield break;
            yield return ShotAt("r5_vault");
            yield return Wait(() => RobotBrain.All.Where(r => r.roomIndex == 5).All(r => r.State == RobotState.Patrol), 15f, "Room 5 robots back on patrol");
            yield return Step(new Vector3(-6.0f, 0, 88.4f), true);
            if (caught) yield break;
            yield return Step(new Vector3(-3.6f, 0, 88.4f), true);
            if (caught) yield break;
            yield return Go(new Vector3(6.0f, 0, 91.4f), true);
            if (caught) yield break;
            yield return Use(new Vector3(6.0f, 1.0f, 93.2f), "the exit panel", 1.6f);
            if (caught) yield break;
            yield return new WaitForSeconds(1.2f);
            yield return ShotAt("r5_exit_open");
            yield return Go(new Vector3(0f, 0, 92.4f), false);
            if (caught) yield break;
            yield return Step(new Vector3(0f, 0, 96.6f), false);
        }

        IEnumerator PlayRoom(int room, Func<IEnumerator> plan)
        {
            for (int attempt = 1; attempt <= 3; attempt++)
            {
                caught = false;
                float start = Time.timeSinceLevelLoad;
                Note("--- Room " + room + " attempt " + attempt + " (cells " + inv.Cells + ", scraps " + inv.Scraps + ")");
                yield return plan();
                if (!caught)
                {
                    if (inv.Cells + GameManager.Instance.CellsInserted < room) Note("LEFT ROOM " + room + " WITHOUT ITS CELL");
                    Note("Room " + room + " done in " + (Time.timeSinceLevelLoad - start).ToString("F0") + " s");
                    yield break;
                }
                yield return new WaitUntil(() => !GameManager.Instance.IsRespawning);
                yield return new WaitForSeconds(0.3f);
            }
            Note("GAVE UP on room " + room + " after 3 attempts");
        }

        [UnityTest, Timeout(1500000)]
        public IEnumerator CarefulPlayerEscapes()
        {
            SceneManager.LoadScene("Scene_Game");
            yield return null;
            yield return new WaitForSeconds(0.5f);
            pc = Object.FindAnyObjectByType<PlayerController>();
            pc.useSimulatedInput = true;
            inv = pc.GetComponent<PlayerInventory>();
            interactor = pc.GetComponent<PlayerInteractor>();
            thrower = pc.GetComponent<ScrapThrower>();
            hud = Object.FindAnyObjectByType<HUDController>();
            Time.timeScale = 2f; // twice as fast as real time; every system uses scaled time
            if (Directory.Exists(ShotDir)) foreach (var f in Directory.GetFiles(ShotDir)) File.Delete(f);

            yield return PlayRoom(1, Room1);
            yield return PlayRoom(2, Room2);
            yield return PlayRoom(3, Room3);
            yield return PlayRoom(4, Room4);
            yield return PlayRoom(5, Room5);
            yield return new WaitForSeconds(0.5f);
            var gm = GameManager.Instance;
            Note("=== won: " + gm.HasWon + ", time " + gm.ElapsedTime.ToString("F0") + " s (game time), captures " + gm.Captures + ", cells in panel " + gm.CellsInserted);
            if (gm.HasWon) { yield return new WaitForSecondsRealtime(0.3f); yield return ShotAt("end_screen"); }
            Directory.CreateDirectory(ShotDir);
            File.WriteAllText(Path.Combine(ShotDir, "report.txt"), report.ToString());
            Debug.Log("[Bot]\n" + report);
            Assert.IsTrue(gm.HasWon, "the careful player did not escape\n" + report);
        }
    }
}
