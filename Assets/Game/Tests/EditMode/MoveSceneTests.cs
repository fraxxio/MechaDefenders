using System.Linq;
using NUnit.Framework;
using RoboDefenders.Editor;
using RoboDefenders.Game;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace RoboDefenders.EditModeTests
{
    // Acceptance tests of Specs/move.md: the MainLevel scene has the character and the following camera, and all their
    // numbers are in one MoveSettings asset.
    public class MoveSceneTests
    {
        [Test]
        public void TheCharacterAndTheCameraShareOneMoveSettingsAsset()
        {
            var scene = EditorSceneManager.OpenPreviewScene(LevelBuilder.ScenePath);
            try
            {
                var roots = scene.GetRootGameObjects();
                var players = roots.SelectMany(o => o.GetComponentsInChildren<PlayerView>(true)).ToList();
                Assert.That(players.Count, Is.EqualTo(1), "one PlayerView in MainLevel");
                Assert.That(players[0].GetComponentInParent<LevelView>(true), Is.Null, "outside the Level object, which the level builder replaces");
                var cameras = roots.SelectMany(o => o.GetComponentsInChildren<FollowCamera>(true)).ToList();
                Assert.That(cameras.Count, Is.EqualTo(1), "one FollowCamera in MainLevel");
                Assert.That(cameras[0].GetComponent<Camera>(), Is.Not.Null, "the FollowCamera is on the camera");
                Assert.That(cameras[0].CompareTag("MainCamera"), Is.True, "on the Main Camera");

                var settings = players[0].Settings;
                Assert.That(settings, Is.Not.Null, "the PlayerView has its MoveSettings");
                Assert.That(cameras[0].Settings, Is.SameAs(settings), "the camera uses the same MoveSettings");
                Assert.That(AssetDatabase.GetAssetPath(settings), Does.StartWith("Assets/").And.EndWith(".asset"), "a saved asset, so it can be changed in the Inspector");

                Assert.That(settings.Speed, Is.EqualTo(4f), "4 cells a second");
                Assert.That(settings.SpeedUpTime, Is.GreaterThanOrEqualTo(0f).And.LessThanOrEqualTo(0.3f), "it gets going quickly");
                Assert.That(settings.SlowDownTime, Is.GreaterThanOrEqualTo(0f).And.LessThanOrEqualTo(0.3f), "it stops quickly");
                Assert.That(settings.TurnSpeed, Is.GreaterThan(0f));
                Assert.That(settings.Radius, Is.GreaterThan(0f).And.LessThan(0.5f));
                Assert.That(settings.CameraPitch, Is.GreaterThan(0f).And.LessThanOrEqualTo(90f), "the camera looks down");
                Assert.That(settings.CameraDistance, Is.GreaterThan(0f));
                Assert.That(settings.CameraFollowTime, Is.GreaterThanOrEqualTo(0f));

                var core = settings.ToPlayerSettings();
                Assert.That(core.Speed, Is.EqualTo(settings.Speed));
                Assert.That(core.SpeedUpTime, Is.EqualTo(settings.SpeedUpTime));
                Assert.That(core.SlowDownTime, Is.EqualTo(settings.SlowDownTime));
                Assert.That(core.TurnSpeed, Is.EqualTo(settings.TurnSpeed));
                Assert.That(core.Radius, Is.EqualTo(settings.Radius));
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(scene);
            }
        }
    }
}
