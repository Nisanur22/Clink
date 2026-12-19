// AI-assisted: Claude (Anthropic), 2026-12-19. Reviewed by: Bünyamin.
// Records training data for the robot hunch model. NOT part of the normal test run: it only runs when the file
// AgentBridge/collect_hunch.txt exists (first line = number of sessions). Hunches are switched off while recording,
// so the robots behave exactly like the game without the AI feature.
// A "restless player" wanders each room: walks (noisy) or sneaks (silent) to random places, throws scrap as a lure,
// stops, and runs from robots that come close. Every time a robot reaches a noise, HunchRecorder stores the 12 model
// inputs and where the player really was when the robot finished looking (AgentBridge/hunch_data.csv).
using System.Collections;
using System.IO;
using System.Linq;
using Clink.Core;
using Clink.Player;
using Clink.Robot;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Clink.Tests
{
    public class HunchDataCollection
    {
        static string Root => Path.Combine(Directory.GetCurrentDirectory(), "AgentBridge");
        PlayerController pc;
        PlayerInventory inv;
        ScrapThrower thrower;
        System.Random rng;

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.timeScale = 1f;
            HunchRecorder.Enabled = false;
            HunchModel.HunchesEnabled = true;
            yield return FullRunThroughTest.FreshEmptyScene();
        }

        float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);

        [UnityTest, Timeout(3600000)]
        public IEnumerator RecordRestlessPlayerSessions()
        {
            string flag = Path.Combine(Root, "collect_hunch.txt");
            if (!File.Exists(flag)) { Assert.Ignore("data collection is off (no AgentBridge/collect_hunch.txt)"); yield break; }
            var lines = File.ReadAllLines(flag);
            int sessions = lines.Length > 0 && int.TryParse(lines[0].Trim(), out var s) ? s : 2;
            int firstSeed = lines.Length > 1 && int.TryParse(lines[1].Trim(), out var fs) ? fs : 1;
            float secondsPerRoom = lines.Length > 2 && float.TryParse(lines[2].Trim(), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var sp) ? sp : 90f;
            string csv = Path.Combine(Root, "hunch_data.csv");

            for (int seed = firstSeed; seed < firstSeed + sessions; seed++)
            {
                rng = new System.Random(seed);
                SceneManager.LoadScene("Scene_Game");
                yield return null;
                yield return new WaitForSeconds(0.3f);
                pc = Object.FindAnyObjectByType<PlayerController>();
                pc.useSimulatedInput = true;
                inv = pc.GetComponent<PlayerInventory>();
                thrower = pc.GetComponent<ScrapThrower>();
                HunchModel.HunchesEnabled = false;
                HunchRecorder.Enabled = true;
                HunchRecorder.CurrentSeed = seed;
                Time.timeScale = 3f;
                for (int room = 1; room <= 5; room++)
                {
                    yield return PlayRoom(room, secondsPerRoom);
                    HunchRecorder.AppendTo(csv);
                }
                Time.timeScale = 1f;
                Debug.Log("[HunchData] session " + seed + " done");
            }
            HunchRecorder.Enabled = false;
            Assert.IsTrue(File.Exists(csv), "data file written");
            Debug.Log("[HunchData] rows in file: " + (File.ReadAllLines(csv).Length - 1));
        }

        Vector3 RandomPointNear(Vector3 c, float radius)
        {
            for (int i = 0; i < 20; i++)
            {
                Vector3 p = c + new Vector3(R(-radius, radius), 0f, R(-radius, radius));
                if (NavMesh.SamplePosition(p, out var hit, 1.5f, NavMesh.AllAreas)) return hit.position;
            }
            return c;
        }

        Vector3 RoomCentre(int room)
        {
            var robots = RobotBrain.All.Where(r => r.roomIndex == room).ToArray();
            if (robots.Length == 0) return pc.transform.position;
            Vector3 sum = Vector3.zero; int n = 0;
            foreach (var r in robots)
            {
                if (r.route != null) for (int i = 0; i < r.route.Count; i++) { sum += r.route.Get(i); n++; }
                else { sum += r.transform.position; n++; }
            }
            return sum / Mathf.Max(1, n);
        }

        void PutPlayerIn(int room)
        {
            Vector3 c = RoomCentre(room);
            for (int i = 0; i < 30; i++)
            {
                Vector3 p = RandomPointNear(c, 7f);
                if (RobotBrain.All.All(r => r.roomIndex != room || Vector3.Distance(r.transform.position, p) > 5f))
                {
                    pc.Teleport(p + Vector3.up * 0.05f, Quaternion.Euler(0f, R(0f, 360f), 0f));
                    return;
                }
            }
            pc.Teleport(c + Vector3.up * 0.05f, Quaternion.identity);
        }

        IEnumerator PlayRoom(int room, float seconds)
        {
            PutPlayerIn(room);
            yield return new WaitForSeconds(0.5f);
            float end = Time.time + seconds;
            int caughtSeen = GameManager.Instance.Captures;
            Vector3 centre = RoomCentre(room);
            while (Time.time < end)
            {
                if (GameManager.Instance.Captures != caughtSeen || GameManager.Instance.IsRespawning)
                {
                    pc.simulatedMove = Vector2.zero;
                    yield return new WaitUntil(() => !GameManager.Instance.IsRespawning);
                    caughtSeen = GameManager.Instance.Captures;
                    yield return new WaitForSeconds(0.3f);
                    PutPlayerIn(room);
                    continue;
                }
                inv.SetScraps(inv.MaxScraps);
                double pick = rng.NextDouble();
                if (pick < 0.40) yield return Move(RandomPointNear(pc.transform.position, 9f), sneak: false, switchToSneak: rng.NextDouble() < 0.5, centre);
                else if (pick < 0.65) yield return Move(RandomPointNear(pc.transform.position, 9f), sneak: true, switchToSneak: false, centre);
                else if (pick < 0.85) yield return Throw(RandomPointNear(pc.transform.position, 10f));
                else { pc.simulatedMove = Vector2.zero; yield return new WaitForSeconds(R(0.5f, 2.5f)); }
            }
            pc.simulatedMove = Vector2.zero;
        }

        RobotBrain Nearest(out float d)
        {
            RobotBrain best = null; d = 999f;
            foreach (var r in RobotBrain.All)
            {
                if (r == null || !r.isActiveAndEnabled) continue;
                float x = Vector3.Distance(r.transform.position, pc.transform.position);
                if (x < d) { d = x; best = r; }
            }
            return best;
        }

        IEnumerator Move(Vector3 target, bool sneak, bool switchToSneak, Vector3 centre)
        {
            // stay roughly in the room
            if (Vector3.Distance(target, centre) > 11f) target = RandomPointNear(centre, 6f);
            var path = new NavMeshPath();
            if (!NavMesh.SamplePosition(pc.transform.position, out var a, 1.5f, NavMesh.AllAreas) ||
                !NavMesh.CalculatePath(a.position, target, NavMesh.AllAreas, path) || path.status != NavMeshPathStatus.PathComplete)
                yield break;
            float t = 0f, total = R(3f, 7f);
            for (int i = 1; i < path.corners.Length && t < total; i++)
            {
                Vector3 c = path.corners[i];
                while (t < total)
                {
                    Vector3 p = pc.transform.position;
                    if (new Vector2(p.x - c.x, p.z - c.z).magnitude < 0.4f) break;
                    var r = Nearest(out float rd);
                    bool flee = r != null && rd < 2.2f;
                    Vector3 look = flee ? p + (p - r.transform.position).normalized * 3f : c;
                    pc.LookAt(new Vector3(look.x, pc.cameraPivot.position.y, look.z));
                    pc.simulatedSneak = sneak || (switchToSneak && t > total * 0.4f) || (flee && rng.NextDouble() < 0.5);
                    pc.simulatedMove = new Vector2(0f, 1f);
                    yield return null;
                    t += Time.deltaTime;
                }
            }
            pc.simulatedMove = Vector2.zero;
        }

        IEnumerator Throw(Vector3 target)
        {
            if (inv.Scraps == 0) yield break;
            Vector3 c = pc.cameraPivot.position;
            Vector3 dh = target - c; float h = dh.y; dh.y = 0f;
            float x = Mathf.Max(1f, dh.magnitude), g = Mathf.Abs(Physics.gravity.y);
            float v = ThrowMath.SpeedForRange(GameTuning.Get().throwMaxRange, Physics.gravity.y);
            float disc = v * v * v * v - g * (g * x * x + 2f * h * v * v);
            float tan = disc >= 0f ? (v * v - Mathf.Sqrt(disc)) / (g * x) : 1f;
            pc.LookAt(c + dh.normalized + Vector3.up * tan);
            yield return null;
            yield return null;
            thrower.TryThrow();
            yield return new WaitForSeconds(R(0.2f, 1.0f));
        }
    }
}
