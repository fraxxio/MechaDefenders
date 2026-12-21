using System.Linq;
using NUnit.Framework;
using RoboDefenders.Core;
using RoboDefenders.Editor;
using RoboDefenders.Game;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace RoboDefenders.EditModeTests
{
    public class MainLevelSceneTests
    {
        /// <summary>Fails when Level.Main changed and the scene wasn't rebuilt (Game/Rebuild Main Level).</summary>
        [Test]
        public void TheSceneHasTheRightTileOnEveryCell()
        {
            var scene = EditorSceneManager.OpenPreviewScene(LevelBuilder.ScenePath);
            try
            {
                var view = scene.GetRootGameObjects().Select(o => o.GetComponent<LevelView>()).Single(v => v != null);
                var level = view.Level;
                var tiles = view.GetComponentsInChildren<MeshFilter>();
                Assert.That(tiles.Length, Is.EqualTo(level.Width * level.Height));
                var track = LayerMask.NameToLayer("Track");
                foreach (var tile in tiles)
                {
                    var p = tile.transform.position;
                    var cell = new Cell(Mathf.RoundToInt(p.x), Mathf.RoundToInt(p.z));
                    Assert.That(Vector3.Distance(p, LevelView.ToWorld(cell)), Is.LessThan(0.001f), tile.name);
                    var size = tile.GetComponent<MeshRenderer>().bounds.size;
                    Assert.That(Mathf.Max(size.x, size.z), Is.EqualTo(1f).Within(0.01f), $"{tile.name} is {size.x} by {size.z}");
                    Assert.That(tile.gameObject.layer == track, Is.EqualTo(level.Lane.Contains(cell)), $"{tile.name} at {cell}");
                }
                Assert.That(tiles.Select(t => t.transform.position).Distinct().Count(), Is.EqualTo(tiles.Length));
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(scene);
            }
        }
    }
}
