using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace RoboDefenders.Game
{
    /// <summary>A point on the Game view in pixels from its bottom left, as `runtime simulate_pointer` takes it.</summary>
    public readonly struct ScreenPoint
    {
        public ScreenPoint(Vector2 at, Vector2 screen)
        {
            At = at;
            Screen = screen;
        }

        public Vector2 At { get; }
        public Vector2 Screen { get; }

        /// <summary>Inside the view. Something in front may still cover it.</summary>
        public bool OnScreen => At.x >= 0 && At.y >= 0 && At.x < Screen.x && At.y < Screen.y;
    }

    public enum LocateResult
    {
        Found,
        /// <summary>No active object, or more than one, has the name.</summary>
        NoSuchTarget,
        /// <summary>The object is there, but has no position on the screen.</summary>
        NoPosition,
    }

    /// <summary>Finds a named object on the screen: the centre of what it draws, or its own position if it draws nothing.</summary>
    public static class ScreenLocator
    {
        public static LocateResult Locate(string target, out ScreenPoint point, out string error)
        {
            point = default;
            error = null;
            var hits = ActiveObjects().Where(t => t.name == target).Take(2).ToList();
            if (hits.Count != 1)
            {
                error = hits.Count == 0
                    ? $"No active object named '{target}' in the loaded scenes."
                    : $"More than one active object is named '{target}'. Give the one you want a name of its own.";
                return LocateResult.NoSuchTarget;
            }
            var camera = Camera.main;
            if (camera == null)
            {
                error = "No active camera is tagged MainCamera, so nothing has a place on the screen.";
                return LocateResult.NoPosition;
            }
            var screen = new Vector2(camera.pixelWidth, camera.pixelHeight);
            var canvas = hits[0] is RectTransform ? hits[0].GetComponentInParent<Canvas>() : null;
            if (canvas != null)
            {
                var root = canvas.rootCanvas;
                var via = root.renderMode == RenderMode.ScreenSpaceOverlay ? null : root.worldCamera != null ? root.worldCamera : camera;
                var rect = (RectTransform)hits[0];
                point = new ScreenPoint(RectTransformUtility.WorldToScreenPoint(via, rect.TransformPoint(rect.rect.center)), screen);
                return LocateResult.Found;
            }
            var p = camera.WorldToScreenPoint(Centre(hits[0]));
            if (p.z <= 0)
            {
                error = $"'{target}' is behind the camera.";
                return LocateResult.NoPosition;
            }
            point = new ScreenPoint(p, screen);
            return LocateResult.Found;
        }

        private static Vector3 Centre(Transform t)
        {
            var renderers = t.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0) return t.position;
            var bounds = renderers[0].bounds;
            foreach (var r in renderers) bounds.Encapsulate(r.bounds);
            return bounds.center;
        }

        private static IEnumerable<Transform> ActiveObjects()
        {
            for (var i = 0; i < SceneManager.sceneCount; i++)
            {
                var scene = SceneManager.GetSceneAt(i);
                if (!scene.isLoaded) continue;
                foreach (var root in scene.GetRootGameObjects())
                    foreach (var t in root.GetComponentsInChildren<Transform>()) yield return t;
            }
        }
    }
}
