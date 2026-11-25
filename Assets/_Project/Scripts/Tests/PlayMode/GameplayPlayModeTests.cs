// AI-assisted: Claude (Anthropic), 2026-11-25. Reviewed by: Berk, Bünyamin.
// Play Mode tests built on a tiny generated test level (a floor plane with a runtime NavMesh).
using System.Collections;
using System.Collections.Generic;
using Clink.Core;
using Clink.Player;
using Clink.Puzzle;
using Clink.Robot;
using Clink.Sound;
using NUnit.Framework;
using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Clink.Tests
{
    public class GameplayPlayModeTests
    {
        readonly List<GameObject> spawned = new List<GameObject>();
        GameTuning tuning;

        GameObject Spawn(string name, params System.Type[] comps)
        {
            var go = new GameObject(name, comps);
            spawned.Add(go);
            return go;
        }

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            yield return FullRunThroughTest.FreshEmptyScene();
            tuning = ScriptableObject.CreateInstance<GameTuning>(); // GDD defaults
            GameTuning.Override(tuning);
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var go in spawned) if (go != null) Object.Destroy(go);
            spawned.Clear();
            GameTuning.Override(null);
            Time.timeScale = 1f;
        }

        void BuildFloor(float size = 40f)
        {
            var floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
            floor.name = "TestFloor";
            floor.transform.localScale = new Vector3(size / 10f, 1f, size / 10f);
            spawned.Add(floor);
            var surface = floor.AddComponent<NavMeshSurface>();
            surface.collectObjects = CollectObjects.Children;
            surface.BuildNavMesh();
        }

        RobotBrain SpawnRobot(Vector3 pos, params Vector3[] waypoints)
        {
            var routeGo = Spawn("Route");
            foreach (var w in waypoints)
            {
                var wp = new GameObject("WP");
                wp.transform.SetParent(routeGo.transform);
                wp.transform.position = w;
            }
            var route = routeGo.AddComponent<PatrolRoute>();
            var go = Spawn("Robot");
            go.transform.position = pos;
            var agent = go.AddComponent<NavMeshAgent>();
            agent.radius = 0.4f;
            var brain = go.AddComponent<RobotBrain>();
            brain.route = route;
            return brain;
        }

        [UnityTest]
        public IEnumerator RobotInvestigatesHeardSoundAfterReactionDelay()
        {
            BuildFloor();
            var robot = SpawnRobot(Vector3.zero, new Vector3(-3, 0, 0), new Vector3(3, 0, 0));
            yield return null;
            yield return null;

            SoundEventBus.Emit(new Vector3(0, 0, 8), 10f, SoundType.ScrapImpact);
            yield return new WaitForSeconds(0.3f);
            Assert.AreEqual(RobotState.Patrol, robot.State, "reacts only after ~0.5 s");
            yield return new WaitForSeconds(0.4f);
            Assert.AreEqual(RobotState.Investigate, robot.State);
            var agent = robot.GetComponent<NavMeshAgent>();
            Assert.Less(Vector3.Distance(agent.destination, new Vector3(0, 0, 8)), 1.0f);
        }

        [UnityTest]
        public IEnumerator RobotIgnoresSoundOutsideRadius()
        {
            BuildFloor();
            var robot = SpawnRobot(Vector3.zero, new Vector3(-3, 0, 0), new Vector3(3, 0, 0));
            yield return null;
            SoundEventBus.Emit(new Vector3(0, 0, 12), 10f, SoundType.ScrapImpact);
            yield return new WaitForSeconds(0.8f);
            Assert.AreEqual(RobotState.Patrol, robot.State);
        }

        [UnityTest]
        public IEnumerator UnreachableSoundSendsRobotToNearestNavMeshPoint()
        {
            BuildFloor(20f);
            var robot = SpawnRobot(Vector3.zero, new Vector3(-3, 0, 0), new Vector3(3, 0, 0));
            yield return null;
            var target = new Vector3(0, 0, 11.5f); // just off the edge of the 20 m floor
            SoundEventBus.Emit(target, 15f, SoundType.ScrapImpact);
            yield return new WaitForSeconds(0.7f);
            Assert.AreEqual(RobotState.Investigate, robot.State);
            var dest = robot.GetComponent<NavMeshAgent>().destination;
            Assert.IsTrue(NavMesh.SamplePosition(dest, out _, 0.3f, NavMesh.AllAreas), "destination must be on the NavMesh");
            Assert.Less(Vector3.Distance(dest, target), 3f);
        }

        [UnityTest]
        public IEnumerator WalkingMakesFootstepsSneakingDoesNot()
        {
            BuildFloor();
            var p = Spawn("Player", typeof(CharacterController));
            p.transform.position = new Vector3(0, 1.1f, 0);
            var pc = p.AddComponent<PlayerController>();
            pc.useSimulatedInput = true;
            p.AddComponent<PlayerInventory>();

            int footsteps = 0;
            System.Action<SoundEvent> h = e => { if (e.type == SoundType.Footstep) footsteps++; };
            SoundEventBus.OnSound += h;
            try
            {
                pc.simulatedMove = new Vector2(0, 1);
                pc.simulatedSneak = false;
                yield return new WaitForSeconds(2f);
                Assert.GreaterOrEqual(footsteps, 1, "walking for 2 s should make noise");

                footsteps = 0;
                pc.simulatedSneak = true;
                yield return new WaitForSeconds(2f);
                Assert.AreEqual(0, footsteps, "sneaking must be silent");
                Assert.AreEqual(tuning.sneakSpeed, pc.CurrentSpeed, 0.05f);
            }
            finally { SoundEventBus.OnSound -= h; }
        }

        [UnityTest]
        public IEnumerator ThrownScrapMakesExactlyOneImpactSound()
        {
            BuildFloor();
            var scrap = GameObject.CreatePrimitive(PrimitiveType.Cube);
            spawned.Add(scrap);
            scrap.transform.localScale = new Vector3(0.25f, 0.08f, 0.15f);
            scrap.transform.position = new Vector3(0, 2f, 0);
            scrap.AddComponent<Rigidbody>();
            var piece = scrap.AddComponent<MetalPiece>();

            int impacts = 0;
            System.Action<SoundEvent> h = e => { if (e.type == SoundType.ScrapImpact) impacts++; };
            SoundEventBus.OnSound += h;
            try
            {
                piece.Launch(new Vector3(2f, 3f, 0f), null);
                yield return new WaitForSeconds(2.5f);
                Assert.AreEqual(1, impacts);
                Assert.AreEqual(1, piece.ImpactsEmitted);
                Assert.IsFalse(piece.InFlight);
            }
            finally { SoundEventBus.OnSound -= h; }
        }

        [UnityTest]
        public IEnumerator InventoryNeverExceedsThreeScraps()
        {
            var p = Spawn("Inv");
            var inv = p.AddComponent<PlayerInventory>();
            yield return null;
            for (int i = 0; i < 5; i++) inv.TryAddScrap();
            Assert.AreEqual(3, inv.Scraps);
        }

        [UnityTest]
        public IEnumerator PlateOpensDoorOnlyForRobotAndClosesAfterTimer()
        {
            tuning.doorStaysOpen = 1f; // shortened for the test
            BuildFloor();
            var doorGo = Spawn("Door");
            var door = doorGo.AddComponent<Door>();
            var plateGo = Spawn("Plate");
            plateGo.transform.position = new Vector3(5, 0, 5);
            var plate = plateGo.AddComponent<PressurePlate>();
            plate.linkedDoor = door;

            // the player standing on it does nothing
            var p = Spawn("Player", typeof(CharacterController));
            p.transform.position = new Vector3(5, 1.1f, 5);
            yield return new WaitForSeconds(0.5f);
            Assert.IsFalse(door.IsOpen, "the player alone must not trigger the plate");
            p.transform.position = new Vector3(15, 1.1f, 15);

            var robot = SpawnRobot(new Vector3(5, 0, 5), new Vector3(5, 0, 5), new Vector3(5.2f, 0, 5));
            yield return new WaitForSeconds(0.1f);
            Assert.IsFalse(door.IsOpen, "needs 0.2 s on the plate");
            yield return new WaitForSeconds(0.3f);
            Assert.IsTrue(door.IsOpen);

            robot.GetComponent<NavMeshAgent>().Warp(new Vector3(-5, 0, -5));
            robot.route.transform.GetChild(0).position = new Vector3(-5, 0, -5);
            robot.route.transform.GetChild(1).position = new Vector3(-5.2f, 0, -5);
            yield return new WaitForSeconds(0.5f);
            Assert.IsTrue(door.IsOpen, "stays open for the timer after the robot leaves");
            yield return new WaitForSeconds(1.0f);
            Assert.IsFalse(door.IsOpen, "closes when the timer ends");
        }

        [UnityTest]
        public IEnumerator CaptureSendsPlayerToCheckpointAndResetsRobot()
        {
            BuildFloor();
            var gmGo = Spawn("GameManager");
            var gm = gmGo.AddComponent<GameManager>();
            gm.captureDelay = 0.2f;

            var cpGo = Spawn("Checkpoint1");
            cpGo.transform.position = new Vector3(-10, 1, -10);
            var cp = cpGo.AddComponent<Checkpoint>();
            cp.roomIndex = 1;

            var p = Spawn("Player", typeof(CharacterController));
            p.tag = "Player";
            p.transform.position = new Vector3(4, 1.1f, 0);
            var pc = p.AddComponent<PlayerController>();
            pc.useSimulatedInput = true;
            p.AddComponent<PlayerInventory>();

            var mgrGo = Spawn("CheckpointManager");
            mgrGo.AddComponent<CheckpointManager>();

            var robot = SpawnRobot(Vector3.zero, Vector3.zero, new Vector3(0.2f, 0, 0));
            yield return null;
            yield return null;

            robot.GetComponent<NavMeshAgent>().Warp(new Vector3(4, 0, 0)); // walk into the player
            yield return null;
            yield return null;
            Assert.AreEqual(RobotState.Capture, robot.State);
            yield return new WaitForSeconds(0.4f);
            Assert.Less(Vector3.Distance(p.transform.position, cpGo.transform.position), 0.5f, "player is back at the checkpoint");
            Assert.AreEqual(RobotState.Patrol, robot.State, "robot reset to Patrol");
            Assert.AreEqual(1, gm.Captures);
        }

        [UnityTest]
        public IEnumerator EyeLightAndIconFollowState()
        {
            BuildFloor();
            var robot = SpawnRobot(Vector3.zero, new Vector3(-3, 0, 0), new Vector3(3, 0, 0));
            var lightGo = new GameObject("Eye");
            lightGo.transform.SetParent(robot.transform);
            var eye = lightGo.AddComponent<Light>();
            var iconGo = new GameObject("Icon");
            iconGo.transform.SetParent(robot.transform);
            var icon = iconGo.AddComponent<TextMesh>();
            var vis = robot.gameObject.AddComponent<RobotStateVisuals>();
            vis.eyeLight = eye;
            vis.stateIcon = icon;
            yield return null;
            Assert.AreEqual(vis.patrolColor, eye.color);
            Assert.AreEqual("", vis.CurrentIcon);

            SoundEventBus.Emit(new Vector3(0, 0, 5), 10f, SoundType.ScrapImpact);
            yield return new WaitForSeconds(0.7f);
            Assert.AreEqual(RobotState.Investigate, robot.State);
            Assert.AreEqual(vis.investigateColor, eye.color);
            Assert.AreEqual("?", vis.CurrentIcon);
        }

        [UnityTest]
        public IEnumerator ExitPanelWithThreeCellsOpensExitAndWins()
        {
            var gmGo = Spawn("GameManager");
            var gm = gmGo.AddComponent<GameManager>();
            var p = Spawn("Player", typeof(CharacterController));
            p.transform.position = new Vector3(0, 1.1f, 0);
            var pc = p.AddComponent<PlayerController>();
            pc.useSimulatedInput = true;
            var inv = p.AddComponent<PlayerInventory>();
            inv.SetCells(3);

            var exitDoorGo = Spawn("ExitDoor");
            var exitDoor = exitDoorGo.AddComponent<Door>();
            var panelGo = Spawn("ExitPanel");
            var panel = panelGo.AddComponent<ExitPanel>();
            panel.exitDoor = exitDoor;
            var exitGo = Spawn("ExitTrigger");
            exitGo.transform.position = new Vector3(0, 1, 6);
            var exit = exitGo.AddComponent<ExitTrigger>();
            exit.exitDoor = exitDoor;
            yield return null;

            panel.Interact(inv);
            Assert.AreEqual(3, gm.CellsInserted);
            Assert.AreEqual(0, inv.Cells);
            Assert.IsTrue(exitDoor.IsOpen);
            Assert.IsFalse(gm.HasWon);

            pc.Teleport(new Vector3(0, 1, 6), Quaternion.identity);
            yield return null;
            yield return null;
            Assert.IsTrue(gm.HasWon);
        }
    }
}
