using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using RoboDefenders.Core;
using RoboDefenders.Game;
using UnityEditor;
using UnityEngine;
using PlayerSettings = RoboDefenders.Core.PlayerSettings;

namespace RoboDefenders.EditModeTests
{
    // Acceptance tests of Specs/build-tower.md: a number in the MoveSettings asset that the game can't use doesn't
    // break the level. The numbers are set as a hand-edited asset file would set them, past the Inspector.
    public class BuildTowerSceneTests
    {
        private readonly List<Object> made = new List<Object>();

        [TearDown]
        public void CleanUp()
        {
            foreach (var o in made) Object.DestroyImmediate(o);
            made.Clear();
        }

        private MoveSettings Make(params (string field, float value)[] numbers)
        {
            var settings = ScriptableObject.CreateInstance<MoveSettings>();
            made.Add(settings);
            foreach (var (field, value) in numbers)
            {
                var f = typeof(MoveSettings).GetField(field, BindingFlags.Instance | BindingFlags.NonPublic);
                Assert.That(f, Is.Not.Null, $"MoveSettings keeps its field {field}");
                f.SetValue(settings, value);
            }
            return settings;
        }

        private static void AssertNamed(IReadOnlyList<string> problems, string name)
        {
            Assert.That(problems.Any(p => p.Contains(name)), Is.True, $"'{name}' is named in: {string.Join(" | ", problems)}");
        }

        [Test]
        public void TheProjectsMoveSettingsHaveNoProblems()
        {
            var guids = AssetDatabase.FindAssets("t:" + nameof(MoveSettings));
            Assert.That(guids, Is.Not.Empty, "a MoveSettings asset");
            foreach (var guid in guids)
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var asset = AssetDatabase.LoadAssetAtPath<MoveSettings>(path);
                Assert.That(asset.Problems(), Is.Empty, path);
            }
            Assert.That(Make().Problems(), Is.Empty, "a new asset has usable defaults");
        }

        [Test]
        public void UnusableMovementNumbersAreNamedAndTheDefaultsAreUsed()
        {
            var settings = Make(("speed", -4f), ("radius", 0.7f), ("turnSpeed", 500f), ("speedUpTime", float.NaN));
            var problems = settings.Problems();
            Assert.That(problems.Count, Is.EqualTo(3), string.Join(" | ", problems));
            AssertNamed(problems, "Radius");
            AssertNamed(problems, "Speed Up Time");

            var player = settings.ToPlayerSettings();
            Assert.That(player.Speed, Is.EqualTo(PlayerSettings.DefaultSpeed));
            Assert.That(player.Radius, Is.EqualTo(PlayerSettings.DefaultRadius));
            Assert.That(player.SpeedUpTime, Is.EqualTo(PlayerSettings.DefaultSpeedUpTime));
            Assert.That(player.TurnSpeed, Is.EqualTo(500f), "a usable number is kept");
            Assert.DoesNotThrow(() => Battle.ForLevel(Level.Main, new BattleSettings(), settings.ToPlayerSettings()), "the level starts");
        }

        [Test]
        public void UnusableCameraNumbersAreNamedAndTheDefaultsAreUsed()
        {
            var settings = Make(("cameraPitch", 0f), ("cameraDistance", -3f), ("cameraFollowTime", float.PositiveInfinity));
            var problems = settings.Problems();
            Assert.That(problems.Count, Is.EqualTo(3), string.Join(" | ", problems));
            AssertNamed(problems, "Camera Pitch");
            AssertNamed(problems, "Camera Distance");
            AssertNamed(problems, "Camera Follow Time");
            Assert.That(settings.CameraPitch, Is.EqualTo(55f));
            Assert.That(settings.CameraDistance, Is.EqualTo(17f));
            Assert.That(settings.CameraFollowTime, Is.EqualTo(0.2f));

            var other = Make(("cameraPitch", 91f), ("cameraDistance", float.NaN), ("cameraFollowTime", -0.1f));
            Assert.That(other.Problems().Count, Is.EqualTo(3), string.Join(" | ", other.Problems()));
            Assert.That(other.CameraPitch, Is.EqualTo(55f));
            Assert.That(other.CameraDistance, Is.EqualTo(17f));
            Assert.That(other.CameraFollowTime, Is.EqualTo(0.2f));
        }

        [Test]
        public void TheEdgesOfTheCameraNumbersAreKept()
        {
            var settings = Make(("cameraPitch", 90f), ("cameraDistance", 0.5f), ("cameraFollowTime", 0f));
            Assert.That(settings.Problems(), Is.Empty);
            Assert.That(settings.CameraPitch, Is.EqualTo(90f));
            Assert.That(settings.CameraDistance, Is.EqualTo(0.5f));
            Assert.That(settings.CameraFollowTime, Is.EqualTo(0f));
        }
    }
}
