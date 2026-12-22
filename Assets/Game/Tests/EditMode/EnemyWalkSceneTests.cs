using System.Linq;
using NUnit.Framework;
using RoboDefenders.Editor;
using RoboDefenders.Game;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace RoboDefenders.EditModeTests
{
    // Acceptance tests of Specs/enemy-walk.md: what the saved MainLevel scene must hold.
    public class EnemyWalkSceneTests
    {
        [Test]
        public void TheSceneHasOneBattleViewOutsideTheLevelAndNoEnemyYet()
        {
            var scene = EditorSceneManager.OpenPreviewScene(LevelBuilder.ScenePath);
            try
            {
                var all = scene.GetRootGameObjects().SelectMany(o => o.GetComponentsInChildren<Transform>(true)).ToList();
                var views = all.Select(t => t.GetComponent<BattleView>()).Where(v => v != null).ToList();
                Assert.That(views.Count, Is.EqualTo(1), "one BattleView in MainLevel");
                Assert.That(views[0].GetComponentInParent<LevelView>(true), Is.Null,
                    "the BattleView is outside the Level object, which the level builder replaces");
                Assert.That(views[0].gameObject.activeSelf && views[0].enabled, Is.True);
                Assert.That(all.Where(t => t.name == BattleView.EnemyName), Is.Empty, "no enemy is saved in the scene");
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(scene);
            }
        }
    }
}
