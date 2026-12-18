// AI-assisted: Claude (Anthropic), 2026-11-25. Reviewed by: Özge (level flow).
// Walks the player through the whole level with real CharacterController physics (no teleports),
// robots switched off, puzzle doors forced open. Reports every spot where the player gets stuck
// and the colliders around it, so a blocked doorway or a badly placed prop is caught by CI.
// AI-assisted: Claude (Anthropic), 2026-12-19: walks Rooms 4 and 5 too.
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Clink.Core;
using Clink.Player;
using Clink.Puzzle;
using Clink.Robot;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Clink.Tests
{
    public class WalkabilityTest
    {
        PlayerController pc;
        readonly List<string> problems = new List<string>();
        readonly StringBuilder trace = new StringBuilder();

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.timeScale = 1f;
            yield return FullRunThroughTest.FreshEmptyScene();
        }

        static string PathOf(Transform t)
        {
            var parts = new List<string>();
            for (int i = 0; t != null && i < 5; i++, t = t.parent) parts.Insert(0, t.name);
            return string.Join("/", parts);
        }

        IEnumerator WalkTo(string label, float x, float z, float timeout = 15f)
        {
            Vector3 target = new Vector3(x, 0f, z);
            float t = 0f, stillFor = 0f;
            Vector3 last = pc.transform.position;
            while (t < timeout)
            {
                Vector3 p = pc.transform.position;
                Vector3 d = target - new Vector3(p.x, 0f, p.z);
                if (d.magnitude < 0.3f) break;
                pc.LookAt(new Vector3(x, pc.cameraPivot.position.y, z));
                pc.simulatedMove = new Vector2(0f, 1f);
                yield return null;
                t += Time.deltaTime;
                float moved = (pc.transform.position - last).magnitude;
                last = pc.transform.position;
                stillFor = moved < 0.002f ? stillFor + Time.deltaTime : 0f;
                if (stillFor > 1.0f) break;
            }
            pc.simulatedMove = Vector2.zero;
            Vector3 end = pc.transform.position;
            float miss = Vector2.Distance(new Vector2(end.x, end.z), new Vector2(x, z));
            trace.AppendLine(string.Format("{0} -> ({1},{2}) reached at ({3:F2},{4:F2}) miss {5:F2}", label, x, z, end.x, end.z, miss));
            if (miss > 0.5f)
            {
                var near = Physics.OverlapSphere(end + Vector3.up * 0.9f, 1.1f)
                    .Where(c => !c.transform.IsChildOf(pc.transform) && !c.isTrigger)
                    .Select(c => PathOf(c.transform) + " (" + c.GetType().Name + ")").Distinct().Take(8);
                problems.Add(string.Format("STUCK going to {0} ({1},{2}) at ({3:F2},{4:F2}); colliders near: {5}",
                    label, x, z, end.x, end.z, string.Join("; ", near)));
                pc.Teleport(target + Vector3.up * 0.05f, pc.transform.rotation); // continue the walk
                yield return null;
            }
        }

        [UnityTest]
        public IEnumerator PlayerCanWalkTheWholeLevel()
        {
            SceneManager.LoadScene("Scene_Game");
            yield return null;
            yield return new WaitForSeconds(0.3f);
            pc = Object.FindAnyObjectByType<PlayerController>();
            pc.useSimulatedInput = true;
            foreach (var r in RobotBrain.All.ToArray()) r.gameObject.SetActive(false);
            foreach (var d in Object.FindObjectsByType<Door>()) d.SetOpen(true);
            yield return new WaitForSeconds(1.5f);

            // Room 1
            yield return WalkTo("R1 east of start", 4f, 3f);
            yield return WalkTo("R1 gap past lockers", 4f, 7.5f);
            yield return WalkTo("R1 cell bench", -3.4f, 9.2f);
            yield return WalkTo("R1 north door approach", 0f, 11f);
            yield return WalkTo("R1 doorway", 0f, 12.6f);
            yield return WalkTo("Corridor 1-2", 0f, 14f);
            yield return WalkTo("R2 entry", 0f, 17.4f);
            // Room 2
            yield return WalkTo("R2 middle", 1f, 22f);
            yield return WalkTo("R2 closet door front", 4f, 24.8f);
            yield return WalkTo("R2 closet inside", 4.3f, 27.2f);
            // the plate lets go while the player is inside: the door must wait instead of locking them in
            var door2 = Object.FindObjectsByType<Door>().First(d => d.name == "Door_Room2");
            door2.SetOpen(false);
            yield return new WaitForSeconds(0.5f);
            if (!door2.IsOpen || !door2.ClosePending) problems.Add("Room 2 closet door closed on the player");
            yield return WalkTo("R2 closet back out", 4f, 24.8f);
            yield return null;
            if (door2.IsOpen) problems.Add("Room 2 closet door did not close after the player left");
            door2.SetOpen(true);
            yield return new WaitForSeconds(1.2f);
            yield return WalkTo("R2 plate", -4.5f, 24f);
            yield return WalkTo("R2 north door approach", 0f, 27f);
            yield return WalkTo("R2 doorway", 0f, 30.4f);
            yield return WalkTo("Corridor 2-3", 0f, 32f);
            yield return WalkTo("R3 entry", 0f, 35.4f);
            // Room 3
            yield return WalkTo("R3 west aisle start", -5.2f, 35.6f);
            yield return WalkTo("R3 west aisle end", -5.2f, 44.8f);
            yield return WalkTo("R3 cross aisle", -4.2f, 45.4f);
            yield return WalkTo("R3 closet inside", -4.4f, 47.4f);
            yield return WalkTo("R3 closet back out", -5.2f, 44.8f);
            yield return WalkTo("R3 west aisle back", -5.2f, 35.6f);
            yield return WalkTo("R3 east aisle start", 5.2f, 35.8f);
            yield return WalkTo("R3 east plate", 5.5f, 40f);
            yield return WalkTo("R3 east aisle end", 5.2f, 46.6f);
            yield return WalkTo("R3 north corner", 3f, 47.6f);
            yield return WalkTo("R3 north door approach", 0f, 48.6f);
            yield return WalkTo("R3 doorway", 0f, 50.5f);
            yield return WalkTo("Corridor 3-4", 0f, 52f);
            yield return WalkTo("R4 entry", 0f, 55.4f);
            // Room 4: east lane to the cell, north aisle, west lane, centre lane
            yield return WalkTo("R4 east lane start", 5.3f, 57.6f);
            yield return WalkTo("R4 east lane end", 5.3f, 68.6f);
            yield return WalkTo("R4 cell stand", 5.6f, 69.8f);
            yield return WalkTo("R4 north aisle", 0f, 70.2f);
            yield return WalkTo("R4 north-west corner", -5.3f, 70.2f);
            yield return WalkTo("R4 west lane end", -5.3f, 57.6f);
            yield return WalkTo("R4 centre lane start", 0f, 57.6f);
            yield return WalkTo("R4 centre lane end", 0f, 69.2f);
            yield return WalkTo("R4 doorway", 0f, 72.5f);
            yield return WalkTo("Corridor 4-5", 0f, 74f);
            yield return WalkTo("R5 entry", 0f, 77.4f);
            // Room 5: east side to the lever, north lane to the vault, round the south of the reactor, exit
            yield return WalkTo("R5 east", 6.4f, 84.5f);
            yield return WalkTo("R5 lever", 7.3f, 88f);
            yield return WalkTo("R5 north lane", 2f, 90.6f);
            // the vault doorway frame sticks 1.1 m into the room (to z 88.9): walk in under it, from the south
            yield return WalkTo("R5 north of reactor", -3.8f, 88.2f);
            yield return WalkTo("R5 vault front", -6f, 88.2f);
            yield return WalkTo("R5 vault inside", -6.4f, 92f);
            yield return WalkTo("R5 vault back out", -6f, 88.2f);
            yield return WalkTo("R5 west lane", -5.5f, 84f);
            yield return WalkTo("R5 south-west", -4f, 80f);
            yield return WalkTo("R5 south-east", 4f, 80f);
            yield return WalkTo("R5 east again", 6.4f, 86f);
            yield return WalkTo("R5 exit panel", 6f, 91.4f);
            yield return WalkTo("R5 exit approach", 0f, 91.6f);
            yield return WalkTo("Exit doorway", 0f, 94.5f);
            // the exit trigger starts at z 95.4: walking in ends the game (controls switch off there)
            yield return WalkTo("Exit corridor", 0f, 95.8f);

            yield return null;
            if (GameManager.Instance == null || !GameManager.Instance.HasWon) problems.Add("walking into the exit corridor did not win");
            Debug.Log("[Walkability]\n" + trace);
            Assert.IsEmpty(problems, string.Join("\n", problems) + "\n--- trace ---\n" + trace);
        }
    }
}
