using System.Collections.Generic;
using Numerics = System.Numerics;
using Unfinished.Data;
using Unfinished.Logic;
using Unfinished.Logic.MovableCaster;
using Unfinished.Presentation.Root;
using UnityEngine;

namespace Unfinished.Presentation
{
    public class CasterMoveController : MonoBehaviour, ISceneRoot, IRenderTicked, IMovableCasterView
    {
        public int Order => SceneOrder.World;

        private void OnEnable() => GameRoot.Instance.RegisterSceneRoot(this);
        private void OnDisable()
        {
            _logic = null;
            _casters.Clear();
            _paintedKey = 0;
            GameRoot.Instance.UnregisterSceneRoot(this);
        }

        [Tooltip("幕后主相机；留空则使用 Camera.main")]
        public Camera mainCam;

        private sealed class CasterEntry
        {
            public readonly GameObject Go;
            public readonly List<Renderer> Renderers = new();
            public readonly List<int> PropIds = new();
            public readonly List<Color> OriginalColors = new();

            public CasterEntry(GameObject go)
            {
                Go = go;
            }
        }

        private readonly Dictionary<int, CasterEntry> _casters = new();
        private CasterMoveLogic _logic;
        private int _paintedKey;

        public void Attach()
        {
            if (_logic != null) return;
            if (mainCam == null) mainCam = Camera.main;
            _logic = new CasterMoveLogic(this);
        }

        public void RenderTick(float deltaTime, in InputSnapshot input)
        {
            if (_logic == null) return;
            if (mainCam == null) mainCam = Camera.main;
            if (mainCam == null || !mainCam.enabled) return;

            _logic.Tick(deltaTime, in input);
        }

        public bool TryPickCaster(in Numerics.Vector2 pointerPosition, out CasterPick pick)
        {
            pick = default;
            if (mainCam == null || !mainCam.enabled) return false;

            Ray ray = mainCam.ScreenPointToRay(new Vector2(pointerPosition.X, pointerPosition.Y));
            if (!Physics.Raycast(ray, out RaycastHit hit, 1000f)) return false;

            Transform t = hit.transform;
            while (t != null)
            {
                GameObject go = t.gameObject;
                if (CasterMoveTable.TryGet(go.name, out _))
                {
                    int key = go.GetInstanceID();
                    if (!_casters.TryGetValue(key, out CasterEntry entry) || entry.Go == null)
                    {
                        entry = new CasterEntry(go);
                        _casters[key] = entry;
                    }
                    pick = new CasterPick(key, go.name);
                    return true;
                }
                t = t.parent;
            }
            return false;
        }

        public void ApplySelection(in CasterSelection selection)
        {
            if (_paintedKey != 0 && _paintedKey != selection.CasterKey)
            {
                RestoreColors(_paintedKey);
                _paintedKey = 0;
            }

            if (!selection.HasSelection || _paintedKey == selection.CasterKey) return;

            if (!TryPaintHighlight(selection.CasterKey, in selection.HighlightColor)) return;
            _paintedKey = selection.CasterKey;
        }

        public void ApplyMove(in CasterMove move)
        {
            if (_casters.TryGetValue(move.CasterKey, out CasterEntry entry) && entry.Go != null)
            {
                entry.Go.transform.Translate(new Vector3(move.Delta.X, move.Delta.Y, move.Delta.Z), Space.World);
            }
        }

        private bool TryPaintHighlight(int key, in Numerics.Vector4 rgba)
        {
            if (!_casters.TryGetValue(key, out CasterEntry entry) || entry.Go == null) return false;

            EnsureColors(entry);
            if (entry.Renderers.Count == 0) return false;
            ApplyColors(entry, new Color(rgba.X, rgba.Y, rgba.Z, rgba.W), false);
            return true;
        }

        private void RestoreColors(int key)
        {
            if (!_casters.TryGetValue(key, out CasterEntry entry) || entry.Go == null) return;
            ApplyColors(entry, Color.white, true);
        }

        private static void ApplyColors(CasterEntry entry, Color color, bool restore)
        {
            MaterialPropertyBlock block = new MaterialPropertyBlock();
            for (int i = 0; i < entry.Renderers.Count; i++)
            {
                Renderer renderer = entry.Renderers[i];
                if (renderer == null) continue;
                block.Clear();
                renderer.GetPropertyBlock(block);
                block.SetColor(entry.PropIds[i], restore ? entry.OriginalColors[i] : color);
                renderer.SetPropertyBlock(block);
            }
        }

        private static void EnsureColors(CasterEntry entry)
        {
            if (entry.Renderers.Count > 0) return;

            Renderer root = entry.Go.GetComponent<Renderer>();
            if (root != null) AddRenderer(entry, root);

            Renderer[] children = entry.Go.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < children.Length; i++)
            {
                if (children[i] != root) AddRenderer(entry, children[i]);
            }
        }

        private static void AddRenderer(CasterEntry entry, Renderer renderer)
        {
            if (renderer == null) return;
            Material mat = renderer.sharedMaterial;
            if (mat == null) return;

            string propName = null;
            if (mat.HasProperty("_BaseColor")) propName = "_BaseColor";
            else if (mat.HasProperty("_baseColor")) propName = "_baseColor";
            if (propName == null) return;

            entry.Renderers.Add(renderer);
            entry.PropIds.Add(Shader.PropertyToID(propName));
            entry.OriginalColors.Add(mat.GetColor(propName));
        }
    }
}
